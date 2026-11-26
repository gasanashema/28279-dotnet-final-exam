---
name: sitetrack-ui-design
description: >-
  Enforces the exact SiteTrack Construction Manager UI design system (colors, borders, radii,
  typography, alignments, sidebar/topbar shell, bento dashboard, tables, forms, and mobile
  responsiveness) documented in docs/design-patterns.md so every Razor view stays 100% consistent.
---

# SiteTrack UI Design System

## Purpose
Prevent visual drift when creating or editing Razor views, partials, CSS, or JavaScript in `SiteTrack`. Every UI component must adhere strictly to [docs/design-patterns.md](../../docs/design-patterns.md) and the approved reference mockup.

## Mandatory Rules Before Writing Any View or CSS
1. **Read the Design Pattern Spec First:** Always consult [docs/design-patterns.md](../../docs/design-patterns.md) before authoring `_Layout.cshtml`, view styles, or new pages.
2. **Use Exact Color Tokens (CSS Variables):**
   - Page canvas: `#F4F6FA` (`--st-bg-canvas`)
   - Cards / Sidebar / Topbar: `#FFFFFF` (`--st-bg-surface`)
   - Subtle fills / Table headers / Inputs: `#F8FAFC` (`--st-bg-subtle`)
   - Borders: `1px solid #E5E9F2` (`--st-border`)
   - Primary Accent: `#1D63ED` (`--st-primary`, hover `#1552CC`, soft tint `#EEF4FF`)
   - Semantic Accents: Emerald `#10B981` (`#ECFDF5`), Amber `#F59E0B` (`#FFFBEB`), Red `#EF4444` (`#FEF2F2`), Text `#0F172A` / `#475569` / `#64748B`.
   - **Never** use dark sidebars, neon colors, or unstyled default Bootstrap blue (`#0d6efd`).
3. **Borders, Radii & Shadows:**
   - Hero/featured cards: `16px` radius. Standard cards/tables/modals: `12px` radius. Inputs/buttons/active nav pills/nested tiles: `10px` radius. Status badges: `9999px` pill.
   - Always pair cards with `1px solid #E5E9F2` and subtle shadow (`0 1px 2px rgba(15, 23, 42, 0.04)`).
4. **Strict Alignment & Typography:**
   - Use `font-variant-numeric: tabular-nums` on all KPI numbers, currency amounts, quantities, percentages, and dates.
   - Table alignment: text columns **left-aligned**, numeric/currency/quantity/action columns **right-aligned**, row cells vertically **centered**.
   - Keep `View All →` links right-aligned inside card headers.
5. **Shell & Responsive Rules:**
   - Preserve the fixed `240px` white left sidebar (active item = solid `#1D63ED` pill with white text), `60px` white sticky top bar (`Ctrl+K` search + `+ Quick Create` + notification bell), and mobile off-canvas drawer (`< 992px`).
   - Dashboard uses the center bento workspace + `310px` right context rail (`Calendar`, `My Tasks`, `Notifications`, `Smart Site Insights`), stacking cleanly on tablet/mobile.
   - Every table, form, and dashboard grid must work cleanly at desktop (`1440px`), tablet (`768px`), and mobile (`390px`) widths without horizontal page overflow.
6. **Consistent Validation & Delete Feedback:**
   - Display `TempData` success/error alerts in soft semantic banners (`#ECFDF5` / `#FEF2F2`).
   - Hide soft-deleted records completely in the UI; confirm deletions via clean modal or confirmation view consistent with the card style.
7. **Self-Check Before Finishing Any UI Task:**
   - Verify no raw unstyled Bootstrap tables/buttons slipped in.
   - Verify all colors reference `--st-*` variables from `wwwroot/css/site.css`.
   - Verify mobile viewport (`390px`) has no clipped text or broken alignment.
