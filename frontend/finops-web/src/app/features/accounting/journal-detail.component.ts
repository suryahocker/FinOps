import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { JournalSource, JournalStatus, journalSourceLabels } from '@core/models/enums';
import { ProblemDetails } from '@core/models/problem-details';
import { ConfirmService } from '@core/services/confirm.service';
import { NotificationService } from '@core/services/notification.service';
import { IconComponent } from '@shared/components/icon.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';
import { StatusBadgeComponent } from '@shared/components/status-badge.component';
import { ErrorStateComponent, LoadingStateComponent } from '@shared/components/state-views.component';
import { AccountingDatePipe } from '@shared/pipes/accounting-date.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';
import { TimestampPipe } from '@shared/pipes/timestamp.pipe';

import { JournalAuditEntry, JournalDetail } from './journal.models';
import { JournalService } from './journal.service';

/**
 * Journal detail and the five lifecycle commands. Every command is confirmed, every irreversible
 * one is confirmed loudly, and rejection and reversal both capture a reason.
 */
@Component({
  selector: 'fin-journal-detail',
  standalone: true,
  imports: [
    RouterLink,
    PageHeaderComponent,
    PanelComponent,
    StatusBadgeComponent,
    LoadingStateComponent,
    ErrorStateComponent,
    IconComponent,
    MoneyPipe,
    AccountingDatePipe,
    TimestampPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let entry = journal();

    @if (loading()) {
      <fin-loading-state />
    } @else if (failure()) {
      <fin-error-state [message]="failure()!" (retry)="load()" />
    } @else if (entry) {
      <fin-page-header
        [heading]="entry.journalNumber"
        [trail]="['Journal Entries', entry.journalNumber]"
        [subheading]="entry.description"
      >
        <div headerActions class="fin-actions">
          <fin-status-badge [status]="entry.status" />

          @if (canEditDraft(entry)) {
            <a class="fin-btn fin-btn--sm" [routerLink]="editRoute(entry.id)">Edit</a>
            <button type="button" class="fin-btn fin-btn--sm fin-btn--navy" (click)="submit(entry)">
              Submit for approval
            </button>
          }

          @if (canApproveEntry(entry)) {
            <button type="button" class="fin-btn fin-btn--sm fin-btn--success" (click)="approve(entry)">
              <fin-icon name="check" [size]="14" /> Approve
            </button>
            <button type="button" class="fin-btn fin-btn--sm fin-btn--danger" (click)="reject(entry)">
              <fin-icon name="cross" [size]="14" /> Reject
            </button>
          }

          @if (canPost(entry)) {
            <button type="button" class="fin-btn fin-btn--sm fin-btn--navy" (click)="post(entry)">
              Post to ledger
            </button>
          }

          @if (canReverse(entry)) {
            <button type="button" class="fin-btn fin-btn--sm fin-btn--danger" (click)="reverse(entry)">
              Reverse
            </button>
          }
        </div>
      </fin-page-header>

      @if (entry.status === statuses.Submitted && !canApproveEntry(entry)) {
        <p class="fin-notice">
          You submitted this entry, so another authorised user must approve it.
        </p>
      }

      @if (entry.rejectionReason) {
        <p class="fin-notice fin-notice--warn">
          Returned to draft: {{ entry.rejectionReason }}
        </p>
      }

      @if (entry.reversedByJournalNumber) {
        <p class="fin-notice">
          Reversed by
          <a [routerLink]="detailRoute(entry.reversedByJournalId!)">{{ entry.reversedByJournalNumber }}</a>.
        </p>
      }

      @if (entry.reversalOfJournalNumber) {
        <p class="fin-notice">
          This is the reversal of
          <a [routerLink]="detailRoute(entry.reversalOfJournalId!)">{{ entry.reversalOfJournalNumber }}</a>.
        </p>
      }

      <div class="fin-detail">
        <fin-panel title="Lines" [flush]="true">
          <div class="fin-table-wrap">
            <table class="fin-table fin-table--total">
              <thead>
                <tr>
                  <th scope="col">#</th>
                  <th scope="col">Account</th>
                  <th scope="col">Description</th>
                  <th scope="col" class="fin-numeric">Debit</th>
                  <th scope="col" class="fin-numeric">Credit</th>
                </tr>
              </thead>
              <tbody>
                @for (line of entry.lines; track line.id) {
                  <tr>
                    <td class="fin-muted">{{ line.lineNumber }}</td>
                    <td>
                      <span class="fin-mono">{{ line.accountCode }}</span> {{ line.accountName }}
                    </td>
                    <td>{{ line.description ?? '-' }}</td>
                    <td class="fin-numeric">{{ line.debit | finMoney: { blankWhenZero: true } }}</td>
                    <td class="fin-numeric">{{ line.credit | finMoney: { blankWhenZero: true } }}</td>
                  </tr>
                }
              </tbody>
              <tfoot>
                <tr>
                  <td colspan="3">Totals</td>
                  <td class="fin-numeric">{{ entry.totalDebit | finMoney }}</td>
                  <td class="fin-numeric">{{ entry.totalCredit | finMoney }}</td>
                </tr>
              </tfoot>
            </table>
          </div>
        </fin-panel>

        <div class="fin-detail__side">
          <fin-panel title="Details">
            <dl class="fin-dl">
              <dt>Date</dt>
              <dd>{{ entry.journalDate | finDate }}</dd>
              <dt>Period</dt>
              <dd>
                {{ entry.periodLabel }}
                <span class="fin-muted">({{ entry.periodIsOpen ? 'open' : 'closed' }})</span>
              </dd>
              <dt>Reference</dt>
              <dd>{{ entry.reference ?? '-' }}</dd>
              <dt>Source</dt>
              <dd>{{ sourceLabel(entry.source) }}</dd>
              <dt>Created</dt>
              <dd>{{ entry.createdByName ?? '-' }}<br /><span class="fin-muted">{{ entry.createdAtUtc | finTimestamp }}</span></dd>
              @if (entry.submittedByName) {
                <dt>Submitted</dt>
                <dd>{{ entry.submittedByName }}<br /><span class="fin-muted">{{ entry.submittedAtUtc | finTimestamp }}</span></dd>
              }
              @if (entry.approvedByName) {
                <dt>Approved</dt>
                <dd>{{ entry.approvedByName }}<br /><span class="fin-muted">{{ entry.approvedAtUtc | finTimestamp }}</span></dd>
              }
              @if (entry.postedByName) {
                <dt>Posted</dt>
                <dd>{{ entry.postedByName }}<br /><span class="fin-muted">{{ entry.postedAtUtc | finTimestamp }}</span></dd>
              }
            </dl>
          </fin-panel>

          <fin-panel title="Audit trail" description="Every action recorded against this entry">
            @if (auditTrail().length === 0) {
              <p class="fin-muted">No audit entries yet.</p>
            } @else {
              <ol class="fin-timeline">
                @for (item of auditTrail(); track item.id) {
                  <li>
                    <strong>{{ item.action }}</strong>
                    <span class="fin-muted">{{ item.userName }} - {{ item.timestampUtc | finTimestamp }}</span>
                    @if (item.details) {
                      <p class="fin-timeline__detail">{{ item.details }}</p>
                    }
                  </li>
                }
              </ol>
            }
          </fin-panel>
        </div>
      </div>
    }
  `,
  styles: [
    `
      .fin-actions {
        display: flex;
        flex-wrap: wrap;
        gap: 0.375rem;
        align-items: center;
      }

      .fin-notice {
        margin: 0 0 1rem;
        padding: 0.625rem 0.875rem;
        border: 1px solid var(--border);
        border-left: 3px solid var(--info);
        border-radius: var(--radius-sm);
        background: var(--card);
        font-size: 0.8125rem;
      }

      .fin-notice--warn {
        border-left-color: var(--pending);
      }

      .fin-detail {
        display: grid;
        gap: 1.5rem;
      }

      @media (min-width: 1280px) {
        .fin-detail {
          grid-template-columns: 2fr 1fr;
          align-items: start;
        }
      }

      .fin-detail__side {
        display: flex;
        flex-direction: column;
        gap: 1.5rem;
      }

      .fin-dl {
        display: grid;
        gap: 0.5rem 1rem;
        margin: 0;
        font-size: 0.8125rem;
        grid-template-columns: auto 1fr;
      }

      .fin-dl dt {
        color: var(--muted-foreground);
      }

      .fin-dl dd {
        margin: 0;
      }

      .fin-timeline {
        display: flex;
        flex-direction: column;
        gap: 0.75rem;
        margin: 0;
        padding: 0;
        list-style: none;
      }

      .fin-timeline li {
        display: flex;
        flex-direction: column;
        padding-left: 0.75rem;
        border-left: 2px solid var(--border);
        font-size: 0.8125rem;
      }

      .fin-timeline__detail {
        margin: 0.25rem 0 0;
        color: var(--muted-foreground);
        font-size: 0.75rem;
      }
    `,
  ],
})
export class JournalDetailComponent implements OnInit {
  private readonly journalService = inject(JournalService);
  private readonly confirmService = inject(ConfirmService);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly journal = signal<JournalDetail | null>(null);
  protected readonly auditTrail = signal<JournalAuditEntry[]>([]);
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);
  protected readonly statuses = JournalStatus;

  private readonly currentUserName = computed(() => this.auth.currentUser()?.fullName ?? '');

  /** The required route input is only available once bindings have been applied. */
  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    const journalId = Number(this.id());
    if (Number.isNaN(journalId)) {
      this.failure.set('That journal reference is not valid.');
      this.loading.set(false);
      return;
    }

    this.loading.set(true);
    this.failure.set(null);

    this.journalService.get(journalId).subscribe({
      next: (entry) => {
        this.journal.set(entry);
        this.loading.set(false);
        this.loadAuditTrail(journalId);
      },
      error: (error: ProblemDetails) => {
        this.failure.set(error.title);
        this.loading.set(false);
      },
    });
  }

  protected canEditDraft(entry: JournalDetail): boolean {
    return (
      entry.status === JournalStatus.Draft &&
      entry.source === JournalSource.Manual &&
      this.auth.canEnterTransactions()
    );
  }

  /** The server refuses self-approval; the button is hidden for the same reason. */
  protected canApproveEntry(entry: JournalDetail): boolean {
    if (entry.status !== JournalStatus.Submitted || !this.auth.canApprove()) {
      return false;
    }

    const me = this.currentUserName();

    return entry.submittedByName !== me && entry.createdByName !== me;
  }

  protected canPost(entry: JournalDetail): boolean {
    return entry.status === JournalStatus.Approved && this.auth.canApprove();
  }

  protected canReverse(entry: JournalDetail): boolean {
    return entry.status === JournalStatus.Posted && !entry.reversedByJournalId && this.auth.canApprove();
  }

  protected sourceLabel(source: JournalSource): string {
    return journalSourceLabels[source];
  }

  protected editRoute(id: number): string {
    return AppRoutes.journalEdit(id);
  }

  protected detailRoute(id: number): string {
    return AppRoutes.journalDetail(id);
  }

  protected async submit(entry: JournalDetail): Promise<void> {
    if (!entry.isBalanced) {
      this.notifications.warn('Debits must equal credits before this entry can be submitted.');
      return;
    }

    const confirmed = await this.confirmService.askDestructive(
      `Submit ${entry.journalNumber} for approval?`,
      'The entry locks for editing until it is approved or returned to draft.',
    );

    if (confirmed) {
      this.run(this.journalService.submit(entry.id, entry.rowVersion), 'submitted for approval');
    }
  }

  protected async approve(entry: JournalDetail): Promise<void> {
    const confirmed = await this.confirmService.askDestructive(
      `Approve ${entry.journalNumber}?`,
      `This approves ${entry.totalDebit.toFixed(2)} for posting to the general ledger.`,
    );

    if (confirmed) {
      this.run(this.journalService.approve(entry.id, entry.rowVersion), 'approved');
    }
  }

  protected async reject(entry: JournalDetail): Promise<void> {
    const result = await this.confirmService.askWithReason(
      `Reject ${entry.journalNumber}?`,
      'The entry returns to draft so the submitter can correct it.',
    );

    if (result.confirmed && result.reason) {
      this.run(
        this.journalService.reject(entry.id, result.reason, entry.rowVersion),
        'returned to draft',
      );
    }
  }

  protected async post(entry: JournalDetail): Promise<void> {
    const confirmed = await this.confirmService.askDestructive(
      `Post ${entry.journalNumber} to the ledger?`,
      `${entry.totalDebit.toFixed(2)} will be written to the general ledger in period ${entry.periodLabel}.`,
      'Posting cannot be undone. A posted entry can only be corrected by a reversal.',
    );

    if (confirmed) {
      this.run(this.journalService.post(entry.id, entry.rowVersion), 'posted to the ledger');
    }
  }

  protected async reverse(entry: JournalDetail): Promise<void> {
    const result = await this.confirmService.ask({
      title: `Reverse ${entry.journalNumber}?`,
      message:
        'A new journal is created with the debits and credits swapped, posted immediately and linked to this one.',
      warning: 'The original entry is never edited. Both entries remain in the ledger.',
      severity: 'danger',
      confirmLabel: 'Create reversal',
      requireReason: true,
      reasonLabel: 'Reason for the reversal',
      requireDate: true,
      dateLabel: 'Reversal date',
      defaultDate: new Date().toISOString().slice(0, 10),
    });

    if (!result.confirmed || !result.reason || !result.date) {
      return;
    }

    this.journalService
      .reverse(entry.id, result.date, result.reason, entry.rowVersion)
      .subscribe({
        next: (reversal) => {
          this.notifications.success(`${entry.journalNumber} reversed by ${reversal.journalNumber}.`);
          void this.router.navigateByUrl(AppRoutes.journalDetail(reversal.id));
        },
        error: () => undefined,
      });
  }

  private run(command: ReturnType<JournalService['submit']>, pastTense: string): void {
    command.subscribe({
      next: (entry) => {
        this.journal.set(entry);
        this.notifications.success(`${entry.journalNumber} ${pastTense}.`);
        this.loadAuditTrail(entry.id);
      },
      error: () => this.load(),
    });
  }

  private loadAuditTrail(journalId: number): void {
    this.journalService.auditTrail(journalId).subscribe({
      next: (entries) => this.auditTrail.set(entries),
      error: () => this.auditTrail.set([]),
    });
  }
}
