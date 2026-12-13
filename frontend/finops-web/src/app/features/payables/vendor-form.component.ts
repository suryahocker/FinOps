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

import { SaveVendorRequest } from '../shared-finance/finance.models';
import { VendorService } from '../shared-finance/party.service';

@Component({
  selector: 'fin-vendor-form',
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
      [heading]="isEdit() ? 'Edit vendor' : 'New vendor'"
      [trail]="['Vendors', isEdit() ? 'Edit' : 'New']"
    />

    @if (loading()) {
      <fin-loading-state />
    } @else {
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <fin-panel title="Vendor details">
          <div class="fin-form-grid">
            <div class="fin-field">
              <label for="vendorCode">Vendor code</label>
              <input
                id="vendorCode"
                class="fin-input"
                formControlName="vendorCode"
                maxlength="10"
                [class.fin-input--invalid]="isInvalid('vendorCode')"
              />
              @if (isInvalid('vendorCode')) {
                <p class="fin-error">A vendor code is required.</p>
              }
              <fin-field-errors [problem]="problem()" field="vendorCode" />
            </div>
            <div class="fin-field">
              <label for="name">Vendor name</label>
              <input
                id="name"
                class="fin-input"
                formControlName="name"
                maxlength="200"
                [class.fin-input--invalid]="isInvalid('name')"
              />
              @if (isInvalid('name')) {
                <p class="fin-error">A vendor name is required.</p>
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
              <p class="fin-field__hint">Used to default the due date on a new bill.</p>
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
            {{ isEdit() ? 'Save changes' : 'Create vendor' }}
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
export class VendorFormComponent implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly vendorService = inject(VendorService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);

  readonly id = input<string>();

  protected readonly busy = signal(false);
  protected readonly loading = signal(false);
  protected readonly problem = signal<ProblemDetails | null>(null);

  protected readonly form = this.formBuilder.nonNullable.group({
    vendorCode: ['', [Validators.required, Validators.maxLength(10)]],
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
    const vendorId = Number(this.id());
    if (!Number.isNaN(vendorId) && vendorId > 0) {
      this.loadExisting(vendorId);
    }
  }

  protected isInvalid(control: 'vendorCode' | 'name'): boolean {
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
    const request: SaveVendorRequest = {
      vendorCode: raw.vendorCode.trim(),
      name: raw.name.trim(),
      paymentTermDays: raw.paymentTermDays,
      contact: raw.contact,
    };

    this.busy.set(true);
    const vendorId = Number(this.id());
    const save$ =
      this.isEdit() && vendorId > 0
        ? this.vendorService.update(vendorId, request)
        : this.vendorService.create(request);

    save$.subscribe({
      next: (vendor) => {
        this.busy.set(false);
        this.notifications.success(`Vendor ${vendor.vendorCode} saved.`);
        void this.router.navigateByUrl(AppRoutes.vendors);
      },
      error: (error: ProblemDetails) => {
        this.busy.set(false);
        this.problem.set(error);
      },
    });
  }

  protected cancel(): void {
    void this.router.navigateByUrl(AppRoutes.vendors);
  }

  private loadExisting(vendorId: number): void {
    this.loading.set(true);

    this.vendorService.get(vendorId).subscribe({
      next: (vendor) => {
        this.form.patchValue({
          vendorCode: vendor.vendorCode,
          name: vendor.name,
          paymentTermDays: vendor.paymentTermDays,
          contact: {
            contactName: vendor.contact.contactName ?? '',
            email: vendor.contact.email ?? '',
            phone: vendor.contact.phone ?? '',
            addressLine1: vendor.contact.addressLine1 ?? '',
            addressLine2: vendor.contact.addressLine2 ?? '',
            city: vendor.contact.city ?? '',
            region: vendor.contact.region ?? '',
            postalCode: vendor.contact.postalCode ?? '',
            country: vendor.contact.country ?? '',
          },
        });
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        void this.router.navigateByUrl(AppRoutes.vendors);
      },
    });
  }
}
