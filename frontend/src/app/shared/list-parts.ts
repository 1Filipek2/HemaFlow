import { Component, computed, input, model, output } from '@angular/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatTooltip } from '@angular/material/tooltip';
import { isoFromLocal, localFromIso } from '../core/format';
import { Paged } from '../core/models';
import { fill, lookup, texts } from '../core/texts';
import { ListQuery } from '../core/list-query';
import { Icon } from './icon';

let nextId = 0;

@Component({
  selector: 'app-pager',
  imports: [Icon],
  template: `
    <span class="muted small">{{ range() }}</span>
    @if (result().totalPages > 1) {
      <nav [attr.aria-label]="pageText()">
        <button
          class="btn icon"
          type="button"
          [disabled]="result().page <= 1"
          [attr.aria-label]="t.list.previous"
          (click)="page.emit(result().page - 1)"
        >
          <app-icon name="left" />
        </button>
        <span class="small">{{ pageText() }}</span>
        <button
          class="btn icon"
          type="button"
          [disabled]="result().page >= result().totalPages"
          [attr.aria-label]="t.list.next"
          (click)="page.emit(result().page + 1)"
        >
          <app-icon name="right" />
        </button>
      </nav>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: var(--s2) var(--s4);
      min-height: 60px;
      padding: var(--s2) var(--panel-pad);
      border-top: 1px solid var(--line);
    }
    nav {
      display: flex;
      align-items: center;
      gap: var(--s3);
    }
  `,
})
export class Pager {
  protected readonly t = texts;
  readonly result = input.required<Paged<unknown>>();
  readonly page = output<number>();
  protected readonly range = computed(() => {
    const { page, pageSize, items, totalCount } = this.result();
    const from = (page - 1) * pageSize + 1;
    return fill(texts.list.range, { from, to: from + items.length - 1, total: totalCount });
  });
  protected readonly pageText = computed(() =>
    fill(texts.list.page, { page: this.result().page, total: this.result().totalPages }),
  );
}

@Component({
  selector: 'app-filter',
  template: `
    <label class="field">
      {{ label() }}
      <select [class.active]="marked() && !!value()" [value]="value()" (change)="pick($event)">
        @if (allowAll()) {
          <option value="" [selected]="!value()">{{ allText() }}</option>
        }
        @for (option of options(); track option[0]) {
          <option [value]="option[0]" [selected]="option[0] === value()">{{ option[1] }}</option>
        }
      </select>
    </label>
  `,
})
export class Filter {
  protected readonly t = texts;
  readonly label = input.required<string>();
  readonly options = input.required<readonly (readonly [string, string])[]>();
  readonly allowAll = input(true);
  readonly allText = input(texts.list.all);
  readonly marked = input(true);
  readonly value = model.required<string>();

  protected pick(event: Event): void {
    this.value.set((event.target as HTMLSelectElement).value);
  }
}

