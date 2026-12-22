import { Component, computed, inject, input, numberAttribute } from '@angular/core';
import { RouterLink } from '@angular/router';
import { map, switchMap } from 'rxjs';
import { Api } from '../core/api';
import { live } from '../core/live';
import { BloodUnit } from '../core/models';
import { PIPES } from '../core/pipes';
import { Refresh } from '../core/refresh';
import { fill, lookup, texts } from '../core/texts';
import { DiscardForm } from '../forms/discard-form';
import { BloodDrop } from '../shared/blood-drop';
import { Dialogs } from '../shared/dialogs';
import { History, historyOf } from '../shared/history';
import { Icon } from '../shared/icon';
import { PageHeader } from '../shared/page-header';
import { SkeletonRows, State } from '../shared/state';
import { ComponentLabel, DonationStatusTag, Expiry, UnitStatusTag } from '../shared/tags';
import { Toast } from '../shared/toast';
import { Write } from '../shared/write';

@Component({
  imports: [
    ...PIPES,
    BloodDrop,
    ComponentLabel,
    DonationStatusTag,
    Expiry,
    History,
    Icon,
    PageHeader,
    RouterLink,
    SkeletonRows,
    State,
    UnitStatusTag,
    Write,
  ],
  template: `
    <app-page-header back="units" [title]="title()" [live]="unit">
      @if (unit.value(); as item) {
        <app-unit-status beside [value]="item.status" [expired]="item.isExpired" />
      }
      @if (unit.value(); as item) {
        @if (item.status === 'Available') {
          <button class="btn danger" type="button" appWrite (click)="discard(item)">
            <app-icon name="trash" />{{ t.units.discard }}
          </button>
        }
      }
    </app-page-header>
    @if (unit.value(); as item) {
      @if (item.isExpired && item.status === 'Available') {
        <p class="notice danger"><app-icon name="alert" />{{ t.units.expiredNote }}</p>
      }
      <div class="columns">
        <div class="stack">
          <section class="panel main">
            <div class="lead">
              <app-drop [value]="item.bloodGroup" [component]="item.componentType" [large]="true" />
              <div>
                <p class="what"><app-component [value]="item.componentType" /></p>
                <p class="muted">{{ item.volumeMl | volume }}</p>
              </div>
            </div>
            <dl class="facts">
              <div>
                <dt>{{ t.units.expiry }}</dt>
                <dd><app-expiry [unit]="item" [tagged]="true" /></dd>
              </div>
              @if (item.bloodRequestId; as requestId) {
                <div>
                  <dt>{{ t.units.request }}</dt>
                  <dd>
                    <a [routerLink]="['/requests', requestId]">{{
                      t.requests.one | fill: { id: requestId }
                    }}</a>
                  </dd>
                </div>
              }
              @if (item.discardReason; as reason) {
                <div class="wide">
                  <dt>{{ t.units.discardReason }}</dt>
                  <dd>{{ translate(reason) }}</dd>
                </div>
              }
            </dl>
          </section>
          <app-history [source]="history" />
        </div>
        <aside class="panel">
          <div class="panel-head">
            <h2>{{ t.units.origin }}</h2>
          </div>
          <div class="panel-body">
            @if (origin.value(); as from) {
              <dl class="facts">
                <div class="wide">
                  <dt>{{ t.units.donor }}</dt>
                  <dd>
                    <a [routerLink]="['/donors', from.donor.id]"
                      >{{ from.donor.firstName }} {{ from.donor.lastName }}</a
                    >
                  </dd>
                </div>
                <div class="wide">
                  <dt>{{ t.units.donation }}</dt>
                  <dd>{{ from.donation.date | day }}, {{ from.donation.volumeMl | volume }}</dd>
                </div>
                <div class="wide">
                  <dt>{{ t.donation.resultTitle }}</dt>
                  <dd><app-donation-status [value]="from.donation.status" /></dd>
                </div>
              </dl>
            } @else if (origin.error(); as problem) {
              <p class="muted">{{ problem.text }}</p>
            } @else {
              <span class="skeleton"></span>
            }
          </div>
        </aside>
      </div>
    } @else if (unit.error(); as problem) {
      <section class="panel">
        @if (problem.status === 404) {
          <app-state icon="search" [title]="t.units.missing" [text]="t.units.missingText">
            <a class="btn primary" routerLink="/units">{{ t.units.toList }}</a>
          </app-state>
        } @else {
          <app-state [error]="problem">
            <button class="btn" type="button" (click)="unit.reload()">{{ t.actions.retry }}</button>
          </app-state>
        }
      </section>
    } @else {
      <section class="panel"><app-skeleton-rows [rows]="5" /></section>
    }
  `,
  styles: `
    .main {
      display: grid;
      gap: 20px;
      padding: var(--panel-pad);
    }
    .lead {
      display: flex;
      align-items: center;
      gap: 18px;
    }
    .what {
      font-size: var(--text-lg);
      font-weight: 600;
    }
  `,
  host: { class: 'page' },
})
export class UnitDetail {
  protected readonly t = texts;
  private readonly api = inject(Api);
  private readonly dialogs = inject(Dialogs);
  private readonly refresh = inject(Refresh);
  private readonly toast = inject(Toast);
  readonly id = input.required({ transform: numberAttribute });
  protected readonly title = computed(() => fill(texts.units.one, { id: this.id() }));
  protected readonly unit = live(
    () => this.id(),
    (id) => this.api.unit(id),
  );
  protected readonly history = historyOf('blood-units', this.id);
  protected readonly origin = live(
    () => this.unit.value()?.donationId,
    (id) =>
      this.api
        .donation(id)
        .pipe(
          switchMap((donation) =>
            this.api.donor(donation.donorId).pipe(map((donor) => ({ donation, donor }))),
          ),
        ),
  );

  protected translate(reason: string): string {
    return lookup(texts.units.reasons, reason) ?? reason;
  }

  protected discard(unit: BloodUnit): void {
    this.dialogs.open<BloodUnit>(DiscardForm, unit, 480).subscribe((saved) => {
      if (!saved) return;
      this.refresh.now();
      this.toast.ok(fill(texts.units.discarded, { id: unit.id }));
    });
  }
}
