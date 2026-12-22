import { Component, computed, input } from '@angular/core';
import { ComponentType } from '../core/models';
import { texts } from '../core/texts';

@Component({
  selector: 'app-drop',
  template: `
    <span class="sr-only">{{ spoken() }}</span>
    <svg viewBox="0 0 58 60" aria-hidden="true" focusable="false">
      <path class="body" d="M23 3C21 13 4 22 4 38a20 20 0 0 0 40 0C44 24 26 16 23 3Z" />
      <text x="24" y="46" text-anchor="middle">{{ value() ? abo() : '?' }}</text>
      @if (value()) {
        <path class="rh" d="M46 2C45.3 7 36 10.5 36 19a10 10 0 0 0 20 0C56 11.5 47 8 46 2Z" />
        <path class="sign" [attr.d]="positive() ? 'M41 19.5h10M46 14.5v10' : 'M41 19.5h10'" />
      }
    </svg>
  `,
  host: {
    '[class.plasma]': "component() === 'Plasma'",
    '[class.positive]': 'positive()',
    '[class.unknown]': '!value()',
    '[class.large]': 'large()',
  },
  styles: `
    :host {
      display: inline-block;
      flex: none;
      width: 45px;
      height: 46px;
      vertical-align: middle;
    }
    :host(.large) {
      width: 85px;
      height: 88px;
    }
    svg {
      display: block;
      width: 100%;
      height: 100%;
      overflow: visible;
    }
    .body {
      fill: var(--drop-red);
    }
    text {
      fill: #fff;
      font-size: 21px;
      font-weight: 700;
    }
    :host(.plasma) .body {
      fill: var(--drop-plasma);
    }
    :host(.plasma) text {
      fill: var(--drop-plasma-ink);
    }
    :host(.unknown) .body {
      fill: none;
      stroke: var(--line-strong);
      stroke-dasharray: 4 3;
      stroke-width: 1.5;
    }
    :host(.unknown) text {
      fill: var(--ink);
    }
    .rh {
      fill: var(--surface);
      stroke: var(--ink);
      stroke-width: 1.75;
    }
    .sign {
      fill: none;
      stroke: var(--ink);
      stroke-linecap: round;
      stroke-width: 2.75;
    }
    :host(.positive) .rh {
      fill: var(--ink);
      stroke: var(--surface);
    }
    :host(.positive) .sign {
      stroke: var(--surface);
    }
  `,
})
export class BloodDrop {
  readonly value = input.required<string | null>();
  readonly component = input<ComponentType>('RedCells');
  readonly large = input(false);
  protected readonly abo = computed(() => this.value()?.slice(0, -1) ?? '');
  protected readonly positive = computed(() => this.value()?.endsWith('+') ?? false);
  protected readonly spoken = computed(() =>
    this.value()
      ? `${this.abo()} ${this.positive() ? texts.history.rhPositive : texts.history.rhNegative}`
      : texts.common.unknownGroup,
  );
}
