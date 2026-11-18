# Smart Canteen Architecture

## 1. System architecture

Smart Canteen is a modular monolith. This keeps deployment and transactions simple for a college-scale system while preserving clear boundaries that can later be extracted into services.

```mermaid
flowchart LR
    Browser[React + Vite SPA] -->|HTTPS REST / JWT| API[ASP.NET Core Web API]
    Browser <-->|WebSocket / SignalR| Hub[OrderHub]
    API --> Auth[Identity and access]
    API --> Menu[Menu module]
    API --> Ordering[Ordering module]
    API --> Queue[Pickup queue module]
    API --> Payment[Payment abstraction]
    API --> Reporting[Reporting module]
    Auth --> DB[(SQL Server)]
    Menu --> DB
    Ordering --> DB
    Queue --> DB
    Payment --> DB
    Reporting --> DB
    API --> Hub
```

- **Frontend:** React, React Router, Axios, Context API, SignalR client, responsive CSS.
- **API:** ASP.NET Core 10 controllers, DTOs, Fluent-style validation implemented with data annotations and service validation, global problem-details errors, dependency injection.
- **Persistence:** EF Core and SQL Server. Controllers never expose entities directly.
- **Real time:** SignalR. The server assigns authenticated users to private groups; clients cannot choose another user's group.
- **Deployment:** SPA and API are independently deployable. SQL Server is external. Secrets come from environment variables or .NET user secrets.

## 2. ER diagram and relationships

```mermaid
erDiagram
    USERS ||--o{ ORDERS : places
    USERS ||--o{ NOTIFICATIONS : receives
    USERS ||--o{ REVIEWS : writes
    CATEGORIES ||--o{ FOOD_ITEMS : contains
    CANTEEN_TABLES ||--o{ ORDERS : serves
    ORDERS ||--|{ ORDER_ITEMS : contains
    FOOD_ITEMS ||--o{ ORDER_ITEMS : ordered_as
    ORDERS ||--o| QUEUE_ENTRIES : may_enter
    ORDERS ||--o{ PAYMENTS : paid_by
    ORDERS ||--o{ NOTIFICATIONS : produces
    FOOD_ITEMS ||--o{ REVIEWS : receives
    USERS {
      uuid UserId PK
      string FullName
      string Email UK
      string PasswordHash
      string PhoneNumber
      string Role
      bool IsActive
      datetime CreatedAt
    }
    CATEGORIES {
      int CategoryId PK
      string CategoryName UK
      string Description
    }
    FOOD_ITEMS {
      int FoodItemId PK
      string Name
      decimal Price
      int CategoryId FK
      bool IsAvailable
      int PreparationTimeMinutes
    }
    CANTEEN_TABLES {
      int TableId PK
      string TableNumber UK
      bytes QrTokenHash UK
      int Capacity
      bool IsActive
    }
    ORDERS {
      uuid OrderId PK
      uuid UserId FK
      int TableId FK
      string GuestAccessTokenHash
      string OrderType
      decimal TotalAmount
      string OrderStatus
      string PaymentStatus
      datetime PickupTime
      rowversion Version
    }
    ORDER_ITEMS {
      int OrderItemId PK
      uuid OrderId FK
      int FoodItemId FK
      int Quantity
      decimal UnitPrice
      decimal Subtotal
      string Customization
    }
    QUEUE_ENTRIES {
      int QueueEntryId PK
      uuid OrderId FK,UK
      string QueueToken UK
      long SequenceNumber UK
      string QueueStatus
    }
    PAYMENTS {
      uuid PaymentId PK
      uuid OrderId FK
      decimal Amount
      string PaymentMethod
      string PaymentStatus
    }
    NOTIFICATIONS {
      long NotificationId PK
      uuid UserId FK
      uuid OrderId FK
      string GuestAccessTokenHash
      bool IsRead
    }
    REVIEWS {
      int ReviewId PK
      uuid UserId FK
      int FoodItemId FK
      int Rating
    }
```

Relationship rules:

- A category has many food items; a food item belongs to exactly one category.
- A user may place many orders. `UserId` is nullable only for guest dine-in orders.
- A canteen table has many orders; `TableId` is required only for dine-in orders.
- Every order has one or more order items. Snapshot prices are stored on order items for auditability.
- Only pre-order and takeaway orders have a queue entry. `OrderId` is unique in `QueueEntries`.
- An order can have multiple payment attempts, but at most one successful payment.
- A user may review a food item once, enforced by a composite unique index.

## 3. Database schema

All timestamps are UTC `datetime2`. Money uses `decimal(18,2)`. Enum-like values use constrained strings in the initial schema and are validated by the domain layer.

