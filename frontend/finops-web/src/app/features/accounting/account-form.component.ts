import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

import { AppRoutes } from '@core/constants/app-routes';
import { AccountType, accountTypeOptions } from '@core/models/enums';
import { ProblemDetails } from '@core/models/problem-details';
import { NotificationService } from '@core/services/notification.service';
import { FieldErrorsComponent } from '@shared/components/field-errors.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';
import { LoadingStateComponent } from '@shared/components/state-views.component';

import { SaveAccountRequest } from './account.models';
import { AccountService } from './account.service';

@Component({
  selector: 'fin-account-form',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    PanelComponent,
    PageHeaderComponent,
    FieldErrorsComponent,
    LoadingStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header
      [heading]="isEdit() ? 'Edit account' : 'New account'"
      [trail]="['Chart of Accounts', isEdit() ? 'Edit' : 'New']"
    />

    @if (loading()) {
      <fin-loading-state />
    } @else {
      <fin-panel
        title="Account details"
        [description]="'Codes must fall inside the range for the selected type: ' + selectedRange()"
      >
        <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
          <div class="fin-form-grid">
            <div class="fin-field">
              <label for="accountType">Account type</label>
              <select id="accountType" class="fin-select" formControlName="accountType">
                @for (option of typeOptions; track option.value) {
                  <option [ngValue]="option.value">{{ option.label }} ({{ option.range }})</option>
                }
              </select>
              <fin-field-errors [problem]="problem()" field="accountType" />
            </div>

            <div class="fin-field">
              <label for="accountCode">Account code</label>
              <input
                id="accountCode"
                class="fin-input"
                inputmode="numeric"
                maxlength="4"
                formControlName="accountCode"
                [class.fin-input--invalid]="isInvalid('accountCode')"
              />
              @if (isInvalid('accountCode')) {
                <p class="fin-error">A four digit account code is required.</p>
              }
              <fin-field-errors [problem]="problem()" field="accountCode" />
            </div>

            <div class="fin-field">
              <label for="name">Account name</label>
              <input
                id="name"
                class="fin-input"
                formControlName="name"
                [class.fin-input--invalid]="isInvalid('name')"
              />
              @if (isInvalid('name')) {
                <p class="fin-error">An account name is required.</p>
              }
              <fin-field-errors [problem]="problem()" field="name" />
            </div>
          </div>

          <div class="fin-field fin-field--wide">
            <label for="description">Description</label>
            <textarea id="description" class="fin-textarea" formControlName="description"></textarea>
            <fin-field-errors [problem]="problem()" field="description" />
          </div>

          <div class="fin-form-actions">
            <button type="button" class="fin-btn" (click)="cancel()">Cancel</button>
            <button type="submit" class="fin-btn fin-btn--primary" [disabled]="busy()">
              {{ isEdit() ? 'Save changes' : 'Create account' }}
            </button>
          </div>
        </form>
      </fin-panel>
    }
  `,
  styles: [
    `
      .fin-field--wide {
        margin-top: 1rem;
      }
    `,
  ],
})
export class AccountFormComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly accountService = inject(AccountService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);

  /** Bound from the route by withComponentInputBinding(). */
  readonly id = input<string>();

  protected readonly busy = signal(false);
  protected readonly loading = signal(false);
  protected readonly problem = signal<ProblemDetails | null>(null);
  protected readonly typeOptions = accountTypeOptions;

  protected readonly form = this.formBuilder.nonNullable.group({
    accountCode: ['', [Validators.required, Validators.pattern(/^[0-9]{4}$/)]],
    name: ['', [Validators.required, Validators.maxLength(200)]],
    accountType: [AccountType.Asset, [Validators.required]],
    description: [''],
  });

  protected readonly isEdit = computed(() => Boolean(this.id()));

  protected readonly selectedRange = computed(() => {
    const type = this.form.controls.accountType.value;

    return accountTypeOptions.find((option) => option.value === type)?.range ?? '';
  });

  /** Route inputs are bound after construction, so the lookup happens here. */
  ngOnInit(): void {
    const accountId = Number(this.id());
    if (!Number.isNaN(accountId) && accountId > 0) {
      this.loadExisting(accountId);
    }
  }

  protected isInvalid(control: 'accountCode' | 'name'): boolean {
    const field = this.form.controls[control];

    return field.invalid && (field.dirty || field.touched);
  }

  protected submit(): void {
    this.problem.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const request: SaveAccountRequest = {
      accountCode: raw.accountCode.trim(),
      name: raw.name.trim(),
      accountType: raw.accountType,
      description: raw.description.trim() || null,
    };

    this.busy.set(true);
    const accountId = Number(this.id());
    const save$ =
      this.isEdit() && accountId > 0
        ? this.accountService.update(accountId, request)
        : this.accountService.create(request);

    save$.subscribe({
      next: (account) => {
        this.busy.set(false);
        this.notifications.success(`Account ${account.accountCode} saved.`);
        void this.router.navigateByUrl(AppRoutes.accounts);
      },
      error: (error: ProblemDetails) => {
        this.busy.set(false);
        this.problem.set(error);
      },
    });
  }

  protected cancel(): void {
    void this.router.navigateByUrl(AppRoutes.accounts);
  }

  private loadExisting(accountId: number): void {
    this.loading.set(true);

    this.accountService.get(accountId).subscribe({
      next: (account) => {
        this.form.patchValue({
          accountCode: account.accountCode,
          name: account.name,
          accountType: account.accountType,
          description: account.description ?? '',
        });
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        void this.router.navigateByUrl(AppRoutes.accounts);
      },
    });
  }
}
