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

## Verification

```powershell
dotnet test SmartCanteen.slnx
Push-Location frontend
npm.cmd run build
Pop-Location
```

Configuration secrets must be supplied with environment variables or .NET user secrets. Never commit a real connection string, JWT key, QR pepper, or provider credential.
