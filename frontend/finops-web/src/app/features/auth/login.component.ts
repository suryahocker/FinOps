import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { ProblemDetails } from '@core/models/problem-details';
import { FieldErrorsComponent } from '@shared/components/field-errors.component';
import { IconComponent } from '@shared/components/icon.component';

@Component({
  selector: 'fin-login',
  standalone: true,
  imports: [ReactiveFormsModule, FieldErrorsComponent, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="fin-login">
      <form class="fin-login__card" [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="fin-login__brand">
          <span class="fin-login__mark"><fin-icon name="brand" [size]="22" /></span>
          <div>
            <h1>FinOps</h1>
            <p>Cloud Finance Management</p>
          </div>
        </div>

        <div class="fin-field">
          <label for="email">Email address</label>
          <input
            id="email"
            class="fin-input"
            type="email"
            autocomplete="username"
            formControlName="email"
            [class.fin-input--invalid]="isInvalid('email')"
          />
          @if (isInvalid('email')) {
            <p class="fin-error">A valid email address is required.</p>
          }
          <fin-field-errors [problem]="problem()" field="email" />
        </div>

        <div class="fin-field">
          <label for="password">Password</label>
          <input
            id="password"
            class="fin-input"
            type="password"
            autocomplete="current-password"
            formControlName="password"
            [class.fin-input--invalid]="isInvalid('password')"
          />
          @if (isInvalid('password')) {
            <p class="fin-error">Your password is required.</p>
          }
          <fin-field-errors [problem]="problem()" field="password" />
        </div>

        @if (signInFailure()) {
          <p class="fin-login__failure" role="alert">{{ signInFailure() }}</p>
        }

        <button type="submit" class="fin-btn fin-btn--primary fin-login__submit" [disabled]="busy()">
          {{ busy() ? 'Signing in...' : 'Sign in' }}
        </button>

        <p class="fin-login__hint">
          Forgotten your password? An administrator can reset it from User Management.
        </p>
      </form>
    </div>
  `,
  styles: [
    `
      .fin-login {
        display: grid;
        min-height: 100dvh;
        padding: 1.5rem;
        background: linear-gradient(160deg, var(--navy) 0%, #0b1d35 100%);
        place-items: center;
      }

      .fin-login__card {
        display: flex;
        width: 100%;
        max-width: 24rem;
        flex-direction: column;
        gap: 1rem;
        padding: 1.75rem;
        border-radius: var(--radius-lg);
        background: var(--card);
        box-shadow: var(--shadow-lg);
      }

      .fin-login__brand {
        display: flex;
        gap: 0.75rem;
        align-items: center;
        margin-bottom: 0.25rem;
      }

      .fin-login__mark {
        display: grid;
        width: 2.5rem;
        height: 2.5rem;
        border-radius: var(--radius-sm);
        background: var(--teal);
        color: var(--teal-foreground);
        place-items: center;
      }

      .fin-login__brand h1 {
        font-size: 1.125rem;
      }

      .fin-login__brand p {
        margin: 0;
        color: var(--muted-foreground);
        font-size: 0.75rem;
      }

      .fin-login__failure {
        margin: 0;
        padding: 0.625rem 0.75rem;
        border: 1px solid rgb(220 38 38 / 25%);
        border-radius: var(--radius-sm);
        background: rgb(220 38 38 / 8%);
        color: var(--error);
        font-size: 0.8125rem;
      }

      .fin-login__submit {
        justify-content: center;
        padding: 0.625rem;
      }

      .fin-login__hint {
        margin: 0;
        color: var(--muted-foreground);
        font-size: 0.75rem;
        text-align: center;
      }
    `,
  ],
})
export class LoginComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly busy = signal(false);
  protected readonly problem = signal<ProblemDetails | null>(null);
  protected readonly signInFailure = signal('');

  protected readonly form = this.formBuilder.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
  });

  protected isInvalid(control: 'email' | 'password'): boolean {
    const field = this.form.controls[control];

    return field.invalid && (field.dirty || field.touched);
  }

  /**
   * Returns the user to the page the guard intercepted. Only same-origin relative paths are
   * accepted, so a crafted returnUrl cannot redirect anywhere else.
   */
  private resolveDestination(): string {
    const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
    const isSafeRelativePath = Boolean(returnUrl?.startsWith('/')) && !returnUrl?.startsWith('//');

    return isSafeRelativePath ? returnUrl! : AppRoutes.dashboard;
  }

  protected submit(): void {
    this.signInFailure.set('');
    this.problem.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.busy.set(true);

    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => {
        this.busy.set(false);
        void this.router.navigateByUrl(this.resolveDestination());
      },
      error: (error: ProblemDetails) => {
        this.busy.set(false);
        this.problem.set(error);
        this.signInFailure.set(error.title);
      },
    });
  }
}
