# SiteTrack UI Design Patterns & Style Guide

Modern **Industrial Construction & Engineering** aesthetic inspired by enterprise field-operations platforms (Procore / Fieldwire): crisp flat surfaces, warm concrete-stone canvas, deep structural slate-charcoal, and high-visibility construction amber accents—**with zero cheesy gradients**.

> **Rule:** Every Razor view, partial, modal, form, data table, and dashboard card in SiteTrack **MUST** strictly follow the tokens, borders, radii, spacing, and alignments in this document. Never introduce AI-style gradients, neon accents, or unstyled default Bootstrap styling.

---

## 1. Construction Industry Color System & Tokens

| Token | Hex / Value | Usage |
| :--- | :--- | :--- |
| `--st-bg-canvas` | `#F6F5F2` | Warm concrete-stone page canvas behind cards |
| `--st-bg-surface` | `#FFFFFF` | Sidebar, top bar, cards, modals, data tables |
| `--st-bg-subtle` | `#FAF9F6` | Table headers, nested specification tiles, search input |
| `--st-bg-hover` | `#F0EEE9` | Hover state for inactive nav items and table rows |
| `--st-border` | `#E2E0D8` | Crisp `1px` architectural hairline border on cards, bars, inputs |
| `--st-border-soft` | `#ECEAE3` | Inner table row dividers and nested list item borders |
| `--st-ink-brand` | `#1C2430` | Deep structural charcoal: active sidebar pill, dark action buttons, high-contrast headers |
| `--st-ink-brand-hover` | `#0F172A` | Hover state on dark structural buttons |
| `--st-primary` | `#D97706` | Construction safety amber: primary brand mark, primary CTA accent, active indicators, key highlights |
| `--st-primary-hover` | `#B45309` | Hover state on amber primary buttons and links |
| `--st-primary-soft` | `#FEF3C7` | Soft warm amber tint for badges and focus highlights |
| `--st-text-primary` | `#18202C` | Headings, KPI figures, primary table cell text |
| `--st-text-secondary` | `#475569` | Sidebar labels, body copy, form labels |
| `--st-text-muted` | `#64748B` | Captions, subtitles, column headers |
| `--st-text-faint` | `#94A3B8` | Placeholders, timestamps, secondary metadata |
| `--st-success` | `#15803D` | Completed status, positive trend (`↑`), `Present` / `Paid` / `Sent` |
| `--st-success-soft` | `#ECFDF3` | Soft green badge background (paired with `1px solid #BBF7D0`) |
| `--st-warning` | `#B45309` | Pending payment/approval, `Queued`, approaching deadline, low stock |
| `--st-warning-soft` | `#FEF3C7` | Soft amber badge background (paired with `1px solid #FDE68A`) |
| `--st-danger` | `#B91C1C` | Overdue task, `High` priority, critical alert, `Failed`, `Absent` / `Wastage` |
| `--st-danger-soft` | `#FEF2F2` | Soft crimson badge background (paired with `1px solid #FECACA`) |
| `--st-info` | `#0369A1` | Steel-blue informational badge, `OTP`, `Ongoing` status (`#F0F9FF` soft bg) |
| `--st-purple` | `#4338CA` | Deep indigo accent for analytics/forecasting metrics (`#EEF2FF` soft bg) |

---

## 2. Borders, Radii & Elevation (Zero Gradients)

- **No Gradients Policy:** Do **NOT** use `linear-gradient` or `radial-gradient` backgrounds on hero banners, cards, or buttons. Use crisp flat solid fills (`#FFFFFF`, `#F6F5F2`, `#FAF9F6`, `#1C2430`, `#D97706`) with sharp `1px solid #E2E0D8` borders and intentional `3px solid #D97706` architectural accent stripes where emphasis is needed.
- **Border Radii (Tight & Architectural):**
  - Hero / Feature Panels: `12px`
  - Standard Cards / Modals / Data Table Containers: `10px`
  - Sidebar Active Pill / Inputs / Buttons / Nested Rows: `8px`
  - Status Badges / Tags: `6px` (crisp rounded tag) or `9999px` (compact pill indicator)
  - Avatars / Compact Icon Badges: `8px` (rounded square) or `50%` (avatar)
