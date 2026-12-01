# Implementation status

Last verified: 2026-12-01

## Completed

### Phase 1 — Architecture and planning

- Architecture, normalized ER model and schema
- REST endpoint and frontend route maps
- Role-permission matrix
- Secure opaque QR workflow
- Concurrency-safe dynamic pickup queue algorithm
- Order state machine and SignalR group workflow

Primary artifact: `docs/ARCHITECTURE.md`

### Phase 2 — Project setup

- .NET 10 Web API and React/Vite projects
- EF Core SQL Server provider and `ApplicationDbContext`
- Explicit credentialed CORS policy
- Portable logging and RFC problem-details fallback
- Health/system endpoints and Axios integration
- Responsive application shell

Verified:

- Backend Release build: 0 warnings, 0 errors
- Frontend production build: successful
- `GET /health`: 200
- `GET /api/system`: 200
- frontend CORS preflight: 204 with the configured origin

### Phase 3 — Authentication and authorization

- SQL Server `Users` table migration with unique normalized email
- PBKDF2 password hashing using ASP.NET `PasswordHasher<TUser>`
- Registration, login and protected profile endpoints
- JWT issuer, audience, signature, lifetime and role validation
- Backend role policy probe and frontend role-aware route guard
- React registration/login/profile pages and session context
- Secrets kept out of committed configuration

Verified against SQL Server LocalDB database `SmartCanteen_Phase3`:

| Scenario | Expected | Result |
|---|---:|---:|
| Weak password | 400 | pass |
| Valid registration | 201 | pass |
| Registration role assignment | Customer | pass |
| Duplicate email | 409 | pass |
| Invalid login | 401 | pass |
| Anonymous profile | 401 | pass |
| Valid login | 200 | pass |
| Authorized own profile | 200 | pass |
| Tampered JWT | 401 | pass |
| Customer accessing Admin endpoint | 403 | pass |

### Phase 4 — Menu and category management

- Normalized `Categories` and `FoodItems` entities with constraints and indexes
- Versioned EF Core `MenuCatalog` migration and design-time context factory
- Public active/available menu APIs with search, category filters, and stable sorting
- Admin-only category and food-item CRUD APIs
- Category reference protection and server-side URL, price, and preparation-time validation
- Administrator bootstrap flow controlled entirely by secret configuration
- Searchable responsive customer menu with image fallbacks and empty/error/loading states
- Administrator menu workspace with create, edit, delete, active-state, and availability controls
- Vercel SPA rewrite configuration and usable mobile navigation

Verified against SQL Server LocalDB database `SmartCanteen`:

| Scenario | Expected | Result |
|---|---:|---:|
| Administrator bootstrap and login | Admin token | pass |
| Admin creates category and food item | 201 | pass |
| Public category filter returns available item | 200 | pass |
| Unavailable item omitted from public menu | empty result | pass |
| Delete referenced category | 409 | pass |
| Anonymous admin request | 401 | pass |
| API Release build | 0 warnings/errors | pass |
| Frontend production build | successful | pass |

### Phase 5 - Cart and ordering

- Persistent customer cart with quantity limits and per-item instructions
- Takeaway and scheduled pre-order checkout
- SQL Server `Orders` and `OrderItems` migration with snapshot prices and restrictive foreign keys
- Server-side availability checks, price calculation, totals and pickup-time validation
- Authenticated order creation, order history, order detail and pending-order cancellation APIs
- Customer order history and tracking pages with responsive status presentation
- Pay-at-counter payment placeholder without collecting financial credentials

Verified:

| Scenario | Expected | Result |
|---|---:|---:|
| API Release build | 0 warnings/errors | pass |
| Frontend production build | successful | pass |
| EF model compared with migration | no pending changes | pass |
| Idempotent SQL migration script | generated | pass |

### Phase 6 - Secure QR-Based Table Ordering

- `CanteenTables` schema and `QrTableOrderingPhase6` EF Core migration adding `TableId`, `TableNumber`, `GuestName`, `GuestAccessTokenHash`, nullable `UserId`, `DineIn` order type, `Served` status, and database-level ownership/table check constraints
- Cryptographically random opaque QR tokens (32 bytes, base64url) stored exclusively as salted SHA-256 hashes (`Security:QrTokenPepper`)
- Signed short-lived HS256 table session tokens (`POST /api/table-sessions/resolve`, rate-limited) carrying table identity and QR rotation timestamp; backend never accepts raw `TableId` from clients
- Admin Table CRUD and QR rotation endpoints (`GET/POST/PUT/DELETE /api/admin/tables`, `POST /api/admin/tables/{id}/rotate-qr`) with order-history delete protection
- Guest and authenticated `DineIn` ordering with one-time high-entropy guest order capability (`X-Guest-Order-Token`) isolating each guest's tracking and cancellation even when multiple guests share a table
- Order-type-aware status transitions enforcing `Ready -> Served` for `DineIn` and `Ready -> Collected` for `Takeaway`/`PreOrder`
- Admin Tables & QR UI (`/admin/tables`) with high-res PNG download, printable table tent card, copy link, and one-click test scan
- Mobile QR entry flow (`/table/:token`), active table session banner, guest Dine-In checkout, and Dine-In tracking + Kitchen/Counter/Admin table badges

