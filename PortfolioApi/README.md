# PortfolioApi — Self-Hosted ASP.NET Core 8 Leads & Admin Backend

A lightweight, self-owned **ASP.NET Core 8 Web API + EF Core SQL Server + Admin Dashboard** built for `ibrahimtarek.dev`.
The Blazor WebAssembly frontend remains hosted for free on GitHub Pages; this separate project handles lead capture (contact messages, course waitlist, newsletter subscribers, and maintenance inquiries) and provides a protected `/admin` dashboard.

---

## Project Structure

```text
PortfolioApi/
├── Controllers/
│   ├── LeadsController.cs      # Public rate-limited lead endpoints
│   └── AdminController.cs      # X-Admin-Key protected admin CRUD & summary
├── Data/
│   └── PortfolioDbContext.cs   # EF Core SQL Server context + indexes
├── DTOs/
│   └── LeadDtos.cs             # DataAnnotations-validated request/response DTOs
├── Models/
│   ├── ContactMessage.cs
│   ├── CourseWaitlistEntry.cs
│   ├── NewsletterSubscriber.cs
│   ├── MaintenanceInquiry.cs
│   └── LeadStatuses.cs
├── Security/
│   └── AdminApiKeyAttribute.cs # Constant-time X-Admin-Key filter (fails closed)
├── wwwroot/admin/index.html    # Built-in responsive Admin Dashboard (/admin)
├── Program.cs
└── appsettings.json
```

---

## API Endpoints

### Public Lead Endpoints (Rate-limited: 20 req/min per IP)
- `GET /api/health` — Health check (`200 OK`)
- `POST /api/leads/contact` — Contact popup message (`FirstName`, `LastName`, `Email`, `Phone`, `PreferredContactMethod`: `Email`|`WhatsApp`, `Message`)
- `POST /api/leads/waitlist` — Course waitlist signup (`FirstName`, `LastName`, `Email`, `Phone`, optional `CourseTopic`)
- `POST /api/leads/newsletter` — Newsletter subscription (`Email`, unique index, idempotent)
- `POST /api/leads/maintenance` — Maintenance plan inquiry (`Plan`: `Quarterly`|`Annual`, optional `WebsiteUrl`, `Name`, `Phone`, `Email`)

### Admin Endpoints (Protected by `X-Admin-Key` header)
- `GET /admin` — Built-in responsive Admin Dashboard (prompts for `X-Admin-Key`, stored in `sessionStorage` only)
- `GET /api/admin/summary` — Counts across all 4 lead tables
- `GET /api/admin/contacts` — List contact messages (optional `?status=New|Contacted|Archived`)
- `GET /api/admin/waitlist` — List waitlist entries (optional `?status=New|Contacted|Archived`)
- `GET /api/admin/newsletter` — List newsletter subscribers (optional `?active=true|false`)
- `GET /api/admin/maintenance` — List maintenance inquiries (optional `?status=New|Contacted|Archived`)
- `PATCH /api/admin/leads/{type}/{id}/status` — Update status (`type`: `contacts`, `waitlist`, `newsletter`, `maintenance`)
- `DELETE /api/admin/leads/{type}/{id}` — Permanently delete a lead

> **Security Note:** `Admin:ApiKey` is intentionally empty in `appsettings.json`. If unset on the server, all `/api/admin/*` endpoints **fail closed** with `503 Service Unavailable`. Never commit real secrets or connection strings to git.

---

## Local Development Setup

1. **Configure local secrets** (never put them in `appsettings.json`):
   ```powershell
   cd PortfolioApi
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\mssqllocaldb;Database=PortfolioLeadsDb;Trusted_Connection=True;TrustServerCertificate=True;"
   dotnet user-secrets set "Admin:ApiKey" "replace-with-a-strong-random-key"
   ```

2. **Create and apply the initial EF Core migration**:
   ```powershell
   dotnet tool install --global dotnet-ef   # if not already installed
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```

3. **Run the API**:
   ```powershell
   dotnet run
   ```
   - Swagger UI (Development only): `http://localhost:5180/swagger`
   - Admin Dashboard: `http://localhost:5180/admin`

---

## Deploying to MonsterASP.NET (Free Tier)

1. **Create your site & SQL Server database** in the MonsterASP.NET control panel:
   - Choose **.NET 8.0** as the application runtime.
   - Provision a free **MS SQL Server** database and copy its connection string (Server, Database, User Id, Password, `TrustServerCertificate=True;`).

2. **Prepare the database schema** (choose one option):
   - **Option A (Recommended — SQL script):** Generate an idempotent SQL script locally and run it in MonsterASP's SQL Manager:
     ```powershell
     cd PortfolioApi
     dotnet ef migrations add InitialCreate
     dotnet ef migrations script --idempotent -o schema.sql
     ```
   - **Option B (Auto-migrate on startup):** After creating the `InitialCreate` migration, set environment variable `Database__AutoMigrate=true` on MonsterASP (you can switch it back to `false` after first boot).

3. **Publish the API**:
   ```powershell
   dotnet publish PortfolioApi/PortfolioApi.csproj -c Release -o publish-api
   ```
   Upload the contents of `publish-api/` to your MonsterASP site root via WebDeploy or FTPS.

4. **Set Production Environment Variables** in MonsterASP (or in the server-side `web.config` `<environmentVariables>` — never commit production `web.config` to git):
   - `ASPNETCORE_ENVIRONMENT` = `Production`
   - `ConnectionStrings__DefaultConnection` = `<your MonsterASP SQL Server connection string>`
   - `Admin__ApiKey` = `<strong 32+ char random secret>`
   - `Database__AutoMigrate` = `true` (only if using Option B)
   - `Cors__AllowedOrigins__0` = `https://ibrahimtarek.dev`

5. **Verify**:
   - Visit `https://<your-monsterasp-domain>/api/health` → should return `{"status":"ok",...}`.
   - Visit `https://<your-monsterasp-domain>/admin` → sign in with your `Admin__ApiKey`.

---

## Alternative: Deploying on Oracle Cloud Free Tier VPS

If you prefer a Linux VPS (Ubuntu) on Oracle Cloud Always Free:
1. Install the **.NET 8 ASP.NET Core Runtime** (`aspnetcore-runtime-8.0`) and **SQL Server Express** (or connect to a managed SQL Server instance).
2. Publish `PortfolioApi` with `dotnet publish -c Release -o /var/www/portfolio-api`.
3. Create a `systemd` service with `Environment="ConnectionStrings__DefaultConnection=..."` and `Environment="Admin__ApiKey=..."` (stored in a `chmod 600` `EnvironmentFile`).
4. Reverse-proxy with **Caddy** (automatic HTTPS) to `http://127.0.0.1:5000`.

---

## Connecting the Blazor Frontend

Once `PortfolioApi` is live and reachable over HTTPS, update `wwwroot/data/profile.json` in the frontend repo:

```json
{
  "apiBaseUrl": "https://your-api-domain.runasp.net"
}
```

Do **not** include a trailing slash. Until `apiBaseUrl` is set, the Blazor frontend stays in an honest fallback state (no fake submissions) and offers direct email/WhatsApp contact.
