# Design System — Ibrahim Tarek Portfolio

This document is the single source of truth for visual design, layout, typography, motion, and accessibility across `ibrahimtarek.dev`. Every UI change must use the tokens defined here and implemented in `wwwroot/css/app.css`.

The site uses **two intentional, complementary visual themes**:
1. **Main Portfolio (`/`, `/projects/{slug}`, `/book-a-call`)** — **Linear-inspired calm dark theme**: deep neutral obsidian surfaces, crisp 1px hairline borders, restrained contrast hierarchy, and a single indigo accent.
2. **Articles (`/articles`, `/articles/{slug}`)** — **Apple-inspired light editorial theme**: bright neutral canvas, generous whitespace, 65–75ch reading measure, and high-legibility typographic hierarchy.

---

## 1. Main Portfolio — Linear-Inspired Calm Dark Theme

### Color Tokens (`:root`)
| Token | Hex / Value | Role & Contrast |
| --- | --- | --- |
| `--bg-canvas` | `#08090A` | Primary page canvas |
| `--bg-surface` | `#101114` | Cards, panels, contact form |
| `--bg-surface-hover` | `#16181D` | Interactive card hover surface |
| `--bg-elevated` | `#191B21` | Form inputs, secondary buttons, skill chips |
| `--bg-header` | `rgba(8, 9, 10, 0.84)` | Sticky top navigation with `backdrop-filter: blur(12px)` |
| `--border-subtle` | `rgba(255, 255, 255, 0.08)` | Section dividers, subtle card hairlines |
| `--border-default` | `rgba(255, 255, 255, 0.12)` | Default 1px card/input borders |
| `--border-strong` | `rgba(255, 255, 255, 0.22)` | Hover/active borders |
| `--text-primary` | `#F7F8F8` | Headings, primary copy (~18:1 on canvas) |
| `--text-secondary` | `#B4BCD0` | Body copy, descriptions (~10.5:1 on canvas) |
| `--text-muted` | `#8A8F98` | Metadata, dates, secondary labels (~6.0:1 on canvas) |
| `--accent` | `#5E6AD2` | Primary CTA fill (`#FFFFFF` text: 4.8:1 AA) |
| `--accent-hover` | `#4E5AC0` | Primary CTA hover fill (`#FFFFFF` text: 5.8:1 AA) |
| `--accent-text` | `#8B95F6` | Inline links, active nav, subtle highlights (~7.5:1 on surface) |
| `--accent-soft` | `rgba(94, 106, 210, 0.14)` | Subtle pill/badge tint |
| `--accent-border` | `rgba(94, 106, 210, 0.36)` | Accent focus/active borders |
| `--status-available` | `#4ADE80` | 8px availability indicator dot only (no glowing borders/backgrounds) |

### Anti-Patterns (Strictly Forbidden)
- Zero 3D emblems, glowing neon borders, animated circuit/flow SVGs, or marquees.
- Zero simulated telemetry, fake live metrics, or terminal HUD chrome.
- Zero arbitrary colors, font sizes, or spacing values outside CSS variables.
- Monospace font is strictly reserved for `<code>`, `<pre>`, and credential IDs — never for UI labels or headings.

---

## 2. Articles — Apple-Inspired Light Editorial Theme

Applied automatically by `MainLayout.razor` on `/articles` and `/articles/*` via `.theme-articles` on `.site-shell` (and available as a standalone scope class).

### Color Tokens (`.theme-articles`)
| Token | Hex / Value | Role & Contrast |
| --- | --- | --- |
| `--bg-canvas` | `#FFFFFF` | Primary reading canvas |
| `--bg-surface` | `#F5F5F7` | Article cards, code blocks, callouts |
| `--bg-surface-hover` | `#EBEBEF` | Interactive hover surface |
| `--bg-elevated` | `#F5F5F7` | Inputs, secondary controls |
| `--bg-header` | `rgba(255, 255, 255, 0.86)` | Translucent light header |
| `--border-subtle` | `rgba(0, 0, 0, 0.08)` | Hairline dividers |
| `--border-default` | `rgba(0, 0, 0, 0.12)` | Card and input borders |
| `--border-strong` | `rgba(0, 0, 0, 0.22)` | Interactive hover borders |
| `--text-primary` | `#1D1D1F` | Headlines, prose (~16.8:1 on white) |
| `--text-secondary` | `#424245` | Lead paragraphs, summaries (~10.0:1 on white) |
| `--text-muted` | `#6E6E73` | Dates, reading time, captions (~5.1:1 on white) |
| `--accent` | `#0066CC` | Links, primary buttons (~5.5:1 on white / with white text) |
| `--accent-hover` | `#0055B3` | Button hover |
| `--accent-text` | `#0066CC` | Inline links |

