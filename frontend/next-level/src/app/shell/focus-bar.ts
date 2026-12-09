import { Component, effect, inject, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { finalize } from 'rxjs';

import { ApiService } from '../core/api.service';
import { CelebrationService } from '../core/celebration.service';
import { errorMessage } from '../core/errors';
import { FOCUS_LENGTHS, FocusService } from '../core/focus.service';

/** The focus session, pinned under the top bar on every page, so it is never out of sight. */
@Component({
  selector: 'app-focus-bar',
  templateUrl: './focus-bar.html',
  styleUrl: './focus-bar.css',
})
export class FocusBar {
  protected readonly focus = inject(FocusService);
  private readonly api = inject(ApiService);
  private readonly celebration = inject(CelebrationService);
  private readonly title = inject(Title);

  protected readonly lengths = FOCUS_LENGTHS;
  protected readonly completing = signal(false);
  protected readonly error = signal<string | null>(null);
  private pageTitle = this.title.getTitle();

  constructor() {
    // The tab title shows the countdown, so the session is visible from any other tab.
    effect(() => {
      const s = this.focus.session();
      if (s?.phase === 'running') {
        this.title.setTitle(`${this.focus.clock()} focus | Next Level`);
      } else if (s?.phase === 'done') {
        this.title.setTitle('Focus done | Next Level');
      } else if (this.title.getTitle().includes('focus') || this.title.getTitle().includes('Focus')) {
        this.title.setTitle(this.pageTitle);
      } else {
        this.pageTitle = this.title.getTitle();
      }
    });
  }

  completeQuest(): void {
    const s = this.focus.session();
    if (!s) return;
    this.completing.set(true);
    this.error.set(null);
    this.api
      .complete(s.questId)
      .pipe(finalize(() => this.completing.set(false)))
      .subscribe({
        next: (result) => {
          this.focus.stop();
          this.celebration.celebrate(result);
        },
        error: (err: unknown) => this.error.set(errorMessage(err)),
      });
  }
}
