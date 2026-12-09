# DESIGN.md: Next Level

The visual system for Next Level. AI agents and contributors read this before changing the UI. Tokens live in `frontend/next-level/src/styles/tokens.css`; never hard-code a colour or font outside that file.

## Mood

Neon noir: a rain-soaked Japanese night city behind the UI. Deep indigo night, one hot-magenta accent, cyan for focus and signage, neon-bright hues per stat. The city is lively at the edges and calm behind the content.

## Colour

| Token | Value | Use |
|---|---|---|
| `--color-paper` / `-2` / `-3` | `oklch(17% / 21.5% / 27% 0.04 285)` | Surfaces, from base to raised |
| `--color-ink` / `-2` / `--color-muted` | `oklch(96% / 86% / 74%)` | Text, secondary text, labels |
| `--color-accent` | `oklch(70% 0.24 350)` hot magenta | Primary buttons, done checks, Daily Clear |
| `--color-focus` | `oklch(84% 0.14 200)` cyan | Focus rings |
| `--heat-1` to `--heat-6` | violet to magenta to white-hot | Streak, XP bar, rank emblems, Ember |
| `--stat-body` / `-mind` / `-career` / `-discipline` | red / cyan / gold / green | Stat icons and bars |
| `--neon-*`, `--sky-*`, `--skyline-*` | | Backdrop only |
| `--glass`, `--glass-strong`, `--glass-blur` | | Frosted panels; solid under `prefers-reduced-transparency` |

Rules: one accent; stats keep their hue everywhere; body text keeps at least 4.5:1 contrast over glass.

## Backdrop

If `frontend/next-level/public/backgrounds/wallpaper.webp` exists (git-ignored: a personal, third-party image), it is the backdrop: sharp, cover-fit, with a dark tint and vignette. Content sits on one frosted glass sheet (`.app-main`) with a visible 1px edge. Without the file, the generated city below is used.

`shared/backdrop.*`, fixed behind every page, all generated from fixed seeds (no images):
three skyline layers (blurred far towers with antenna beacons, mid towers, near towers with cyan rooflines and sparse lit windows),
vertical neon signs with original words (次 next, 成長 growth, 修行 training, 集中 focus, 道 path, 挑戦 challenge, 継続 keep going, 限界突破 break limits), one flickering,
magenta smog, a wet street with neon reflections, two sheets of rain, faint scanlines, and a calm column behind the content.
Decorative only (`aria-hidden`); rain and all motion stop under reduced motion.

## Type

- Display: Chakra Petch 600 (techy sans) for figures and headings.
- Body: Geist, 16px minimum. Labels sentence case, never tracked capitals.
- Signs: Noto Sans JP 700, loaded only for the sign glyphs (`&text=` subset).

## Characters and emblems

- **Ember**: the original flame companion (`shared/companion.*`). Grows with rank (side flames D/C, halo B, sparks A, white heat S). Moods: idle, cheer, proud, sleepy. Always says one concrete next step.
- **Rank emblems** (`shared/rank-badge.*`): E ring, D shield, C crest, B winged hexagon, A eight-point star, S sun crown.
- **Stat glyphs** (`shared/stat-glyph.ts`): heart, book, rising arrow, hourglass.

Original artwork only: no references to existing games, anime or apps.

## Motion

- Animate only `transform` and `opacity`; never `transition: all`.
- Feedback within 100ms of a tap (optimistic tick, spark burst, Ember cheer).
- Ambient motion stays slow and small (embers, bob, flicker).
- Everything turns off under `prefers-reduced-motion: reduce`.

## Layout

- App container 1120px, one column of sections, generous spacing.
- No card inside a card. Hairline rules (`--color-rule`) separate rows.
- Mobile first-class at 375px: HUD stacks, the companion centres.
