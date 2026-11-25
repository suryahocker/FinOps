import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { FormArray, FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

import { AppRoutes } from '@core/constants/app-routes';
import { ProblemDetails } from '@core/models/problem-details';
import { NotificationService } from '@core/services/notification.service';
import { FieldErrorsComponent } from '@shared/components/field-errors.component';
import { IconComponent } from '@shared/components/icon.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';
import { LoadingStateComponent } from '@shared/components/state-views.component';
import { MoneyPipe } from '@shared/pipes/money.pipe';

import { AccountListItem } from './account.models';
import { AccountService } from './account.service';
import { SaveJournalRequest } from './journal.models';
import { JournalService } from './journal.service';

interface LineForm {
  accountId: number;
  debit: number;
  credit: number;
  description: string;
}

/**
 * The journal line editor. Totals and the out-of-balance figure are recalculated as the user
 * types, but the server remains the authority: BR-001 is enforced again on submit.
 */
@Component({
  selector: 'fin-journal-form',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    PanelComponent,
    PageHeaderComponent,
    FieldErrorsComponent,
    LoadingStateComponent,
    IconComponent,
    MoneyPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header
      [heading]="isEdit() ? 'Edit journal ' + journalNumber() : 'New journal entry'"
      [trail]="['Journal Entries', isEdit() ? 'Edit' : 'New']"
    />

    @if (loading()) {
      <fin-loading-state />
    } @else {
      <form [formGroup]="form" (ngSubmit)="save()" novalidate>
        <fin-panel title="Journal header">
          <div class="fin-form-grid">
            <div class="fin-field">
              <label for="journalDate">Journal date</label>
              <input id="journalDate" class="fin-input" type="date" formControlName="journalDate" />
              <p class="fin-field__hint">The entry posts into the period that contains this date.</p>
              <fin-field-errors [problem]="problem()" field="journalDate" />
            </div>

            <div class="fin-field">
              <label for="reference">Reference</label>
              <input id="reference" class="fin-input" formControlName="reference" maxlength="50" />
              <fin-field-errors [problem]="problem()" field="reference" />
            </div>

            <div class="fin-field">
              <label for="description">Description</label>
              <input
                id="description"
                class="fin-input"
                formControlName="description"
                maxlength="500"
                [class.fin-input--invalid]="isDescriptionInvalid()"
              />
              @if (isDescriptionInvalid()) {
                <p class="fin-error">A description is required.</p>
              }
              <fin-field-errors [problem]="problem()" field="description" />
            </div>
          </div>
        </fin-panel>

        <fin-panel title="Lines" description="Each line carries either a debit or a credit." [flush]="true">
          <button panelActions type="button" class="fin-btn fin-btn--sm" (click)="addLine()">
            <fin-icon name="plus" [size]="14" /> Add line
          </button>

          <div class="fin-table-wrap">
            <table class="fin-table">
              <thead>
                <tr>
                  <th scope="col" class="fin-line-no">#</th>
                  <th scope="col">Account</th>
                  <th scope="col">Line description</th>
                  <th scope="col" class="fin-numeric">Debit</th>
                  <th scope="col" class="fin-numeric">Credit</th>
                  <th scope="col"><span class="fin-visually-hidden">Remove</span></th>
                </tr>
              </thead>
              <tbody formArrayName="lines">
                @for (line of lines.controls; track $index; let index = $index) {
                  <tr [formGroupName]="index">
                    <td class="fin-muted">{{ index + 1 }}</td>
                    <td>
                      <select class="fin-select" formControlName="accountId">
                        <option [ngValue]="0" disabled>Select an account</option>
                        @for (account of accounts(); track account.id) {
                          <option [ngValue]="account.id">
                            {{ account.accountCode }} - {{ account.name }}
                          </option>
                        }
                      </select>
                    </td>
                    <td>
                      <input class="fin-input" formControlName="description" maxlength="500" />
                    </td>
                    <td>
                      <input
                        class="fin-input fin-input--numeric"
                        type="number"
                        step="0.01"
                        min="0"
                        formControlName="debit"
                        (focus)="clearOtherSide(index, 'credit')"
                      />
                    </td>
                    <td>
                      <input
                        class="fin-input fin-input--numeric"
                        type="number"
                        step="0.01"
                        min="0"
                        formControlName="credit"
                        (focus)="clearOtherSide(index, 'debit')"
                      />
                    </td>
                    <td>
                      <button
                        type="button"
                        class="fin-btn fin-btn--sm fin-btn--ghost"
                        [disabled]="lines.length <= 2"
                        (click)="removeLine(index)"
                        [attr.aria-label]="'Remove line ' + (index + 1)"
                      >
                        <fin-icon name="cross" [size]="14" />
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
              <tfoot>
                <tr>
                  <td colspan="3">Totals</td>
                  <td class="fin-numeric">{{ totalDebit() | finMoney }}</td>
                  <td class="fin-numeric">{{ totalCredit() | finMoney }}</td>
                  <td></td>
                </tr>
              </tfoot>
            </table>
          </div>

          <div class="fin-balance" [class.fin-balance--ok]="isBalanced()">
            @if (isBalanced()) {
              <fin-icon name="check" [size]="15" />
              <span>Balanced</span>
            } @else {
              <span>
                Out of balance by {{ difference() | finMoney }} - debits must equal credits before
                this entry can be submitted.
              </span>
            }
          </div>

          <fin-field-errors [problem]="problem()" field="lines" />
        </fin-panel>

        <div class="fin-form-actions">
          <button type="button" class="fin-btn" (click)="cancel()">Cancel</button>
          <button type="submit" class="fin-btn fin-btn--primary" [disabled]="busy()">
            Save draft
          </button>
        </div>
      </form>
    }
  `,
  styles: [
    `
      form {
        display: flex;
        flex-direction: column;
        gap: 1.5rem;
      }

      .fin-line-no {
        width: 2.5rem;
      }

      .fin-table td .fin-select,
      .fin-table td .fin-input {
        min-width: 7rem;
        padding: 0.375rem 0.5rem;
      }

      .fin-balance {
        display: flex;
        gap: 0.5rem;
        align-items: center;
        padding: 0.75rem 1.25rem;
        border-top: 1px solid var(--border);
        color: var(--error);
        font-size: 0.8125rem;
        font-weight: 500;
      }

      .fin-balance--ok {
        color: var(--success);
      }
    `,
  ],
})
export class JournalFormComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly journalService = inject(JournalService);
  private readonly accountService = inject(AccountService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);

  readonly id = input<string>();

  protected readonly busy = signal(false);
  protected readonly loading = signal(true);
  protected readonly problem = signal<ProblemDetails | null>(null);
  protected readonly accounts = signal<AccountListItem[]>([]);
  protected readonly journalNumber = signal('');

  private readonly rowVersion = signal<string | null>(null);

  protected readonly form = this.formBuilder.nonNullable.group({
    journalDate: [new Date().toISOString().slice(0, 10), [Validators.required]],
    reference: [''],
    description: ['', [Validators.required, Validators.maxLength(500)]],
    lines: this.formBuilder.array<FormGroup>([]),
  });

  protected readonly isEdit = computed(() => Boolean(this.id()));

  /** Recomputed from the form on every keystroke so the editor shows live totals. */
  protected readonly totals = signal({ debit: 0, credit: 0 });
  protected readonly totalDebit = computed(() => this.totals().debit);
  protected readonly totalCredit = computed(() => this.totals().credit);
  protected readonly difference = computed(() => Math.abs(this.totals().debit - this.totals().credit));
  protected readonly isBalanced = computed(
    () => this.totals().debit > 0 && this.difference() < 0.005,
  );

  get lines(): FormArray<FormGroup> {
    return this.form.controls.lines;
  }

  constructor() {
    this.form.controls.lines.valueChanges.subscribe(() => this.recalculateTotals());
  }

  /** Route inputs are bound after construction, so loading starts here. */
  ngOnInit(): void {
    this.loadAccounts();
  }

  protected addLine(): void {
    this.lines.push(this.createLineGroup());
  }

  protected removeLine(index: number): void {
    if (this.lines.length > 2) {
      this.lines.removeAt(index);
    }
  }

  /** A line carries one side only, so focusing one amount clears the other. */
  protected clearOtherSide(index: number, side: 'debit' | 'credit'): void {
    const group = this.lines.at(index);
    if (group.get(side)?.value) {
      group.patchValue({ [side]: 0 }, { emitEvent: true });
    }
  }

  protected isDescriptionInvalid(): boolean {
    const control = this.form.controls.description;

    return control.invalid && (control.dirty || control.touched);
  }

  protected save(): void {
    this.problem.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.notifications.warn('Complete the highlighted fields before saving.');
      return;
    }

    const raw = this.form.getRawValue();
    const request: SaveJournalRequest = {
      journalDate: raw.journalDate,
      description: raw.description.trim(),
      reference: raw.reference.trim() || null,
      rowVersion: this.rowVersion(),
      lines: (raw.lines as unknown as LineForm[]).map((line) => ({
        accountId: Number(line.accountId),
        debit: Number(line.debit) || 0,
        credit: Number(line.credit) || 0,
        description: line.description?.trim() || null,
      })),
    };

    this.busy.set(true);
    const journalId = Number(this.id());
    const save$ =
      this.isEdit() && journalId > 0
        ? this.journalService.update(journalId, request)
        : this.journalService.create(request);

    save$.subscribe({
      next: (journal) => {
        this.busy.set(false);
        this.notifications.success(`Journal ${journal.journalNumber} saved as draft.`);
        void this.router.navigateByUrl(AppRoutes.journalDetail(journal.id));
      },
      error: (error: ProblemDetails) => {
        this.busy.set(false);
        this.problem.set(error);
      },
    });
  }

  protected cancel(): void {
    void this.router.navigateByUrl(AppRoutes.journals);
  }

  private createLineGroup(line?: Partial<LineForm>): FormGroup {
    return this.formBuilder.nonNullable.group({
      accountId: [line?.accountId ?? 0, [Validators.required, Validators.min(1)]],
      debit: [line?.debit ?? 0, [Validators.min(0)]],
      credit: [line?.credit ?? 0, [Validators.min(0)]],
      description: [line?.description ?? ''],
    });
  }

  private recalculateTotals(): void {
    const lines = this.lines.getRawValue() as unknown as LineForm[];

    this.totals.set({
      debit: lines.reduce((sum, line) => sum + (Number(line.debit) || 0), 0),
      credit: lines.reduce((sum, line) => sum + (Number(line.credit) || 0), 0),
    });
  }

  private loadAccounts(): void {
    this.accountService.list({ page: 1, pageSize: 200, isActive: true }).subscribe({
      next: (result) => {
        this.accounts.set(result.items);
        this.loadExistingOrSeedLines();
      },
      error: () => {
        this.loading.set(false);
        this.notifications.error('The chart of accounts could not be loaded.');
      },
    });
  }

  private loadExistingOrSeedLines(): void {
    const journalId = Number(this.id());

    if (Number.isNaN(journalId) || journalId <= 0) {
      this.lines.push(this.createLineGroup());
      this.lines.push(this.createLineGroup());
      this.loading.set(false);
      return;
    }

    this.journalService.get(journalId).subscribe({
      next: (journal) => {
        this.journalNumber.set(journal.journalNumber);
        this.rowVersion.set(journal.rowVersion);
        this.form.patchValue({
          journalDate: journal.journalDate.slice(0, 10),
          reference: journal.reference ?? '',
          description: journal.description,
        });

        this.lines.clear();
        for (const line of journal.lines) {
          this.lines.push(
            this.createLineGroup({
              accountId: line.accountId,
              debit: line.debit,
              credit: line.credit,
              description: line.description ?? '',
            }),
          );
        }

        this.recalculateTotals();
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        void this.router.navigateByUrl(AppRoutes.journals);
      },
    });
  }
}
