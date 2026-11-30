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

## Remaining

- Phase 6: secure table QR lifecycle, dine-in orders and guest order capabilities
- Phase 7: kitchen and canteen staff workflows
- Phase 8: virtual pickup queue and concurrency tests
- Phase 9: authenticated SignalR groups and live events
- Phase 10: mock payment provider and analytics
- Phase 11: end-to-end/security/responsive tests, Postman collection and deployment preparation

The repository is not yet a complete Smart Canteen product. The completed phases are buildable and tested; later-phase UI buttons are intentionally not presented as operational features.
