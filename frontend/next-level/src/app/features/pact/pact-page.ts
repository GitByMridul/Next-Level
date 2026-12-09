import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';

import { ApiService } from '../../core/api.service';
import { errorMessage } from '../../core/errors';
import { PlayerSummary } from '../../core/models';
import { LocalDatePipe } from '../../shared/local-date.pipe';

/** The numbers in the rule book come from the server's PowerCalculator; keep them in step. */
export const RULES = {
  start: 100,
  clearedDay: 3,
  activeDay: 1,
  missStep: 4,
  maxMiss: 20,
  week: 5,
} as const;

/**
 * The rule book, then the contract. Shown once after sign-up and again whenever a contract ends.
 * Signing starts the power count: from then on, every missed day costs.
 */
@Component({
  selector: 'app-pact-page',
  imports: [RouterLink, LocalDatePipe],
  templateUrl: './pact-page.html',
  styleUrls: ['../welcome/welcome-page.css', './pact-page.css'],
})
export class PactPage {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  protected readonly rules = RULES;
  protected readonly lengths = [30, 60, 90] as const;

  protected readonly me = signal<PlayerSummary | null>(null);
  protected readonly days = signal<number>(30);
  protected readonly understood = signal(false);
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);

  constructor() {
    this.api.me().subscribe({
      next: (me) => this.me.set(me),
      error: (err: unknown) => this.error.set(errorMessage(err, 'Could not load your profile.')),
    });
  }

  accept(): void {
    if (!this.understood() || this.submitting()) return;
    this.submitting.set(true);
    this.error.set(null);
    this.api.acceptContract(this.days()).subscribe({
      next: () => void this.router.navigate(['/']),
      error: (err: unknown) => {
        this.error.set(errorMessage(err, 'Could not sign the contract. Try again.'));
        this.submitting.set(false);
      },
    });
  }
}
