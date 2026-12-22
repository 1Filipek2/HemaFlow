import { Component, inject, input } from '@angular/core';
import { MatTooltip } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { formatClock } from '../core/format';
import { ListName, Trail } from '../core/trail';
import { Live } from '../core/live';
import { Refresh } from '../core/refresh';
import { fill, texts } from '../core/texts';
import { Icon } from './icon';

@Component({
  selector: 'app-page-header',
  imports: [Icon, MatTooltip, RouterLink],
  template: `
    <div class="titles">
      @if (back(); as list) {
        <a class="back" [routerLink]="trail.listUrl(list)">
          <app-icon name="back" [size]="16" />{{ t.nav[list] }}
        </a>
      }
      <div class="title">
        <h1>{{ title() }}</h1>
        <ng-content select="[beside]" />
      </div>
      @if (live(); as source) {
        @if (source.loadedAt(); as time) {
          <p class="loaded" [class.failed]="source.refreshFailed()">
            {{ describe(source.refreshFailed(), time) }}
            <button
              type="button"
              [attr.aria-label]="t.actions.refresh"
              [matTooltip]="t.actions.refresh"
              (click)="refresh.now()"
            >
              <app-icon name="refresh" [size]="14" />
            </button>
          </p>
        }
      }
    </div>
    <div class="actions"><ng-content /></div>
  `,
  host: { class: 'no-print' },
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-start;
      justify-content: space-between;
      gap: var(--s3) var(--s5);
    }
    .titles {
      min-width: 0;
    }
    .title {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: var(--s2) var(--s3);
      min-height: 40px;
    }
    .back {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      min-height: 32px;
      color: var(--ink-2);
      font-size: var(--text-sm);
      font-weight: 500;
      text-decoration: none;
    }
    .back:hover {
      color: var(--ink);
      text-decoration: underline;
    }
    .loaded {
      display: flex;
      align-items: center;
      gap: 2px;
      color: var(--ink-2);
      font-size: var(--text-sm);
    }
    .failed {
      color: var(--danger-text);
    }
    button {
      display: grid;
      place-items: center;
      width: 32px;
      height: 32px;
      margin: -4px 0;
      border: 0;
      border-radius: var(--r-control);
      background: none;
      color: inherit;
      cursor: pointer;
    }
    button:hover {
      background: var(--sunken);
    }
    .actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--s2);
    }
    .actions:empty {
      display: none;
    }
    @media (max-width: 719px) {
      .back {
        min-height: 44px;
        margin-block: -8px 0;
      }
      .actions {
        flex-wrap: nowrap;
        width: 100%;
      }
      .actions ::ng-deep > .btn:not(.icon) {
        flex: 0 1 auto;
        gap: 6px;
        padding: 0 10px;
        white-space: nowrap;
      }
      button {
        width: 44px;
        height: 44px;
        margin: -10px 0;
      }
    }
  `,
})
export class PageHeader {
  protected readonly t = texts;
  protected readonly refresh = inject(Refresh);
  protected readonly trail = inject(Trail);
  readonly back = input<ListName>();
  readonly title = input.required<string>();
  readonly live = input<Live<unknown>>();

  protected describe(failed: boolean, time: Date): string {
    return fill(failed ? texts.live.failed : texts.live.loadedAt, { time: formatClock(time) });
  }
}
