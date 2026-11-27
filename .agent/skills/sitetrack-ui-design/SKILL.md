---
name: sitetrack-ui-design
description: >-
  Enforces the SiteTrack Construction Manager industrial UI design system (slate-charcoal &
  construction-amber palette, flat crisp surfaces with zero gradients, borders, radii, alignments,
  layout shells, and responsive patterns) documented in docs/design-patterns.md.
---

# SiteTrack UI Design System

## Purpose
Prevent visual drift or generic AI-template styling when creating or editing Razor views, partials, CSS, or JavaScript in `SiteTrack`. Every UI component must adhere strictly to [docs/design-patterns.md](../../docs/design-patterns.md).

## Mandatory Rules Before Writing Any View or CSS
1. **Read the Design Pattern Spec First:** Always consult [docs/design-patterns.md](../../docs/design-patterns.md) before authoring views or styles.
2. **Use the Construction Color Palette (CSS Variables, Zero Gradients):**
   - Page canvas: `#F6F5F2` (`--st-bg-canvas` warm concrete stone)
   - Cards / Sidebar / Topbar: `#FFFFFF` (`--st-bg-surface`)
   - Subtle fills / Table headers / Inputs: `#FAF9F6` (`--st-bg-subtle`)
   - Borders: `1px solid #E2E0D8` (`--st-border`)
   - Structural Ink: `#1C2430` (`--st-ink-brand` for active nav pills, dark secondary/structural actions, headings)
   - Primary Construction Accent: `#D97706` (`--st-primary`, hover `#B45309`, soft tint `#FEF3C7`)
   - Semantic Accents: Forest Emerald `#15803D` (`#ECFDF3`), Industrial Amber `#B45309` (`#FEF3C7`), Brick Crimson `#B91C1C` (`#FEF2F2`), Steel Blue `#0369A1` (`#F0F9FF`).
   - **Never** use `linear-gradient` / `radial-gradient` backgrounds, neon colors, or unstyled default Bootstrap blue (`#0d6efd`).
3. **Borders, Radii & Shadows:**
   - Hero/featured cards: `12px` radius. Standard cards/tables/modals: `10px` radius. Inputs/buttons/active nav pills/nested tiles: `8px` radius. Status badges: `6px` tag or `9999px` pill.
   - Always pair cards with `1px solid #E2E0D8` and minimal shadow (`0 1px 2px rgba(24, 32, 44, 0.04)`).
4. **Strict Alignment & Typography:**
   - Use `font-variant-numeric: tabular-nums` on all KPI numbers, currency amounts, quantities, percentages, and dates.
   - Table alignment: text columns **left-aligned**, numeric/currency/quantity/action columns **right-aligned**, row cells vertically **centered**.
5. **Shell & Responsive Rules:**
   - Use `_PublicLayout.cshtml` (clean top navbar, no sidebar) on unauthenticated website and auth pages (`Home/Index`, `Home/Privacy`, `Account/*`).
   - Use `_Layout.cshtml` (`240px` white left sidebar with `#1C2430` active pill + `#D97706` accent bar, `60px` sticky top bar, mobile `< 992px` off-canvas drawer) on authenticated workspace pages.
   - Every table, form, and dashboard grid must work cleanly at desktop (`1440px`), tablet (`768px`), and mobile (`390px`) widths without horizontal overflow.
6. **Consistent Validation & Delete Feedback:**
   - Display `TempData` success/error alerts in flat bordered semantic banners.
   - Hide soft-deleted records completely in the UI; confirm deletions via clean modal or confirmation view consistent with the card style.
