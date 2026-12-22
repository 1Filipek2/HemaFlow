import { Component, inject } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { Api } from '../core/api';
import { formatDate, isoFromLocal, localFromIso, today } from '../core/format';
import { Donor, DonorInput } from '../core/models';
import { texts } from '../core/texts';
import { Choice, GROUP_OPTIONS } from '../shared/choice';
import { DialogFrame } from '../shared/dialogs';
import { EditForm, FieldText, notBlank } from '../shared/edit-form';
import { Icon } from '../shared/icon';
import { Write } from '../shared/write';

const nameRules = [Validators.required, notBlank, Validators.maxLength(100)];

function emailAsOnServer(control: AbstractControl<string>): ValidationErrors | null {
  const value = control.value.trim();
  const at = value.indexOf('@');
  const valid = at > 0 && at < value.length - 1 && at === value.lastIndexOf('@');
  return !value || valid ? null : { email: true };
}

@Component({
  imports: [
    Choice,
    DialogFrame,
    Icon,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInput,
    ReactiveFormsModule,
    Write,
  ],
  template: `
    <app-dialog-frame
      [title]="record() ? t.donor.editTitle : t.donor.createTitle"
      [busy]="busy()"
      [dirty]="isDirty"
      [error]="error()"
    >
      <form id="donor-form" class="dialog-form" [formGroup]="form" (ngSubmit)="submit()">
        @if (notice(); as text) {
          <p class="notice full" role="status"><app-icon name="info" />{{ text }}</p>
        }
        <mat-form-field>
          <mat-label>{{ t.donor.firstName }}</mat-label>
          <input matInput formControlName="firstName" autocomplete="off" />
          <mat-error>{{ problemOf(form.controls.firstName) }}</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ t.donor.lastName }}</mat-label>
          <input matInput formControlName="lastName" autocomplete="off" />
          <mat-error>{{ problemOf(form.controls.lastName) }}</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ t.donors.born }}</mat-label>
          <input
            matInput
            formControlName="dateOfBirth"
            placeholder="31. 12. 1990"
            [matDatepicker]="picker"
            [max]="max"
          />
          <mat-datepicker-toggle matIconSuffix [for]="picker" />
          <mat-datepicker #picker startView="multi-year" [startAt]="startAt" />
          <mat-hint>{{ t.donor.ageLimit }}</mat-hint>
          <mat-error>{{ problemOf(form.controls.dateOfBirth) }}</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ t.donor.email }}</mat-label>
          <input matInput type="email" formControlName="email" autocomplete="off" />
          <mat-error>{{ problemOf(form.controls.email) }}</mat-error>
        </mat-form-field>
        <app-choice
          class="full"
          formControlName="bloodGroup"
          [label]="t.common.bloodGroup"
          [options]="groups"
          [problem]="form.controls.bloodGroup.touched ? problemOf(form.controls.bloodGroup) : ''"
        />
        @if (record()?.donationCount) {
          <p class="notice full"><app-icon name="info" />{{ t.donor.locked }}</p>
        }
      </form>
      <button action class="btn primary" type="submit" form="donor-form" appWrite [busy]="busy()">
        {{ busy() ? t.actions.saving : record() ? t.actions.save : t.donor.create }}
      </button>
    </app-dialog-frame>
  `,
})
export class DonorForm extends EditForm<Donor, DonorInput> {
  private readonly api = inject(Api);
  protected readonly groups = GROUP_OPTIONS;
  protected readonly max = localFromIso(today());
  protected readonly startAt = localFromIso(`${Number(today().slice(0, 4)) - 30}-01-01`);
  protected readonly form = new FormGroup({
    firstName: new FormControl('', { nonNullable: true, validators: nameRules }),
    lastName: new FormControl('', { nonNullable: true, validators: nameRules }),
    dateOfBirth: new FormControl<Date | null>(null, Validators.required),
    bloodGroup: new FormControl('', { nonNullable: true, validators: Validators.required }),
    email: new FormControl('', {
      nonNullable: true,
      validators: [emailAsOnServer, Validators.maxLength(200)],
    }),
  });
  protected readonly fields: readonly FieldText<DonorInput>[] = [
    { name: 'firstName', label: texts.donor.firstName, show: (d) => d.firstName },
    { name: 'lastName', label: texts.donor.lastName, show: (d) => d.lastName },
    { name: 'dateOfBirth', label: texts.donors.born, show: (d) => formatDate(d.dateOfBirth) },
    { name: 'bloodGroup', label: texts.common.bloodGroup, show: (d) => d.bloodGroup },
    { name: 'email', label: texts.donor.email, show: (d) => d.email ?? texts.app.none },
  ];

  constructor() {
    super();
    const donor = inject<Donor | null>(MAT_DIALOG_DATA);
    if (donor) this.start(donor);
  }

  protected toInput(): DonorInput {
    const value = this.form.getRawValue();
    return {
      firstName: value.firstName.trim(),
      lastName: value.lastName.trim(),
      dateOfBirth: value.dateOfBirth ? isoFromLocal(value.dateOfBirth) : '',
      bloodGroup: value.bloodGroup,
      email: value.email.trim().toLowerCase() || null,
    };
  }

  protected inputOf(donor: Donor): DonorInput {
    const { firstName, lastName, dateOfBirth, bloodGroup, email } = donor;
    return { firstName, lastName, dateOfBirth, bloodGroup, email };
  }

  protected fillForm(donor: Donor): void {
    this.form.setValue({
      firstName: donor.firstName,
      lastName: donor.lastName,
      dateOfBirth: localFromIso(donor.dateOfBirth),
      bloodGroup: donor.bloodGroup,
      email: donor.email ?? '',
    });
  }

  protected override lockedFields(donor: Donor): readonly string[] {
    return donor.donationCount > 0 ? ['dateOfBirth', 'bloodGroup'] : [];
  }

  protected create(input: DonorInput) {
    return this.api.createDonor(input);
  }

  protected update(donor: Donor, input: DonorInput) {
    return this.api.updateDonor(donor.id, donor.version, input);
  }

  protected load(donor: Donor) {
    return this.api.donor(donor.id);
  }
}
