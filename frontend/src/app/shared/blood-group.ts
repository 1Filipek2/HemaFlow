import { Component, computed, input } from '@angular/core';
import { texts } from '../core/texts';

@Component({
  selector: 'app-group',
  template: `
    <span class="sr-only">{{ spoken() }}</span>
    <span aria-hidden="true">{{ value() ? abo() : '?' }}</span>
    @if (value()) {
      <span class="rh" aria-hidden="true">{{ positive() ? '+' : '−' }}</span>
    }
  `,
  host: {
    '[class.positive]': 'positive()',
    '[class.unknown]': '!value()',
  },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      gap: 1px;
      width: 46px;
      height: 26px;
      flex: none;
      border: 1.5px solid var(--ink);
      border-radius: var(--r-label);
      background: var(--surface);
      color: var(--ink);
      font-size: 15px;
      font-weight: 700;
      line-height: 1;
      vertical-align: middle;
    }
    :host(.positive) {
      background: var(--ink);
      color: var(--surface);
    }
    :host(.unknown) {
      border-style: dashed;
      border-color: var(--line-strong);
    }
    .rh {
      font-size: 1.1em;
    }
  `,
})
export class BloodGroup {
  readonly value = input.required<string | null>();
  protected readonly abo = computed(() => this.value()?.slice(0, -1) ?? '');
  protected readonly positive = computed(() => this.value()?.endsWith('+') ?? false);
  protected readonly spoken = computed(() =>
    this.value()
      ? `${this.abo()} ${this.positive() ? texts.history.rhPositive : texts.history.rhNegative}`
      : texts.common.unknownGroup,
  );
}