- **Shadows (Minimal, Crisp):**
  - Card resting shadow: `0 1px 2px rgba(24, 32, 44, 0.04)`
  - Dropdown / Elevated Modal shadow: `0 8px 24px rgba(24, 32, 44, 0.08)`
  - Focus ring: `0 0 0 3px rgba(217, 119, 6, 0.18)` with border `#D97706`

---

## 3. Typography & Tabular Alignment

- **Font Family:** `'SiteTrackSans', 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif`
- **Scale & Weights:**
  - Hero Headline: `clamp(1.9rem, 3.2vw, 2.55rem)`, weight `700`, `#18202C`, letter-spacing `-0.025em`
  - Page Title: `20px–22px`, weight `700`, `#18202C`, letter-spacing `-0.02em`
  - Section Eyebrow / Module Code: `11px`, weight `700`, uppercase, `letter-spacing: 0.07em`, `#B45309`
  - Card Title: `14.5px`, weight `600`, `#18202C`
  - KPI Stat Number: `22px–24px`, weight `700`, `#18202C`, `font-variant-numeric: tabular-nums`
  - Body / Table Cell / Nav Item: `13.5px`, weight `400` (`500–600` for active nav & labels)
- **Numeric Alignment Rule:** All quantities, unit prices, totals, percentages, and dates in tables or KPI cards MUST use `font-variant-numeric: tabular-nums`. In tables, text aligns **left**, status tags align **left**, and numeric/currency/action columns align **right**.

---

## 4. Application Shell Layout (`_PublicLayout.cshtml` & `_Layout.cshtml`)

- **Public Website Layout (`_PublicLayout.cshtml`):** Used on `Home/Index`, `Home/Privacy`, and `Account/*` (Login, OTP, AccessDenied). Features a crisp solid white top navbar (`68px` height, `1px solid #E2E0D8` bottom border) with the `#D97706` / `#1C2430` SiteTrack mark, clean navigation links, and a high-contrast **Sign In** CTA—no left dashboard sidebar.
- **Authenticated Workspace Layout (`_Layout.cshtml`):** Used on all authenticated operational pages (`Dashboard`, `Projects`, `Materials`, `Workers`, `Notifications`, etc.).

### A. Fixed Left Sidebar (`240px` desktop, off-canvas drawer `< 992px`)
- Crisp `#FFFFFF` surface, right border `1px solid #E2E0D8`.
- **Brand Header (`60px` height):** Construction amber `#D97706` architectural badge (`34px`, `8px` radius) + **SiteTrack** (`15px` bold) + charcoal `CM` tag.
- **Active Nav Item:** Solid structural charcoal `#1C2430` background, `#FFFFFF` text, `3px` `#D97706` left accent indicator, `8px` radius.
- **Hover (Inactive):** `#F0EEE9` background, `#18202C` text.

### B. Top Header Bar (`60px` height, sticky top)
- Solid `#FFFFFF` surface, bottom border `1px solid #E2E0D8`, `Ctrl+K` search input (`#FAF9F6` bg), `#D97706` primary `+ Quick Create` / action button, and `36px` bordered icon buttons (`NotificationBadge` with `#D97706` count badge).

---

## 5. Dashboard Bento Grid & Page Patterns

- **Bento Dashboard (Phase 21):** Flat `#FFFFFF` panels with `1px solid #E2E0D8` borders on `#F6F5F2` canvas, `3px` amber top highlight on the Project Health summary card, 6 KPI cards with tabular numerals, Chart.js panels using charcoal/amber/emerald/steel-blue series (no neon gradients), Quick Links strip, 3 operational feeds, and Right Context Rail.
- **Standard CRUD List, Form & Detail Pages:**
  - Crisp filter card + `.st-table-card` (`#FAF9F6` header row, `>= 48px` row height, `#ECEAE3` dividers, bordered semantic tags).
  - Form cards with `3px` top charcoal or amber architectural rule, `40px` height inputs (`8px` radius), and `#D97706` focus ring.
  - Feedback banners: `.st-alert-success` (`#ECFDF3` / `#BBF7D0`) and `.st-alert-danger` (`#FEF2F2` / `#FECACA`).
