import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';

/**
 * The contact and address block shared by the customer and vendor forms. It binds the group it
 * is given, so it works without the parent form's context.
 */
@Component({
  selector: 'fin-party-contact-fields',
  standalone: true,
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="fin-form-grid" [formGroup]="group()">
      <div class="fin-field">
        <label for="contactName">Contact name</label>
        <input id="contactName" class="fin-input" formControlName="contactName" maxlength="200" />
      </div>
      <div class="fin-field">
        <label for="contactEmail">Email</label>
        <input id="contactEmail" class="fin-input" type="email" formControlName="email" maxlength="256" />
      </div>
      <div class="fin-field">
        <label for="contactPhone">Phone</label>
        <input id="contactPhone" class="fin-input" formControlName="phone" maxlength="30" />
      </div>
      <div class="fin-field">
        <label for="addressLine1">Address line 1</label>
        <input id="addressLine1" class="fin-input" formControlName="addressLine1" maxlength="200" />
      </div>
      <div class="fin-field">
        <label for="addressLine2">Address line 2</label>
        <input id="addressLine2" class="fin-input" formControlName="addressLine2" maxlength="200" />
      </div>
      <div class="fin-field">
        <label for="city">City</label>
        <input id="city" class="fin-input" formControlName="city" maxlength="100" />
      </div>
      <div class="fin-field">
        <label for="region">Region</label>
        <input id="region" class="fin-input" formControlName="region" maxlength="100" />
      </div>
      <div class="fin-field">
        <label for="postalCode">Postal code</label>
        <input id="postalCode" class="fin-input" formControlName="postalCode" maxlength="20" />
      </div>
      <div class="fin-field">
        <label for="country">Country</label>
        <input id="country" class="fin-input" formControlName="country" maxlength="100" />
      </div>
    </div>
  `,
})
export class PartyContactFieldsComponent {
  readonly group = input.required<FormGroup>();
}