Verified against SQL Server LocalDB:

| Scenario | Expected | Result |
|---|---:|---:|
| Admin creates tables & receives opaque QR tokens once | 201 | pass |
| Duplicate table number | 409 | pass |
| Invalid or inactive QR token resolution | 404 | pass |
| Multiple guests resolve same table QR & place separate orders | 201 | pass |
| Anonymous Takeaway blocked / missing or tampered table token | 401 / 400 | pass |
| Guest A tracks own order (`guestAccessToken` omitted on GET) | 200 | pass |
| Guest A blocked from reading or cancelling Guest B's order at same table | 404 | pass |
| Logged-in customer places authenticated DineIn order | 201 | pass |
| DineIn `Ready -> Collected` rejected; `Ready -> Served` succeeds | 409 / 200 | pass |
| Delete table with orders blocked | 409 | pass |
| QR rotation immediately invalidates old QR & old table session | 404 / 401 | pass |
| API Release build & EF model check | 0 warnings / synced | pass |
| Frontend production build | successful | pass |

### Phase 7 - Kitchen, Canteen Staff & Admin Order Operations

- Operational order listing (`GET /api/orders`) with status (`active`, `kitchen`, or specific status), order type, search, and FIFO/newest sorting
- Operational summary endpoint (`GET /api/orders/summary`) returning queue counts to staff while keeping revenue metrics Admin-only
- Role-enforced order status transition endpoint (`PUT /api/orders/{orderId}/status`) supporting `Pending -> Accepted -> Preparing -> Ready -> Collected` and Admin `Pending -> Cancelled`
- Separate counter payment status endpoint (`PATCH /api/orders/{orderId}/payment-status`) for Canteen Staff / Admin (`Pending -> Paid`) and Admin-only (`Paid -> Refunded`)
- Admin staff and user management APIs (`GET/POST /api/admin/users`, role and active-state updates) with own-account safety guards
- Responsive Kitchen Board (`/kitchen`), Pickup Counter (`/staff`), Admin Order Operations (`/admin/orders`), and Admin Staff & Users (`/admin/users`) dashboards with auto-refresh and role-based post-login redirects
- Auto-refresh on live customer order tracking (`/orders/:orderId/track`) while orders are active

Verified against SQL Server LocalDB:

| Scenario | Expected | Result |
|---|---:|---:|
| Admin creates KitchenStaff & CanteenStaff accounts | 201 | pass |
| Admin self role-change / self-deactivation | 409 | pass |
| Customer blocked from operational orders, summary, admin users | 403 | pass |
| Kitchen `Pending -> Accepted -> Preparing -> Ready` | 200 | pass |
| Invalid transitions (`Pending -> Ready`, `Collected -> Ready`) | 409 | pass |
| Kitchen blocked from `Ready -> Collected`, cancel, or payment update | 403 | pass |
| Kitchen summary hides revenue fields | null | pass |
| Canteen Staff marks counter payment `Paid` and `Ready -> Collected` | 200 | pass |
| Canteen Staff blocked from `Pending -> Accepted` and `Refunded` | 403 | pass |
| Admin sees today & paid revenue and can cancel pending orders | 200 | pass |
| Cancelled order blocked from `Paid` | 409 | pass |
| API Release build | 0 warnings/errors | pass |
| Frontend production build | successful | pass |

### Phase 8 & Phase 9 - Virtual Pickup Queue & Real-Time SignalR

- `QueueSequence` singleton row and `QueueEntries` table via `VirtualQueuePhase8` EF Core migration with unique `OrderId`, `QueueToken`, and `SequenceNumber` constraints
- Concurrency-safe atomic sequence allocation inside the order-creation transaction using `UPDATE [canteen].[QueueSequence] WITH (UPDLOCK, HOLDLOCK) OUTPUT DELETED.[NextValue]`
- Strict Dine-In exclusion: only `Takeaway` and `PreOrder` orders enter the pickup queue
- Dynamic queue position, orders-ahead, and wait-time calculation (never persisted as stale positions); automatic recalculation on cancellation and completion/readiness
- Queue REST endpoints (`GET /api/queue/my-position`, `GET /api/queue/orders/{orderId}`, `GET /api/queue/active`)
- ASP.NET Core SignalR `OrderHub` (`/hubs/orders`) with server-assigned user/role groups (`user:{id}`, `role:kitchen`, `role:staff`, `role:admin`) and verified guest tracking (`JoinGuestOrder` checked against `GuestAccessTokenHash`)
- Post-commit `OrderRealtimeNotifier` dispatching `OrderCreated`, `OrderStatusChanged`, `QueueUpdated`, and `DashboardStatsChanged`
- Frontend `RealtimeContext` with automatic reconnect, `LiveStatusPill` indicators, live Virtual Pickup Queue cards on customer tracking and order history, and active pickup queue strip on the pickup counter board

