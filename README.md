# Ibrahim Tarek — Junior Backend Developer Portfolio

A fast, honest, bilingual (EN/AR + RTL) developer portfolio built with standalone **Blazor WebAssembly (.NET 8)** and hosted for free as static files on **GitHub Pages** at [ibrahimtarek.dev](https://ibrahimtarek.dev/).

- **Main Portfolio (`/`, `/projects/{slug}`, `/book-a-call`):** Linear-inspired calm dark theme (`DESIGN.md`).
- **Articles (`/articles`, `/articles/{slug}`):** Apple-inspired light editorial theme (`.theme-articles`) backed by Markdown files.
- **No backend or database required:** Content lives in Git (`wwwroot/data/*.json` and `wwwroot/content/articles/*.md`) and can be edited directly or via **Pages CMS**.

---

## Run Locally

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), then run:

```powershell
dotnet run --project PortfolioApp.csproj
```

Build and publish static files:

```powershell
dotnet build PortfolioApp.csproj
dotnet publish PortfolioApp.csproj -c Release -o publish
```

---

## Content Structure

- `wwwroot/data/profile.json` — name, role, summary, contact details (`ibrahimtarek1965@outlook.com`), social links, resume, Formspree contact endpoint, booking link, and newsletter configuration.
- `wwwroot/data/projects.json` — selected projects, architecture notes, highlights, tech stack, and links.
- `wwwroot/data/experience.json` — freelance, DEPI training, and education entries.
- `wwwroot/data/skills.json` — interview-defensible skills grouped by Backend, Database, and Tools.
- `wwwroot/data/certificates.json` — featured certificates (DEPI & .NET).
- `wwwroot/data/testimonials.json` — verified mentor and client testimonials.
- `wwwroot/content/articles/*.md` — Markdown articles with YAML front matter (`title`, `slug`, `date`, `category`, `description`, `cover`, `readingTime`, `draft`).
- `wwwroot/content/articles/index.json` — static manifest read by Blazor WebAssembly to discover and sort articles.

---

## CMS Setup (Pages CMS — Recommended, Free)

