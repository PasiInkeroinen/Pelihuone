---
name: "Pelihuone (Xamk) — Design System"
description: "Calm, accessible, student-friendly design system for Xamk's campus game room reservation web app."
---

## Overview

Pelihuone is the campus game room reservation and status web app for Xamk (Kaakkois-Suomen ammattikorkeakoulu / South-Eastern Finland University of Applied Sciences). The interface is designed to feel calm, trustworthy, and effortless to scan—closer to a modern university campus service than a dark "gamer neon" portal.

The aesthetic blends **Corporate / Modern** clarity with **Minimalism**: generous breathing room, crisp typographic hierarchy, and unmistakable status indicators that pair color with both text labels and icons ("Vapaa", "Varattu", "Huollossa") so availability is clear at a glance for every student and staff member.

## Colors

The palette uses Xamk's exact official **musta–keltainen** brand colors from *Xamkin värikartta* (`#000000` Musta and `#FDB92A` Keltainen), paired with clean neutral surfaces in light mode and deep charcoal surfaces in dark mode (to prevent text halation). Xamk's official additional colors (`#1DBED0` Turkoosi, `#595CA9` Violetti, `#F16280` Pinkki, `#A6CE39` Vihreä) are preserved as reference tokens.

- **Primary:** Xamk Musta (`#000000`) in light mode and Xamk Keltainen (`#FDB92A`) in dark mode for primary actions and key brand moments.
- **Accent & Containers:** Xamk Keltainen (`#FDB92A` and soft tint `#FFE8B3`) for active navigation states, tournament highlights, and brand punctuation.
- **Status Tokens:** Dedicated semantic tokens (`free`, `busy`, `maintenance`, `danger`) with paired `on-*` and `*-container` roles so station availability and alerts meet WCAG 2.1 AA contrast in both light and dark themes.

```yaml
colors:
  accent: "#FDB92A"
  xamk-keltainen: "#FDB92A"
  xamk-musta: "#000000"
  xamk-turkoosi: "#1DBED0"
  xamk-violetti: "#595CA9"
  xamk-pinkki: "#F16280"
  xamk-vihrea: "#A6CE39"
  light:
    primary: "#000000"
    on-primary: "#FFFFFF"
    primary-container: "#1F1F23"
    on-primary-container: "#FDB92A"
    secondary: "#5C4100"
    on-secondary: "#FFFFFF"
    secondary-container: "#FFE8B3"
    on-secondary-container: "#1A1200"
    tertiary: "#7A5500"
    on-tertiary: "#FFFFFF"
    tertiary-container: "#FDB92A"
    on-tertiary-container: "#000000"
    surface: "#FAFAFA"
    surface-muted: "#F0F0F2"
    surface-container-lowest: "#FFFFFF"
    surface-container-low: "#F5F5F7"
    surface-container: "#EEEEF0"
    surface-container-high: "#E5E5E8"
    on-surface: "#000000"
    on-surface-muted: "#4A4A52"
    outline: "#6E6E77"
    outline-variant: "#D0D0D6"
    free: "#146C2E"
    on-free: "#FFFFFF"
    free-container: "#D8F5E0"
    on-free-container: "#0A3D19"
    busy: "#93000A"
    on-busy: "#FFFFFF"
    busy-container: "#FFDAD6"
    on-busy-container: "#410002"
    maintenance: "#7A4F00"
    on-maintenance: "#FFFFFF"
    maintenance-container: "#FFE8C2"
    on-maintenance-container: "#3B2400"
    danger: "#BA1A1A"
    on-danger: "#FFFFFF"
    danger-container: "#FFDAD6"
    on-danger-container: "#410002"
  dark:
    primary: "#FDB92A"
    on-primary: "#000000"
    primary-container: "#E0A01B"
    on-primary-container: "#000000"
    secondary: "#FFE8B3"
    on-secondary: "#1A1200"
    secondary-container: "#3D2B00"
    on-secondary-container: "#FFE8B3"
    tertiary: "#FDB92A"
    on-tertiary: "#000000"
    tertiary-container: "#4D3600"
    on-tertiary-container: "#FFE8B3"
    surface: "#121214"
    surface-muted: "#1C1C1F"
    surface-container-lowest: "#0D0D0F"
    surface-container-low: "#18181B"
    surface-container: "#1E1E22"
    surface-container-high: "#27272C"
    on-surface: "#F2F2F5"
    on-surface-muted: "#C4C4CC"
    outline: "#8E8E98"
    outline-variant: "#383840"
    free: "#7BDA94"
    on-free: "#003914"
    free-container: "#0F5223"
    on-free-container: "#D8F5E0"
    busy: "#FFB4AB"
    on-busy: "#690005"
    busy-container: "#7A1116"
    on-busy-container: "#FFDAD6"
    maintenance: "#F5C065"
    on-maintenance: "#452B00"
    maintenance-container: "#5E3C00"
    on-maintenance-container: "#FFE8C2"
    danger: "#FFB4AB"
    on-danger: "#690005"
    danger-container: "#93000A"
    on-danger-container: "#FFDAD6"
```

## Typography

