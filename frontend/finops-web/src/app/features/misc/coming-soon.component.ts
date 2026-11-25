import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';

import { AppRoutes } from '@core/constants/app-routes';
import { navGroups } from '../../layout/navigation';
import { IconComponent } from '@shared/components/icon.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';

/**
 * Honest placeholder for the modules that are planned but not built. It states what the module
 * will do rather than implying it already works.
 */
@Component({
  selector: 'fin-coming-soon',
  standalone: true,
  imports: [RouterLink, PageHeaderComponent, PanelComponent, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header [heading]="label" [trail]="[label]" />

    <fin-panel>
      <div class="fin-soon">
        <span class="fin-soon__icon"><fin-icon name="chevron-right" [size]="22" /></span>
        <h2>{{ label }} is not built yet</h2>
        <p class="fin-muted">
          This module is planned for a later phase. Accounting, the general ledger and the three
          financial reports are available today.
        </p>
        <a class="fin-btn fin-btn--navy" [routerLink]="dashboardRoute">Back to dashboard</a>
      </div>
    </fin-panel>
  `,
  styles: [
    `
      .fin-soon {
        display: flex;
        flex-direction: column;
        gap: 0.625rem;
        align-items: center;
        padding: 3rem 1rem;
        text-align: center;
      }

      .fin-soon__icon {
        display: grid;
        width: 3rem;
        height: 3rem;
        border-radius: var(--radius);
        background: var(--accent);
        color: var(--teal);
        place-items: center;
      }

      .fin-soon p {
        max-width: 30rem;
        margin: 0;
        font-size: 0.875rem;
      }
    `,
  ],
})
export class ComingSoonComponent {
  private readonly route = inject(ActivatedRoute);

  protected readonly dashboardRoute = AppRoutes.dashboard;

  protected readonly label = this.resolveLabel();

  private resolveLabel(): string {
    const path = '/' + (this.route.snapshot.url[0]?.path ?? '');
    const item = navGroups.flatMap((group) => group.items).find((candidate) => candidate.route === path);

    return item?.label ?? 'This module';
  }
}
