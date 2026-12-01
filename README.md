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
- Postman v2.1 API collection (`docs/postman/SmartCanteen.postman_collection.json`) and unified E2E verification suite (`scripts/verify-e2e.mjs`)

## API testing with Postman

1. Import `docs/postman/SmartCanteen.postman_collection.json` into Postman.
2. Update `baseUrl` (default `http://localhost:5080`), `adminEmail`, and `adminPassword` in the collection variables.
3. Run requests in folder order (`1. System & Health` → `7. Payments, Notifications, Reviews & Analytics`). Built-in test scripts automatically chain JWTs, category/item IDs, QR tokens, table sessions, order IDs, and signed mock payment tokens.

## Hosted deployment (Azure App Service + Azure SQL + Vercel)

1. **Azure App Service (API):**
   - Configure `ConnectionStrings__DefaultConnection`, `Jwt__SigningKey` (≥ 32 chars), `Security__QrTokenPepper` (≥ 16 chars), and `Cors__AllowedOrigins__0` (your Vercel URL).
   - Enable **WebSockets** under Azure App Service → Configuration → General settings (required for SignalR `/hubs/orders`).
   - When deploying new EF Core migrations, temporarily set `DatabaseMigrations__ApplyOnStartup=true`, deploy once, verify `GET /health` returns `Healthy`, and immediately set it back to `false`.
2. **Vercel (Frontend):**
   - Import the repository with `frontend` as the Root Directory (Vite preset).
   - Set `VITE_API_URL` (e.g. `https://<your-api>.azurewebsites.net/api`) and `VITE_HUB_URL` (e.g. `https://<your-api>.azurewebsites.net/hubs/orders`).

## Verification

```powershell
dotnet build SmartCanteen.slnx -c Release
dotnet ef migrations has-pending-model-changes --project src/SmartCanteen.API
Push-Location frontend
npm.cmd run build
Pop-Location
node scripts/verify-e2e.mjs
```

Configuration secrets must be supplied with environment variables or .NET user secrets. Never commit a real connection string, JWT key, QR pepper, or provider credential.
