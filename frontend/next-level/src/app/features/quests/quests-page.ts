import { Component, DestroyRef, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';

import { ApiService } from '../../core/api.service';
import { errorMessage } from '../../core/errors';
import { CATEGORIES, FREQUENCIES, FREQUENCY_LABELS, Quest, QuestCategory, QuestFrequency, STAT_NAMES } from '../../core/models';

@Component({
  selector: 'app-quests-page',
  imports: [ReactiveFormsModule],
  templateUrl: './quests-page.html',
  styleUrl: './quests-page.css',
})
export class QuestsPage {
  private readonly api = inject(ApiService);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly categories = CATEGORIES;
  protected readonly frequencies = FREQUENCIES;
  protected readonly statNames = STAT_NAMES;
  protected readonly frequencyLabels = FREQUENCY_LABELS;

  protected readonly quests = signal<Quest[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly showInactive = signal(false);
  protected readonly editing = signal<Quest | null>(null);
  protected readonly saving = signal(false);
  protected readonly saveError = signal<string | null>(null);
  protected readonly notice = signal<{ text: string; undoId?: number } | null>(null);

  protected readonly form = this.fb.group({
    title: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(100)]],
    category: ['Body' as QuestCategory, Validators.required],
    frequency: ['Daily' as QuestFrequency, Validators.required],
    xpReward: [30, [Validators.required, Validators.min(1), Validators.max(1000)]],
    dailyTarget: [null as number | null, [Validators.min(0.01), Validators.max(100000)]],
  });

  private noticeTimer: ReturnType<typeof setTimeout> | undefined;

  constructor() {
    this.load();
    this.destroyRef.onDestroy(() => clearTimeout(this.noticeTimer));
  }

  load(): void {
    this.loadError.set(null);
    this.api.quests(this.showInactive()).subscribe({
      next: (quests) => this.quests.set(quests),
      error: (err: unknown) => this.loadError.set(errorMessage(err, 'Could not load your quests.')),
    });
  }

  toggleInactive(event: Event): void {
    this.showInactive.set((event.target as HTMLInputElement).checked);
    this.load();
  }

  invalid(name: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[name];
    return control.invalid && (control.touched || control.dirty);
  }

  edit(quest: Quest): void {
    this.editing.set(quest);
    this.saveError.set(null);
    this.form.setValue({
      title: quest.title,
      category: quest.category,
      frequency: quest.frequency,
      xpReward: quest.xpReward,
      dailyTarget: quest.dailyTarget,
    });
    queueMicrotask(() => document.getElementById('quest-title')?.focus());
  }

  cancelEdit(): void {
    this.editing.set(null);
    this.saveError.set(null);
    this.form.reset();
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      queueMicrotask(() => document.querySelector<HTMLElement>('.quest-form .ng-invalid:not(form)')?.focus());
      return;
    }

    const value = this.form.getRawValue();
    const input = { ...value, title: value.title.trim(), dailyTarget: value.dailyTarget || null };
    const editing = this.editing();
    const request = editing ? this.api.updateQuest(editing.id, input) : this.api.createQuest(input);

    this.saving.set(true);
    this.saveError.set(null);
    request.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: (quest) => {
        this.showNotice({ text: editing ? `Saved ${quest.title}.` : `Added ${quest.title}.` });
        this.cancelEdit();
        this.load();
      },
      error: (err: unknown) => this.saveError.set(errorMessage(err, 'Could not save the quest.')),
    });
  }

  deactivate(quest: Quest): void {
    this.api.deactivateQuest(quest.id).subscribe({
      next: () => {
        if (this.editing()?.id === quest.id) this.cancelEdit();
        this.showNotice({ text: `Deactivated ${quest.title}. Its history and XP are kept.`, undoId: quest.id });
        this.load();
      },
      error: (err: unknown) => this.showNotice({ text: errorMessage(err) }),
    });
  }

  reactivate(id: number): void {
    this.api.reactivateQuest(id).subscribe({
      next: (quest) => {
        this.showNotice({ text: `${quest.title} is active again.` });
        this.load();
      },
      error: (err: unknown) => this.showNotice({ text: errorMessage(err) }),
    });
  }

  private showNotice(notice: { text: string; undoId?: number }): void {
    this.notice.set(notice);
    clearTimeout(this.noticeTimer);
    this.noticeTimer = setTimeout(() => this.notice.set(null), 6000);
  }
}
