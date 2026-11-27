# SiteTrack UI Design Patterns & Style Guide

Derived directly from the approved UI reference mockup (`BuildAxis ERP` light SaaS aesthetic), adapted for **SiteTrack Construction Manager** (`ASP.NET Core MVC` + `Bootstrap 5` + `Chart.js`).

> **Rule:** Every Razor view, partial, modal, form, data table, and dashboard card in SiteTrack **MUST** strictly follow the tokens, borders, colors, spacing, and alignments in this document. Do not introduce dark sidebars, neon colors, unstyled default Bootstrap tables, or inconsistent card radii.

---

## 1. Color System & Tokens

| Token | Hex / Value | Usage |
| :--- | :--- | :--- |
| `--st-bg-canvas` | `#F4F6FA` | Main page background behind cards |
| `--st-bg-surface` | `#FFFFFF` | Sidebar, top bar, cards, modals, data tables |
| `--st-bg-subtle` | `#F8FAFC` | Nested row cards, search input, table headers, Quick Link tiles |
| `--st-bg-hover` | `#F1F5F9` | Hover state for inactive nav items and table rows |
| `--st-border` | `#E5E9F2` | Primary 1px hairline border on all cards, sidebar, header, inputs |
| `--st-border-soft` | `#EDF1F7` | Inner table row dividers and nested list item borders |
| `--st-primary` | `#1D63ED` | Active sidebar pill, primary CTA buttons, active calendar day, primary ring/line |
| `--st-primary-hover` | `#1552CC` | Hover state on primary buttons and links |
| `--st-primary-soft` | `#EEF4FF` | Soft blue tint for hero gradient, icon badges, focus rings |
| `--st-text-primary` | `#0F172A` | Headings, KPI figures, primary table cell text |
| `--st-text-secondary` | `#475569` | Sidebar labels, body copy, form labels |
| `--st-text-muted` | `#64748B` | Captions, subtitles, column headers |
| `--st-text-faint` | `#94A3B8` | Placeholders, timestamps, secondary metadata |
| `--st-success` | `#10B981` | Completed status, positive trend (`↑`), `Present` / `Paid` / `Low` priority |
| `--st-success-soft` | `#ECFDF5` | Soft green badge/icon background |
| `--st-warning` | `#F59E0B` | Pending payment/approval, `Medium` priority, approaching deadline, low stock |
| `--st-warning-soft` | `#FFFBEB` | Soft amber badge/icon background |
| `--st-danger` | `#EF4444` | Overdue task, `High` priority, critical alert, budget overrun, `Absent` / `Wastage` |
| `--st-danger-soft` | `#FEF2F2` | Soft red badge/icon background |
| `--st-info` | `#3B82F6` | Informational badge, ongoing status, notification icon |
| `--st-purple` | `#7C3AED` | Accent icon tint for analytics/worker categories (`#F5F3FF` soft bg) |

---

## 2. Borders, Radii & Elevation

- **Hairline Border Standard:** `1px solid #E5E9F2` on every card, sidebar panel, top bar, dropdown, and nested tile. Never rely solely on heavy drop shadows without a crisp border.
- **Border Radii:**
  - Hero / Major Panel Cards: `16px`
  - Standard Cards / Modals / Data Table Containers: `12px`
  - Sidebar Active Pill / Inputs / Primary Buttons / Nested List Rows: `10px`
  - Small Badges / Priority Pills / Tags: `9999px` (full pill) or `6px` (compact kbd/tag)
  - Avatar / KPI Icon Badges: `50%` (circle)
- **Shadows (Subtle, Clean):**
  - Card resting shadow: `0 1px 2px rgba(15, 23, 42, 0.04)`
  - Card / Dropdown elevated shadow: `0 6px 20px rgba(15, 23, 42, 0.08)`
  - Focus ring: `0 0 0 3px rgba(29, 99, 237, 0.15)` with border `#1D63ED`

---

## 3. Typography & Tabular Alignment

