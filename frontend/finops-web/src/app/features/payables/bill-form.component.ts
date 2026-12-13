import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormArray, FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

import { AppRoutes } from '@core/constants/app-routes';
import { AccountType } from '@core/models/enums';
import { LookupItem } from '@core/models/lookup-item';
import { ProblemDetails } from '@core/models/problem-details';
import { NotificationService } from '@core/services/notification.service';
import { DocumentLinesEditorComponent } from '@shared/components/document-lines-editor.component';
import { FieldErrorsComponent } from '@shared/components/field-errors.component';
import { IconComponent } from '@shared/components/icon.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';
import { LoadingStateComponent } from '@shared/components/state-views.component';

import { AccountService } from '../accounting/account.service';
import { SaveBillRequest } from '../shared-finance/finance.models';
import { BillService } from '../shared-finance/document.service';
import { VendorService } from '../shared-finance/party.service';

interface LineForm {
  accountId: number;
  description: string;
  quantity: number;
  unitPrice: number;
}

@Component({
  selector: 'fin-bill-form',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    PanelComponent,
    PageHeaderComponent,
    FieldErrorsComponent,
    LoadingStateComponent,
    DocumentLinesEditorComponent,
    IconComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header
      [heading]="isEdit() ? 'Edit bill ' + documentNumber() : 'New bill'"
      [trail]="['Bills', isEdit() ? 'Edit' : 'New']"
      subheading="Saving keeps the bill a draft. Receive it to post it to the ledger."
    />

    @if (loading()) {
      <fin-loading-state />
    } @else {
      <form [formGroup]="form" (ngSubmit)="save()" novalidate>
        <fin-panel title="Bill header">
          <div class="fin-form-grid">
            <div class="fin-field">
              <label for="vendorId">Vendor</label>
              <select id="vendorId" class="fin-select" formControlName="vendorId">
                <option [ngValue]="0" disabled>Select a vendor</option>
                @for (vendor of vendors(); track vendor.id) {
                  <option [ngValue]="vendor.id">{{ vendor.code }} - {{ vendor.name }}</option>
                }
              </select>
              <fin-field-errors [problem]="problem()" field="vendorId" />
            </div>
            <div class="fin-field">
              <label for="documentDate">Bill date</label>
              <input id="documentDate" class="fin-input" type="date" formControlName="documentDate" />
              <fin-field-errors [problem]="problem()" field="documentDate" />
            </div>
            <div class="fin-field">
              <label for="dueDate">Due date</label>
              <input id="dueDate" class="fin-input" type="date" formControlName="dueDate" />
              <fin-field-errors [problem]="problem()" field="dueDate" />
            </div>
            <div class="fin-field">
              <label for="reference">Reference</label>
              <input id="reference" class="fin-input" formControlName="reference" maxlength="50" />
            </div>
            <div class="fin-field">
              <label for="description">Description</label>
              <input id="description" class="fin-input" formControlName="description" maxlength="500" />
              <fin-field-errors [problem]="problem()" field="description" />
            </div>
          </div>
        </fin-panel>

        <fin-panel title="Lines" description="Each line debits an expense account." [flush]="true">
          <button panelActions type="button" class="fin-btn fin-btn--sm" (click)="addLine()">
            <fin-icon name="plus" [size]="14" /> Add line
          </button>

          <fin-document-lines-editor
            [lines]="lines"
            [accounts]="expenseAccounts()"
            accountLabel="Expense account"
            [total]="total()"
            (remove)="removeLine($event)"
          />

          <fin-field-errors [problem]="problem()" field="lines" />
        </fin-panel>

        <div class="fin-form-actions">
          <button type="button" class="fin-btn" (click)="cancel()">Cancel</button>
          <button type="submit" class="fin-btn fin-btn--primary" [disabled]="busy()">Save draft</button>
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
    `,
  ],
})
export class BillFormComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly billService = inject(BillService);
  private readonly vendorService = inject(VendorService);
  private readonly accountService = inject(AccountService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);

  readonly id = input<string>();

  protected readonly busy = signal(false);
  protected readonly loading = signal(true);
  protected readonly problem = signal<ProblemDetails | null>(null);
  protected readonly vendors = signal<LookupItem[]>([]);
  protected readonly expenseAccounts = signal<LookupItem[]>([]);
  protected readonly documentNumber = signal('');
  protected readonly total = signal(0);

  private readonly rowVersion = signal<string | null>(null);

  protected readonly form = this.formBuilder.nonNullable.group({
    vendorId: [0, [Validators.required, Validators.min(1)]],
    documentDate: [this.today(), [Validators.required]],
    dueDate: [this.todayPlus(30), [Validators.required]],
    description: ['', [Validators.required, Validators.maxLength(500)]],
    reference: [''],
    lines: this.formBuilder.array<FormGroup>([]),
  });

  protected readonly isEdit = computed(() => Boolean(this.id()));

  get lines(): FormArray<FormGroup> {
    return this.form.controls.lines;
  }

  constructor() {
    this.lines.valueChanges.subscribe(() => this.recalculateTotal());
  }

  ngOnInit(): void {
    this.loadReferenceData();
  }

  protected addLine(): void {
    this.lines.push(this.createLineGroup());
  }

  protected removeLine(index: number): void {
    if (this.lines.length > 1) {
      this.lines.removeAt(index);
    }
  }

  protected save(): void {
    this.problem.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.notifications.warn('Complete the highlighted fields before saving.');
      return;
    }

    const raw = this.form.getRawValue();
    const request: SaveBillRequest = {
      vendorId: Number(raw.vendorId),
      documentDate: raw.documentDate,
      dueDate: raw.dueDate,
      description: raw.description.trim(),
      reference: raw.reference.trim() || null,
      rowVersion: this.rowVersion(),
      lines: (raw.lines as unknown as LineForm[]).map((line) => ({
        accountId: Number(line.accountId),
        description: line.description?.trim() ?? '',
        quantity: Number(line.quantity) || 0,
        unitPrice: Number(line.unitPrice) || 0,
      })),
    };

    this.busy.set(true);
    const billId = Number(this.id());
    const save$ =
      this.isEdit() && billId > 0
        ? this.billService.update(billId, request)
        : this.billService.create(request);

    save$.subscribe({
      next: (bill) => {
        this.busy.set(false);
        this.notifications.success(`Bill ${bill.documentNumber} saved as draft.`);
        void this.router.navigateByUrl(AppRoutes.billDetail(bill.id));
      },
      error: (error: ProblemDetails) => {
        this.busy.set(false);
        this.problem.set(error);
      },
    });
  }

  protected cancel(): void {
    void this.router.navigateByUrl(AppRoutes.bills);
  }

  private createLineGroup(line?: Partial<LineForm>): FormGroup {
    return this.formBuilder.nonNullable.group({
      accountId: [line?.accountId ?? 0, [Validators.required, Validators.min(1)]],
      description: [line?.description ?? '', [Validators.required]],
      quantity: [line?.quantity ?? 1, [Validators.required, Validators.min(0.01)]],
      unitPrice: [line?.unitPrice ?? 0, [Validators.required, Validators.min(0)]],
    });
  }

  private recalculateTotal(): void {
    const lines = this.lines.getRawValue() as unknown as LineForm[];
    const total = lines.reduce(
      (sum, line) => sum + Math.round((Number(line.quantity) || 0) * (Number(line.unitPrice) || 0) * 100) / 100,
      0,
    );

    this.total.set(Math.round(total * 100) / 100);
  }

  private loadReferenceData(): void {
    this.vendorService.lookup('').subscribe({
      next: (vendors) => this.vendors.set(vendors),
      error: () => this.vendors.set([]),
    });

    this.accountService.lookup('', AccountType.Expense).subscribe({
      next: (accounts) => {
        this.expenseAccounts.set(accounts);
        this.loadExistingOrSeedLines();
      },
      error: () => {
        this.loading.set(false);
        this.notifications.error('The expense accounts could not be loaded.');
      },
    });
  }

  private loadExistingOrSeedLines(): void {
    const billId = Number(this.id());

    if (Number.isNaN(billId) || billId <= 0) {
      this.lines.push(this.createLineGroup());
      this.loading.set(false);
      return;
    }

    this.billService.get(billId).subscribe({
      next: (bill) => {
        this.documentNumber.set(bill.documentNumber);
        this.rowVersion.set(bill.rowVersion);
        this.form.patchValue({
          vendorId: bill.vendorId,
          documentDate: bill.documentDate.slice(0, 10),
          dueDate: bill.dueDate.slice(0, 10),
          description: bill.description,
          reference: bill.reference ?? '',
        });

        this.lines.clear();
        for (const line of bill.lines) {
          this.lines.push(
            this.createLineGroup({
              accountId: line.accountId,
              description: line.description,
              quantity: line.quantity,
              unitPrice: line.unitPrice,
            }),
          );
        }

        this.recalculateTotal();
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        void this.router.navigateByUrl(AppRoutes.bills);
      },
    });
  }

  private today(): string {
    return new Date().toISOString().slice(0, 10);
  }

  private todayPlus(days: number): string {
    const date = new Date();
    date.setDate(date.getDate() + days);

    return date.toISOString().slice(0, 10);
  }
}
