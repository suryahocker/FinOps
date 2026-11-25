import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { ProblemDetails } from '@core/models/problem-details';

/**
 * Renders the server's field-level validation messages. The server is authoritative, so its
 * messages are shown verbatim rather than restated by the client.
 */
@Component({
  selector: 'fin-field-errors',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (messages().length > 0) {
      <ul class="fin-field-errors" role="alert">
        @for (message of messages(); track message) {
          <li>{{ message }}</li>
        }
      </ul>
    }
  `,
  styles: [
    `
      .fin-field-errors {
        margin: 0.25rem 0 0;
        padding-left: 1rem;
        color: var(--error);
        font-size: 0.75rem;
      }
    `,
  ],
})
export class FieldErrorsComponent {
  readonly problem = input<ProblemDetails | null>(null);
  readonly field = input<string>('');

  protected readonly messages = computed(() => {
    const errors = this.problem()?.errors;
    if (!errors) {
      return [];
    }

    const field = this.field();
    if (field) {
      return errors[field] ?? [];
    }

    return Object.values(errors).flat();
  });
}