- **Font Family:** `'Inter', 'Plus Jakarta Sans', -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif`
- **Scale & Weights:**
  - Hero Greeting: `22px`, weight `700`, `#0F172A`, letter-spacing `-0.02em`
  - Page Title: `20px`, weight `700`, `#0F172A`
  - Card Title: `14px–15px`, weight `600`, `#0F172A`
  - KPI Stat Number: `22px–24px`, weight `700`, `#0F172A`, `font-variant-numeric: tabular-nums`
  - Body / Table Cell / Nav Item: `13px–13.5px`, weight `400` (`500` for active nav & emphasis)
  - Label / Micro Caption / Table Header: `11px–12px`, weight `500–600`, `#64748B`
- **Numeric Alignment Rule:** All quantities, unit prices, totals, percentages, and dates in tables or KPI cards MUST use `font-variant-numeric: tabular-nums`. In tables, text/entity names align **left**, status badges align **center** or **left**, and numbers/currency/actions align **right**.

---

## 4. Application Shell Layout (`_PublicLayout.cshtml` & `_Layout.cshtml`)

- **Public Website Layout (`_PublicLayout.cshtml`):** Used on `Home/Index`, `Home/Privacy`, and `Account/*` (Login, OTP, AccessDenied). Features a clean white top website navbar (`68px` height, `1px solid #E5E9F2` bottom border) with brand mark, anchor links, and a `#1D63ED` **Sign In** button—no left dashboard sidebar.
- **Authenticated Workspace Layout (`_Layout.cshtml`):** Used on all authenticated operational pages (`Dashboard`, `Projects`, `Materials`, `Workers`, `Notifications`, etc.).

### A. Fixed Left Sidebar (`240px` desktop, off-canvas drawer `< 992px`)
- White background (`#FFFFFF`), right border `1px solid #E5E9F2`.
- **Brand Header (`60px` height):** Rounded blue (`#1D63ED`) construction icon (`34px`) + **SiteTrack** (`15px` bold) + subtle `CM` / `ERP` badge.
- **Navigation List:**
  - Vertical stack with `4px` gap, `12px` container padding.
  - Each item: `display: flex; align-items: center; gap: 10px; height: 38px; padding: 0 12px; border-radius: 10px; font-size: 13px; color: #475569`.
  - **Active Item:** `background: #1D63ED; color: #FFFFFF; font-weight: 500; box-shadow: 0 2px 6px rgba(29, 99, 237, 0.25);`
  - **Hover (Inactive):** `background: #F1F5F9; color: #0F172A;`
  - Grouped cleanly without noisy accordion clutter; role-gated items hidden when unauthorized.
- **Sidebar Footer Stack (pinned bottom):**
  - Active Scope / Project Context Card (`#F8FAFC` bg, `1px solid #E5E9F2`, `10px` radius).
  - Signed-In User Card (`32px` avatar + Full Name + Role subtitle + green `#10B981` `● Online` indicator).
  - Compact copyright footer (`SiteTrack Construction Manager © 2026`).

### B. Top Header Bar (`60px` height, sticky top)
- White background (`#FFFFFF`), bottom border `1px solid #E5E9F2`, `padding: 0 24px`, `display: flex; align-items: center; justify-content: space-between;`.
- **Left:** Mobile hamburger toggle (`< 992px`) + Global Search input (`max-width: 420px`, `#F8FAFC` bg, `1px solid #E5E9F2`, `10px` radius, magnifier icon, `Ctrl+K` hint chip).
- **Right (`gap: 10px`):**
  - Primary `+ Quick Create` dropdown button (`#1D63ED` pill, white text, `height: 36px`, `border-radius: 10px`).
  - Offline/Sync status pill (only visible when offline or pending queue > 0).
  - Circular/Rounded-square icon buttons (`36px x 36px`, `border: 1px solid #E5E9F2`, `background: #FFFFFF`, `border-radius: 10px`): Notification Bell (with `#1D63ED` unread count pill), Messages/Email Logs shortcut, Help/User Guide modal trigger.

---

## 5. Dashboard Bento Grid & Page Patterns

### A. Dashboard Two-Area Workspace (`>= 1200px`)
- **Main Center Column (`flex: 1; min-width: 0;`)** + **Right Context Rail (`310px` fixed on `>= 1280px`, stacks smoothly below on smaller screens)**, separated by `16px` gap.
- **1. Hero Welcome Banner:**
  - Soft gradient `linear-gradient(135deg, #EFF5FF 0%, #FFFFFF 65%)`, `border: 1px solid #E5E9F2`, `border-radius: 16px`, `padding: 20px 24px`.
  - Left: Greeting (`Good morning, <FirstName>!`), concise subtitle, date pill + active-sites summary pill + green `● Live Data` pill (`#ECFDF5` bg, `#047857` text).
  - Right: Embedded white **Project Health Score** card (`border-radius: 12px`, `border: 1px solid #E5E9F2`) showing circular SVG/Chart.js score ring (`XX/100`), health label, and key operational insight + link.