@Component({
  selector: 'app-date-filter',
  imports: [Icon, MatDatepickerModule, MatTooltip],
  template: `
    <div class="field">
      <label [for]="id">{{ label() }}</label>
      <span class="box">
        <input
          type="text"
          inputmode="numeric"
          autocomplete="off"
          placeholder="31. 12. 2026"
          [id]="id"
          [class.active]="marked() && !!value()"
          [matDatepicker]="picker"
          [max]="max() ? toDate(max()) : null"
          [value]="value() ? toDate(value()) : null"
          (dateChange)="pick($event.value)"
        />
        <button
          type="button"
          [attr.aria-label]="t.list.calendar"
          [matTooltip]="t.list.calendar"
          (click)="picker.open()"
        >
          <app-icon name="calendar" />
        </button>
      </span>
    </div>
    <mat-datepicker #picker />
  `,
  styles: `
    .box {
      display: grid;
      position: relative;
    }
    input {
      width: 100%;
      height: 40px;
      padding: 0 40px 0 var(--s3);
      border: 1px solid var(--line-strong);
      border-radius: var(--r-control);
      background: var(--surface);
      color: var(--ink);
      font: inherit;
      font-size: var(--text-md);
    }
    input::placeholder {
      color: var(--ink-2);
    }
    input.active {
      border-color: var(--brand-text);
      box-shadow: inset 0 0 0 1px var(--brand-text);
    }
    button {
      position: absolute;
      top: 0;
      right: 0;
      display: grid;
      place-items: center;
      width: 40px;
      height: 100%;
      border: 0;
      background: none;
      color: var(--ink-2);
      cursor: pointer;
    }
    @media (max-width: 719px) {
      input {
        height: 44px;
        padding-right: 36px;
        padding-left: 10px;
        font-size: 1rem;
      }
    }
  `,
})
export class DateFilter {
  protected readonly t = texts;
  protected readonly id = `date-${nextId++}`;
  protected readonly toDate = localFromIso;
  readonly label = input.required<string>();
  readonly value = input.required<string>();
  readonly max = input('');
  readonly marked = input(true);
  readonly valueChange = output<string>();

  protected pick(date: Date | null): void {
    this.valueChange.emit(date ? isoFromLocal(date) : '');
  }
}

@Component({
  selector: 'th[appSort]',
  imports: [Icon],
  template: `
    <button type="button" [attr.aria-label]="label()" (click)="toggle()">
      {{ name() }}
      <app-icon [name]="descending() ? 'down' : 'up'" [size]="14" [class.idle]="!active()" />
    </button>
  `,
  host: { '[attr.aria-sort]': 'active() ? (descending() ? "descending" : "ascending") : null' },
  styles: `
    button {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      margin: 0 -6px;
      padding: 4px 6px;
      border: 0;
      border-radius: var(--r-label);
      background: none;
      color: inherit;
      font: inherit;
      cursor: pointer;
    }
    button:hover {
      color: var(--ink);
    }
    .idle {
      opacity: 0;
    }
    button:hover .idle {
      opacity: 0.6;
    }
  `,
})
export class SortHead {
  readonly appSort = input.required<string>();
  readonly names = input.required<object>();
  readonly query = input.required<ListQuery>();
  readonly fallback = input.required<string>();
  private readonly current = computed(() => this.query().get('sort') || this.fallback());
  protected readonly name = computed(() => lookup(this.names(), this.appSort()) ?? '');
  protected readonly label = computed(() => fill(texts.list.sortBy, { name: this.name() }));
  protected readonly active = computed(() => this.current().replace('-', '') === this.appSort());
  protected readonly descending = computed(() => this.active() && this.current().startsWith('-'));

  protected toggle(): void {
    const next = this.active() && !this.descending() ? `-${this.appSort()}` : this.appSort();
    this.query().set('sort', next === this.fallback() ? '' : next);
  }
}

@Component({
  selector: 'app-sort-select',
  imports: [Filter],
  template: `
    <app-filter
      [label]="t.list.sort"
      [options]="options()"
      [allowAll]="false"
      [marked]="false"
      [value]="query().get('sort') || fallback()"
      (valueChange)="query().set('sort', $event === fallback() ? '' : $event)"
    />
  `,
  styles: `
    :host {
      display: none;
    }
    @media (max-width: 1199px) {
      :host {
        display: block;
      }
    }
    @media (max-width: 719px) {
      :host(.alone) {
        grid-column: 1 / -1;
      }
    }
  `,
})
export class SortSelect {
  protected readonly t = texts;
  readonly names = input.required<Record<string, string>>();
  readonly query = input.required<ListQuery>();
  readonly fallback = input.required<string>();
  protected readonly options = computed(() =>
    Object.entries(this.names()).flatMap(([field, name]) => [
      [field, `${name} ↑`] as const,
      [`-${field}`, `${name} ↓`] as const,
    ]),
  );
}
