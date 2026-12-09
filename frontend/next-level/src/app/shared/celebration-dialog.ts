import { Component, ElementRef, effect, inject, viewChild } from '@angular/core';

import { CelebrationService } from '../core/celebration.service';
import { Companion } from './companion';
import { RankBadge } from './rank-badge';

/** One big moment at a time, in a real modal <dialog> (focus trapped, Escape closes). */
@Component({
  selector: 'app-celebration-dialog',
  imports: [RankBadge, Companion],
  templateUrl: './celebration-dialog.html',
  styleUrl: './celebration-dialog.css',
})
export class CelebrationDialog {
  protected readonly celebration = inject(CelebrationService);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    effect(() => {
      const dialog = this.dialog().nativeElement;
      const moment = this.celebration.current();
      if (moment && !dialog.open) dialog.showModal();
      if (!moment && dialog.open) dialog.close();
    });
  }

  /** Sparks rising behind the panel: [left %, delay ms]. */
  protected readonly sparks = [8, 18, 30, 42, 55, 66, 78, 90].map((left, i) => ({ left, delay: (i * 230) % 900 }));

  next(): void {
    this.celebration.dismiss();
  }
}
