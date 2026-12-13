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
import { SaveInvoiceRequest } from '../shared-finance/finance.models';
import { InvoiceService } from '../shared-finance/document.service';
import { CustomerService } from '../shared-finance/party.service';

interface LineForm {
  accountId: number;
  description: string;
  quantity: number;
  unitPrice: number;
}

@Component({
  selector: 'fin-invoice-form',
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
      [heading]="isEdit() ? 'Edit invoice ' + documentNumber() : 'New invoice'"
      [trail]="['Invoices', isEdit() ? 'Edit' : 'New']"
      subheading="Saving keeps the invoice a draft. Issue it to post it to the ledger."
    />

    @if (loading()) {
      <fin-loading-state />
    } @else {
      <form [formGroup]="form" (ngSubmit)="save()" novalidate>
        <fin-panel title="Invoice header">
          <div class="fin-form-grid">
            <div class="fin-field">
              <label for="customerId">Customer</label>
              <select id="customerId" class="fin-select" formControlName="customerId">
                <option [ngValue]="0" disabled>Select a customer</option>
                @for (customer of customers(); track customer.id) {
                  <option [ngValue]="customer.id">{{ customer.code }} - {{ customer.name }}</option>
                }
              </select>
              <fin-field-errors [problem]="problem()" field="customerId" />
            </div>
            <div class="fin-field">
              <label for="documentDate">Invoice date</label>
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

        <fin-panel title="Lines" description="Each line credits a revenue account." [flush]="true">
          <button panelActions type="button" class="fin-btn fin-btn--sm" (click)="addLine()">
            <fin-icon name="plus" [size]="14" /> Add line
          </button>

          <fin-document-lines-editor
            [lines]="lines"
            [accounts]="revenueAccounts()"
            accountLabel="Revenue account"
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
export class InvoiceFormComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly invoiceService = inject(InvoiceService);
  private readonly customerService = inject(CustomerService);
  private readonly accountService = inject(AccountService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);

  readonly id = input<string>();

  protected readonly busy = signal(false);
  protected readonly loading = signal(true);
  protected readonly problem = signal<ProblemDetails | null>(null);
  protected readonly customers = signal<LookupItem[]>([]);
  protected readonly revenueAccounts = signal<LookupItem[]>([]);
  protected readonly documentNumber = signal('');
  protected readonly total = signal(0);

  private readonly rowVersion = signal<string | null>(null);

  protected readonly form = this.formBuilder.nonNullable.group({
    customerId: [0, [Validators.required, Validators.min(1)]],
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
    const request: SaveInvoiceRequest = {
      customerId: Number(raw.customerId),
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
    const invoiceId = Number(this.id());
    const save$ =
      this.isEdit() && invoiceId > 0
        ? this.invoiceService.update(invoiceId, request)
        : this.invoiceService.create(request);

    save$.subscribe({
      next: (invoice) => {
        this.busy.set(false);
        this.notifications.success(`Invoice ${invoice.documentNumber} saved as draft.`);
        void this.router.navigateByUrl(AppRoutes.invoiceDetail(invoice.id));
      },
      error: (error: ProblemDetails) => {
        this.busy.set(false);
        this.problem.set(error);
      },
    });
  }

  protected cancel(): void {
    void this.router.navigateByUrl(AppRoutes.invoices);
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
    this.customerService.lookup('').subscribe({
      next: (customers) => this.customers.set(customers),
      error: () => this.customers.set([]),
    });

    this.accountService.lookup('', AccountType.Revenue).subscribe({
      next: (accounts) => {
        this.revenueAccounts.set(accounts);
        this.loadExistingOrSeedLines();
      },
      error: () => {
        this.loading.set(false);
        this.notifications.error('The revenue accounts could not be loaded.');
      },
    });
  }

  private loadExistingOrSeedLines(): void {
    const invoiceId = Number(this.id());

    if (Number.isNaN(invoiceId) || invoiceId <= 0) {
      this.lines.push(this.createLineGroup());
      this.loading.set(false);
      return;
    }

    this.invoiceService.get(invoiceId).subscribe({
      next: (invoice) => {
        this.documentNumber.set(invoice.documentNumber);
        this.rowVersion.set(invoice.rowVersion);
        this.form.patchValue({
          customerId: invoice.customerId,
          documentDate: invoice.documentDate.slice(0, 10),
          dueDate: invoice.dueDate.slice(0, 10),
          description: invoice.description,
          reference: invoice.reference ?? '',
        });

        this.lines.clear();
        for (const line of invoice.lines) {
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
        void this.router.navigateByUrl(AppRoutes.invoices);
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
