import { Component, computed, forwardRef, input, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { BLOOD_GROUPS } from '../core/models';
import { texts } from '../core/texts';
import { BloodDrop } from './blood-drop';

export interface ChoiceOption {
  value: string;
  text: string;
}

export const UNKNOWN_GROUP = 'unknown';
export const GROUP_OPTIONS: readonly ChoiceOption[] = BLOOD_GROUPS.map((group) => ({
  value: group,
  text: group,
}));

export function optionsOf<K extends string>(
  values: readonly K[],
  names: Record<K, string>,
): readonly ChoiceOption[] {
  return values.map((value) => ({ value, text: names[value] }));
}

let nextId = 0;

@Component({
  selector: 'app-choice',
  imports: [BloodDrop],
  template: `
    <fieldset [disabled]="disabled()" [attr.aria-describedby]="problem() ? id + '-problem' : null">
      <legend>{{ label() }}</legend>
      <div class="options" [class.groups]="groups()">
        @for (option of options(); track option.value) {
          <label [class.on]="option.value === value()" [class.unknown]="option.value === unknown">
            <input
              type="radio"
              [name]="id"
              [value]="option.value"
              [checked]="option.value === value()"
              (change)="pick(option.value)"
              (blur)="touched()"
            />
            @if (groups() && option.value !== unknown) {
              <app-drop [value]="option.value" />
            } @else {
              {{ option.text }}
            }
          </label>
        }
      </div>
    </fieldset>
    @if (problem()) {
      <p class="problem" [id]="id + '-problem'" role="alert">{{ problem() }}</p>
    } @else if (hint()) {
      <p class="muted">{{ hint() }}</p>
    }
  `,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => Choice), multi: true }],
  styles: `
    :host {
      display: block;
      min-width: 0;
    }
    fieldset {
      min-width: 0;
      margin: 0;
      padding: 0;
      border: 0;
    }
    fieldset:disabled {
      opacity: 0.6;
    }
    legend {
      margin-bottom: 6px;
      padding: 0;
      color: var(--ink-2);
      font-size: var(--text-sm);
    }
    .options {
      display: grid;
      grid-auto-columns: 1fr;
      grid-auto-flow: column;
      gap: 8px;
    }
    .groups {
      grid-auto-flow: row;
      grid-template-columns: repeat(4, 1fr);
    }
    label {
      position: relative;
      display: flex;
      align-items: center;
      justify-content: center;
      min-height: 44px;
      padding: 6px 8px;
      border: 1px solid var(--line-strong);
      border-radius: var(--r-control);
      font-size: var(--text-sm);
      font-weight: 500;
      text-align: center;
      cursor: pointer;
      transition: background var(--fast);
    }
    label:hover {
      background: var(--hover);
    }
    fieldset:disabled label {
      cursor: not-allowed;
    }
    .on {
      border-color: var(--brand-text);
      background: var(--brand-soft);
      box-shadow: inset 0 0 0 1px var(--brand-text);
    }
    label:has(:focus-visible) {
      outline: 2px solid var(--info-text);
      outline-offset: 2px;
    }
    .unknown {
      grid-column: 1 / -1;
    }
    input {
      position: absolute;
      opacity: 0;
    }
    p {
      margin-top: 5px;
      font-size: var(--text-xs);
    }
    .problem {
      color: var(--danger-text);
    }
  `,
})
export class Choice implements ControlValueAccessor {
  protected readonly id = `choice-${nextId++}`;
  protected readonly unknown = UNKNOWN_GROUP;
  protected readonly t = texts;
  readonly label = input.required<string>();
  readonly options = input.required<readonly ChoiceOption[]>();
  readonly hint = input<string>();
  readonly problem = input<string>('');
  protected readonly groups = computed(() => this.options().some((o) => o.value === 'O-'));
  protected readonly value = signal<string | null>(null);
  protected readonly disabled = signal(false);
  protected touched: () => void = () => undefined;
  private changed: (value: string) => void = () => undefined;

  writeValue(value: string | null): void {
    this.value.set(value);
  }

  registerOnChange(changed: (value: string) => void): void {
    this.changed = changed;
  }

  registerOnTouched(touched: () => void): void {
    this.touched = touched;
  }

  setDisabledState(disabled: boolean): void {
    this.disabled.set(disabled);
  }

  protected pick(value: string): void {
    this.value.set(value);
    this.changed(value);
  }
}