| Table | Important columns and constraints | Indexes |
|---|---|---|
| Users | `UserId uniqueidentifier PK`, `FullName nvarchar(120)`, `Email nvarchar(256) UK`, `PasswordHash nvarchar(500)`, `PhoneNumber nvarchar(20)`, `Role nvarchar(30)`, `CreatedAt`, `IsActive bit` | unique normalized email; role/status |
| Categories | `CategoryId int identity PK`, `CategoryName nvarchar(80) UK`, `Description nvarchar(500)` | unique name |
| FoodItems | required category FK, name, description, price, image URL, availability, preparation minutes, created/updated | category + availability; name |
| CanteenTables | number, **SHA-256 QR token hash only**, capacity, active, created/updated | unique number; unique token hash |
| Orders | nullable user/table FKs, optional guest token hash, type, totals, order/payment statuses, pickup time, estimate, timestamps, `rowversion` | user+created; status+created; table+status |
| OrderItems | order and food FKs, quantity, unit price, subtotal, optional customization | order; food |
| QueueEntries | unique order FK, public queue token, unique monotonic sequence, status, timestamps | unique active sequence; status+sequence |
| Payments | order FK, amount, method/status, provider and transaction references, timestamps | order+created; unique provider transaction reference when non-null |
| Notifications | nullable user FK, order FK, optional guest token hash, message, read flag, created | user+read+created; order |
| Reviews | user and food FKs, rating 1..5, comment, created/updated | unique `(UserId, FoodItemId)`; food+created |
| QueueSequence | singleton key and `NextValue bigint` used for concurrency-safe sequence allocation | PK |

Check constraints enforce positive prices, quantities, capacities, preparation durations, and review range. Delete behavior is restrictive for transactional records and cascade only from orders to owned order items.

## 4. REST API structure

All protected endpoints require JWT. Role annotations are applied at the API boundary and ownership is checked again in services.

| Area | Endpoints | Access |
|---|---|---|
| Auth | `POST /api/auth/register`, `POST /api/auth/login`, `GET/PUT /api/auth/profile` | public / user |
| Menu | `GET /api/categories`, `GET /api/food-items`, `GET /api/food-items/{id}` | public |
| Menu admin | category and food item `POST`, `PUT`, `DELETE`; `PATCH /availability` | Admin |
| Orders | `POST /api/orders`, `GET /api/orders/my`, `GET /api/orders/{id}`, `POST /api/orders/{id}/cancel` | Customer/guest owner |
| Operations | `GET /api/orders?status=&type=`, `PUT /api/orders/{id}/status` | Kitchen/Staff/Admin, transition-specific |
| Tables | CRUD, `POST /{id}/rotate-qr`, `GET /{id}/qr.png` | Admin |
| QR session | `POST /api/table-sessions/resolve`, `POST /api/table-sessions/refresh` | public, rate-limited |
| Queue | `GET /api/queue/orders/{orderId}`, `GET /api/queue/active` | owner / staff |
| Payments | `POST /api/payments`, `POST /api/payments/{id}/mock-confirm`, `POST /api/payments/webhook`, `GET /api/payments/order/{orderId}` | owner; webhook verifies provider signature |
| Notifications | list, unread count, mark read, mark all read | authenticated owner |
| Reviews | list by food, create/update/delete own review | public read / Customer write |
| Admin | summary, sales series, popular items, users, user role/active state | Admin |
| Health | `GET /health`, `GET /health/ready` | public / infrastructure |

Responses use RFC 9457 problem details for errors. List endpoints support pagination and bounded page sizes.

## 5. Frontend pages and routes

| Route | Page | Guard |
|---|---|---|
| `/` | landing/menu | public |
| `/menu`, `/menu/:id` | menu and item detail | public |
| `/login`, `/register` | authentication | anonymous |
| `/table/:token` | resolve QR, then dine-in menu | signed table session |
| `/cart`, `/checkout` | cart and checkout | order-context aware |
| `/orders/:id/track` | live tracking | owner/guest capability |
| `/account`, `/account/orders`, `/account/notifications` | customer dashboard | Customer |
| `/admin/*` | overview, menu, categories, tables/QR, users, analytics, settings | Admin |
| `/kitchen` | live kitchen board | KitchenStaff/Admin |
| `/staff` | ready-to-serve/collect board | CanteenStaff/Admin |
| `/forbidden`, `*` | access denied / not found | public |

`AuthContext`, `CartContext`, and `RealtimeContext` own cross-cutting state. Feature API modules use one configured Axios client. Route guards improve UX; backend authorization remains authoritative.

## 6. Role-permission matrix

| Capability | Customer | Admin | Kitchen | Canteen staff | Guest dine-in |
|---|:---:|:---:|:---:|:---:|:---:|
| Browse menu | yes | yes | yes | yes | yes |
| Place pre-order/takeaway | yes | optional | no | no | no |
| Place dine-in order | yes | optional | no | no | yes, valid QR session |
| View own order | yes | all | operational | ready orders | capability-owned order |
| Cancel pending own order | yes | yes | no | no | yes |
| Manage menu/tables/users | no | yes | no | no | no |
| Accept/start preparation/ready | no | override | yes | no | no |
| Mark served/collected | no | override | no | yes | no |
| View analytics/revenue | no | yes | no | no | no |
| Submit review | yes | no | no | no | no |

## 7. Secure QR ordering workflow

