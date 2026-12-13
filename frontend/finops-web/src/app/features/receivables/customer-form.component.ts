import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

import { AppRoutes } from '@core/constants/app-routes';
import { ProblemDetails } from '@core/models/problem-details';
import { NotificationService } from '@core/services/notification.service';
import { FieldErrorsComponent } from '@shared/components/field-errors.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';
import { PartyContactFieldsComponent } from '@shared/components/party-contact-fields.component';
import { LoadingStateComponent } from '@shared/components/state-views.component';

import { SaveCustomerRequest } from '../shared-finance/finance.models';
import { CustomerService } from '../shared-finance/party.service';

@Component({
  selector: 'fin-customer-form',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    PanelComponent,
    PageHeaderComponent,
    FieldErrorsComponent,
    LoadingStateComponent,
    PartyContactFieldsComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header
      [heading]="isEdit() ? 'Edit customer' : 'New customer'"
      [trail]="['Customers', isEdit() ? 'Edit' : 'New']"
    />

    @if (loading()) {
      <fin-loading-state />
    } @else {
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <fin-panel title="Customer details">
          <div class="fin-form-grid">
            <div class="fin-field">
              <label for="customerCode">Customer code</label>
              <input
                id="customerCode"
                class="fin-input"
                formControlName="customerCode"
                maxlength="10"
                [class.fin-input--invalid]="isInvalid('customerCode')"
              />
              @if (isInvalid('customerCode')) {
                <p class="fin-error">A customer code is required.</p>
              }
              <fin-field-errors [problem]="problem()" field="customerCode" />
            </div>
            <div class="fin-field">
              <label for="name">Customer name</label>
              <input
                id="name"
                class="fin-input"
                formControlName="name"
                maxlength="200"
                [class.fin-input--invalid]="isInvalid('name')"
              />
              @if (isInvalid('name')) {
                <p class="fin-error">A customer name is required.</p>
              }
              <fin-field-errors [problem]="problem()" field="name" />
            </div>
            <div class="fin-field">
              <label for="paymentTermDays">Payment terms (days)</label>
              <input
                id="paymentTermDays"
                class="fin-input fin-input--numeric"
                type="number"
                min="0"
                max="365"
                formControlName="paymentTermDays"
              />
              <p class="fin-field__hint">Used to default the due date on a new invoice.</p>
              <fin-field-errors [problem]="problem()" field="paymentTermDays" />
            </div>
          </div>
        </fin-panel>

        <fin-panel title="Contact and address">
          <fin-party-contact-fields [group]="contactGroup" />
          <fin-field-errors [problem]="problem()" field="contact" />
        </fin-panel>

        <div class="fin-form-actions">
          <button type="button" class="fin-btn" (click)="cancel()">Cancel</button>
          <button type="submit" class="fin-btn fin-btn--primary" [disabled]="busy()">
            {{ isEdit() ? 'Save changes' : 'Create customer' }}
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
    `,
  ],
})
export class CustomerFormComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly customerService = inject(CustomerService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);

  readonly id = input<string>();

  protected readonly busy = signal(false);
  protected readonly loading = signal(false);
  protected readonly problem = signal<ProblemDetails | null>(null);

  protected readonly form = this.formBuilder.nonNullable.group({
    customerCode: ['', [Validators.required, Validators.maxLength(10)]],
    name: ['', [Validators.required, Validators.maxLength(200)]],
    paymentTermDays: [30, [Validators.required, Validators.min(0), Validators.max(365)]],
    contact: this.formBuilder.nonNullable.group({
      contactName: [''],
      email: [''],
      phone: [''],
      addressLine1: [''],
      addressLine2: [''],
      city: [''],
      region: [''],
      postalCode: [''],
      country: [''],
    }),
  });

  protected readonly isEdit = computed(() => Boolean(this.id()));

  protected get contactGroup(): FormGroup {
    return this.form.controls.contact;
  }

  ngOnInit(): void {
    const customerId = Number(this.id());
    if (!Number.isNaN(customerId) && customerId > 0) {
      this.loadExisting(customerId);
    }
  }

  protected isInvalid(control: 'customerCode' | 'name'): boolean {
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
    const request: SaveCustomerRequest = {
      customerCode: raw.customerCode.trim(),
      name: raw.name.trim(),
      paymentTermDays: raw.paymentTermDays,
      contact: raw.contact,
    };

    this.busy.set(true);
    const customerId = Number(this.id());
    const save$ =
      this.isEdit() && customerId > 0
        ? this.customerService.update(customerId, request)
        : this.customerService.create(request);

    save$.subscribe({
      next: (customer) => {
        this.busy.set(false);
        this.notifications.success(`Customer ${customer.customerCode} saved.`);
        void this.router.navigateByUrl(AppRoutes.customers);
      },
      error: (error: ProblemDetails) => {
        this.busy.set(false);
        this.problem.set(error);
      },
    });
  }

  protected cancel(): void {
    void this.router.navigateByUrl(AppRoutes.customers);
  }

  private loadExisting(customerId: number): void {
    this.loading.set(true);

    this.customerService.get(customerId).subscribe({
      next: (customer) => {
        this.form.patchValue({
          customerCode: customer.customerCode,
          name: customer.name,
          paymentTermDays: customer.paymentTermDays,
          contact: {
            contactName: customer.contact.contactName ?? '',
            email: customer.contact.email ?? '',
            phone: customer.contact.phone ?? '',
            addressLine1: customer.contact.addressLine1 ?? '',
            addressLine2: customer.contact.addressLine2 ?? '',
            city: customer.contact.city ?? '',
            region: customer.contact.region ?? '',
            postalCode: customer.contact.postalCode ?? '',
            country: customer.contact.country ?? '',
          },
        });
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        void this.router.navigateByUrl(AppRoutes.customers);
      },
    });
  }
}
