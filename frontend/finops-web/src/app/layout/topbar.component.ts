import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { IconComponent } from '@shared/components/icon.component';

@Component({
  selector: 'fin-topbar',
  standalone: true,
  imports: [RouterLink, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="fin-topbar">
      <button
        type="button"
        class="fin-topbar__menu"
        (click)="openSidebar.emit()"
        aria-label="Open navigation"
        aria-controls="fin-sidebar"
      >
        <fin-icon name="menu" [size]="20" />
      </button>

      <p class="fin-topbar__title">{{ title() }}</p>

      <div class="fin-topbar__spacer"></div>

      <time class="fin-topbar__date">{{ today }}</time>

      <div class="fin-topbar__user">
        <button
          type="button"
          class="fin-topbar__trigger"
          (click)="menuOpen.set(!menuOpen())"
          [attr.aria-expanded]="menuOpen()"
          aria-haspopup="menu"
        >
          <span class="fin-avatar">{{ initials() }}</span>
          <span class="fin-topbar__identity">
            <strong>{{ user()?.fullName }}</strong>
            <small>{{ roleLabel() }}</small>
          </span>
        </button>

        @if (menuOpen()) {
          <div class="fin-menu" role="menu">
            <p class="fin-menu__header">
              <strong>{{ user()?.fullName }}</strong>
              <small>{{ user()?.email }}</small>
            </p>
            <a class="fin-menu__item" [routerLink]="changePasswordRoute" (click)="menuOpen.set(false)">
              Change password
            </a>
            <button type="button" class="fin-menu__item fin-menu__item--danger" (click)="signOut()">
              <fin-icon name="logout" [size]="15" /> Sign out
            </button>
          </div>
        }
      </div>
    </header>
  `,
  styles: [
    `
      .fin-topbar {
        position: sticky;
        top: 0;
        z-index: 20;
        display: flex;
        height: var(--topbar-height);
        gap: 1rem;
        align-items: center;
        padding: 0 1rem;
        border-bottom: 1px solid var(--border);
        background: var(--card);
      }

      @media (min-width: 768px) {
        .fin-topbar {
          padding: 0 1.5rem;
        }
      }

      .fin-topbar__menu {
        display: inline-flex;
        padding: 0.5rem;
        border: none;
        border-radius: var(--radius-sm);
        background: none;
        color: var(--foreground);
        cursor: pointer;
      }

      @media (min-width: 1024px) {
        .fin-topbar__menu {
          display: none;
        }
      }

      .fin-topbar__title {
        margin: 0;
        overflow: hidden;
        color: var(--navy);
        font-size: 1rem;
        font-weight: 600;
        text-overflow: ellipsis;
        white-space: nowrap;
      }

      .fin-topbar__spacer {
        flex: 1;
      }

      .fin-topbar__date {
        display: none;
        padding: 0.3125rem 0.625rem;
        border: 1px solid var(--border);
        border-radius: var(--radius-sm);
        color: var(--foreground);
        font-size: 0.75rem;
        font-weight: 500;
      }

      @media (min-width: 1280px) {
        .fin-topbar__date {
          display: inline-block;
        }
      }

      .fin-topbar__user {
        position: relative;
      }

      .fin-topbar__trigger {
        display: flex;
        gap: 0.5rem;
        align-items: center;
        padding: 0.25rem 0.5rem 0.25rem 0.25rem;
        border: none;
        border-radius: var(--radius-sm);
        background: none;
        cursor: pointer;

        &:hover {
          background: var(--muted);
        }
      }

      .fin-avatar {
        display: grid;
        width: 2rem;
        height: 2rem;
        border-radius: 50%;
        background: var(--navy);
        color: #ffffff;
        font-size: 0.75rem;
        font-weight: 600;
        place-items: center;
      }

      .fin-topbar__identity {
        display: none;
        flex-direction: column;
        line-height: 1.2;
        text-align: left;
      }

      @media (min-width: 640px) {
        .fin-topbar__identity {
          display: flex;
        }
      }

      .fin-topbar__identity strong {
        color: var(--foreground);
        font-size: 0.8125rem;
        font-weight: 500;
      }

      .fin-topbar__identity small {
        color: var(--muted-foreground);
        font-size: 0.6875rem;
      }

      .fin-menu {
        position: absolute;
        top: calc(100% + 0.375rem);
        right: 0;
        display: flex;
        width: 14rem;
        flex-direction: column;
        padding: 0.375rem;
        border: 1px solid var(--border);
        border-radius: var(--radius);
        background: var(--card);
        box-shadow: var(--shadow-md);
      }

      .fin-menu__header {
        display: flex;
        flex-direction: column;
        margin: 0;
        padding: 0.5rem 0.625rem;
        border-bottom: 1px solid var(--border);

        strong {
          font-size: 0.8125rem;
        }

        small {
          color: var(--muted-foreground);
          font-size: 0.6875rem;
        }
      }

      .fin-menu__item {
        display: flex;
        gap: 0.5rem;
        align-items: center;
        padding: 0.5rem 0.625rem;
        border: none;
        border-radius: var(--radius-sm);
        background: none;
        color: var(--foreground);
        font: inherit;
        font-size: 0.8125rem;
        text-align: left;
        cursor: pointer;

        &:hover {
          background: var(--muted);
          text-decoration: none;
        }
      }

      .fin-menu__item--danger {
        color: var(--error);
      }
    `,
  ],
})
export class TopbarComponent {
  private readonly auth = inject(AuthService);

  readonly title = input('Dashboard');
  readonly openSidebar = output<void>();

  protected readonly menuOpen = signal(false);
  protected readonly user = this.auth.currentUser;
  protected readonly changePasswordRoute = AppRoutes.changePassword;

  protected readonly today = new Intl.DateTimeFormat('en-US', {
    weekday: 'short',
    day: 'numeric',
    month: 'short',
    year: 'numeric',
  }).format(new Date());

  protected initials(): string {
    const name = this.user()?.fullName ?? '';

    return name
      .split(' ')
      .filter((part) => part.length > 0)
      .slice(0, 2)
      .map((part) => part[0]?.toUpperCase() ?? '')
      .join('');
  }

  protected roleLabel(): string {
    return this.auth.roles().join(', ');
  }

  protected signOut(): void {
    this.menuOpen.set(false);
    this.auth.logout();
  }
}
