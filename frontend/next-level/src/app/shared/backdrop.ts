import { Component, signal } from '@angular/core';

type Neon = 'magenta' | 'cyan' | 'amber' | 'violet';

interface Building {
  x: number;
  w: number;
  h: number;
  windows: { x: number; y: number; lit: boolean }[];
  antenna: boolean;
}

interface Sign {
  x: number;
  y: number;
  chars: string[];
  tone: Neon;
  flicker: boolean;
}

const WIDTH = 1600;
const HEIGHT = 560;
const SIGN_CHAR = 38;

/** Words for the vertical signs: next, growth, training, focus, path, challenge, keep going, break limits. */
const WORDS = ['次', '成長', '修行', '集中', '道', '挑戦', '継続', '限界突破'];
const TONES: Neon[] = ['magenta', 'cyan', 'amber', 'violet'];

/** Small seeded PRNG (mulberry32): the same city on every load, no assets to download. */
function random(seed: number): () => number {
  return () => {
    seed = (seed + 0x6d2b79f5) | 0;
    let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

/** Lays buildings left to right across the strip. Windows are a sparse grid, most of them dark. */
export function skyline(seed: number, minW: number, maxW: number, minH: number, maxH: number, withWindows: boolean): Building[] {
  const rnd = random(seed);
  const buildings: Building[] = [];
  for (let x = -20; x < WIDTH; ) {
    const w = minW + Math.floor(rnd() * (maxW - minW));
    const h = minH + Math.floor(rnd() * (maxH - minH));
    const windows: Building['windows'] = [];
    if (withWindows) {
      for (let wy = HEIGHT - h + 12; wy < HEIGHT - 8; wy += 10) {
        for (let wx = x + 5; wx < x + w - 6; wx += 8) {
          if (rnd() < 0.22) windows.push({ x: wx, y: wy, lit: rnd() < 0.5 });
        }
      }
    }
    buildings.push({ x, w, h, windows, antenna: h > maxH * 0.8 && rnd() < 0.7 });
    x += w + Math.floor(rnd() * 4);
  }
  return buildings;
}

/** Hangs a vertical neon sign on the side of every tall-enough building, cycling words and colours. */
export function signs(buildings: Building[], seed: number): Sign[] {
  const rnd = random(seed);
  const result: Sign[] = [];
  let i = 0;
  for (const b of buildings) {
    if (b.h < 220 || b.w < 60 || rnd() < 0.25) continue;
    const word = WORDS[i % WORDS.length];
    const room = Math.floor((b.h - 60) / SIGN_CHAR);
    if (room < word.length) continue;
    result.push({
      x: rnd() < 0.5 ? b.x + 6 : b.x + b.w - 6 - SIGN_CHAR,
      y: HEIGHT - b.h + 24 + Math.floor(rnd() * 20),
      chars: [...word],
      tone: TONES[i % TONES.length],
      flicker: i % 5 === 2,
    });
    i++;
  }
  return result;
}

/**
 * The app's backdrop, behind every page: the player's wallpaper if present, otherwise a rain-soaked neon city.
 * Fixed and decorative (aria-hidden); all motion stops under prefers-reduced-motion.
 */
@Component({
  selector: 'app-backdrop',
  templateUrl: './backdrop.html',
  styleUrl: './backdrop.css',
  host: { 'aria-hidden': 'true' },
})
export class Backdrop {
  /** The player's own wallpaper (public/backgrounds/wallpaper.webp, git-ignored); the generated city is the fallback. */
  protected readonly wallpaper = signal(true);
  /** Petals drifting over the wallpaper: start column (%), size (px), fall time and offset (s). */
  protected readonly petals = (() => {
    const rnd = random(11);
    return Array.from({ length: 16 }, () => ({
      left: Math.round(rnd() * 100),
      size: 8 + Math.round(rnd() * 10),
      duration: 14 + Math.round(rnd() * 12),
      delay: -Math.round(rnd() * 26),
    }));
  })();
  protected readonly width = WIDTH;
  protected readonly height = HEIGHT;
  protected readonly charSize = SIGN_CHAR;
  protected readonly far = skyline(7, 24, 70, 300, 540, false);
  protected readonly mid = skyline(19, 40, 90, 200, 460, true);
  protected readonly near = skyline(42, 70, 150, 140, 470, true);
  protected readonly signs = signs(this.near, 5);
  /** Short lines floating in the background, fading in one after another. */
  protected readonly whispers = [
    { text: 'Show up first. Get good later.', top: '16%', left: '5%', delay: 0 },
    { text: 'Your streak is a promise you keep.', top: '9%', right: '24%', delay: 4 },
    { text: 'One quest at a time.', bottom: '9%', left: '36%', delay: 8 },
  ] as { text: string; top?: string; bottom?: string; left?: string; right?: string; delay: number }[];

  /** Neon reflections on the wet street: [left %, width %, tone]. */
  protected readonly reflections: { left: number; width: number; tone: Neon }[] = [
    { left: 6, width: 4, tone: 'magenta' },
    { left: 19, width: 3, tone: 'cyan' },
    { left: 33, width: 5, tone: 'violet' },
    { left: 52, width: 3, tone: 'amber' },
    { left: 64, width: 4, tone: 'magenta' },
    { left: 79, width: 3, tone: 'cyan' },
    { left: 90, width: 5, tone: 'magenta' },
  ];
}
