import { Component, computed, inject } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { Api } from '../core/api';
import {
  BloodRequest,
  COMPONENTS,
  ComponentType,
  PRIORITIES,
  Priority,
  RequestInput,
} from '../core/models';
import { PIPES } from '../core/pipes';
import { fill, texts } from '../core/texts';
import { Choice, GROUP_OPTIONS, UNKNOWN_GROUP, optionsOf } from '../shared/choice';
import { DialogFrame } from '../shared/dialogs';
import { EditForm, FieldText, wholeNumber } from '../shared/edit-form';
import { Icon } from '../shared/icon';
import { Write } from '../shared/write';

function knownUnlessEmergency(form: AbstractControl): ValidationErrors | null {
  const group: unknown = form.get('patientBloodGroup')?.value;
  const priority: unknown = form.get('priority')?.value;
  return group === UNKNOWN_GROUP && priority !== 'Emergency' ? { groupUnknown: true } : null;
}

@Component({
  imports: [
    ...PIPES,
    Choice,
    DialogFrame,
    Icon,
    MatFormFieldModule,
    MatInput,
    ReactiveFormsModule,
    Write,
  ],
  template: `
    <app-dialog-frame [title]="title" [busy]="busy()" [dirty]="isDirty" [error]="error()">
      <form id="request-form" class="dialog-form" [formGroup]="form" (ngSubmit)="submit()">
        @if (notice(); as text) {
          <p class="notice full" role="status"><app-icon name="info" />{{ text }}</p>
        }
        @if (onlyNote(); as request) {
          <p class="full">
            <strong>
              {{ request.quantity | plural: t.plural.units }}
              {{ t.componentOf[request.componentType] }},
              {{ request.patientBloodGroup ?? t.common.unknownGroup }},
              {{ t.priority[request.priority] }}
            </strong>
          </p>
          <p class="notice full"><app-icon name="info" />{{ t.request.onlyNote }}</p>
        } @else {
          <app-choice
            class="full"
            formControlName="componentType"
            [label]="t.common.component"
            [options]="components"
            [problem]="shown(form.controls.componentType)"
          />
          <app-choice
            class="full"
            formControlName="patientBloodGroup"
            [label]="t.request.patientGroup"
            [options]="groups"
            [hint]="t.request.unknownHint"
            [problem]="
              shown(form.controls.patientBloodGroup) ||
              (unknownProblem() ? t.validation.groupUnknown : '')
            "
          />
          <app-choice
            class="full"
            formControlName="priority"
            [label]="t.requests.priority"
            [options]="priorities"
            [problem]="shown(form.controls.priority)"
          />
          <mat-form-field class="full">
            <mat-label>{{ t.request.quantityField }}</mat-label>
            <input matInput type="number" inputmode="numeric" formControlName="quantity" />
            <mat-hint>{{ t.request.quantityHint }}</mat-hint>
            <mat-error>{{ problemOf(form.controls.quantity) }}</mat-error>
          </mat-form-field>
        }
        <mat-form-field class="full">
          <mat-label>{{ t.common.note }}</mat-label>
          <textarea matInput rows="3" formControlName="note"></textarea>
          <mat-hint>{{ t.request.noteHint }}</mat-hint>
          <mat-error>{{ problemOf(form.controls.note) }}</mat-error>
        </mat-form-field>
      </form>
      <button action class="btn primary" type="submit" form="request-form" appWrite [busy]="busy()">
        {{ busy() ? t.actions.saving : record() ? t.actions.save : t.request.create }}
      </button>
    </app-dialog-frame>
  `,
})
export class RequestForm extends EditForm<BloodRequest, RequestInput> {
  private readonly api = inject(Api);
  private readonly data = inject<BloodRequest | null>(MAT_DIALOG_DATA);
  protected readonly onlyNote = computed(() => {
    const request = this.record();
    return request?.status === 'Allocated' ? request : null;
  });
  protected readonly title = this.data
    ? fill(texts.request.editTitle, { id: this.data.id })
    : texts.request.createTitle;
  protected readonly components = optionsOf(COMPONENTS, texts.componentType);
  protected readonly priorities = optionsOf(PRIORITIES, texts.priority);
  protected readonly groups = [
    ...GROUP_OPTIONS,
    { value: UNKNOWN_GROUP, text: texts.common.unknownGroup },
  ];
  protected readonly form = new FormGroup(
    {
      componentType: new FormControl<ComponentType>('RedCells', {
        nonNullable: true,
        validators: Validators.required,
      }),
      patientBloodGroup: new FormControl('', {
        nonNullable: true,
        validators: Validators.required,
      }),
      quantity: new FormControl<number | null>(1, [
        Validators.required,
        Validators.min(1),
        Validators.max(20),
        wholeNumber,
      ]),
      priority: new FormControl<Priority>('Routine', {
        nonNullable: true,
        validators: Validators.required,
      }),
      note: new FormControl('', { nonNullable: true, validators: Validators.maxLength(500) }),
    },
    knownUnlessEmergency,
  );
  protected readonly fields: readonly FieldText<RequestInput>[] = [
    {
      name: 'componentType',
      label: texts.common.component,
      show: (r) => texts.componentType[r.componentType],
    },
    {
      name: 'patientBloodGroup',
      label: texts.request.patientGroup,
      show: (r) => r.patientBloodGroup ?? texts.common.unknownGroup,
    },
    { name: 'quantity', label: texts.request.quantityField, show: (r) => String(r.quantity) },
    { name: 'priority', label: texts.requests.priority, show: (r) => texts.priority[r.priority] },
    { name: 'note', label: texts.common.note, show: (r) => r.note ?? texts.request.noNote },
  ];

  constructor() {
    super();
    if (this.data) this.start(this.data);
  }

  protected shown(control: AbstractControl): string {
    return control.touched ? this.problemOf(control) : '';
  }

  protected unknownProblem(): boolean {
    return this.form.hasError('groupUnknown');
  }

  protected toInput(): RequestInput {
    const value = this.form.getRawValue();
    return {
      componentType: value.componentType,
      patientBloodGroup: value.patientBloodGroup === UNKNOWN_GROUP ? null : value.patientBloodGroup,
      quantity: value.quantity ?? 0,
      priority: value.priority,
      note: value.note.trim() || null,
    };
  }

  protected inputOf(request: BloodRequest): RequestInput {
    const { componentType, patientBloodGroup, quantity, priority, note } = request;
    return { componentType, patientBloodGroup, quantity, priority, note };
  }

  protected fillForm(request: BloodRequest): void {
    this.form.setValue({
      componentType: request.componentType,
      patientBloodGroup: request.patientBloodGroup ?? UNKNOWN_GROUP,
      quantity: request.quantity,
      priority: request.priority,
      note: request.note ?? '',
    });
  }

  protected override lockedFields(request: BloodRequest): readonly string[] {
    if (request.status === 'Allocated')
      return ['componentType', 'patientBloodGroup', 'quantity', 'priority'];
    return request.status === 'New' || request.status === 'OnHold'
      ? []
      : ['componentType', 'patientBloodGroup', 'quantity', 'priority', 'note'];
  }

  protected create(input: RequestInput) {
    return this.api.createRequest(input);
  }

  protected update(request: BloodRequest, input: RequestInput) {
    return this.api.updateRequest(request.id, request.version, input);
  }

  protected load(request: BloodRequest) {
    return this.api.request(request.id);
  }
}
