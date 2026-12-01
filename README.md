# Smart Canteen

Production-oriented canteen ordering platform for pre-orders, secure QR table ordering, takeaway, virtual pickup queues, and live order tracking.

The planned architecture and security decisions are documented in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Prerequisites

- .NET SDK 10.0.401 or a compatible 10.0 patch
- Node.js 20+ and npm
- Microsoft SQL Server 2022+ (used from the persistence phase onward)

## Local setup

```powershell
Copy-Item .env.example frontend/.env.local
dotnet restore SmartCanteen.slnx
dotnet tool restore
Push-Location frontend
npm.cmd install
Pop-Location
```

Configure backend secrets without committing them:

```powershell
dotnet user-secrets set "Jwt:SigningKey" "replace-with-at-least-32-random-characters" --project src/SmartCanteen.API
dotnet user-secrets set "Security:QrTokenPepper" "replace-with-an-independent-random-secret" --project src/SmartCanteen.API
```

The default connection uses a local SQL Server instance. For SQL Server LocalDB, set:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\\MSSQLLocalDB;Database=SmartCanteen;Trusted_Connection=True;TrustServerCertificate=True" --project src/SmartCanteen.API
dotnet ef database update --project src/SmartCanteen.API
```

Create or reset the initial administrator only when explicitly enabled. Store these values in user secrets for local development, start the API once, and then disable the bootstrap flag:

```powershell
dotnet user-secrets set "BootstrapAdmin:Enabled" "true" --project src/SmartCanteen.API
dotnet user-secrets set "BootstrapAdmin:FullName" "Canteen Administrator" --project src/SmartCanteen.API
dotnet user-secrets set "BootstrapAdmin:Email" "admin@example.com" --project src/SmartCanteen.API
dotnet user-secrets set "BootstrapAdmin:Password" "replace-with-a-strong-temporary-password" --project src/SmartCanteen.API
```

After the administrator has been provisioned:

```powershell
dotnet user-secrets set "BootstrapAdmin:Enabled" "false" --project src/SmartCanteen.API
```

Run the API:

```powershell
dotnet run --project src/SmartCanteen.API
```

Run the frontend in another terminal:

```powershell
Push-Location frontend
npm.cmd run dev
Pop-Location
```

The Vite app is served at `http://localhost:5173` and proxies `/api` and `/hubs` to the API at `http://localhost:5080`.

## Current features

- Customer registration, login, JWT authorization, and protected profiles
- Public searchable menu with category and price/preparation sorting
- Administrator category and food-item management
- Food availability and active-state controls
- Persistent cart with quantities and item instructions
- Takeaway, scheduled pre-order, and secure QR-based dine-in table ordering (including guest dine-in ordering without login)
- Admin table & QR management (`/admin/tables`) with opaque hashed tokens, QR rotation, PNG download, and printable table cards
- Server-calculated prices, transactional order creation, history, tracking, and pending-order cancellation
- Kitchen board (`/kitchen`), Pickup counter & table service (`/staff`), and Admin order operations (`/admin/orders`) with strict role- and order-type-aware status transitions (`Pending → Accepted → Preparing → Ready → Served / Collected`) and separate counter payment recording
- Concurrency-safe virtual pickup queue (`Q-001`, dynamic queue positions, orders ahead, and estimated wait times for Takeaway and Pre-Order; Dine-In excluded)
- Real-time SignalR push updates (`/hubs/orders`) across Kitchen, Counter, Admin, authenticated customers, and verified guest dine-in trackers
- Modular payment abstraction (`IPaymentProvider`) with signed HMAC-SHA256 mock online payment workflow and payment status tracking
- Persistent order notifications (`/account/notifications`) with live unread badge
- Food item ratings and reviews on the menu (`/menu`)
- Admin sales & analytics dashboard (`/admin/analytics`) with daily revenue charts, channel mix, popular items, and recent orders
- Admin staff and user management (`/admin/users`) to provision Kitchen Staff and Canteen Staff accounts
- Responsive React interface and Vercel SPA routing configuration

Phase 11 (Postman API collection and final deployment polish) is the final remaining roadmap item.

## Frontend deployment

For Vercel, import the repository with `frontend` as the Root Directory and select the Vite preset. Build, output, and install settings can remain on their detected defaults. After the API is deployed, configure `VITE_API_URL` and `VITE_HUB_URL` in the Vercel project.

For a controlled hosted migration, temporarily set `DatabaseMigrations__ApplyOnStartup=true` on the API, deploy once, verify the schema, and immediately set it back to `false`.

## Verification

```powershell
dotnet test SmartCanteen.slnx
Push-Location frontend
npm.cmd run build
Pop-Location
```

Configuration secrets must be supplied with environment variables or .NET user secrets. Never commit a real connection string, JWT key, QR pepper, or provider credential.
