import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { ProblemDetails } from '@core/models/problem-details';
import { NotificationService } from '@core/services/notification.service';
import { FieldErrorsComponent } from '@shared/components/field-errors.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';

@Component({
  selector: 'fin-change-password',
  standalone: true,
  imports: [ReactiveFormsModule, PanelComponent, PageHeaderComponent, FieldErrorsComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header heading="Change password" [trail]="['Change password']" />

    <fin-panel title="Your password" description="Choose a password you do not use anywhere else.">
      <form class="fin-password-form" [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="fin-field">
          <label for="current">Current password</label>
          <input id="current" class="fin-input" type="password" formControlName="currentPassword" />
          <fin-field-errors [problem]="problem()" field="currentPassword" />
        </div>

        <div class="fin-field">
          <label for="next">New password</label>
          <input id="next" class="fin-input" type="password" formControlName="newPassword" />
          <p class="fin-field__hint">
            At least 8 characters, with an upper case letter, a lower case letter and a digit.
          </p>
          <fin-field-errors [problem]="problem()" field="newPassword" />
        </div>

        <div class="fin-form-actions">
          <button type="submit" class="fin-btn fin-btn--primary" [disabled]="busy()">
            Change password
          </button>
        </div>
      </form>
    </fin-panel>
  `,
  styles: [
    `
      .fin-password-form {
        display: flex;
        max-width: 24rem;
        flex-direction: column;
        gap: 1rem;
      }
    `,
  ],
})
export class ChangePasswordComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);

  protected readonly busy = signal(false);
  protected readonly problem = signal<ProblemDetails | null>(null);

  protected readonly form = this.formBuilder.nonNullable.group({
    currentPassword: ['', [Validators.required]],
    newPassword: ['', [Validators.required, Validators.minLength(8)]],
  });

  protected submit(): void {
    this.problem.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.busy.set(true);

    this.auth.changePassword(this.form.getRawValue()).subscribe({
      next: () => {
        this.busy.set(false);
        this.notifications.success('Your password has been changed.');
        void this.router.navigateByUrl(AppRoutes.dashboard);
      },
      error: (error: ProblemDetails) => {
        this.busy.set(false);
        this.problem.set(error);
      },
    });
  }
}
