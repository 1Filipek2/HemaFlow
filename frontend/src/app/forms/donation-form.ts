import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { Api } from '../core/api';
import { formatDate, formatVolume, isoFromLocal, localFromIso, today } from '../core/format';
import { Donation, DonationInput, Donor } from '../core/models';
import { fill, texts } from '../core/texts';
import { DialogFrame } from '../shared/dialogs';
import { EditForm, FieldText, wholeNumber } from '../shared/edit-form';
import { Icon } from '../shared/icon';
import { Write } from '../shared/write';

export interface DonationFormData {
  donor: Donor;
  donation: Donation | null;
}

function deferralOf(donor: Donor): string {
  if (donor.eligibility === 'AgeDeferral') return texts.donation.ageDeferral;
  return donor.eligibility === 'IntervalDeferral' && donor.nextEligibleDate
    ? fill(texts.donation.intervalDeferral, { date: formatDate(donor.nextEligibleDate) })
    : '';
}

@Component({
  imports: [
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
      [title]="record() ? t.donation.editTitle : t.donation.title"
      [subtitle]="data.donor.firstName + ' ' + data.donor.lastName"
      [busy]="busy()"
      [dirty]="isDirty"
      [error]="error()"
    >
      <form id="donation-form" class="dialog-form" [formGroup]="form" (ngSubmit)="submit()">
        @if (notice(); as text) {
          <p class="notice full" role="status"><app-icon name="info" />{{ text }}</p>
        }
        @if (deferral) {
          <p class="notice warn full"><app-icon name="clock" />{{ deferral }}</p>
        }
        <mat-form-field>
          <mat-label>{{ t.donation.date }}</mat-label>
          <input matInput formControlName="date" [matDatepicker]="picker" [max]="max" />
          <mat-datepicker-toggle matIconSuffix [for]="picker" />
          <mat-datepicker #picker />
          <mat-error>{{ problemOf(form.controls.date) }}</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ t.donation.volume }}</mat-label>
          <input matInput type="number" inputmode="numeric" formControlName="volumeMl" />
          <mat-error>{{ problemOf(form.controls.volumeMl) }}</mat-error>
        </mat-form-field>
        <p class="full muted small">{{ t.donation.volumeHint }}</p>
      </form>
      <button
        action
        class="btn primary"
        type="submit"
        form="donation-form"
        appWrite
        [busy]="busy()"
      >
        {{ busy() ? t.actions.saving : record() ? t.actions.save : t.donation.create }}
      </button>
    </app-dialog-frame>
  `,
})
export class DonationForm extends EditForm<Donation, DonationInput> {
  private readonly api = inject(Api);
  protected readonly data = inject<DonationFormData>(MAT_DIALOG_DATA);
  protected readonly max = localFromIso(today());
  protected readonly deferral = this.data.donation ? '' : deferralOf(this.data.donor);
  protected readonly form = new FormGroup({
    date: new FormControl<Date | null>(this.deferral ? null : this.max, Validators.required),
    volumeMl: new FormControl<number | null>(450, [
      Validators.required,
      Validators.min(200),
      Validators.max(550),
      wholeNumber,
    ]),
  });
  protected readonly fields: readonly FieldText<DonationInput>[] = [
    { name: 'date', label: texts.donation.date, show: (d) => formatDate(d.date) },
    { name: 'volumeMl', label: texts.common.volume, show: (d) => formatVolume(d.volumeMl) },
  ];

  constructor() {
    super();
    if (this.data.donation) this.start(this.data.donation);
  }

  protected override lockedFields(donation: Donation): readonly string[] {
    return donation.status === 'Collected' ? [] : ['date', 'volumeMl'];
  }

  protected toInput(): DonationInput {
    const { date, volumeMl } = this.form.getRawValue();
    return { date: date ? isoFromLocal(date) : '', volumeMl: volumeMl ?? 0 };
  }

  protected inputOf({ date, volumeMl }: Donation): DonationInput {
    return { date, volumeMl };
  }

  protected fillForm(donation: Donation): void {
    this.form.setValue({ date: localFromIso(donation.date), volumeMl: donation.volumeMl });
  }

  protected create(input: DonationInput) {
    return this.api.recordDonation(this.data.donor.id, input);
  }

  protected update(donation: Donation, input: DonationInput) {
    return this.api.updateDonation(donation.id, donation.version, input);
  }

  protected load(donation: Donation) {
    return this.api.donation(donation.id);
  }
}
