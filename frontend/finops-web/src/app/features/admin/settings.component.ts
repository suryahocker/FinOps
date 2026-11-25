import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { AuthService } from '@core/auth/auth.service';
import { FiscalPeriodStatus } from '@core/models/enums';
import { ProblemDetails } from '@core/models/problem-details';
import { ConfirmService } from '@core/services/confirm.service';
import { NotificationService } from '@core/services/notification.service';
import { FieldErrorsComponent } from '@shared/components/field-errors.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';
import { StatusBadgeComponent } from '@shared/components/status-badge.component';
import { LoadingStateComponent } from '@shared/components/state-views.component';
import { AccountingDatePipe } from '@shared/pipes/accounting-date.pipe';

import { FiscalPeriod, FiscalYear } from './admin.models';
import { CompanyService } from './company.service';
import { FiscalService } from './fiscal.service';

/**
 * Company profile and the fiscal calendar. Closing a period is what makes BR-005 real, so it is
 * confirmed loudly and reopening always captures a reason.
 */
@Component({
  selector: 'fin-settings',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    PageHeaderComponent,
    PanelComponent,
    StatusBadgeComponent,
    LoadingStateComponent,
    FieldErrorsComponent,
    AccountingDatePipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header heading="Settings" [trail]="['Settings']" />

    @if (loading()) {
      <fin-loading-state />
    } @else {
      <div class="fin-settings">
        <fin-panel
          title="Company profile"
          description="The single company every record belongs to."
        >
          <form [formGroup]="form" (ngSubmit)="saveCompany()" novalidate>
            <div class="fin-form-grid">
              <div class="fin-field">
                <label for="name">Company name</label>
                <input id="name" class="fin-input" formControlName="name" [readonly]="!isAdmin()" />
                <fin-field-errors [problem]="problem()" field="name" />
              </div>
              <div class="fin-field">
                <label for="legalName">Legal name</label>
                <input id="legalName" class="fin-input" formControlName="legalName" [readonly]="!isAdmin()" />
                <fin-field-errors [problem]="problem()" field="legalName" />
              </div>
              <div class="fin-field">
                <label for="taxId">Tax id</label>
                <input id="taxId" class="fin-input" formControlName="taxId" [readonly]="!isAdmin()" />
              </div>
              <div class="fin-field">
                <label for="email">Email</label>
                <input id="email" class="fin-input" type="email" formControlName="email" [readonly]="!isAdmin()" />
              </div>
              <div class="fin-field">
                <label for="phone">Phone</label>
                <input id="phone" class="fin-input" formControlName="phone" [readonly]="!isAdmin()" />
              </div>
              <div class="fin-field">
                <label for="startMonth">Fiscal year starts in month</label>
                <input
                  id="startMonth"
                  class="fin-input fin-input--numeric"
                  type="number"
                  min="1"
                  max="12"
                  formControlName="fiscalYearStartMonth"
                  [readonly]="!isAdmin()"
                />
                <p class="fin-field__hint">1 means the fiscal year matches the calendar year.</p>
              </div>
              <div class="fin-field">
                <label for="city">City</label>
                <input id="city" class="fin-input" formControlName="city" [readonly]="!isAdmin()" />
              </div>
              <div class="fin-field">
                <label for="country">Country</label>
                <input id="country" class="fin-input" formControlName="country" [readonly]="!isAdmin()" />
              </div>
            </div>

            @if (isAdmin()) {
              <div class="fin-form-actions">
                <button type="submit" class="fin-btn fin-btn--primary" [disabled]="busy()">
                  Save company
                </button>
              </div>
            }
          </form>
        </fin-panel>

        <fin-panel
          title="Fiscal calendar"
          description="Creating a year generates its twelve monthly periods."
          [flush]="true"
        >
          @if (isAdmin()) {
            <button panelActions type="button" class="fin-btn fin-btn--sm" (click)="createNextYear()">
              Create year {{ nextYear() }}
            </button>
          }

          <div class="fin-years">
            @for (year of years(); track year.id) {
              <button
                type="button"
                class="fin-year"
                [class.fin-year--active]="year.id === selectedYearId()"
                (click)="selectYear(year.id)"
              >
                <strong>{{ year.year }}</strong>
                <span class="fin-muted">{{ year.openPeriodCount }} open / {{ year.closedPeriodCount }} closed</span>
              </button>
            }
          </div>

          <div class="fin-table-wrap">
            <table class="fin-table">
              <thead>
                <tr>
                  <th scope="col">Period</th>
                  <th scope="col">Start</th>
                  <th scope="col">End</th>
                  <th scope="col">Status</th>
                  <th scope="col"><span class="fin-visually-hidden">Actions</span></th>
                </tr>
              </thead>
              <tbody>
                @for (period of periods(); track period.id) {
                  <tr>
                    <td>{{ period.label }}</td>
                    <td>{{ period.startDate | finDate }}</td>
                    <td>{{ period.endDate | finDate }}</td>
                    <td>
                      <fin-status-badge
                        [text]="period.status === 0 ? 'Open' : 'Closed'"
                        [toneOverride]="period.status === 0 ? 'success' : 'neutral'"
                      />
                    </td>
                    <td>
                      <div class="fin-table__actions">
                        @if (canClose()) {
                          @if (period.status === 0) {
                            <button type="button" class="fin-btn fin-btn--sm fin-btn--danger" (click)="closePeriod(period)">
                              Close
                            </button>
                          } @else {
                            <button type="button" class="fin-btn fin-btn--sm" (click)="reopenPeriod(period)">
                              Reopen
                            </button>
                          }
                        }
                      </div>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </fin-panel>
      </div>
    }
  `,
  styles: [
    `
      .fin-settings {
        display: flex;
        flex-direction: column;
        gap: 1.5rem;
      }

      .fin-years {
        display: flex;
        flex-wrap: wrap;
        gap: 0.5rem;
        padding: 1rem 1.25rem;
        border-bottom: 1px solid var(--border);
      }

      .fin-year {
        display: flex;
        flex-direction: column;
        padding: 0.5rem 0.875rem;
        border: 1px solid var(--border);
        border-radius: var(--radius-sm);
        background: var(--card);
        font: inherit;
        text-align: left;
        cursor: pointer;
      }

      .fin-year--active {
        border-color: var(--teal);
        background: var(--accent);
      }

      .fin-year span {
        font-size: 0.6875rem;
      }
    `,
  ],
})
export class SettingsComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly companyService = inject(CompanyService);
  private readonly fiscalService = inject(FiscalService);
  private readonly confirmService = inject(ConfirmService);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);

  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly problem = signal<ProblemDetails | null>(null);
  protected readonly years = signal<FiscalYear[]>([]);
  protected readonly periods = signal<FiscalPeriod[]>([]);
  protected readonly selectedYearId = signal<number | null>(null);

  protected readonly isAdmin = this.auth.isAdmin;
  protected readonly canClose = this.auth.canApprove;

  protected readonly form = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required]],
    legalName: ['', [Validators.required]],
    taxId: [''],
    email: [''],
    phone: [''],
    fiscalYearStartMonth: [1, [Validators.required, Validators.min(1), Validators.max(12)]],
    addressLine1: [''],
    addressLine2: [''],
    city: [''],
    region: [''],
    postalCode: [''],
    country: [''],
  });

  constructor() {
    this.loadCompany();
    this.loadYears();
  }

  protected nextYear(): number {
    const existing = this.years().map((year) => year.year);

    return existing.length === 0 ? new Date().getFullYear() : Math.max(...existing) + 1;
  }

  protected saveCompany(): void {
    this.problem.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    this.busy.set(true);

    this.companyService
      .update({
        name: raw.name,
        legalName: raw.legalName,
        taxId: raw.taxId || null,
        email: raw.email || null,
        phone: raw.phone || null,
        fiscalYearStartMonth: raw.fiscalYearStartMonth,
        addressLine1: raw.addressLine1 || null,
        addressLine2: raw.addressLine2 || null,
        city: raw.city || null,
        region: raw.region || null,
        postalCode: raw.postalCode || null,
        country: raw.country || null,
      })
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.notifications.success('Company profile saved.');
        },
        error: (error: ProblemDetails) => {
          this.busy.set(false);
          this.problem.set(error);
        },
      });
  }

  protected selectYear(fiscalYearId: number): void {
    this.selectedYearId.set(fiscalYearId);
    this.loadPeriods(fiscalYearId);
  }

  protected createNextYear(): void {
    this.fiscalService.createYear(this.nextYear()).subscribe({
      next: (year) => {
        this.notifications.success(`Fiscal year ${year.year} created with twelve periods.`);
        this.loadYears();
      },
      error: () => undefined,
    });
  }

  protected async closePeriod(period: FiscalPeriod): Promise<void> {
    const confirmed = await this.confirmService.askDestructive(
      `Close period ${period.label}?`,
      'Nothing can be posted into a closed period.',
      'Journals dated inside this period will be refused until it is reopened.',
    );

    if (!confirmed) {
      return;
    }

    this.fiscalService.closePeriod(period.id).subscribe({
      next: () => {
        this.notifications.success(`Period ${period.label} closed.`);
        this.refreshPeriods();
      },
      error: () => undefined,
    });
  }

  protected async reopenPeriod(period: FiscalPeriod): Promise<void> {
    const result = await this.confirmService.askWithReason(
      `Reopen period ${period.label}?`,
      'Reopening a closed period is unusual and is recorded in the audit trail.',
      'Reason for reopening',
    );

    if (!result.confirmed || !result.reason) {
      return;
    }

    this.fiscalService.reopenPeriod(period.id, result.reason).subscribe({
      next: () => {
        this.notifications.success(`Period ${period.label} reopened.`);
        this.refreshPeriods();
      },
      error: () => undefined,
    });
  }

  private loadCompany(): void {
    this.companyService.get().subscribe({
      next: (company) => {
        this.form.patchValue({
          name: company.name,
          legalName: company.legalName,
          taxId: company.taxId ?? '',
          email: company.email ?? '',
          phone: company.phone ?? '',
          fiscalYearStartMonth: company.fiscalYearStartMonth,
          addressLine1: company.addressLine1 ?? '',
          addressLine2: company.addressLine2 ?? '',
          city: company.city ?? '',
          region: company.region ?? '',
          postalCode: company.postalCode ?? '',
          country: company.country ?? '',
        });
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  private loadYears(): void {
    this.fiscalService.listYears().subscribe({
      next: (years) => {
        this.years.set(years);
        const firstYear = years[0];
        if (firstYear) {
          this.selectYear(firstYear.id);
        }
      },
      error: () => this.years.set([]),
    });
  }

  private loadPeriods(fiscalYearId: number): void {
    this.fiscalService.listPeriods(fiscalYearId).subscribe({
      next: (periods) => this.periods.set(periods),
      error: () => this.periods.set([]),
    });
  }

  private refreshPeriods(): void {
    const yearId = this.selectedYearId();
    if (yearId) {
      this.loadPeriods(yearId);
    }

    this.fiscalService.listYears().subscribe({
      next: (years) => this.years.set(years),
      error: () => undefined,
    });
  }
}
