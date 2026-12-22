import { Component, inject, signal } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { Api } from '../core/api';
import { ApiError, toApiError } from '../core/errors';
import { BloodUnit } from '../core/models';
import { Refresh } from '../core/refresh';
import { fill, texts } from '../core/texts';
import { DialogFrame } from '../shared/dialogs';
import { markServerErrors, notBlank, problemOf } from '../shared/edit-form';
import { Write } from '../shared/write';

const MIN_LENGTH = 3;

function longEnough(control: AbstractControl<string>): ValidationErrors | null {
  return control.value.trim().length < MIN_LENGTH
    ? { minlength: { requiredLength: MIN_LENGTH } }
    : null;
}

@Component({
  imports: [DialogFrame, MatFormFieldModule, MatInput, ReactiveFormsModule, Write],
  template: `
    <app-dialog-frame [title]="title" [busy]="busy()" [dirty]="isDirty" [error]="error()">
      <form id="discard-form" [formGroup]="form" (ngSubmit)="submit()">
        <p>{{ description }}</p>
        <mat-form-field>
          <mat-label>{{ t.units.reason }}</mat-label>
          <input matInput formControlName="reason" autocomplete="off" />
          <mat-hint>{{ t.units.reasonHint }}</mat-hint>
          <mat-error>{{ problemOf(reason) }}</mat-error>
        </mat-form-field>
      </form>
      <button action class="btn danger" type="submit" form="discard-form" appWrite [busy]="busy()">
        {{ busy() ? t.actions.saving : t.units.discard }}
      </button>
    </app-dialog-frame>
  `,
  styles: `
    form {
      display: grid;
      gap: 20px;
    }
  `,
})
export class DiscardForm {
  protected readonly t = texts;
  protected readonly problemOf = problemOf;
  private readonly api = inject(Api);
  private readonly refresh = inject(Refresh);
  private readonly ref = inject<MatDialogRef<DiscardForm, BloodUnit>>(MatDialogRef);
  private readonly unit = inject<BloodUnit>(MAT_DIALOG_DATA);
  protected readonly title = fill(texts.units.discardTitle, { id: this.unit.id });
  protected readonly description = fill(texts.units.discardText, {
    component: texts.componentType[this.unit.componentType],
    group: this.unit.bloodGroup,
    volume: this.unit.volumeMl,
  });
  protected readonly busy = signal(false);
  protected readonly error = signal<ApiError | undefined>(undefined);
  protected readonly reason = new FormControl(this.unit.isExpired ? texts.expiry.expired : '', {
    nonNullable: true,
    validators: [Validators.required, notBlank, longEnough, Validators.maxLength(200)],
  });
  protected readonly form = new FormGroup({ reason: this.reason });
  protected readonly isDirty = () => this.form.dirty;

  protected submit(): void {
    if (this.busy()) return;
    this.reason.markAsTouched();
    if (this.reason.invalid) return;
    this.busy.set(true);
    this.error.set(undefined);
    this.api.discardUnit(this.unit.id, this.reason.value.trim()).subscribe({
      next: (unit) => this.ref.close(unit),
      error: (problem: unknown) => {
        const failure = toApiError(problem);
        this.busy.set(false);
        this.error.set(failure);
        markServerErrors(this.form, failure.fields);
        if (failure.status === 409) this.refresh.now();
      },
    });
  }
}