1. Admin creates a table. The API generates 32 random bytes and returns the base64url token once for QR generation.
2. SQL Server stores only `SHA-256(token + server pepper)`, never the raw token. Rotating a QR invalidates the previous token.
3. The QR URL is `/table/{opaqueToken}`; it contains no table ID or number.
4. The SPA posts the token to `table-sessions/resolve`. The API performs a fixed-time hash comparison and checks table activity.
5. The API issues a short-lived, signed table-session token containing only an internal table claim and nonce. The UI displays the resolved table label.
6. Order creation submits the table-session token, not a `TableId`. The server derives the table from its validated claim.
7. Guest order creation returns a separate high-entropy guest order capability. Only its hash is persisted; it permits tracking/cancellation for that order, not listing table orders.
8. Authenticated users use normal ownership checks. Multiple scans create independent table sessions and independent orders.

Rate limiting, token rotation, active-table checks, short session lifetime, TLS, and log redaction protect the workflow.

## 8. Virtual queue algorithm

Queue position is not stored. Only an immutable sequence number is stored.

1. In the same serializable transaction as order creation, lock the singleton `QueueSequence` row using SQL Server update locking and increment `NextValue`.
2. Create one queue entry with that sequence and a unique human-friendly token. A unique index prevents duplicate sequences and order entries; transient deadlocks are retried.
3. Dine-in orders skip this process entirely.
4. Position for active entry `q` is `1 + COUNT(active entries with SequenceNumber < q.SequenceNumber)`. Orders ahead are `position - 1`.
5. Estimate equals the bounded sum/rolling average of active work ahead, adjusted by configured kitchen parallelism. It is advisory.
6. Ready, collected, cancelled, and expired entries leave the active set. Remaining positions therefore update automatically without rewriting rows.
7. After a membership/status change, the server publishes queue snapshots only to affected order/user groups.

This is fair by committed sequence, concurrency safe, and does not retain stale queue positions.

## 9. Order state machine

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Accepted
    Pending --> Cancelled
    Accepted --> Preparing
    Preparing --> Ready
    Ready --> Served: DineIn only
    Ready --> Collected: PreOrder/Takeaway only
    Cancelled --> [*]
    Served --> [*]
    Collected --> [*]
```

Kitchen may perform `Pending -> Accepted -> Preparing -> Ready`. Canteen staff may perform `Ready -> Served/Collected` according to order type. Admin has an audited override, but still cannot make a type-invalid transition. Customer cancellation is allowed only from `Pending` and may trigger a refund workflow.

## 10. SignalR communication

1. JWT is validated during the hub handshake. The server adds connections to `user:{UserId}` and server-authorized role groups.
2. Guest tracking connections present the guest order capability; the server validates it before joining `order:{OrderId}`.
3. Order creation commits first, then an event dispatcher sends `OrderCreated` to `role:kitchen` and `DashboardStatsChanged` to `role:admin`.
4. Status changes send `OrderStatusChanged` to the private user/order group, plus filtered updates to kitchen/staff groups.
5. Queue membership changes send `QueuePositionChanged` to affected private order groups.
6. Clients treat events as invalidation hints and refetch canonical REST resources after reconnect. No authorization decision relies on client event payloads.

For production reliability, domain events will use an outbox table and background dispatcher so a committed change is not lost if SignalR delivery temporarily fails.

## 11. Security baseline

- Passwords are hashed by ASP.NET `PasswordHasher<TUser>` (PBKDF2); hashes and secrets are never returned.
- JWT signing keys, QR pepper, and DB credentials are configuration secrets, not committed values.
- Short access-token lifetime; issuer, audience, signature, expiry and role claims are validated.
- DTO allowlists prevent over-posting. Prices, totals, roles, table identity and state transitions are calculated server-side.
- Ownership filters are applied in database queries to avoid fetching unauthorized rows.
- CORS uses explicit configured origins. Authentication, QR validation, and payment endpoints are rate limited.
- Structured logs redact authorization, QR, guest, and payment tokens.
- Optimistic concurrency (`rowversion`) protects status updates.

## 12. Implementation roadmap and gates

1. **Architecture:** this document; architecture review complete.
2. **Project setup:** .NET 10 API, Vite React SPA, SQL Server/EF configuration, CORS, health check, successful builds.
3. **Authentication:** migrations, registration/login/profile, JWT/RBAC, tests.
4. **Menu:** categories/food CRUD, availability, filtering, admin UI, tests.
5. **Cart and ordering:** all three order types, transactional totals, state machine foundations, tests.
6. **QR ordering:** table CRUD, token hashing/rotation, QR output, guest capability, mobile flow, tests.
7. **Kitchen/staff:** role dashboards, valid transitions, tests.
8. **Virtual queue:** transactional sequencing, dynamic positions/estimates, concurrency tests.
9. **Real time:** SignalR groups/events/reconnect behavior, integration tests.
10. **Payments and analytics:** provider abstraction, signed mock workflow, reporting and charts.
11. **Finalization:** end-to-end, security and responsive tests, Postman collection, deployment docs.

Each phase must compile and its core tests must pass before the next phase begins.
