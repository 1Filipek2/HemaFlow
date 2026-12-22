import { Component, computed, input } from '@angular/core';
import { addDays, today } from '../core/format';
import { EXPIRES_SOON_DAYS } from '../core/blood';
import {
  BloodUnit,
  ComponentType,
  DonationStatus,
  Eligibility,
  Priority,
  RequestStatus,
  UnitStatus,
} from '../core/models';
import { DayPipe, FromNowPipe } from '../core/pipes';
import { texts } from '../core/texts';
import { Icon, IconName } from './icon';

type Tone = '' | 'info' | 'ok' | 'warn' | 'ready' | 'danger';

const REQUEST: Record<RequestStatus, [Tone, IconName]> = {
  New: ['info', 'add'],
  OnHold: ['warn', 'clock'],
  Allocated: ['ready', 'unlock'],
  Issued: ['ok', 'check'],
  Cancelled: ['', 'ban'],
};
const UNIT: Record<UnitStatus, [Tone, IconName]> = {
  Quarantined: ['warn', 'flask'],
  Available: ['info', 'stock'],
  Allocated: ['ready', 'unlock'],
  Issued: ['ok', 'check'],
  Discarded: ['', 'ban'],
};
const DONATION: Record<DonationStatus, [Tone, IconName]> = {
  Collected: ['warn', 'flask'],
  Released: ['ok', 'check'],
  Discarded: ['', 'ban'],
};
const ELIGIBILITY: Record<Eligibility, [Tone, IconName]> = {
  Eligible: ['ok', 'check'],
  IntervalDeferral: ['warn', 'clock'],
  AgeDeferral: ['', 'ban'],
};

const TAG = `<span class="tag {{ look()[0] }}"><app-icon [name]="look()[1]" [size]="14" />{{ text() }}</span>`;

@Component({ selector: 'app-request-status', imports: [Icon], template: TAG })
export class RequestStatusTag {
  readonly value = input.required<RequestStatus>();
  protected readonly look = computed(() => REQUEST[this.value()]);
  protected readonly text = computed(() => texts.requestStatus[this.value()]);
}

@Component({ selector: 'app-unit-status', imports: [Icon], template: TAG })
export class UnitStatusTag {
  readonly value = input.required<UnitStatus>();
  readonly expired = input(false);
  private readonly unusable = computed(() => this.expired() && this.value() === 'Available');
  protected readonly look = computed((): [Tone, IconName] =>
    this.unusable() ? ['danger', 'alert'] : UNIT[this.value()],
  );
  protected readonly text = computed(() =>
    this.unusable() ? texts.expiry.expired : texts.unitStatus[this.value()],
  );
}

@Component({ selector: 'app-donation-status', imports: [Icon], template: TAG })
export class DonationStatusTag {
  readonly value = input.required<DonationStatus>();
  protected readonly look = computed(() => DONATION[this.value()]);
  protected readonly text = computed(() => texts.donationStatus[this.value()]);
}

@Component({ selector: 'app-eligibility', imports: [Icon], template: TAG })
export class EligibilityTag {
  readonly value = input.required<Eligibility>();
  protected readonly look = computed(() => ELIGIBILITY[this.value()]);
  protected readonly text = computed(() => texts.eligibility[this.value()]);
}

@Component({
  selector: 'app-priority',
  imports: [Icon],
  template: `
    @if (value() !== 'Routine') {
      <app-icon [name]="value() === 'Emergency' ? 'siren' : 'urgent'" [size]="16" />
    }
    {{ text() }}
  `,
  host: { '[class]': 'value()' },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      vertical-align: middle;
      color: var(--ink-2);
    }
    :host(.Urgent) {
      color: var(--warn-text);
      font-weight: 500;
    }
    :host(.Emergency) {
      color: var(--danger-text);
      font-weight: 600;
    }
  `,
})
export class PriorityLabel {
  readonly value = input.required<Priority>();
  protected readonly text = computed(() => texts.priority[this.value()]);
}

@Component({
  selector: 'app-component',
  imports: [Icon],
  template: `<app-icon [name]="value() === 'RedCells' ? 'redCells' : 'plasma'" [size]="17" />{{
      text()
    }}`,
  host: { '[class]': 'value()' },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 7px;
      vertical-align: middle;
      white-space: nowrap;
    }
    :host(.RedCells) app-icon {
      color: var(--red-cells);
    }
    :host(.RedCells) ::ng-deep svg {
      fill: currentColor;
    }
    :host(.Plasma) app-icon {
      color: var(--plasma);
    }
  `,
})
export class ComponentLabel {
  readonly value = input.required<ComponentType>();
  protected readonly text = computed(() => texts.componentType[this.value()]);
}

@Component({
  selector: 'app-expiry',
  imports: [DayPipe, FromNowPipe, Icon],
  template: `
    <span class="nowrap">{{ unit().expiryDate | day }}</span>
    @if (matters()) {
      <span class="note" [class.expired]="unit().isExpired" [class.soon]="soon()">
        @if (unit().isExpired || soon()) {
          <app-icon [name]="unit().isExpired ? 'alert' : 'clock'" [size]="14" />
        }
        {{ unit().isExpired ? t.expiry.expired : (unit().expiryDate | fromNow) }}
      </span>
    }
  `,
  styles: `
    :host {
      display: inline-flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 2px 10px;
    }
    .note {
      display: inline-flex;
      align-items: center;
      gap: 5px;
      color: var(--ink-2);
      font-size: var(--text-sm);
    }
    .soon {
      color: var(--warn-text);
      font-weight: 500;
    }
    .expired {
      color: var(--danger-text);
      font-weight: 600;
    }
  `,
})
export class Expiry {
  protected readonly t = texts;
  readonly unit = input.required<BloodUnit>();
  readonly tagged = input(false);
  protected readonly matters = computed(
    () =>
      !['Issued', 'Discarded'].includes(this.unit().status) &&
      !(this.tagged() && this.unit().isExpired && this.unit().status === 'Available'),
  );
  protected readonly soon = computed(
    () => !this.unit().isExpired && this.unit().expiryDate <= addDays(today(), EXPIRES_SOON_DAYS),
  );
}
