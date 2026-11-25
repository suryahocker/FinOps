import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { CompanyService } from '@features/admin/company.service';
import { FiscalService } from '@features/admin/fiscal.service';
import { LoadingService } from '@core/interceptors/loading.interceptor';
import { ConfirmDialogComponent } from '@shared/components/confirm-dialog.component';

import { SidebarComponent } from './sidebar.component';
import { TopbarComponent } from './topbar.component';

/**
 * The authenticated application frame: sidebar, top bar, routed content, plus the single dialog
 * host. The company name and open period are loaded once here rather than per screen.
 */
@Component({
  selector: 'fin-shell',
  standalone: true,
  imports: [RouterOutlet, SidebarComponent, TopbarComponent, ConfirmDialogComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="fin-shell">
      <fin-sidebar
        [open]="sidebarOpen()"
        [companyName]="companyName()"
        [periodLabel]="periodLabel()"
        (close)="sidebarOpen.set(false)"
      />

      <div class="fin-shell__main">
        <fin-topbar (openSidebar)="sidebarOpen.set(true)" />

        @if (loading.isLoading()) {
          <div class="fin-progress" role="progressbar" aria-label="Loading"></div>
        }

        <main class="fin-shell__content">
          <div class="fin-shell__inner">
            <router-outlet />
          </div>
        </main>
      </div>
    </div>

    <fin-confirm-dialog />
  `,
  styles: [
    `
      .fin-shell {
        min-height: 100dvh;
        background: var(--background);
      }

      .fin-shell__main {
        display: flex;
        min-height: 100dvh;
        flex-direction: column;
      }

      @media (min-width: 1024px) {
        .fin-shell__main {
          padding-left: var(--sidebar-width);
        }
      }

      .fin-shell__content {
        flex: 1;
        padding: 1.5rem 1rem;
      }

      @media (min-width: 768px) {
        .fin-shell__content {
          padding: 1.5rem;
        }
      }

      .fin-shell__inner {
        max-width: var(--content-max-width);
        margin: 0 auto;
      }

      .fin-progress {
        height: 2px;
        background: linear-gradient(90deg, var(--teal), var(--info), var(--teal));
        background-size: 200% 100%;
        animation: fin-progress 1.1s linear infinite;
      }

      @keyframes fin-progress {
        from {
          background-position: 200% 0;
        }

        to {
          background-position: 0 0;
        }
      }
    `,
  ],
})
export class ShellComponent {
  private readonly companyService = inject(CompanyService);
  private readonly fiscalService = inject(FiscalService);

  protected readonly loading = inject(LoadingService);
  protected readonly sidebarOpen = signal(false);
  protected readonly companyName = signal('FinOps');
  protected readonly periodLabel = signal('');

  constructor() {
    this.companyService.get().subscribe({
      next: (company) => this.companyName.set(company.name),
      error: () => this.companyName.set('FinOps'),
    });

    this.fiscalService.getCurrentPeriod().subscribe({
      next: (period) =>
        this.periodLabel.set(
          period ? `Period ${period.label} ${period.status === 0 ? 'open' : 'closed'}` : 'No open period',
        ),
      error: () => this.periodLabel.set(''),
    });
  }
}
