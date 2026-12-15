# Ibrahim Tarek — Junior Backend Developer Portfolio (v2)

A fast, honest, bilingual (EN/AR + RTL) developer portfolio built with standalone **Blazor WebAssembly (.NET 8)** and hosted for free on **GitHub Pages** at [ibrahimtarek.dev](https://ibrahimtarek.dev/), paired with a separate, deploy-ready **ASP.NET Core 8 Web API + SQL Server** backend (`PortfolioApi/`) for leads and admin management.

- **Design System (`DESIGN.md`):** v2 Light Consultancy Theme — off-white (`#fbfcfb`), pale mint (`#f3f7f5`), dark teal full-width bands (`#0b353d`), teal (`#0f5e63`), orange accent (`#eb881f`), and unified `IBM Plex Sans Arabic` typography across `/`, `/maintenance`, `/courses`, `/articles`, `/articles/{slug}`, `/projects/{slug}`, and `/book-a-call`.
- **Content & CMS:** Static JSON (`wwwroot/data/*.json`) + Markdown articles (`wwwroot/content/articles/*.md`) editable directly in Git or via **Pages CMS** (`.pages.yml`).
- **Leads Backend (`PortfolioApi/`):** Separate ASP.NET Core 8 Web API + EF Core SQL Server project with a built-in `/admin` dashboard (deployable to MonsterASP free tier or Oracle Cloud Free Tier VPS). Frontend stays 100% static on GitHub Pages.

---

## Run Locally

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

### 1. Run the Blazor WASM Frontend

```powershell
dotnet run --project PortfolioApp.csproj
```

Build and publish static files:

```powershell
dotnet build PortfolioApp.csproj
dotnet publish PortfolioApp.csproj -c Release -o publish
```

### 2. Run the Separate Leads Backend (`PortfolioApi/`)

See [`PortfolioApi/README.md`](PortfolioApi/README.md) for local user-secrets (`Admin:ApiKey`, `ConnectionStrings:DefaultConnection`), EF Core SQL Server migrations, MonsterASP free-tier deployment, and `/admin` dashboard usage.

```powershell
dotnet build PortfolioApi/PortfolioApi.csproj
```

---

## Architecture & Data Flow

1. **Public Portfolio Frontend (GitHub Pages — Free):**
   - `Pages/Home.razor` — 14-section consultancy homepage (Hero, Services, Selected Work, Real Clients, Process 01–06, Philosophy, Approach, Testimonials drag carousel, Latest Articles, About/Credentials/Skills/Certificates, Free Consultation, FAQ, Final CTA, Footer).
   - `Pages/Maintenance.razor` (`/maintenance`) — SiteCare-style Care Plan page (`[Name TBD]` / `[Price TBD]`), 6 care cards, Quarterly & Annual pricing cards, FAQ, and direct WhatsApp deep-link CTA (`wa.me/201019804919` with prefilled plan message — no payment gateway).
   - `Pages/Courses.razor` (`/courses`) — "In Development" courses page with 3 proposed `.NET` tracks (TBD), accessible Waitlist Modal (`POST /api/leads/waitlist`), and FAQ.
   - `Pages/Articles.razor` & `Pages/ArticleDetail.razor` (`/articles`, `/articles/{slug}`) — Markdown-backed articles with typographic covers, code copy buttons, share links, related posts, and hidden drafts (`draft: true`).
   - `Components/MessagePopup.razor` — Scroll-triggered bottom-right contact pill opening a contact modal (`POST /api/leads/contact`, WhatsApp/Email reply preference).
   - `Components/NewsletterForm.razor` — Footer & article newsletter signup (`POST /api/leads/newsletter`).
2. **Honest Fallback Until Backend Is Deployed:**
   - When `apiBaseUrl` in `wwwroot/data/profile.json` is empty (`""`), **no form ever fakes a submission**. Newsletter shows an honest "Coming soon" state, while MessagePopup and the Courses Waitlist Modal offer direct prefilled WhatsApp (`wa.me/201019804919`) and Outlook email (`ibrahimtarek1965@outlook.com`) links.
   - Once `PortfolioApi` is deployed (e.g. MonsterASP free tier), set `"apiBaseUrl": "https://your-api-domain"` in `wwwroot/data/profile.json` to activate live lead capture across MessagePopup, Newsletter, Courses Waitlist, and Maintenance inquiries.

---

## CMS Setup (Pages CMS — Free, Git-Backed)

This repository includes [`.pages.yml`](.pages.yml) at the repo root for **[Pages CMS](https://app.pagescms.org)** (no backend server, no OAuth Worker, and no secrets in the repo).

### Connect Pages CMS (after your approval):

1. Sign in at **[https://app.pagescms.org](https://app.pagescms.org)** with GitHub.
2. Install the Pages CMS GitHub App on **`IbrahimElmasry/IbrahimElmasry.github.io` only** (Selected repositories).
3. Pages CMS automatically loads `.pages.yml`, letting you edit:
   - **Articles (Markdown)** (`wwwroot/content/articles/*.md`)
   - **Articles Index (`index.json`)** (`wwwroot/content/articles/index.json`)
   - **Profile & Settings**, **Projects**, **Experience & Education**, **Skills**, **Certificates**, and **Testimonials**
   - **Media** (`wwwroot/images` → `/images`)
4. Every save commits to GitHub and triggers GitHub Pages deployment.

### Keeping `wwwroot/content/articles/index.json` in Sync

Because Blazor WebAssembly runs statically in the browser, `ArticleService` reads `wwwroot/content/articles/index.json` to list articles. Whenever you add, rename, or toggle `draft` on an article `.md` file, update its matching entry in **Articles Index (`index.json`)** inside Pages CMS. Any article with `draft: true` is hidden from Home, `/articles`, and direct `/articles/{slug}` URLs.

---

## Privacy-Friendly Analytics Activation

No analytics scripts are active by default (and Google Analytics is omitted). After approving a free account on **Cloudflare Web Analytics** or **GoatCounter**, uncomment one of the prepared `<script>` blocks at the bottom of `wwwroot/index.html` and paste your token/subdomain.

---

## Booking a Call (`/book-a-call`)

Update `bookingUrl`, `bookingDuration`, and `bookingFormat` in `wwwroot/data/profile.json` to connect Google Calendar Appointment Schedules, Cal.com, or Calendly.

---

## Project Structure

```text
PortfolioApp/
├── .pages.yml                  # Pages CMS configuration (app.pagescms.org)
├── DESIGN.md                   # v2 Light Consultancy Design System
├── PortfolioApi/               # Separate ASP.NET Core 8 Web API + SQL Server + /admin dashboard
├── Components/                 # ArticlesSection, CertificatesSection, GitHubActivity, MessagePopup, NewsletterForm
├── Layout/                     # MainLayout (signature logo, Services dropdown, mobile drawer, footer)
├── Models/                     # Profile, Project, Experience, Skill, Certificate, Testimonial, ArticleItem
├── Pages/                      # Home, Maintenance, Courses, Articles, ArticleDetail, ProjectDetails, BookCall
├── Services/                   # ContentService, ArticleService, LanguageService
├── wwwroot/content/articles/   # Markdown articles + index.json manifest
├── wwwroot/data/               # Editable JSON portfolio data
├── wwwroot/css/                # app.css (v2 tokens & layout) + articles.css (articles polish)
├── wwwroot/js/                 # motion.js (reveal, drag carousel, FAB) + articles.js (copy buttons)
├── wwwroot/404.html            # GitHub Pages SPA route fallback
└── .github/workflows/          # GitHub Pages deployment workflow
```

## Colophon and Rights

See [COLOPHON.md](COLOPHON.md) for authorship, design, and rights information.