Verified against SQL Server LocalDB + live SignalR clients:

| Scenario | Expected | Result |
|---|---:|---:|
| 10 simultaneous Takeaway orders | 10 × 201, unique `Q-001..Q-010` | pass |
| Dine-In order excluded from pickup queue | `queueToken: null`, queue `404` | pass |
| Cancel `Q-001` recalculates `Q-002` → `#1`, `Q-003` → `#2` | dynamic recalculation | pass |
| `Q-002` Ready recalculates `Q-003` → `#1` (`Q-002` pos `0`) | dynamic recalculation | pass |
| Customer B blocked from Customer A's queue entry | 404 | pass |
| `OrderHub` rejects invalid guest token | HubException | pass |
| Guest receives live `OrderStatusChanged` after valid `JoinGuestOrder` | delivered | pass |
| Kitchen receives live `OrderCreated`; Customer A receives `OrderStatusChanged` & `QueueUpdated` | delivered | pass |
| Customer B receives zero events for Customer A's order | 0 events | pass |
| API Release build, EF model check, Frontend build | pass | pass |

### Phase 10 - Payments Abstraction, Notifications, Reviews & Admin Analytics

- `Payments`, `Notifications`, and `Reviews` tables via `PaymentsReviewsNotificationsPhase10` EF Core migration with check constraints, unique `(UserId, FoodItemId)` review constraint, and unique filtered provider/transaction reference indexes
- Modular `IPaymentProvider` abstraction with signed `MockPaymentProvider` (HMAC-SHA256 verification) and rate-limited `PaymentsController` (`POST /api/payments/create`, `POST /api/payments/verify`, `GET /api/payments/order/{orderId}`) supporting both authenticated owners and guest dine-in capabilities
- Persistent `Notifications` service & `NotificationsController` (`GET /api/notifications`, mark-read, mark-all-read) wired into order creation, status updates, cancellation, and payment verification + real-time SignalR `NotificationReceived` push
- `ReviewsController` (`GET /api/reviews/summary`, `GET /api/reviews/food-items/{id}`, Customer upsert `POST /api/reviews`, Customer/Admin `DELETE /api/reviews/{id}`)
- `AdminAnalyticsController` (`GET /api/admin/analytics?days=14`) computing revenue, paid totals, average order value, daily sales series, order-type mix, popular food items, and recent orders
- Frontend `MockPaymentPanel` on order tracking, live navbar notification bell + `/account/notifications`, star ratings & `FoodReviewsModal` on `/menu`, and `/admin/analytics` with interactive SVG charts

Verified against SQL Server LocalDB:

| Scenario | Expected | Result |
|---|---:|---:|
| Signed mock payment intent uses server-calculated amount | 201 | pass |
| Tampered payment signature rejected | 400 | pass |
| Cross-user payment creation blocked | 404 | pass |
| Signed failure recorded; retry + signed approval marks `Paid` + generates reference | 200 | pass |
| Replay verify / new intent on already-paid order rejected | 409 | pass |
| Guest dine-in online payment via `X-Guest-Order-Token` | 200 | pass |
| Persistent notifications created on order & payment events; cross-user blocked; mark-read works | 200 / 404 / 204 | pass |
| Customer review upsert (no duplicate), Admin review blocked (403), cross-user delete blocked (404) | pass | pass |
| Customer blocked from analytics (403); Admin analytics exact totals, 14-day series & top items | 200 | pass |
| API Release build, EF model check, Frontend build | pass | pass |

### Phase 11 - Testing, Postman Collection & Deployment Finalization

- Added ready-to-import Postman v2.1 API collection (`docs/postman/SmartCanteen.postman_collection.json`) covering all 7 API areas with chained collection variables
- Added repeatable unified full-platform end-to-end verification suite (`scripts/verify-e2e.mjs`) covering Auth/RBAC, Menu, Tables/QR, QR rotation, Guest Dine-In, 6-order concurrent Virtual Queue, live SignalR WebSocket delivery & privacy isolation, Signed Mock Payments, Notifications, Reviews, and Admin Analytics
- Finalized `README.md` with local setup, Postman testing, automated E2E verification, and Azure App Service + Azure SQL + Vercel deployment checklists

Verified:

| Check | Result |
|---|---|
| `dotnet build SmartCanteen.slnx -c Release` | 0 warnings, 0 errors |
| `dotnet ef migrations has-pending-model-changes` | no pending changes |
| `npm.cmd run build` (Vite production bundle) | successful |
| `node scripts/verify-e2e.mjs` (SQL Server LocalDB + SignalR) | 22/22 passed |
| Postman v2.1 collection JSON validation | valid (7 groups) |

## All Planned Phases Complete

Phases 1 through 11 are implemented, built, and verified end-to-end.
