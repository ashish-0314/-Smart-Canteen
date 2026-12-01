# Smart Canteen

**Pre-Ordering, Secure QR-Based Table Ordering & Virtual Queue Management System**

Smart Canteen is a full-stack campus food ordering platform built with **React + Vite**, **ASP.NET Core 10 Web API**, **Entity Framework Core**, **Microsoft SQL Server**, and **ASP.NET Core SignalR**. It eliminates physical canteen queues by combining scheduled pre-orders, takeaway virtual pickup queues, secure QR-based dine-in table ordering (including guest checkout without login), and real-time role-based dashboards.

- **Live Web App:** [smart-canteen-nu.vercel.app](https://smart-canteen-nu.vercel.app)
- **Architecture & Security Design:** [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
- **Implementation & Verification Log:** [docs/STATUS.md](docs/STATUS.md)
- **Postman v2.1 API Collection:** [docs/postman/SmartCanteen.postman_collection.json](docs/postman/SmartCanteen.postman_collection.json)

---

## Screenshots

### Landing Page
![Smart Canteen Landing Page](docs/screenshots/home.png)

### Customer Menu with Live Ratings & Filters
![Smart Canteen Menu](docs/screenshots/menu.png)

### Live Order Tracking, Virtual Pickup Queue & Mock Online Payment
![Live Order Tracking and Virtual Pickup Queue](docs/screenshots/order-tracking.png)

### Real-Time Kitchen Operations Board
![Kitchen Operations Board](docs/screenshots/kitchen-board.png)

### Admin Tables & Secure QR Code Generator (Download PNG & Print Card)
![Admin Tables and QR Codes](docs/screenshots/admin-tables-qr.png)

### Admin Sales & Analytics Dashboard
![Admin Sales and Analytics](docs/screenshots/admin-analytics.png)

---

## Core Capabilities

- **Three Ordering Workflows:**
  - **Pre-Ordering:** Schedule a pickup slot between 15 minutes and 7 days in advance.
  - **Takeaway Ordering:** Order ahead and collect from the counter using a virtual queue token.
  - **Secure QR-Based Dine-In:** Scan an opaque table QR code (`/table/:token`) to order directly from a seat — supports both authenticated users and **guest checkout without login**, with per-order `X-Guest-Order-Token` isolation so guests at the same table cannot view or modify each other's orders.
- **Concurrency-Safe Virtual Pickup Queue:** Uses SQL Server `UPDLOCK, HOLDLOCK` atomic sequencing for Takeaway and Pre-Order queues (`Q-001`, `Q-002`, …), dynamically computes queue position and estimated wait time, and strictly excludes Dine-In orders.
- **Real-Time SignalR Updates (`/hubs/orders`):** Instant zero-refresh updates for Kitchen (`OrderCreated`), Counter & Admin (`OrderStatusChanged`, `DashboardStatsChanged`), authenticated customers (`QueueUpdated`, `NotificationReceived`), and verified guest dine-in trackers (`JoinGuestOrder`).
- **Modular Payments (`IPaymentProvider`):** Supports counter cash recording (`Pending → Paid` / Admin `Refunded`) alongside a server-signed HMAC-SHA256 mock online payment workflow designed for drop-in Razorpay/gateway integration.
- **Notifications, Ratings & Analytics:** Persistent notification center with live unread bell badge, 1–5 star food reviews on `/menu`, and an Admin analytics dashboard (`/admin/analytics`) with daily sales charts, channel breakdown, and popular items.

---

## User Roles & Permissions

| Role | Default Route | Key Capabilities |
|---|---|---|
| **Guest (QR Dine-In)** | `/table/:token` → `/menu` | Browse menu, scan table QR, place dine-in orders without login, track/cancel/pay own order via private capability token |
| **Customer / Student** | `/account` | Takeaway, Pre-Order & Dine-In checkout, live virtual pickup queue, order history & live tracking, notifications, ratings & reviews |
| **Kitchen Staff** | `/kitchen` | Real-time FIFO kitchen board distinguishing Dine-In, Takeaway & Pre-Order; advances `Pending → Accepted → Preparing → Ready` |
| **Canteen Staff** | `/staff` | Real-time pickup counter & table service board, live pickup queue strip, marks `Ready → Served` (Dine-In) / `Collected` (Pickup) and records counter payments (`Paid`) |
| **Admin** | `/admin/orders` | Full operations oversight, sales analytics (`/admin/analytics`), menu CRUD (`/admin/menu`), tables & QR rotation/printing (`/admin/tables`), staff & user management (`/admin/users`), refunds, cancellations & review moderation |

---

## Technology Stack

| Layer | Technologies |
|---|---|
| **Frontend** | React 19, Vite, React Router 7, Axios, Context API, `@microsoft/signalr`, `qrcode`, React Icons, Responsive CSS |
| **Backend** | ASP.NET Core 10 Web API, C#, Entity Framework Core, SignalR, JWT Bearer Auth, PBKDF2 Password Hashing, Built-in Rate Limiting |
| **Database** | Microsoft SQL Server (Azure SQL in production, LocalDB locally) with versioned EF Core migrations |
| **Hosting & CI/CD** | Vercel (Frontend SPA) + Azure App Service on Linux (API) + GitHub Actions |

---

## Local Setup

### Prerequisites
- .NET SDK 10.0.401 (or compatible 10.0 patch)
- Node.js 20+ and npm
- Microsoft SQL Server 2022+ or SQL Server LocalDB

### Install Dependencies & Apply Migrations

```powershell
Copy-Item .env.example frontend/.env.local
dotnet restore SmartCanteen.slnx
dotnet tool restore
Push-Location frontend
npm.cmd install
Pop-Location
```

Configure backend secrets using .NET user secrets (never commit real secrets):

```powershell
dotnet user-secrets set "Jwt:SigningKey" "replace-with-at-least-32-random-characters" --project src/SmartCanteen.API
dotnet user-secrets set "Security:QrTokenPepper" "replace-with-an-independent-random-secret" --project src/SmartCanteen.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\\MSSQLLocalDB;Database=SmartCanteen;Trusted_Connection=True;TrustServerCertificate=True" --project src/SmartCanteen.API
dotnet ef database update --project src/SmartCanteen.API
```

Provision the initial administrator once, start the API, then immediately disable the bootstrap flag:

```powershell
dotnet user-secrets set "BootstrapAdmin:Enabled" "true" --project src/SmartCanteen.API
dotnet user-secrets set "BootstrapAdmin:FullName" "Canteen Administrator" --project src/SmartCanteen.API
dotnet user-secrets set "BootstrapAdmin:Email" "admin@example.com" --project src/SmartCanteen.API
dotnet user-secrets set "BootstrapAdmin:Password" "replace-with-a-strong-temporary-password" --project src/SmartCanteen.API
```

After the administrator has been created:

```powershell
dotnet user-secrets set "BootstrapAdmin:Enabled" "false" --project src/SmartCanteen.API
```

### Run Locally

```powershell
# Terminal 1 — ASP.NET Core API (http://localhost:5080)
dotnet run --project src/SmartCanteen.API

# Terminal 2 — React + Vite SPA (http://localhost:5173)
Push-Location frontend
npm.cmd run dev
Pop-Location
```

---

## API Testing & Automated Verification

### Postman Collection
1. Import [docs/postman/SmartCanteen.postman_collection.json](docs/postman/SmartCanteen.postman_collection.json) into Postman.
2. Set `baseUrl` (`http://localhost:5080`), `adminEmail`, and `adminPassword` in the collection variables.
3. Run folders `1` through `7` in order — built-in test scripts automatically chain JWTs, menu IDs, QR tokens, table sessions, order IDs, and signed mock payment tokens.

### Full-Platform Build & E2E Suite
```powershell
dotnet build SmartCanteen.slnx -c Release
dotnet ef migrations has-pending-model-changes --project src/SmartCanteen.API
Push-Location frontend
npm.cmd run build
Pop-Location
node scripts/verify-e2e.mjs
```

---

## Hosted Deployment (Azure App Service + Azure SQL + Vercel)

1. **Azure App Service (Linux API):**
   - Set `ConnectionStrings__DefaultConnection`, `Jwt__SigningKey` (≥ 32 chars), `Security__QrTokenPepper` (≥ 16 chars), and `Cors__AllowedOrigins__0` (`https://smart-canteen-nu.vercel.app`).
   - WebSockets are enabled by default on Azure App Service on Linux (for SignalR `/hubs/orders`).
   - When deploying new EF Core migrations, temporarily set `DatabaseMigrations__ApplyOnStartup=true`, verify `GET /health` returns `Healthy`, and immediately switch it back to `false`.
2. **Vercel (Frontend):**
   - Import the repository with `frontend` as the Root Directory (Vite preset).
   - Set `VITE_API_URL` (`https://<your-api>.azurewebsites.net/api`) and `VITE_HUB_URL` (`https://<your-api>.azurewebsites.net/hubs/orders`).
