import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { IconComponent } from '@shared/components/icon.component';

import { NavGroup, navGroups } from './navigation';

@Component({
  selector: 'fin-sidebar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div
      class="fin-scrim"
      [class.fin-scrim--open]="open()"
      (click)="close.emit()"
      aria-hidden="true"
    ></div>

    <aside class="fin-sidebar" [class.fin-sidebar--open]="open()" aria-label="Primary navigation">
      <div class="fin-sidebar__brand">
        <a [routerLink]="dashboardRoute" class="fin-sidebar__brand-link" (click)="close.emit()">
          <span class="fin-sidebar__mark"><fin-icon name="brand" [size]="20" /></span>
          <span class="fin-sidebar__names">
            <strong>FinOps</strong>
            <small>Cloud Finance Management</small>
          </span>
        </a>
        <button type="button" class="fin-sidebar__close" (click)="close.emit()" aria-label="Close navigation">
          <fin-icon name="close" />
        </button>
      </div>

      <nav class="fin-sidebar__nav">
        @for (group of visibleGroups(); track group.label) {
          <div class="fin-sidebar__group">
            <p class="fin-sidebar__group-label">{{ group.label }}</p>
            <ul>
              @for (item of group.items; track item.route) {
                <li>
                  <a
                    [routerLink]="item.route"
                    routerLinkActive="fin-nav-link--active"
                    [routerLinkActiveOptions]="{ exact: false }"
                    class="fin-nav-link"
                    (click)="close.emit()"
                  >
                    <fin-icon [name]="item.icon" [size]="16" />
                    <span>{{ item.label }}</span>
                    @if (item.comingSoon) {
                      <span class="fin-nav-link__soon">Soon</span>
                    }
                  </a>
                </li>
              }
            </ul>
          </div>
        }
      </nav>

      <div class="fin-sidebar__footer">
        <p class="fin-sidebar__company">{{ companyName() }}</p>
        <p>{{ periodLabel() }}</p>
      </div>
    </aside>
  `,
  styles: [
    `
      .fin-scrim {
        position: fixed;
        inset: 0;
        z-index: 30;
        background: rgb(20 45 78 / 40%);
        opacity: 0;
        pointer-events: none;
        transition: opacity 180ms ease;
      }

      .fin-scrim--open {
        opacity: 1;
        pointer-events: auto;
      }

      @media (min-width: 1024px) {
        .fin-scrim {
          display: none;
        }
      }

      .fin-sidebar {
        position: fixed;
        inset-block: 0;
        left: 0;
        z-index: 40;
        display: flex;
        width: var(--sidebar-width);
        flex-direction: column;
        background: var(--sidebar);
        color: #ffffff;
        transform: translateX(-100%);
        transition: transform 180ms ease;
      }

      .fin-sidebar--open {
        transform: translateX(0);
      }

      @media (min-width: 1024px) {
        .fin-sidebar {
          transform: translateX(0);
        }
      }

      .fin-sidebar__brand {
        display: flex;
        height: var(--topbar-height);
        flex: none;
        align-items: center;
        justify-content: space-between;
        padding: 0 1.25rem;
        border-bottom: 1px solid var(--sidebar-border);
      }

      .fin-sidebar__brand-link {
        display: flex;
        gap: 0.75rem;
        align-items: center;
        color: inherit;

        &:hover {
          text-decoration: none;
        }
      }

      .fin-sidebar__mark {
        display: grid;
        width: 2.25rem;
        height: 2.25rem;
        border-radius: var(--radius-sm);
        background: var(--teal);
        color: var(--teal-foreground);
        place-items: center;
      }

      .fin-sidebar__names {
        display: flex;
        flex-direction: column;
        line-height: 1.2;
      }

      .fin-sidebar__names strong {
        font-size: 1rem;
      }

      .fin-sidebar__names small {
        color: rgb(255 255 255 / 70%);
        font-size: 0.6875rem;
      }

      .fin-sidebar__close {
        border: none;
        background: none;
        color: rgb(255 255 255 / 75%);
        cursor: pointer;
      }

      @media (min-width: 1024px) {
        .fin-sidebar__close {
          display: none;
        }
      }

      .fin-sidebar__nav {
        flex: 1;
        padding: 1rem 0.75rem;
        overflow-y: auto;
      }

      .fin-sidebar__group + .fin-sidebar__group {
        margin-top: 1rem;
      }

      /* 60% opacity keeps this label above the 4.5:1 contrast minimum on the navy sidebar. */
      .fin-sidebar__group-label {
        margin: 0 0 0.375rem;
        padding: 0 0.75rem;
        color: rgb(255 255 255 / 60%);
        font-size: 0.6875rem;
        font-weight: 600;
        letter-spacing: 0.06em;
        text-transform: uppercase;
      }

      .fin-sidebar__nav ul {
        display: flex;
        flex-direction: column;
        gap: 0.125rem;
        margin: 0;
        padding: 0;
        list-style: none;
      }

      .fin-nav-link {
        display: flex;
        gap: 0.75rem;
        align-items: center;
        padding: 0.5rem 0.75rem;
        border-radius: var(--radius-sm);
        color: rgb(255 255 255 / 88%);
        font-size: 0.8125rem;
        font-weight: 500;

        &:hover {
          background: var(--sidebar-accent);
          color: #ffffff;
          text-decoration: none;
        }
      }

      .fin-nav-link--active {
        background: var(--teal);
        color: #ffffff;
      }

      .fin-nav-link__soon {
        margin-left: auto;
        padding: 0.0625rem 0.3125rem;
        border-radius: var(--radius-pill);
        background: rgb(255 255 255 / 15%);
        font-size: 0.625rem;
        font-weight: 600;
      }

      .fin-sidebar__footer {
        flex: none;
        padding: 1rem 1.25rem;
        border-top: 1px solid var(--sidebar-border);
        color: rgb(255 255 255 / 70%);
        font-size: 0.75rem;

        p {
          margin: 0;
        }
      }

      .fin-sidebar__company {
        color: rgb(255 255 255 / 90%);
        font-weight: 500;
      }
    `,
  ],
})
export class SidebarComponent {
  private readonly auth = inject(AuthService);

  readonly open = input(false);
  readonly companyName = input('FinOps');
  readonly periodLabel = input('');

  readonly close = output<void>();

  protected readonly dashboardRoute = AppRoutes.dashboard;

  /** Items the signed-in user may open; the API enforces the same boundary. */
  protected readonly visibleGroups = computed<NavGroup[]>(() =>
    navGroups
      .map((group) => ({
        label: group.label,
        items: group.items.filter((item) => this.auth.hasAnyRole(item.roles)),
      }))
      .filter((group) => group.items.length > 0),
  );
}
