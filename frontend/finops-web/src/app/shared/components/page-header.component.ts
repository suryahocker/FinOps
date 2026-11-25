import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

import { AppRoutes } from '@core/constants/app-routes';

/** Page title plus breadcrumb, so every screen announces itself the same way. */
@Component({
  selector: 'fin-page-header',
  standalone: true,
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="fin-page-header">
      <div>
        <nav aria-label="Breadcrumb">
          <ol class="fin-breadcrumb">
            <li><a [routerLink]="dashboardRoute">Home</a></li>
            @for (crumb of trail(); track crumb) {
              <li aria-hidden="true">/</li>
              <li>{{ crumb }}</li>
            }
          </ol>
        </nav>
        <h1>{{ heading() }}</h1>
        @if (subheading()) {
          <p class="fin-page-header__sub">{{ subheading() }}</p>
        }
      </div>
      <div class="fin-page-header__actions">
        <ng-content select="[headerActions]" />
      </div>
    </div>
  `,
  styles: [
    `
      .fin-page-header {
        display: flex;
        flex-wrap: wrap;
        gap: 1rem;
        align-items: flex-end;
        justify-content: space-between;
        margin-bottom: 1.25rem;
      }

      h1 {
        margin-top: 0.25rem;
        font-size: 1.25rem;
      }

      .fin-page-header__sub {
        margin: 0.25rem 0 0;
        color: var(--muted-foreground);
        font-size: 0.8125rem;
      }

      .fin-breadcrumb {
        display: flex;
        gap: 0.375rem;
        margin: 0;
        padding: 0;
        color: var(--muted-foreground);
        font-size: 0.75rem;
        list-style: none;
      }

      .fin-page-header__actions {
        display: flex;
        flex-wrap: wrap;
        gap: 0.5rem;
      }
    `,
  ],
})
export class PageHeaderComponent {
  readonly heading = input.required<string>();
  readonly subheading = input<string>('');
  readonly trail = input<string[]>([]);

  protected readonly dashboardRoute = AppRoutes.dashboard;
}
