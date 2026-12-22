import { Component, Signal, inject, input, signal } from '@angular/core';
import { MatTooltip } from '@angular/material/tooltip';
import { Api } from '../core/api';
import { Directory } from '../core/directory';
import { formatDate, formatMoment, formatVolume } from '../core/format';
import { Live, live } from '../core/live';
import { ChangeEntry, Entity, FieldChange, Paged } from '../core/models';
import { PIPES } from '../core/pipes';
import { fill, lookup, texts } from '../core/texts';
import { SkeletonRows, State } from './state';

const PAGE = 10;
const MAX = 100;

export interface HistorySource {
  entity: Entity;
  live: Live<Paged<ChangeEntry>>;
  more: () => void;
}

export function historyOf(entity: Entity, id: Signal<number>): HistorySource {
  const api = inject(Api);
  const size = signal(PAGE);
  return {
    entity,
    live: live(
      () => ({ id: id(), size: size() }),
      (key) => api.history(entity, key.id, key.size),
      { keep: true, rows: (result) => result.items },
    ),
    more: () => size.update((value) => Math.min(MAX, value + 30)),
  };
}

@Component({
  selector: 'app-history',
  imports: [...PIPES, MatTooltip, SkeletonRows, State],
  template: `
    @let source = this.source();
    <div class="panel-head">
      <h2>{{ t.history.title }}</h2>
    </div>
    @if (source.live.value(); as result) {
      <ol>
        @for (entry of result.items; track entry.id) {
          <li [class.fresh]="source.live.changed().has(entry.id)">
            <div class="who">
              <strong>{{ t.history.action[entry.action] }}</strong>
              <span class="mail">{{ entry.changedByEmail }}</span>
              <time
                [attr.datetime]="entry.changedAt"
                [matTooltip]="entry.changedAt | moment"
                class="muted small"
                >{{ entry.changedAt | fromNow }}</time
              >
            </div>
            @if (entry.action === 'Updated') {
              <dl>
                @for (change of entry.changes; track change.field) {
                  <div>
                    <dt>{{ name(change.field) }}</dt>
                    <dd>
                      <span class="sr-only">{{ t.history.was }}</span>
                      <del>{{ show(change, change.oldValue) }}</del>
                      <span class="sr-only">{{ t.history.is }}</span>
                      <ins>{{ show(change, change.newValue) }}</ins>
                    </dd>
                  </div>
                }
              </dl>
            } @else {
              <details>
                <summary>{{ entry.changes.length | plural: t.plural.fields }}</summary>
                <dl>
                  @for (change of entry.changes; track change.field) {
                    <div>
                      <dt>{{ name(change.field) }}</dt>
                      <dd>
                        <ins>{{ show(change, change.newValue ?? change.oldValue) }}</ins>
                      </dd>
                    </div>
                  }
                </dl>
              </details>
            }
          </li>
        } @empty {
          <app-state icon="history" [title]="t.history.empty" [text]="t.history.emptyText" />
        }
      </ol>
      @if (result.totalCount > result.items.length && result.items.length < 100) {
        <div class="panel-body">
          <button class="btn compact" type="button" (click)="source.more()">
            {{ t.history.more }}
          </button>
        </div>
      }
    } @else if (source.live.error(); as problem) {
      <app-state [title]="t.history.failed" [error]="problem">
        <button class="btn" type="button" (click)="source.live.reload()">
          {{ t.actions.retry }}
        </button>
      </app-state>
    } @else {
      <app-skeleton-rows [rows]="3" />
    }
  `,
  host: { class: 'panel no-print' },
  styles: `
    :host {
      display: block;
    }
    li {
      padding: 14px var(--panel-pad);
      border-top: 1px solid var(--line);
    }
    li.fresh {
      animation: noticed 8s ease-out;
    }
    .who {
      display: flex;
      flex-wrap: wrap;
      gap: 2px 10px;
      align-items: baseline;
    }
    .mail {
      overflow-wrap: anywhere;
    }
    time {
      margin-left: auto;
    }
    dl {
      display: grid;
      gap: 4px;
      margin-top: 8px;
      font-size: var(--text-sm);
    }
    dl div {
      display: grid;
      grid-template-columns: 170px 1fr;
      gap: 12px;
    }
    dt,
    summary {
      color: var(--ink-2);
    }
    dd {
      display: flex;
      flex-wrap: wrap;
      gap: 2px 10px;
      overflow-wrap: anywhere;
    }
    del {
      color: var(--ink-2);
    }
    ins {
      font-weight: 500;
      text-decoration: none;
    }
    summary {
      width: fit-content;
      margin-top: 4px;
      font-size: var(--text-sm);
      cursor: pointer;
    }
    @media (max-width: 719px) {
      li {
        padding: 12px 16px;
      }
      dl div {
        grid-template-columns: 1fr;
        gap: 0;
      }
      summary {
        padding: 10px 0;
      }
    }
  `,
})
export class History {
  protected readonly t = texts;
  private readonly directory = inject(Directory);
  readonly source = input.required<HistorySource>();

  protected name(field: string): string {
    return lookup(texts.history.fields, field) ?? field;
  }

  protected show({ field }: FieldChange, value: string | null): string {
    if (value === null || value === '') return texts.history.empty_value;
    if (field.endsWith('IsRhDPositive'))
      return value === 'True' ? texts.history.rhPositive : texts.history.rhNegative;
    if (field === 'VolumeMl') return formatVolume(Number(value));
    if (field === 'BloodEstablishmentId') return this.directory.stationName(Number(value)) || value;
    if (field === 'HospitalId') return this.directory.hospitalName(Number(value)) || value;
    if (['DonorId', 'DonationId', 'BloodRequestId'].includes(field))
      return fill(texts.history.record, { id: value });
    if (['CreatedAt', 'IssuedAt', 'TestedAt'].includes(field)) return formatMoment(value);
    if (['DateOfBirth', 'Date', 'ExpiryDate', 'IssueDate'].includes(field))
      return formatDate(value);
    return lookup(this.dictionary(field), value) ?? value;
  }

  private dictionary(field: string): object {
    if (field === 'Status') {
      const entity = this.source().entity;
      if (entity === 'blood-units') return texts.unitStatus;
      return entity === 'donations' ? texts.donationStatus : texts.requestStatus;
    }
    if (field === 'Priority') return texts.priority;
    if (field === 'ComponentType') return texts.componentType;
    if (field === 'HoldReason') return texts.holdReason;
    if (field === 'DiscardReason') return texts.units.reasons;
    return {};
  }
}
