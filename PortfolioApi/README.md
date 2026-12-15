# PortfolioApi — Self-Hosted ASP.NET Core 10 Leads & Admin Backend

A lightweight, self-owned **ASP.NET Core 10 Web API + EF Core 10 SQL Server + Admin Dashboard** built for `ibrahimtarek.dev`.
The Blazor WebAssembly frontend remains hosted for free on GitHub Pages; this separate project handles lead capture (contact messages, course waitlist, newsletter subscribers, and DevCare maintenance inquiries) and serves a protected `/admin` dashboard.

---

## Project Structure

```text
PortfolioApi/
├── Controllers/
│   ├── LeadsController.cs      # Public rate-limited lead endpoints
│   └── AdminController.cs      # X-Admin-Key protected admin CRUD & summary
├── Data/
│   └── PortfolioDbContext.cs   # EF Core 10 SQL Server context + indexes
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
- `POST /api/leads/maintenance` — DevCare inquiry (`Plan`: `DevCare Quarterly` | `DevCare Annual` | `DevCare Plus Quarterly` | `DevCare Plus Annual` | `Quarterly` | `Annual`, optional `WebsiteUrl`, `Name`, `Phone`, `Email`)

### Admin Endpoints (Protected by `X-Admin-Key` header)
- `GET /admin` — Built-in responsive Admin Dashboard (prompts for `X-Admin-Key`, stored in `sessionStorage` only)
- `GET /api/admin/summary` — Counts across all 4 lead tables
- `GET /api/admin/contacts` — List contact messages (optional `?status=New|Contacted|Archived`)
- `GET /api/admin/waitlist` — List waitlist entries (optional `?status=New|Contacted|Archived`)
- `GET /api/admin/newsletter` — List newsletter subscribers (optional `?active=true|false`)
- `GET /api/admin/maintenance` — List DevCare inquiries (optional `?status=New|Contacted|Archived`)
- `PATCH /api/admin/leads/{type}/{id}/status` — Update status (`type`: `contacts`, `waitlist`, `newsletter`, `maintenance`)
- `DELETE /api/admin/leads/{type}/{id}` — Permanently delete a lead

> **Security Note:** `Admin:ApiKey` and `ConnectionStrings:DefaultConnection` are intentionally empty in `appsettings.json`. If `Admin:ApiKey` is unset on the server, all `/api/admin/*` endpoints **fail closed** with `503 Service Unavailable`. Never commit real secrets or connection strings to git.

---

## Local Development Setup

1. **Configure local secrets** (stored outside git via .NET User Secrets):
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

3. **Run the API locally**:
   ```powershell
   dotnet run
   ```
   - Swagger UI (Development only): `http://localhost:5180/swagger`
   - Admin Dashboard: `http://localhost:5180/admin`

---

## Step-by-Step Deployment Guide — MonsterASP.NET (Free Tier)

Deploy `PortfolioApi` on MonsterASP.NET's free tier with the **.NET 10 LTS** runtime, free **MS SQL Server**, and free Let's Encrypt SSL. The configured live site is `https://ibrahimtarek-api.runasp.net`; its database is `db87988` on `db87988.databaseasp.net`.

### Step 1: Create Your Free MonsterASP.NET Account & Website
1. Sign up for a free account at [monsterasp.net](https://www.monsterasp.net/) and verify your email.
2. In the MonsterASP Control Panel, click **Websites → Add Website** (free plan).
3. Choose **.NET 10** as the runtime / application pool.
4. Use the site URL `https://ibrahimtarek-api.runasp.net` and enable **Free Let's Encrypt SSL** under **SSL / HTTPS** so the API runs over HTTPS (required by browsers when called from `https://ibrahimtarek.dev`).

### Step 2: Provision the Free SQL Server Database
1. In the MonsterASP Control Panel, go to **Databases → MS SQL Server → Add Database**.
2. Use database `db87988` on server `db87988.databaseasp.net`, and create or select its database user with a strong password.
3. Copy the **Connection String** shown by MonsterASP. It will look like:
   ```text
   Server=dbXXXX.public.databaseasp.net;Database=dbXXXX;User Id=dbXXXX;Password=YOUR_DB_PASSWORD;Encrypt=True;TrustServerCertificate=True;
   ```

### Step 3: Generate a Strong Admin API Key
Generate a random 32+ character key locally in PowerShell (do **not** commit it to git — save it in your password manager):
```powershell
[Convert]::ToBase64String((1..32 | ForEach-Object { Get-Random -Minimum 0 -Maximum 256 }))
```

### Step 4: Prepare the EF Core Migration & Publish Locally
From the repository root:
```powershell
cd PortfolioApi
dotnet ef migrations add InitialCreate
dotnet ef migrations script --idempotent -o schema.sql
cd ..
dotnet publish PortfolioApi/PortfolioApi.csproj -c Release -o publish-api
```
> Keep `publish-api/` and `schema.sql` local (do not commit `publish-api/`).

### Step 5: Apply the Database Schema
The API is configured to run EF Core migrations at startup (`Database__AutoMigrate=true`). On deployment, it applies pending migrations, including the newsletter draft and send-history tables. Keep the production database connection string in MonsterASP environment settings only; never put it in this repository.

### Step 6: Upload `publish-api/` to MonsterASP
1. In MonsterASP Control Panel, open **Websites → [Your Site] → Web Deploy / FTP**.
2. Upload **all files inside `publish-api/`** into your MonsterASP site's `wwwroot` directory (using Visual Studio Publish, FileZilla FTPS, or MonsterASP's Web File Manager).

### Step 7: Set Production Environment Variables on MonsterASP
Configure these environment variables in MonsterASP's **Environment Variables** settings (or inside the server-side `web.config` `<aspNetCore><environmentVariables>` block on the host — never commit production `web.config` to git):

| Variable Name | Value |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__DefaultConnection` | `<your MonsterASP SQL Server connection string from Step 2>` |
| `Admin__ApiKey` | `<your 32+ char secret from Step 3>` |
| `Resend__ApiKey` | `<Resend API key, stored only in MonsterASP environment settings>` |
| `Cors__AllowedOrigins__0` | `https://ibrahimtarek.dev` |
| `Cors__AllowedOrigins__1` | `https://www.ibrahimtarek.dev` |
| `Cors__AllowedOrigins__2` | `http://localhost:5247` |
| `Cors__AllowedOrigins__3` | `http://127.0.0.1:5247` |
| `Cors__AllowedOrigins__4` | `https://localhost:7078` |
| `Cors__AllowedOrigins__5` | `https://localhost:7247` |
| `Database__AutoMigrate` | `true` |

All notification, test, and newsletter messages use `contact@ibrahimtarek.dev` as both From and Reply-To. The Resend key must be supplied only through the `Resend__ApiKey` environment variable and must never be committed or logged. New contact, waitlist, DevCare, and newsletter leads trigger an owner notification. The admin Newsletter Campaigns tab supports saved drafts, a fixed site-styled preview, active subscriber management, a test message to the owner, and a separately confirmed broadcast to active subscribers. Newsletter sends are individualized; each includes a visible unsubscribe link and one-click unsubscribe headers. Sent history records recipient, success, and failure counts. Check SPF/DKIM verification in Resend's Domains dashboard; the application does not change DNS.

Restart the site's Application Pool in MonsterASP after saving.

### Step 8: Verify the Live API & Admin Dashboard
1. Open `https://<your-monsterasp-domain>/api/health` in your browser → should return `{"status":"ok","timestampUtc":"..."}`.
2. Open `https://<your-monsterasp-domain>/admin` → paste your `Admin__ApiKey` to unlock the dashboard.
3. Confirm the 4 tabs (Contacts, Course Waitlist, Newsletter, Maintenance) load with `0` entries and zero errors.

### Step 9: Connect the Blazor Frontend (`wwwroot/data/profile.json`)
Once the API is live over HTTPS, open `wwwroot/data/profile.json` in the repository and set `apiBaseUrl` (with **no trailing slash**):

```json
{
  "apiBaseUrl": "https://<your-monsterasp-domain>"
}
```

Commit and push to `main` so GitHub Actions redeploys `ibrahimtarek.dev`.
Until `apiBaseUrl` is set, the Blazor frontend stays in an honest fallback state (no fake submissions) and offers direct WhatsApp (`wa.me/201019804919`) and email (`contact@ibrahimtarek.dev`) contact.

---

## Alternative: Deploying on Oracle Cloud Free Tier VPS

If you later prefer a Linux VPS (Ubuntu) on Oracle Cloud Always Free:
1. Install the **.NET 10 ASP.NET Core Runtime** (`aspnetcore-runtime-10.0`) and **SQL Server Express** (or point to a managed SQL Server instance).
2. Publish with `dotnet publish PortfolioApi/PortfolioApi.csproj -c Release -o /var/www/portfolio-api`.
3. Create a `systemd` service with an `EnvironmentFile` (`chmod 600`) containing `ConnectionStrings__DefaultConnection=...` and `Admin__ApiKey=...`.
4. Reverse-proxy with **Caddy** (automatic HTTPS) to `http://127.0.0.1:5000`.
