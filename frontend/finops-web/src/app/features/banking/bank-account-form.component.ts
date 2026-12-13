import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

import { AppRoutes } from '@core/constants/app-routes';
import { AccountType } from '@core/models/enums';
import { LookupItem } from '@core/models/lookup-item';
import { ProblemDetails } from '@core/models/problem-details';
import { NotificationService } from '@core/services/notification.service';
import { FieldErrorsComponent } from '@shared/components/field-errors.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';
import { LoadingStateComponent } from '@shared/components/state-views.component';

import { AccountService } from '../accounting/account.service';
import { BankAccountService } from '../shared-finance/banking.service';

@Component({
  selector: 'fin-bank-account-form',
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
      [heading]="isEdit() ? 'Edit bank account' : 'New bank account'"
      [trail]="['Banking', isEdit() ? 'Edit account' : 'New account']"
    />

    @if (loading()) {
      <fin-loading-state />
    } @else {
      <fin-panel
        title="Bank account"
        description="Every receipt, payment and movement on this account posts through the ledger account you choose."
      >
        <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
          <div class="fin-form-grid">
            <div class="fin-field">
              <label for="accountName">Account name</label>
              <input id="accountName" class="fin-input" formControlName="accountName" maxlength="200" />
              <fin-field-errors [problem]="problem()" field="accountName" />
            </div>
            <div class="fin-field">
              <label for="bankName">Bank name</label>
              <input id="bankName" class="fin-input" formControlName="bankName" maxlength="200" />
              <fin-field-errors [problem]="problem()" field="bankName" />
            </div>
            <div class="fin-field">
              <label for="accountNumber">Account number</label>
              <input id="accountNumber" class="fin-input" formControlName="accountNumber" maxlength="50" />
              <fin-field-errors [problem]="problem()" field="accountNumber" />
            </div>
            <div class="fin-field">
              <label for="ledgerAccountId">Cash at bank ledger account</label>
              <select id="ledgerAccountId" class="fin-select" formControlName="ledgerAccountId">
                <option [ngValue]="0" disabled>Select a ledger account</option>
                @for (account of assetAccounts(); track account.id) {
                  <option [ngValue]="account.id">{{ account.code }} - {{ account.name }}</option>
                }
              </select>
              <p class="fin-field__hint">
                An asset account. The balance shown on the banking screen is this account's ledger balance.
              </p>
              <fin-field-errors [problem]="problem()" field="ledgerAccountId" />
            </div>
          </div>

          <div class="fin-form-actions">
            <button type="button" class="fin-btn" (click)="cancel()">Cancel</button>
            <button type="submit" class="fin-btn fin-btn--primary" [disabled]="busy()">
              {{ isEdit() ? 'Save changes' : 'Create bank account' }}
            </button>
          </div>
        </form>
      </fin-panel>
    }
  `,
})
export class BankAccountFormComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly bankAccountService = inject(BankAccountService);
  private readonly accountService = inject(AccountService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);

  readonly id = input<string>();

  protected readonly busy = signal(false);
  protected readonly loading = signal(true);
  protected readonly problem = signal<ProblemDetails | null>(null);
  protected readonly assetAccounts = signal<LookupItem[]>([]);

  protected readonly form = this.formBuilder.nonNullable.group({
    accountName: ['', [Validators.required, Validators.maxLength(200)]],
    bankName: ['', [Validators.required, Validators.maxLength(200)]],
    accountNumber: ['', [Validators.required, Validators.maxLength(50)]],
    ledgerAccountId: [0, [Validators.required, Validators.min(1)]],
  });

  protected readonly isEdit = computed(() => Boolean(this.id()));

  ngOnInit(): void {
    this.accountService.lookup('', AccountType.Asset).subscribe({
      next: (accounts) => {
        this.assetAccounts.set(accounts);
        this.loadExisting();
      },
      error: () => {
        this.loading.set(false);
        this.notifications.error('The asset accounts could not be loaded.');
      },
    });
  }

  protected submit(): void {
    this.problem.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    this.busy.set(true);

    const bankAccountId = Number(this.id());
    const save$ =
      this.isEdit() && bankAccountId > 0
        ? this.bankAccountService.update(bankAccountId, raw)
        : this.bankAccountService.create(raw);

    save$.subscribe({
      next: (account) => {
        this.busy.set(false);
        this.notifications.success(`${account.accountName} saved.`);
        void this.router.navigateByUrl(AppRoutes.banking);
      },
      error: (error: ProblemDetails) => {
        this.busy.set(false);
        this.problem.set(error);
      },
    });
  }

  protected cancel(): void {
    void this.router.navigateByUrl(AppRoutes.banking);
  }

  private loadExisting(): void {
    const bankAccountId = Number(this.id());

    if (Number.isNaN(bankAccountId) || bankAccountId <= 0) {
      this.loading.set(false);
      return;
    }

    this.bankAccountService.get(bankAccountId).subscribe({
      next: (account) => {
        this.form.patchValue({
          accountName: account.accountName,
          bankName: account.bankName,
          accountNumber: account.accountNumber,
          ledgerAccountId: account.ledgerAccountId,
        });
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        void this.router.navigateByUrl(AppRoutes.banking);
      },
    });
  }
}
