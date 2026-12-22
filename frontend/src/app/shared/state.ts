import { Component, computed, input } from '@angular/core';
import { ApiError } from '../core/errors';
import { texts } from '../core/texts';
import { Icon, IconName } from './icon';

@Component({
  selector: 'app-state',
  imports: [Icon],
  template: `
    <app-icon [name]="error() ? 'alert' : icon()" [size]="26" />
    @if (page()) {
      <h1>{{ title() }}</h1>
    } @else {
      <h3>{{ title() ?? t.list.failed }}</h3>
    }
    <p>{{ message() }}</p>
    <div class="row"><ng-content /></div>
  `,
  host: { '[attr.role]': 'error() ? "alert" : null' },
  styles: `
    :host {
      display: grid;
      justify-items: center;
      gap: 6px;
      padding: 28px var(--panel-pad) 32px;
      text-align: center;
    }
    h1 {
      font-size: var(--text-lg);
    }
    app-icon {
      margin-bottom: 6px;
      color: var(--ink-2);
    }
    p {
      max-width: 46ch;
      color: var(--ink-2);
      font-size: var(--text-sm);
    }
    .row {
      justify-content: center;
      margin-top: 10px;
    }
    .row:empty {
      display: none;
    }
  `,
})
export class State {
  protected readonly t = texts;
  readonly icon = input<IconName>('info');
  readonly page = input(false);
  readonly title = input<string>();
  readonly text = input<string>('');
  readonly error = input<ApiError>();
  protected readonly message = computed(() => this.text() || this.error()?.text || '');
}

@Component({
  selector: 'app-skeleton-rows',
  template: `
    <span class="sr-only" role="status">{{ t.app.loading }}</span>
    @for (row of lines(); track row) {
      <div class="line">
        <span class="skeleton" style="width: 46px; height: 26px"></span>
        <span class="skeleton" [style.width.%]="22 + ((row * 7) % 16)"></span>
        <span class="skeleton" style="width: 14%"></span>
        <span class="skeleton end" style="width: 16%"></span>
      </div>
    }
  `,
  styles: `
    .line {
      display: flex;
      align-items: center;
      gap: 24px;
      height: 53px;
      padding: 0 var(--panel-pad);
      border-bottom: 1px solid var(--line);
    }
    .line:last-child {
      border-bottom: 0;
    }
    .end {
      margin-left: auto;
    }
  `,
})
export class SkeletonRows {
  protected readonly t = texts;
  readonly rows = input(8);
  protected readonly lines = computed(() => Array.from({ length: this.rows() }, (_, i) => i));
}