This repository includes a ready-to-use [`.pages.yml`](.pages.yml) at the repository root for **[Pages CMS](https://app.pagescms.org)** (free hosted Git-based CMS — no server, no Cloudflare Worker, and no OAuth secrets to manage).

### How to connect Pages CMS (after your approval):

1. Visit **[https://app.pagescms.org](https://app.pagescms.org)** and sign in with your GitHub account.
2. Install the Pages CMS GitHub App and grant access **only to `IbrahimElmasry/IbrahimElmasry.github.io`** (Selected repositories).
3. Open the repository in Pages CMS — it automatically reads `.pages.yml` and exposes:
   - **Articles (Markdown)** (`wwwroot/content/articles/*.md`)
   - **Articles Index (`index.json`)** (`wwwroot/content/articles/index.json`)
   - **Profile & Settings**, **Projects**, **Experience & Education**, **Skills**, **Certificates**, and **Testimonials**
   - **Media** (`wwwroot/images` → `/images`)
4. Every save in Pages CMS creates a Git commit on GitHub and triggers the GitHub Pages deployment workflow.

### Keeping `wwwroot/content/articles/index.json` in Sync

Because Blazor WebAssembly runs purely in the browser on GitHub Pages (with no server-side directory listing), `ArticleService` reads `wwwroot/content/articles/index.json` to list articles on the Home page and `/articles`.

When you **add, rename, publish, or toggle `draft`** on an article in `wwwroot/content/articles/{slug}.md`:
- Open **Articles Index (`index.json`)** in Pages CMS (or edit `wwwroot/content/articles/index.json` directly) and add/update the matching entry (`slug`, `file`, `title`, `date`, `category`, `description`, `cover`, `readingTime`, `draft`).
- Articles with `"draft": true` (in either `index.json` or `.md` front matter) are hidden from Home, `/articles`, and direct `/articles/{slug}` URLs.

---

## Newsletter Activation (Hostinger Reach or HTML Endpoint)

`<NewsletterForm />` is mounted on the Home page (right before Contact) and at the bottom of every article (`/articles/{slug}`). By default, it displays an honest **"Coming soon"** state and never fakes a subscription confirmation.

### Option A: Activate Hostinger Reach (Free Trial)

1. In your **Hostinger Reach** dashboard, go to **Forms → Create form** (email field required; tag/segment new subscribers) and **activate/publish** the form.
2. Open **Add it to your site → Embed** and copy:
   - The **onsite tracking `<script>`** → paste it into the commented Hostinger Reach slot before `</body>` in `wwwroot/index.html`.
   - The **form ID / embed snippet** → set `"newsletterProvider": "reach"` and `"newsletterReachFormId": "<your-form-id>"` in `wwwroot/data/profile.json`.
3. **DNS caution (important):** If you verify `ibrahimtarek.dev` as a sending domain in Hostinger Reach, merge any SPF/DKIM DNS records carefully so you do **not** overwrite or break your existing Zoho Mail MX/SPF/DKIM records.
4. Test locally across SPA navigation (`/` → `/articles/{slug}` → `/`) to confirm the Reach embed mounts reliably inside Blazor WebAssembly.

### Option B: Simple HTML Form Provider (Buttondown / MailerLite / Formspree)

If you prefer a pure HTML form action (or if Reach's JS embed does not re-mount cleanly inside Blazor SPA navigation):
- Set `"newsletterProvider": "endpoint"` and `"newsletterFormEndpoint": "https://..."` in `wwwroot/data/profile.json`. The component automatically renders a native `<form method="POST">` with accessible labels and zero third-party JS.

---

## Privacy-Friendly Analytics Activation

No analytics or tracking scripts are active by default, and Google Analytics is intentionally omitted.

To enable lightweight, cookieless analytics after approval:
1. Create a free account on **Cloudflare Web Analytics** or **GoatCounter**.
2. Open `wwwroot/index.html` and uncomment **one** of the two prepared `<script>` blocks right before `</body>`, pasting your token or subdomain.

---

## Booking a Call (`/book-a-call`)

Update `bookingUrl`, `bookingDuration`, and `bookingFormat` in `wwwroot/data/profile.json` to connect Google Calendar Appointment Schedules, Cal.com, or Calendly. If `bookingUrl` is empty, the page displays an honest awaiting-configuration notice while keeping direct email and WhatsApp links available.

---

## SEO Note (Blazor WebAssembly on GitHub Pages)

The site sets canonical URLs, Open Graph/Twitter cards, JSON-LD (`Person` + `WebSite`), `robots.txt`, and `sitemap.xml` on `https://ibrahimtarek.dev/`, and updates `<PageTitle>` and `<HeadContent>` per route. Because GitHub Pages serves a static Blazor WASM SPA without server-side prerendering, social link preview scrapers that do not execute JavaScript will read the default `index.html` OG tags rather than per-article dynamic tags.

---

## Deploy to GitHub Pages

1. Under **Settings → Pages → Build and deployment**, select **GitHub Actions**.
2. Push to `main` (only after final review) or run **Actions → Deploy portfolio to GitHub Pages → Run workflow**.
3. The workflow in `.github/workflows/deploy.yml` publishes the Blazor WebAssembly app and preserves the SPA fallback (`wwwroot/404.html`).

---

## Project Structure

```text
PortfolioApp/
├── .pages.yml                  # Pages CMS configuration (app.pagescms.org)
├── DESIGN.md                   # Linear dark + Apple light editorial design tokens
├── Components/                 # ArticlesSection, CertificatesSection, GitHubActivity, NewsletterForm
├── Layout/                     # MainLayout (responsive header, mobile drawer, footer, theme scope)
├── Models/                     # Profile, Project, Experience, Skill, Certificate, Testimonial, ArticleItem
├── Pages/                      # Home, Articles, ArticleDetail, ProjectDetails, BookCall
├── Services/                   # ContentService, ArticleService, LanguageService
├── wwwroot/content/articles/   # Markdown articles + index.json manifest
├── wwwroot/data/               # Editable JSON portfolio data
├── wwwroot/css/                # app.css (design tokens & portfolio) + articles.css (editorial theme)
├── wwwroot/js/                 # motion.js + articles.js (copy buttons)
├── wwwroot/404.html            # GitHub Pages SPA route fallback
└── .github/workflows/          # GitHub Pages deployment workflow
```

## Colophon and Rights

See [COLOPHON.md](COLOPHON.md) for authorship, design, and rights information.
