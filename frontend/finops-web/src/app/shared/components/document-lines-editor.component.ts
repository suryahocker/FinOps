import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { FormArray, FormGroup, ReactiveFormsModule } from '@angular/forms';

import { LookupItem } from '@core/models/lookup-item';

import { IconComponent } from './icon.component';
import { MoneyPipe } from '../pipes/money.pipe';

/**
 * The line grid shared by the invoice and bill forms. Each row binds its own FormGroup, so the
 * component works without needing the parent form's context.
 */
@Component({
  selector: 'fin-document-lines-editor',
  standalone: true,
  imports: [ReactiveFormsModule, IconComponent, MoneyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="fin-table-wrap">
      <table class="fin-table fin-table--total">
        <thead>
          <tr>
            <th scope="col" class="fin-line-no">#</th>
            <th scope="col">{{ accountLabel() }}</th>
            <th scope="col">Description</th>
            <th scope="col" class="fin-numeric">Quantity</th>
            <th scope="col" class="fin-numeric">Unit price</th>
            <th scope="col" class="fin-numeric">Amount</th>
            <th scope="col"><span class="fin-visually-hidden">Remove</span></th>
          </tr>
        </thead>
        <tbody>
          @for (group of rows(); track $index; let index = $index) {
            <tr [formGroup]="group">
              <td class="fin-muted">{{ index + 1 }}</td>
              <td>
                <select class="fin-select" formControlName="accountId">
                  <option [ngValue]="0" disabled>Select an account</option>
                  @for (account of accounts(); track account.id) {
                    <option [ngValue]="account.id">{{ account.code }} - {{ account.name }}</option>
                  }
                </select>
              </td>
              <td><input class="fin-input" formControlName="description" maxlength="500" /></td>
              <td>
                <input
                  class="fin-input fin-input--numeric"
                  type="number"
                  step="0.01"
                  min="0.01"
                  formControlName="quantity"
                />
              </td>
              <td>
                <input
                  class="fin-input fin-input--numeric"
                  type="number"
                  step="0.01"
                  min="0"
                  formControlName="unitPrice"
                />
              </td>
              <td class="fin-numeric">{{ lineAmount(group) | finMoney }}</td>
              <td>
                <button
                  type="button"
                  class="fin-btn fin-btn--sm fin-btn--ghost"
                  [disabled]="rows().length <= 1"
                  (click)="remove.emit(index)"
                  [attr.aria-label]="'Remove line ' + (index + 1)"
                >
                  <fin-icon name="cross" [size]="14" />
                </button>
              </td>
            </tr>
          }
        </tbody>
        <tfoot>
          <tr>
            <td colspan="5">Total</td>
            <td class="fin-numeric">{{ total() | finMoney }}</td>
            <td></td>
          </tr>
        </tfoot>
      </table>
    </div>
  `,
  styles: [
    `
      .fin-line-no {
        width: 2.5rem;
      }

      .fin-table td .fin-select,
      .fin-table td .fin-input {
        min-width: 6rem;
        padding: 0.375rem 0.5rem;
      }
    `,
  ],
})
export class DocumentLinesEditorComponent {
  readonly lines = input.required<FormArray<FormGroup>>();
  readonly accounts = input.required<LookupItem[]>();
  readonly accountLabel = input('Account');
  readonly total = input(0);

  readonly remove = output<number>();

  protected rows(): FormGroup[] {
    return this.lines().controls;
  }

  /** Quantity times unit price, recomputed for display as the user types. */
  protected lineAmount(group: FormGroup): number {
    const quantity = Number(group.get('quantity')?.value ?? 0);
    const unitPrice = Number(group.get('unitPrice')?.value ?? 0);

    return Math.round(quantity * unitPrice * 100) / 100;
  }
}
