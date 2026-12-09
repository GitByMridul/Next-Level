import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';

import { AuthService } from '../../core/auth.service';
import { errorMessage } from '../../core/errors';
import { Companion } from '../../shared/companion';

type Mode = 'login' | 'register';

@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule, Companion],
  templateUrl: './login-page.html',
  styleUrl: './login-page.css',
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly mode = signal<Mode>('login');
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly timeZones = supportedTimeZones();

  protected readonly form = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    displayName: ['', [Validators.minLength(2), Validators.maxLength(40)]],
    timeZoneId: [Intl.DateTimeFormat().resolvedOptions().timeZone || 'Asia/Kolkata'],
  });

  setMode(mode: Mode): void {
    this.mode.set(mode);
    this.error.set(null);
    const displayName = this.form.controls.displayName;
    displayName.setValidators(mode === 'register'
      ? [Validators.required, Validators.minLength(2), Validators.maxLength(40)]
      : []);
    displayName.updateValueAndValidity();
  }

  invalid(name: 'email' | 'password' | 'displayName'): boolean {
    const control = this.form.controls[name];
    return control.invalid && (control.touched || control.dirty);
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      focusFirstInvalid();
      return;
    }

    const { email, password, displayName, timeZoneId } = this.form.getRawValue();
    const request: Observable<boolean> = this.mode() === 'login'
      ? this.auth.login(email, password)
      : this.auth.register({ email, password, displayName, timeZoneId });

    this.submitting.set(true);
    this.error.set(null);
    request.subscribe({
      next: (onboarded) => void this.router.navigate([onboarded ? '/' : '/welcome']),
      error: (err: unknown) => {
        this.error.set(errorMessage(err, 'Could not sign you in. Try again.'));
        this.submitting.set(false);
      },
    });
  }
}

function supportedTimeZones(): string[] {
  try {
    return Intl.supportedValuesOf('timeZone');
  } catch {
    return ['Asia/Kolkata', 'Europe/London', 'America/New_York', 'UTC'];
  }
}

function focusFirstInvalid(): void {
  queueMicrotask(() => document.querySelector<HTMLElement>('form .ng-invalid:not(form)')?.focus());
}
