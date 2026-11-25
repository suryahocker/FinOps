import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

import { AppRoutes } from '@core/constants/app-routes';
import { PanelComponent } from '@shared/components/panel.component';

@Component({
  selector: 'fin-not-found',
  standalone: true,
  imports: [RouterLink, PanelComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-panel>
      <div class="fin-notfound">
        <h2>That page does not exist</h2>
        <p class="fin-muted">The link may be out of date, or the record may have been removed.</p>
        <a class="fin-btn fin-btn--navy" [routerLink]="dashboardRoute">Back to dashboard</a>
      </div>
    </fin-panel>
  `,
  styles: [
    `
      .fin-notfound {
        display: flex;
        flex-direction: column;
        gap: 0.625rem;
        align-items: center;
        padding: 3rem 1rem;
        text-align: center;
      }

      .fin-notfound p {
        margin: 0;
      }
    `,
  ],
})
export class NotFoundComponent {
  protected readonly dashboardRoute = AppRoutes.dashboard;
}
