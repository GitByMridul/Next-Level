# DESIGN.md: Next Level

The visual system for Next Level. AI agents and contributors read this before changing the UI. Tokens live in `frontend/next-level/src/styles/tokens.css`; never hard-code a colour or font outside that file.

## Mood

iOS, dark mode: calm, minimal, native-feeling. Large bold titles, translucent blurred materials over a dimmed wallpaper, inset-grouped cards, one violet accent. The game (levels, ranks, Ember, stat colours) lives inside that calm frame.

## Colour

| Token | Value | Use |
|---|---|---|
| `--color-bg`, `--color-paper` / `-2` / `-3` | `oklch(13% / 16% / 21% / 27%, violet tint)` | iOS system backgrounds, base to raised |
| `--color-fill` / `-strong` | white at 7% / 12% | Inputs, gray buttons, segmented control, hover |
| `--color-ink` / `-2` / `--color-muted` | `oklch(98% / 88% / 72%)` | Label, secondary label, tertiary |
| `--color-accent` | `oklch(55% 0.22 290)` violet (white text passes 4.5:1) | Primary buttons, done checks; `--color-link` is its lighter tint for text buttons |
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

- One family: SF Pro on Apple devices (`-apple-system`), Inter everywhere else. Titles 700 with tight tracking (-0.022em); body 400/500, 16px minimum.
- Large titles (`--text-large-title`) open each page. Labels sentence case, never tracked capitals.
- Signs (generated city only): Noto Sans JP 700, `&text=` subset.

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

- App container 1120px. No big sheet: every block is its own material card (`.card` / `.well`, `--radius-card` 22px) on the dimmed wallpaper, like an iOS grouped list.
- Lists and tables are inset-grouped: one card, hairlines between rows, none after the last.
- Controls: pill buttons (filled accent or tinted gray `btn--ghost`), filled borderless inputs, iOS segmented control (`.tabs` / `.tab`), round checkmarks.
- Navigation: a segmented control in the translucent top bar; on phones (< 40rem) a bottom tab bar with icons.
- Mobile first-class at 375px.
