import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** The white card used by every screen: header, optional description, action slot, body. */
@Component({
  selector: 'fin-panel',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="fin-panel">
      @if (title() || description()) {
        <header class="fin-panel__header">
          <div class="fin-panel__heading">
            @if (title()) {
              <h2>{{ title() }}</h2>
            }
            @if (description()) {
              <p class="fin-panel__description">{{ description() }}</p>
            }
          </div>
          <div class="fin-panel__actions">
            <ng-content select="[panelActions]" />
          </div>
        </header>
      }
      <div class="fin-panel__body" [class.fin-panel__body--flush]="flush()">
        <ng-content />
      </div>
    </section>
  `,
  styles: [
    `
      .fin-panel {
        display: flex;
        flex-direction: column;
        border: 1px solid var(--border);
        border-radius: var(--radius);
        background: var(--card);
        box-shadow: var(--shadow-sm);
      }

      .fin-panel__header {
        display: flex;
        flex-wrap: wrap;
        gap: 1rem;
        align-items: flex-start;
        justify-content: space-between;
        padding: 1rem 1.25rem;
        border-bottom: 1px solid var(--border);
      }

      .fin-panel__heading h2 {
        font-size: 1rem;
      }

      .fin-panel__description {
        margin: 0.125rem 0 0;
        color: var(--muted-foreground);
        font-size: 0.75rem;
      }

      .fin-panel__actions {
        display: flex;
        flex-wrap: wrap;
        gap: 0.5rem;
        align-items: center;
      }

      .fin-panel__body {
        flex: 1;
        padding: 1.25rem;
      }

      .fin-panel__body--flush {
        padding: 0;
      }
    `,
  ],
})
export class PanelComponent {
  readonly title = input<string>('');
  readonly description = input<string>('');
  readonly flush = input(false);
}
