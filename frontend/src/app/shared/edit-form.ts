import { Directive, ElementRef, inject, signal } from '@angular/core';
import { AbstractControl, FormGroup, ValidationErrors } from '@angular/forms';
import { MatDialogRef } from '@angular/material/dialog';
import { Observable } from 'rxjs';
import { ApiError, toApiError } from '../core/errors';
import { Refresh } from '../core/refresh';
import { fill, lookup, texts } from '../core/texts';
import { ConflictChoice, ConflictData, ConflictDialog, Difference } from './conflict-dialog';
import { Dialogs } from './dialogs';

export function problemOf(control: AbstractControl): string {
  const errors = control.errors;
  if (!errors) return '';
  const order = ['matDatepickerParse', 'server', ...Object.keys(errors)];
  const name = order.find((key) => key in errors) ?? 'server';
  const details: unknown = errors[name];
  return fill(
    lookup(texts.validation, name) ?? texts.validation.server,
    typeof details === 'object' && details !== null
      ? (details as Record<string, string | number>)
      : {},
  );
}

export function notBlank(control: AbstractControl): ValidationErrors | null {
  return typeof control.value === 'string' && !control.value.trim() ? { blank: true } : null;
}

export function wholeNumber(control: AbstractControl): ValidationErrors | null {
  return control.value === null || Number.isInteger(control.value) ? null : { integer: true };
}

export function markServerErrors(form: FormGroup, fields: readonly string[]): void {
  for (const [name, control] of Object.entries(form.controls)) {
    if (!fields.includes(name.toLowerCase())) continue;
    control.setErrors({ server: true });
    control.markAsTouched();
  }
}

export interface FieldText<I> {
  name: keyof I & string;
  label: string;
  show: (value: I) => string;
}

@Directive()
export abstract class EditForm<R extends { version: number }, I extends object> {
  protected readonly t = texts;
  protected readonly problemOf = problemOf;
  protected readonly ref = inject<MatDialogRef<unknown, R>>(MatDialogRef);
  private readonly dialogs = inject(Dialogs);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly refresh = inject(Refresh);
  protected readonly busy = signal(false);
  protected readonly error = signal<ApiError | undefined>(undefined);
  protected readonly notice = signal<string | undefined>(undefined);
  protected readonly record = signal<R | null>(null);

  protected abstract readonly form: FormGroup;
  protected abstract readonly fields: readonly FieldText<I>[];
  protected abstract toInput(): I;
  protected abstract inputOf(record: R): I;
  protected abstract fillForm(record: R): void;
  protected abstract create(input: I): Observable<R>;
  protected abstract update(record: R, input: I): Observable<R>;
  protected abstract load(record: R): Observable<R>;
  protected lockedFields(_: R): readonly string[] {
    return [];
  }

  protected readonly isDirty = () => this.form.dirty;

  protected start(record: R): void {
    this.record.set(record);
    this.fillForm(record);
    this.lock(record);
  }

  protected submit(): void {
    this.error.set(undefined);
    this.notice.set(undefined);
    if (this.busy()) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.element.nativeElement
        .querySelector<HTMLElement>(
          'input.ng-invalid, textarea.ng-invalid, app-choice.ng-invalid input',
        )
        ?.focus();
      return;
    }
    this.send();
  }

  private send(): void {
    const record = this.record();
    const input = this.toInput();
    this.busy.set(true);
    (record ? this.update(record, input) : this.create(input)).subscribe({
      next: (saved) => this.ref.close(saved),
      error: (problem: unknown) => {
        const failure = toApiError(problem);
        if (record && failure.code === 'STALE_VERSION') this.loadConflict(record, input);
        else this.fail(failure);
      },
    });
  }

  private fail(failure: ApiError): void {
    this.busy.set(false);
    this.error.set(failure);
    markServerErrors(this.form, failure.fields);
    if (failure.status === 409 || failure.status === 404) this.refresh.now();
  }

  private loadConflict(base: R, mine: I): void {
    this.load(base).subscribe({
      next: (current) => {
        this.busy.set(false);
        const closed = this.fields.every((field) =>
          this.lockedFields(current).includes(field.name),
        );
        const data: ConflictData = { closed, differences: this.compare(base, current, mine) };
        this.dialogs
          .open<ConflictChoice>(ConflictDialog, data, 640, 'first-tabbable')
          .subscribe((choice) => {
            this.refresh.now();
            if (closed) this.ref.close();
            else if (choice) this.resolve(choice, base, current, mine);
          });
      },
      error: (problem: unknown) => this.fail(toApiError(problem)),
    });
  }

  private compare(base: R, current: R, mine: I): Difference[] {
    const before = this.inputOf(base);
    const now = this.inputOf(current);
    return this.fields
      .filter((field) => now[field.name] !== mine[field.name])
      .map((field) => ({
        label: field.label,
        current: field.show(now),
        mine: field.show(mine),
        changedByOther: now[field.name] !== before[field.name],
        changedByMe: mine[field.name] !== before[field.name],
      }));
  }

  private resolve(choice: ConflictChoice, base: R, current: R, mine: I): void {
    if (choice === 'current') {
      this.start(current);
      this.form.markAsPristine();
      this.notice.set(texts.conflict.loaded);
      return;
    }
    const before = this.inputOf(base);
    const merged = this.inputOf(current);
    let blocked = false;
    for (const { name } of this.fields) {
      if (mine[name] === before[name] || mine[name] === merged[name]) continue;
      if (this.lockedFields(current).includes(name)) blocked = true;
      else merged[name] = mine[name];
    }
    this.start(current);
    this.fillForm({ ...current, ...merged });
    this.form.markAsDirty();
    if (blocked) this.notice.set(texts.conflict.locked);
    else this.send();
  }

  private lock(record: R): void {
    for (const name of this.lockedFields(record)) this.form.get(name)?.disable();
  }
}