### Editorial Reading Rules
- Prose container width: `max-width: 68ch` (within 65–75ch optimal reading measure).
- Article body text: `1.125rem` (`18px`), `line-height: 1.75`.
- Generous vertical rhythm between headings (`margin-top: 2.25rem`), paragraphs (`1.25rem`), and code blocks (`1.75rem`).

---

## 3. Typography Scale

- **Latin Sans:** `'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif`
- **Arabic Sans (`[dir="rtl"]`):** `'Cairo', 'Inter', -apple-system, BlinkMacSystemFont, sans-serif`
- **Monospace (code only):** `'JetBrains Mono', ui-monospace, SFMono-Regular, Menlo, Consolas, monospace`

| Role | Size | Weight | Line Height | Tracking (LTR) |
| --- | --- | --- | --- | --- |
| Display (`h1`) | `clamp(2rem, 4.5vw, 3.25rem)` | 600–700 | `1.12` | `-0.03em` (`0` in RTL) |
| Section (`h2`) | `clamp(1.5rem, 2.8vw, 2.125rem)` | 600 | `1.2` | `-0.02em` (`0` in RTL) |
| Card Title (`h3`) | `1.125rem`–`1.25rem` | 600 | `1.35` | `-0.01em` (`0` in RTL) |
| Body | `1rem` (`16px` minimum) | 400 | `1.65` | `0` |
| Lead | `1.125rem` (`18px`) | 400 | `1.65` | `0` |
| Small / Meta | `0.875rem` (`14px`) | 400–500 | `1.5` | `0` |
| Code | `0.875rem` (`14px`) | 400 | `1.6` | `0` |

---

## 4. Spacing, Layout & Responsive Breakpoints

- **Container:** `max-width: 1120px`, inline padding `clamp(16px, 4vw, 32px)`.
- **Spacing scale:** `--space-1: 4px`, `--space-2: 8px`, `--space-3: 12px`, `--space-4: 16px`, `--space-5: 20px`, `--space-6: 24px`, `--space-8: 32px`, `--space-10: 40px`, `--space-12: 48px`, `--space-16: 64px`, `--space-20: 80px`.
- **Radius scale:** `--radius-sm: 6px`, `--radius-md: 8px`, `--radius-lg: 12px`, `--radius-pill: 9999px`.
- **Mobile-first breakpoints:**
  - Base: `320px+` (single-column cards, 44px touch targets, hamburger drawer).
  - Tablet: `640px` / `768px` (2-column grids where appropriate).
  - Desktop nav switch: `900px` (full horizontal header with 4 links + CV + language toggle + Book a call).
  - Wide desktop: `1024px`, `1280px`, `1440px+`.
- **Zero horizontal overflow** across all widths from `320px` to `1920px`.

---

## 5. Motion & Interaction Principles

- **Curves:**
  - `--ease-out: cubic-bezier(0.23, 1, 0.32, 1)` (UI interactions, hover, press, focus)
  - `--ease-drawer: cubic-bezier(0.32, 0.72, 0, 1)` (mobile drawer slide)
- **Durations:** `120ms–240ms` for UI controls; `240ms` for mobile drawer.
- **Properties:** Animate only `transform`, `opacity`, `background-color`, `border-color`, and `color`. Never use `transition: all` or `scale(0)`.
- **Press feedback:** Interactive buttons use `transform: scale(0.97)` on `:active`.
- **Hover gating:** Hover transforms are gated behind `@media (hover: hover) and (pointer: fine)` to prevent sticky touch hover on mobile.
- **Reduced motion:** `@media (prefers-reduced-motion: reduce)` disables movement/transforms and reduces transitions to instant/gentle opacity only.

---

## 6. Accessibility & Bilingual (EN/AR) Standards

- **WCAG 2.2 AA:** Minimum 4.5:1 text contrast, 3:1 UI border/focus contrast, visible `:focus-visible` outline (`2px solid var(--accent-text)` with `2px` offset).
- **Skip link:** First focusable element jumps to `#main-content`.
- **Scroll offset:** Anchor targets and focused elements use `scroll-margin-top: 84px` to clear the sticky 64px header.
- **Touch targets:** Minimum `44px × 44px` on all interactive mobile controls.
- **Landmarks & headings:** One `<main>`, one `<h1>` per page, sequential `<h2>`/`<h3>`.
- **RTL support:** Full English and Arabic coverage on every visible string; `dir="rtl"` switches font family to `Cairo`, resets letter-spacing to `0`, and uses logical CSS properties (`margin-inline`, `padding-inline`, `text-align: start`) so layouts mirror cleanly.