**Montserrat** (Xamk's web brand typeface) anchors all headings and station codes with geometric clarity. **Commissioner** handles body copy, status descriptions, and form labels for high legibility on mobile screens. **Source Code Pro** is reserved for station identifiers, time ranges, and 6-digit verification codes with `tabular-nums`.

```yaml
typography:
  display-lg:
    fontFamily: "Montserrat"
    fontSize: 36px
    fontWeight: 700
    lineHeight: 44px
    letterSpacing: -0.5px
  display-lg-mobile:
    fontFamily: "Montserrat"
    fontSize: 28px
    fontWeight: 700
    lineHeight: 34px
    letterSpacing: -0.25px
  headline-lg:
    fontFamily: "Montserrat"
    fontSize: 24px
    fontWeight: 700
    lineHeight: 30px
    letterSpacing: -0.2px
  headline-md:
    fontFamily: "Montserrat"
    fontSize: 18px
    fontWeight: 600
    lineHeight: 24px
    letterSpacing: -0.1px
  title-md:
    fontFamily: "Montserrat"
    fontSize: 16px
    fontWeight: 600
    lineHeight: 22px
    letterSpacing: 0px
  body-lg:
    fontFamily: "Commissioner"
    fontSize: 16px
    fontWeight: 400
    lineHeight: 24px
    letterSpacing: 0px
  body-md:
    fontFamily: "Commissioner"
    fontSize: 14px
    fontWeight: 400
    lineHeight: 21px
    letterSpacing: 0px
  label-lg:
    fontFamily: "Commissioner"
    fontSize: 14px
    fontWeight: 600
    lineHeight: 20px
    letterSpacing: 0.1px
  label-sm:
    fontFamily: "Commissioner"
    fontSize: 12px
    fontWeight: 600
    lineHeight: 16px
    letterSpacing: 0.2px
  mono-md:
    fontFamily: "Source Code Pro"
    fontSize: 14px
    fontWeight: 600
    lineHeight: 20px
    letterSpacing: 0px
```

## Layout & Spacing

The layout uses a **Mobile-First Fluid Grid** that expands into a **Left-Sidebar + Fixed-Max-Width Content Grid** (`max-w-6xl`) on desktop (`lg:`). A strict `4px` / `8px` spacing scale keeps cards, timelines, and navigation rails aligned.

- **Mobile (`390px`):** Single-column flow with a sticky top bar (`Pelihuone`, `FI | EN`, theme toggle) and a fixed bottom navigation bar (`Nyt`, `Päivä`, `Kartta`, `Omat`, `Lisää`). Touch targets are at least `44px` tall.
- **Desktop (`1280px+`):** Persistent left navigation sidebar (`240px`) with the same 5 items (plus Admin section when applicable) and a multi-column station grid (`grid-cols-2` / `grid-cols-4`).

```yaml
spacing:
  gutter-xs: 4px
  gutter-sm: 8px
  gutter-md: 16px
  gutter-lg: 24px
  gutter-xl: 32px
  section: 40px
  page-margin: 16px
```

## Elevation & Depth

Hierarchy relies on **tonal layering** and **low-contrast hairline outlines** (`outline-variant`) rather than heavy drop shadows. Cards sit on `surface-container-lowest` (`#FFFFFF` in light mode, `#0C0E12` in dark mode) over `surface` (`#F9F9FF` / `#111317`), with subtle `1px` borders for crisp definition. Interactive hover states step up one tonal tier (`surface-container-low`) and tighten border contrast.

## Shapes

Corners are friendly and structured: `8px` (`DEFAULT`) for buttons and inputs, `12px` (`md`) for station cards and banners, `16px` (`lg`) for dialogs and bottom sheets, and `9999px` (`full`) for status chips.

```yaml
rounded:
  sm: 4px
  DEFAULT: 8px
  md: 12px
  lg: 16px
  xl: 24px
  full: 9999px
```

## Motion & Micro-interaction

Motion is crisp and understated. Button presses, chip toggles, and card hovers respond within `120ms`. Drawers, bottom sheets, and dialogs enter smoothly over `220ms` with deceleration easing. Nothing loops or pulses decoratively.

```yaml
motion:
  state-change:
    duration: 120ms
    delay: 0ms
    timingFunction: ease-out
  surface-enter:
    duration: 220ms
    delay: 0ms
    timingFunction: cubic-bezier(0.2, 0, 0, 1)
  surface-exit:
    duration: 150ms
    delay: 0ms
    timingFunction: cubic-bezier(0.3, 0, 1, 1)
```

## Voice & Content Strategy

- **Language & Tone:** Default UI language is **Finnish**. Tone is friendly, direct, and student-oriented ("Vapaa klo 14.00 asti", "Kirjaudu varataksesi", "Yritä uudelleen"). Avoids bureaucratic jargon and gamer slang.
- **Capitalisation:** Sentence case across all headings, buttons, navigation items, and status chips.
- **Time & Number Formatting:** Finnish 24-hour dot notation (`7.00–16.00`, `10.00–11.00`, `klo 14.00 asti`). Durations in `h` and `min` (`1 h 30 min / 4 h`). All timestamps and station numbers use `tabular-nums`.
- **Accessibility:** Status is never communicated by color alone—every status chip pairs its semantic background with an icon and explicit label (`Vapaa`, `Varattu`, `Huollossa`).

## Components

Component implementations live as individual HTML sticker sheet files in
`components/`. Each file contains the canonical, styled HTML components with
`<!-- COMPONENT: name -->` comment markers. Read each file before use.

- **Banner** → `@components/banner.html` — `banner-info`, `banner-with-action`, `banner-dismissible`
- **Button** → `@components/button.html` — `button-primary`, `button-icon`, `button-with-icon`
- **Card** → `@components/card.html` — `card-elevated`, `card-action`, `card-interactive`, `card-interactive-2`
- **Chip** → `@components/chip.html` — `chip-action`, `chip-input`, `chip-with-icon`
