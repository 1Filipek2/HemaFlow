import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { Api } from '../core/api';
import { live } from '../core/live';
import { PIPES } from '../core/pipes';
import { texts } from '../core/texts';
import { Availability } from './availability';
import { BloodGroup } from '../shared/blood-group';
import { Icon } from '../shared/icon';
import { PageHeader } from '../shared/page-header';
import { SkeletonRows, State } from '../shared/state';
import { PriorityLabel, RequestStatusTag } from '../shared/tags';

@Component({
  selector: 'app-hospital-overview',
  imports: [
    ...PIPES,
    Availability,
    BloodGroup,
    Icon,
    PageHeader,
    PriorityLabel,
    RequestStatusTag,
    RouterLink,
    SkeletonRows,
    State,
  ],
  template: `
    <app-page-header [title]="t.overview.title" [live]="data">
      <a class="btn primary" routerLink="/requests" [queryParams]="{ open: 'new' }">
        <app-icon name="add" />{{ t.requests.new }}
      </a>
    </app-page-header>
    @if (data.value(); as value) {
      <section class="panel">
        <div class="panel-head">
          <h2>{{ t.overview.hospitalOpen }}</h2>
        </div>
        <ul class="open">
          @for (status of open; track status) {
            <li>
              <a routerLink="/requests" [queryParams]="{ status }">
                <strong>{{ value[status].totalCount }}</strong>
                <app-request-status [value]="status" />
                <span class="muted small">{{ t.overview.next[status] }}</span>
              </a>
            </li>
          }
        </ul>
      </section>
      <app-availability />
      <section class="panel">
        <div class="panel-head">
          <h2>{{ t.overview.hospitalLatest }}</h2>
          <a class="small tap" routerLink="/requests">{{ t.actions.showAll }}</a>
        </div>
        <ul>
          @for (request of value.latest.items; track request.id) {
            <li class="item" [class.fresh]="data.changed().has(request.id)">
              <a class="line" [routerLink]="['/requests', request.id]">
                <app-group [value]="request.patientBloodGroup" />
                <span class="text">
                  <strong
                    >{{ request.quantity | plural: t.plural.units }}
                    {{ t.componentOf[request.componentType] }}</strong
                  >
                  <span class="muted small"
                    >{{ t.requests.one | fill: { id: request.id } }},
                    {{ request.createdAt | fromNow }}</span
                  >
                </span>
                <span class="marks">
                  <app-priority class="small" [value]="request.priority" />
                  <app-request-status [value]="request.status" />
                </span>
              </a>
            </li>
          } @empty {
            <app-state
              icon="requests"
              [title]="t.overview.hospitalEmpty"
              [text]="t.overview.hospitalEmptyText"
            />
          }
        </ul>
      </section>
    } @else if (data.error(); as problem) {
      <section class="panel">
        <app-state [error]="problem">
          <button class="btn" type="button" (click)="data.reload()">{{ t.actions.retry }}</button>
        </app-state>
      </section>
    } @else {
      <section class="panel"><app-skeleton-rows [rows]="6" /></section>
    }
  `,
  styles: `
    app-availability:empty {
      display: none;
    }
    .open {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      border-top: 1px solid var(--line);
    }
    .open li + li {
      border-left: 1px solid var(--line);
    }
    .open a {
      display: grid;
      grid-template-columns: auto 1fr;
      align-items: center;
      gap: 6px 12px;
      height: 100%;
      padding: 16px var(--panel-pad);
      color: inherit;
      text-decoration: none;
    }
    .open a:hover,
    .line:hover {
      background: var(--hover);
    }
    .open strong {
      font-size: var(--text-xl);
      font-weight: 600;
      line-height: 1.2;
    }
    .open .muted {
      grid-column: 1 / -1;
    }
    .item {
      border-top: 1px solid var(--line);
    }
    .fresh {
      animation: noticed 8s ease-out;
    }
    .line {
      display: flex;
      align-items: center;
      gap: 14px;
      min-height: 62px;
      padding: 9px var(--panel-pad);
      color: inherit;
      text-decoration: none;
    }
    .text {
      display: grid;
      min-width: 0;
      margin-right: auto;
    }
    .marks {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: flex-end;
      gap: 4px 14px;
    }
    @media (max-width: 719px) {
      .open {
        grid-template-columns: 1fr;
      }
      .open li + li {
        border-top: 1px solid var(--line);
        border-left: 0;
      }
      .open a,
      .line {
        padding-right: 16px;
        padding-left: 16px;
      }
      .marks {
        flex-direction: column;
        align-items: flex-end;
      }
    }
  `,
  host: { class: 'page' },
})
export class HospitalOverview {
  protected readonly t = texts;
  private readonly api = inject(Api);
  protected readonly open = ['New', 'OnHold', 'Allocated'] as const;
  private readonly count = (status: string) => this.api.requests({ status, pageSize: 1 });
  protected readonly data = live(
    () => 'hospital',
    () =>
      forkJoin({
        New: this.count('New'),
        OnHold: this.count('OnHold'),
        Allocated: this.count('Allocated'),
        latest: this.api.requests({ pageSize: 6 }),
      }),
    { rows: ({ latest }) => latest.items },
  );
}
