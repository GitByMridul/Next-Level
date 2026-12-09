import { DecimalPipe } from '@angular/common';
import { Component, DestroyRef, effect, inject, input, signal, untracked } from '@angular/core';

const prefersReducedMotion = () =>
  typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches;

/** A number that counts from its previous value to the new one (about 600ms), so gains are felt, not just shown. */
@Component({
  selector: 'app-tick',
  imports: [DecimalPipe],
  template: '{{ shown() | number: "1.0-0" }}',
})
export class TickNumber {
  readonly value = input.required<number>();
  protected readonly shown = signal(0);
  private frame = 0;
  private first = true;

  constructor() {
    inject(DestroyRef).onDestroy(() => cancelAnimationFrame(this.frame));

    effect(() => {
      const target = this.value();
      untracked(() => this.animateTo(target));
    });
  }

  private animateTo(target: number): void {
    cancelAnimationFrame(this.frame);
    const from = this.shown();
    if (this.first || prefersReducedMotion() || typeof requestAnimationFrame !== 'function') {
      this.first = false;
      this.shown.set(target);
      return;
    }

    const start = performance.now();
    const duration = 600;
    const step = (now: number) => {
      const t = Math.min(1, (now - start) / duration);
      const eased = 1 - Math.pow(1 - t, 4); // ease-out
      this.shown.set(from + (target - from) * eased);
      if (t < 1) this.frame = requestAnimationFrame(step);
    };
    this.frame = requestAnimationFrame(step);
  }
}