- **2. 6-Card KPI Strip (`grid-template-columns: repeat(6, 1fr)` -> `3` on tablet -> `2` on mobile):**
  - Compact white card (`12px` radius, `14px` padding), horizontal flex: `38px` circular tinted icon on left + stacked label (`11px`), bold number (`20px–22px`), and trend delta (`11px`).
- **3. 3-Card Analytics Row (`grid-template-columns: 1fr 1.45fr 1fr` -> `1fr` on mobile/tablet):**
  - Card 1: **Budget Utilization Overview** (Donut chart with center `%` + dot-aligned breakdown list + `View Budget Report →`).
  - Card 2: **Project Timeline & Spend Forecast** (Multi-line Chart.js chart: Planned, Actual, Forecast with legend pills + dark tooltip `#0F172A`).
  - Card 3: **Site-wise Performance** (Compact rows with project badge, name/location, `6px` rounded progress bar + `%`).
- **4. Quick Links Bar:**
  - Full-width white card containing equal horizontal icon-above-label tiles (`#F8FAFC`, `1px solid #EDF1F7`, `10px` radius, hover lifts border to `#1D63ED`).
- **5. 3-Column Operational Feeds:**
  - `Recent Site Updates` | `Critical Issue & Low Stock Alerts` (`High`/`Medium` pill + date) | `Upcoming Deadlines` (`X Days Left` / `Overdue` color pill).
- **6. Right Context Rail Cards:**
  - **Mini Calendar** (`7`-column grid, `#1D63ED` solid circle for today/selected date, `4px` colored event dots beneath active dates).
  - **My Tasks** (bordered task rows with checkbox, title, project name, right-aligned priority pill).
  - **Notifications** (colored circular icon + 1-line summary + relative timestamp).
  - **Smart Site Insights & Reminders** (white card with `#1D63ED` compact header/pill footer surfacing live actionable database alerts).

### B. Standard CRUD List, Form & Detail Pages
- **Page Header:** Left-aligned Title + Breadcrumb/Subtitle; Right-aligned filter controls + Primary Blue CTA button (`+ New <Entity>`).
- **Filter Toolbar Card:** White card (`12px` radius, `12px 16px` padding) with search input, select dropdowns, date range pickers, and Export buttons (`PDF`, `Excel`, `CSV`) styled as subtle bordered buttons (`#FFFFFF`, `1px solid #E5E9F2`).
- **Data Table Card:**
  - White card (`12px` radius, `overflow: hidden`), header row `#F8FAFC` (`11.5px` uppercase/semibold `#64748B`, `letter-spacing: 0.03em`).
  - Row height `>= 48px`, `1px solid #EDF1F7` bottom border, subtle `#F8FAFC` hover.
  - Inline **Actions** column right-aligned with compact icon+text buttons (`View`, `Edit`, `Delete` — `Delete` uses soft-red outline/hover `#EF4444` and opens a clean confirmation modal/view).
  - **Mobile (`< 768px`):** Wide tables either wrap cleanly in responsive horizontal scroll or switch to stacked white mobile cards (`12px` radius) preserving all key fields and action buttons.
- **Create / Edit Form Card:**
  - Centered or 2-column form card (`max-width: 860px` or `100%` for bulk sheets), clear section dividers, `10px` input radius (`border: 1px solid #CBD5E1`, height `40px`), inline validation errors in `#EF4444` (`12px`), and sticky/bottom action bar (`Cancel` secondary bordered button on left/right + `Save` solid `#1D63ED` button).
- **Feedback Banners:**
  - `TempData["Success"]` -> `#ECFDF5` bg, `1px solid #A7F3D0`, `#065F46` text.
  - `TempData["Error"]` / `ValidationSummary` -> `#FEF2F2` bg, `1px solid #FECACA`, `#991B1B` text.
