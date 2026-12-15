# Design System — Ibrahim Tarek Portfolio (v2 Light Consultancy)

This document is the single source of truth for visual design, layout, typography, motion, and accessibility across `ibrahimtarek.dev`. Every UI component and page must use the CSS variables defined in `wwwroot/css/app.css`.

Inspired by the editorial consultancy structure and rhythm of `heshamsaad.com` (structure, spacing, colors, and section alternation only — 100% tailored to Ibrahim Tarek's real .NET backend work and facts).

---

## 1. Color Palette & Surface Alternation (`:root`)

The site uses a **calm light theme** alternating across three surface tiers:
- **White / Off-white (`#ffffff` / `#fbfcfb`)** — Header, Services, Selected Work, Articles, FAQ, Footer
- **Pale Mint (`#f3f7f5` / `#f3f7f6`)** — Hero, Process, Philosophy panel, Testimonials, Pricing band
- **Dark Teal Bands (`#0b353d` / `#093b3d`)** — My Approach, Free Consultation, Final CTA, Portrait backdrop, Waitlist band

| Token | Value | Role & Contrast |
| --- | --- | --- |
| `--bg-canvas` | `#fbfcfb` | Primary off-white page canvas |
| `--bg-white` | `#ffffff` | Header, cards on mint, modals |
| `--bg-mint` | `#f3f7f5` | Pale mint panels & alternating sections |
| `--bg-mint-soft` | `#e8f0f2` | Subtle teal-tinted badges & pills |
| `--bg-dark` | `#0b353d` | Dark teal full-width bands |
| `--bg-dark-deep` | `#093b3d` | Portrait backdrop, deep cards on dark |
| `--bg-dark-card` | `#10444e` | Elevated card surface on dark teal bands |
| `--border-subtle` | `#e1eae5` | Default 1px hairline card/section border |
| `--border-divider` | `#dfe7e3` | Thin horizontal/vertical dividers |
| `--border-strong` | `#c4d5ce` | Interactive hover border |
| `--border-dark` | `rgba(255, 255, 255, 0.14)` | Borders on dark teal bands |
| `--teal` | `#0f5e63` | Primary brand teal (eyebrows, links, icons, badges) |
| `--teal-hover` | `#0b484c` | Hover teal |
| `--teal-light` | `#7ec2cc` | Teal eyebrow/accent on dark teal bands |
| `--orange` | `#eb881f` | Primary CTA fill, checks, numbers, stars, icons |
| `--orange-hover` | `#d97812` | Primary CTA hover |
| `--orange-ink` | `#171b1a` | High-contrast dark ink on orange buttons (WCAG AA+ ~7.6:1) |
| `--orange-text` | `#b85d00` | High-contrast orange text on light surfaces (WCAG AA ~4.6:1) |
| `--orange-on-dark` | `#f1ac62` | Bright warm orange accents/numbers on `#0b353d` (~7.8:1) |
| `--text-primary` | `#10262b` | Bold near-black headings & primary ink (~15.2:1 on white) |
| `--text-secondary` | `#53635f` | Body copy & descriptions (~6.1:1 on white, ~5.6:1 on mint) |
| `--text-muted` | `#5c6e6a` | Captions, dates, secondary metadata (~5.3:1 on white) |
| `--text-on-dark` | `#ffffff` | Headings on dark teal bands |
| `--text-on-dark-muted` | `rgba(255, 255, 255, 0.80)` | Body copy on dark teal bands (~10:1) |

---

## 2. Typography & Eyebrow Rhythm

- **Primary Sans (EN + AR/RTL unified):** `'IBM Plex Sans Arabic', ui-sans-serif, -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif` (weights 400, 500, 600, 700).
- **Monospace (code blocks & credential IDs ONLY):** `'JetBrains Mono', ui-monospace, SFMono-Regular, Menlo, Consolas, monospace`.
- **Signature Logo:** Custom black handwritten SVG path for `"Ibrahim Tarek"` in header-left and footer-left (`height: 36px`).

| Role | Size | Weight | Line Height | Tracking (LTR) |
| --- | --- | --- | --- | --- |
| Eyebrow | `0.75rem` (`12px`) | 700 | `1.3` | `0.13em` (`0` in RTL), uppercase, teal `--teal` (with optional `28px × 2px` orange bar) |
| Hero `h1` | `clamp(2.25rem, 4.6vw, 3.625rem)` | 700 | `1.1` | `-0.035em` (`0` in RTL) |
| Section `h2` | `clamp(1.75rem, 3.4vw, 2.75rem)` | 700 | `1.15` | `-0.03em` (`0` in RTL) |
| Card `h3` | `1.25rem`–`1.4375rem` | 700 | `1.25` | `-0.02em` (`0` in RTL) |
| Body | `1rem` (`16px` minimum) | 400 | `1.68` | `0` |
| Article Prose | `1.0625rem` (`17px`), `max-width: 68ch` | 400 | `1.74` | `0` |

---

## 3. Layout, Radii & Responsive Rules

- **Container:** `max-width: 1200px`, inline padding `clamp(16px, 3.5vw, 32px)`.
- **Section Padding:** `clamp(56px, 7vw, 96px)` vertical rhythm.
- **Border Radii:** `6px` (`--radius-sm`) buttons/inputs/service cards, `8px` (`--radius-md`) standard cards, `12px–16px` (`--radius-lg`/`--radius-xl`) pricing cards & modals/popup panel, `9999px` (`--radius-pill`) pills/avatars/FAB.
- **Responsive Verification Widths:** `360px`, `390px`, `768px`, `1024px`, `1280px`, `1440px+` with **zero horizontal overflow**, working hamburger menu, accessible Services dropdown, and `>= 44px` touch targets.

---

## 4. Motion & Interaction (Zero External Libraries)

- **Scroll Reveal:** Subtle fade-up (`translateY(14px)` → `0`, `opacity: 0` → `1`, `500ms cubic-bezier(0.23, 1, 0.32, 1)`) via `IntersectionObserver` in `wwwroot/js/motion.js`.
- **Hover Interactions** (gated behind `@media (hover: hover) and (pointer: fine)`):
  - Card lift (`translateY(-4px)`) + soft shadow (`0 10px 25px rgba(16, 38, 43, 0.08)`).
  - Card image zoom (`scale(1.03)`).
  - Arrow nudge (`translateX(4px)`, mirrored `-4px` in RTL).
  - Underlined links grow cleanly.
  - Buttons press feedback (`scale(0.97)` on `:active`).
- **Testimonials Carousel:** Smooth pointer/touch horizontal drag + prev/next buttons + live progress bar.
- **Floating Message Pill:** Appears after slight scroll (`> 220px`) bottom-right (bottom-left in RTL).
- **Reduced Motion:** `@media (prefers-reduced-motion: reduce)` disables reveal transforms, hover lifts, and transitions.

---

## 5. Accessibility & Honesty Standards

- **WCAG 2.2 AA:** Minimum 4.5:1 text contrast, visible teal focus ring (`3px solid var(--teal)` / `--orange-on-dark` on dark), skip link to `#main-content`, single `<h1>` per page, semantic landmarks.
- **Full EN / AR + RTL:** Every visible string translated; `<html lang>` and `dir` synced dynamically.
- **Honesty:** Real facts only (Port Said University B.Tech Information Systems Sep 2020–Jun 2024, DEPI Oct 2023–Jun 2024, RAWAFID 2,000+ users, El Wakeel, TechXpress, E-Learning, DevERP). Zero invented claims, zero fake submissions, zero AI chat widget, zero video testimonials.
