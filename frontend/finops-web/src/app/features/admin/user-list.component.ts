import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';

import { AuthService } from '@core/auth/auth.service';
import { RoleName, allRoles } from '@core/constants/roles';
import { PagedResult, emptyPage } from '@core/models/paged-result';
import { ProblemDetails } from '@core/models/problem-details';
import { ConfirmService } from '@core/services/confirm.service';
import { NotificationService } from '@core/services/notification.service';
import { FieldErrorsComponent } from '@shared/components/field-errors.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PaginatorComponent } from '@shared/components/paginator.component';
import { PanelComponent } from '@shared/components/panel.component';
import { StatusBadgeComponent } from '@shared/components/status-badge.component';
import {
  EmptyStateComponent,
  ErrorStateComponent,
  LoadingStateComponent,
} from '@shared/components/state-views.component';
import { TimestampPipe } from '@shared/pipes/timestamp.pipe';

import { User } from './admin.models';
import { UserService } from './user.service';

/**
 * User administration. The password reset here is what replaces a forgot-password flow
 * (decision A-1).
 */
@Component({
  selector: 'fin-user-list',
  standalone: true,
  imports: [
    FormsModule,
    ReactiveFormsModule,
    PageHeaderComponent,
    PanelComponent,
    PaginatorComponent,
    StatusBadgeComponent,
    LoadingStateComponent,
    EmptyStateComponent,
    ErrorStateComponent,
    FieldErrorsComponent,
    TimestampPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header heading="User Management" [trail]="['User Management']">
      <button headerActions type="button" class="fin-btn fin-btn--primary" (click)="showCreate.set(!showCreate())">
        {{ showCreate() ? 'Close form' : 'New user' }}
      </button>
    </fin-page-header>

    @if (showCreate()) {
      <fin-panel title="New user" description="The user signs in with the email address below.">
        <form [formGroup]="createForm" (ngSubmit)="create()" novalidate>
          <div class="fin-form-grid">
            <div class="fin-field">
              <label for="email">Email address</label>
              <input id="email" class="fin-input" type="email" formControlName="email" />
              <fin-field-errors [problem]="problem()" field="email" />
            </div>
            <div class="fin-field">
              <label for="fullName">Full name</label>
              <input id="fullName" class="fin-input" formControlName="fullName" />
              <fin-field-errors [problem]="problem()" field="fullName" />
            </div>
            <div class="fin-field">
              <label for="password">Initial password</label>
              <input id="password" class="fin-input" type="text" formControlName="password" />
              <p class="fin-field__hint">
                At least 8 characters with upper case, lower case and a digit.
              </p>
              <fin-field-errors [problem]="problem()" field="password" />
            </div>
            <div class="fin-field">
              <label for="role">Role</label>
              <select id="role" class="fin-select" formControlName="role">
                @for (role of roles; track role) {
                  <option [ngValue]="role">{{ role }}</option>
                }
              </select>
              <fin-field-errors [problem]="problem()" field="roles" />
            </div>
          </div>
          <div class="fin-form-actions">
            <button type="submit" class="fin-btn fin-btn--primary" [disabled]="busy()">Create user</button>
          </div>
        </form>
      </fin-panel>
    }

    <fin-panel [flush]="true">
      <div class="fin-filters fin-filters--padded">
        <div class="fin-field">
          <label for="search">Search</label>
          <input
            id="search"
            class="fin-input"
            type="search"
            placeholder="Name or email"
            [(ngModel)]="search"
            (keyup.enter)="applyFilters()"
          />
        </div>
        <div class="fin-field">
          <label for="status">Status</label>
          <select id="status" class="fin-select" [(ngModel)]="activeFilter" (change)="applyFilters()">
            <option [ngValue]="null">All</option>
            <option [ngValue]="true">Active</option>
            <option [ngValue]="false">Inactive</option>
          </select>
        </div>
        <button type="button" class="fin-btn" (click)="applyFilters()">Apply</button>
      </div>

      @if (loading()) {
        <fin-loading-state message="Loading users..." />
      } @else if (failure()) {
        <fin-error-state [message]="failure()!" (retry)="load()" />
      } @else if (page().items.length === 0) {
        <fin-empty-state title="No users match these filters" />
      } @else {
        <div class="fin-table-wrap">
          <table class="fin-table">
            <thead>
              <tr>
                <th scope="col">Name</th>
                <th scope="col">Email</th>
                <th scope="col">Roles</th>
                <th scope="col">Last sign-in</th>
                <th scope="col">Status</th>
                <th scope="col"><span class="fin-visually-hidden">Actions</span></th>
              </tr>
            </thead>
            <tbody>
              @for (user of page().items; track user.id) {
                <tr>
                  <td>{{ user.fullName }}</td>
                  <td class="fin-muted">{{ user.email }}</td>
                  <td>
                    <select
                      class="fin-select fin-role-select"
                      [value]="user.roles[0] ?? ''"
                      (change)="changeRole(user, $any($event.target).value)"
                      [attr.aria-label]="'Role for ' + user.fullName"
                    >
                      @for (role of roles; track role) {
                        <option [value]="role">{{ role }}</option>
                      }
                    </select>
                  </td>
                  <td class="fin-muted">{{ user.lastLoginAtUtc | finTimestamp }}</td>
                  <td>
                    <fin-status-badge
                      [text]="user.isActive ? 'Active' : 'Inactive'"
                      [toneOverride]="user.isActive ? 'success' : 'neutral'"
                    />
                  </td>
                  <td>
                    <div class="fin-table__actions">
                      <button type="button" class="fin-btn fin-btn--sm" (click)="resetPassword(user)">
                        Reset password
                      </button>
                      <button
                        type="button"
                        class="fin-btn fin-btn--sm"
                        [class.fin-btn--danger]="user.isActive"
                        [disabled]="user.id === currentUserId()"
                        (click)="toggleActive(user)"
                      >
                        {{ user.isActive ? 'Deactivate' : 'Activate' }}
                      </button>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        <fin-paginator
          [page]="page().page"
          [pageSize]="page().pageSize"
          [totalCount]="page().totalCount"
          [totalPages]="page().totalPages"
          (pageChange)="goToPage($event)"
          (pageSizeChange)="changePageSize($event)"
        />
      }
    </fin-panel>
  `,
  styles: [
    `
      .fin-filters--padded {
        padding: 1rem 1.25rem;
        border-bottom: 1px solid var(--border);
        margin-bottom: 0;
      }

      fin-panel {
        display: block;
        margin-bottom: 1.5rem;
      }

      .fin-role-select {
        width: auto;
        padding: 0.25rem 0.375rem;
        font-size: 0.75rem;
      }
    `,
  ],
})
export class UserListComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly userService = inject(UserService);
  private readonly confirmService = inject(ConfirmService);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);

  protected readonly page = signal<PagedResult<User>>(emptyPage<User>());
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly showCreate = signal(false);
  protected readonly problem = signal<ProblemDetails | null>(null);
  protected readonly roles = allRoles;

  protected search = '';
  protected activeFilter: boolean | null = null;

  private currentPage = 1;
  private currentPageSize = 25;

  protected readonly createForm = this.formBuilder.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    fullName: ['', [Validators.required]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    role: ['Accountant' as RoleName, [Validators.required]],
  });

  constructor() {
    this.load();
  }

  protected currentUserId(): string {
    return this.auth.currentUser()?.id ?? '';
  }

  protected load(): void {
    this.loading.set(true);
    this.failure.set(null);

    this.userService
      .list({
        page: this.currentPage,
        pageSize: this.currentPageSize,
        search: this.search,
        isActive: this.activeFilter,
      })
      .subscribe({
        next: (result) => {
          this.page.set(result);
          this.loading.set(false);
        },
        error: (error: ProblemDetails) => {
          this.failure.set(error.title);
          this.loading.set(false);
        },
      });
  }

  protected applyFilters(): void {
    this.currentPage = 1;
    this.load();
  }

  protected goToPage(page: number): void {
    this.currentPage = page;
    this.load();
  }

  protected changePageSize(pageSize: number): void {
    this.currentPageSize = pageSize;
    this.currentPage = 1;
    this.load();
  }

  protected create(): void {
    this.problem.set(null);

    if (this.createForm.invalid) {
      this.createForm.markAllAsTouched();
      return;
    }

    const raw = this.createForm.getRawValue();
    this.busy.set(true);

    this.userService
      .create({
        email: raw.email.trim(),
        fullName: raw.fullName.trim(),
        password: raw.password,
        roles: [raw.role],
      })
      .subscribe({
        next: (user) => {
          this.busy.set(false);
          this.notifications.success(`${user.email} created.`);
          this.createForm.reset({ role: 'Accountant' as RoleName });
          this.showCreate.set(false);
          this.load();
        },
        error: (error: ProblemDetails) => {
          this.busy.set(false);
          this.problem.set(error);
        },
      });
  }

  protected changeRole(user: User, role: string): void {
    if (!role || user.roles[0] === role) {
      return;
    }

    this.userService.setRoles(user.id, [role as RoleName]).subscribe({
      next: () => {
        this.notifications.success(`${user.fullName} is now ${role}.`);
        this.load();
      },
      error: () => this.load(),
    });
  }

  protected async toggleActive(user: User): Promise<void> {
    if (user.isActive) {
      const confirmed = await this.confirmService.askDestructive(
        `Deactivate ${user.fullName}?`,
        'They lose access immediately. Everything they recorded is kept for audit.',
      );

      if (!confirmed) {
        return;
      }
    }

    this.userService.setActive(user.id, !user.isActive).subscribe({
      next: () => {
        this.notifications.success(
          `${user.fullName} ${user.isActive ? 'deactivated' : 'activated'}.`,
        );
        this.load();
      },
      error: () => undefined,
    });
  }

  protected async resetPassword(user: User): Promise<void> {
    const result = await this.confirmService.ask({
      title: `Reset the password for ${user.fullName}?`,
      message: 'Type the temporary password you will give them. They can change it after signing in.',
      requireReason: true,
      reasonLabel: 'Temporary password',
      confirmLabel: 'Reset password',
      severity: 'warning',
    });

    if (!result.confirmed || !result.reason) {
      return;
    }

    this.userService.resetPassword(user.id, result.reason).subscribe({
      next: () => this.notifications.success(`Password reset for ${user.email}.`),
      error: () => undefined,
    });
  }
}
