import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { toSignal } from '@angular/core/rxjs-interop';
import { Api } from '../core/api';
import { ApiError, toApiError } from '../core/errors';
import { formatDate } from '../core/format';
import { Donation, Donor } from '../core/models';
import { Refresh } from '../core/refresh';
import { fill, texts } from '../core/texts';
import { Choice } from '../shared/choice';
import { DialogFrame } from '../shared/dialogs';
import { problemOf } from '../shared/edit-form';
import { Icon } from '../shared/icon';
import { Write } from '../shared/write';

@Component({
  imports: [Choice, DialogFrame, Icon, MatFormFieldModule, MatInput, ReactiveFormsModule, Write],
  template: `
    <app-dialog-frame
      [title]="t.donation.resultTitle"
      [subtitle]="subtitle"
      [busy]="busy()"
      [dirty]="isDirty"
      [error]="error()"
    >
      <form id="result-form" class="dialog-form" [formGroup]="form" (ngSubmit)="submit()">
        <app-choice
          class="full"
          formControlName="result"
          [label]="t.donation.resultTitle"
          [options]="options"
          [problem]="
            form.controls.result.touched && form.controls.result.invalid
              ? t.donation.resultRequired
              : ''
          "
        />
        @if (result(); as chosen) {
          <p class="notice full" [class.danger]="chosen === 'failed'" role="status">
            <app-icon [name]="chosen === 'failed' ? 'alert' : 'info'" />
            <span>
              {{ chosen === 'failed' ? t.donation.failedText : t.donation.passedText }}
              {{ t.donation.final }}
            </span>
          </p>
        }
        <mat-form-field class="full">
          <mat-label>{{ t.common.note }}</mat-label>
          <textarea matInput rows="3" formControlName="note"></textarea>
          <mat-error>{{ problemOf(form.controls.note) }}</mat-error>
        </mat-form-field>
      </form>
      <button action class="btn primary" type="submit" form="result-form" appWrite [busy]="busy()">
        {{ busy() ? t.actions.saving : t.donation.saveResult }}
      </button>
    </app-dialog-frame>
  `,
})
export class TestResultForm {
  protected readonly t = texts;
  protected readonly problemOf = problemOf;
  private readonly api = inject(Api);
  private readonly refresh = inject(Refresh);
  private readonly ref = inject<MatDialogRef<TestResultForm, Donation>>(MatDialogRef);
  private readonly data = inject<{ donor: Donor; donation: Donation }>(MAT_DIALOG_DATA);
  protected readonly subtitle = fill(texts.donation.resultFor, {
    name: `${this.data.donor.firstName} ${this.data.donor.lastName}`,
    date: formatDate(this.data.donation.date),
    volume: this.data.donation.volumeMl,
  });
  protected readonly options = [
    { value: 'passed', text: texts.donation.passed },
    { value: 'failed', text: texts.donation.failed },
  ];
  protected readonly busy = signal(false);
  protected readonly error = signal<ApiError | undefined>(undefined);
  protected readonly form = new FormGroup({
    result: new FormControl('', { nonNullable: true, validators: Validators.required }),
    note: new FormControl('', { nonNullable: true, validators: Validators.maxLength(500) }),
  });
  protected readonly result = toSignal(this.form.controls.result.valueChanges);
  protected readonly isDirty = () => this.form.dirty;

  protected submit(): void {
    if (this.busy()) return;
    this.form.markAllAsTouched();
    if (this.form.invalid) return;
    const { result, note } = this.form.getRawValue();
    this.busy.set(true);
    this.error.set(undefined);
    this.api
      .recordTestResult(this.data.donation.id, result === 'passed', note.trim() || null)
      .subscribe({
        next: (donation) => this.ref.close(donation),
        error: (problem: unknown) => {
          const failure = toApiError(problem);
          this.busy.set(false);
          this.error.set(failure);
          if (failure.status === 409) this.refresh.now();
        },
      });
  }
}
