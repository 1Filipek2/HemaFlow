import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin, map, of, switchMap } from 'rxjs';
import { Api } from '../core/api';
import { EXPIRES_SOON_DAYS, LOW_STOCK_MAX, countByGroup } from '../core/blood';
import { addDays, today } from '../core/format';
import { live } from '../core/live';
import { BLOOD_GROUPS, BloodRequest, COMPONENTS } from '../core/models';
import { PIPES } from '../core/pipes';
import { texts } from '../core/texts';
import { BloodDrop } from '../shared/blood-drop';
import { BloodGroup } from '../shared/blood-group';
import { Icon } from '../shared/icon';
import { PageHeader } from '../shared/page-header';
import { SkeletonRows, State } from '../shared/state';
import { ComponentLabel, Expiry, PriorityLabel, RequestStatusTag } from '../shared/tags';

const SHOWN = 6;
const URGENCY = { Emergency: 0, Urgent: 1, Routine: 2 } as const;

function byUrgency(a: BloodRequest, b: BloodRequest): number {
  return URGENCY[a.priority] - URGENCY[b.priority] || a.createdAt.localeCompare(b.createdAt);
}

@Component({
  selector: 'app-lab-overview',
  imports: [
    ...PIPES,
    BloodDrop,
    BloodGroup,
    ComponentLabel,
    Expiry,
    Icon,
    PageHeader,
    PriorityLabel,
    RequestStatusTag,
    RouterLink,
    SkeletonRows,
    State,
  ],
  templateUrl: './overview-lab.html',
  styleUrl: './overview-lab.scss',
  host: { class: 'page' },
})
export class LabOverview {
  protected readonly t = texts;
  private readonly api = inject(Api);
  protected readonly groups = BLOOD_GROUPS;
  protected readonly days = EXPIRES_SOON_DAYS;
  protected readonly low = LOW_STOCK_MAX;

  private readonly requestsIn = (status: string) =>
    this.api.requests({ status, sort: '-priority', pageSize: 100 });

  protected readonly requests = live(
    () => 'requests',
    () =>
      forkJoin({
        fresh: this.requestsIn('New'),
        held: this.requestsIn('OnHold'),
        ready: this.requestsIn('Allocated'),
      }),
    {
      rows: ({ fresh, held, ready }) => [...fresh.items, ...held.items, ...ready.items],
    },
  );
  protected readonly stock = live(
    () => 'stock',
    () => this.api.allUnits({ status: 'Available' }),
  );
  protected readonly testing = live(
    () => 'testing',
    () =>
      this.api.allUnits({ status: 'Quarantined' }).pipe(
        switchMap((units) => {
          const ids = [...new Set(units.map((unit) => unit.donationId))].sort((a, b) => a - b);
          const shown = ids
            .slice(0, SHOWN)
            .map((id) =>
              this.api
                .donation(id)
                .pipe(
                  switchMap((donation) =>
                    this.api
                      .donor(donation.donorId)
                      .pipe(map((donor) => ({ id, donation, donor }))),
                  ),
                ),
            );
          return (shown.length > 0 ? forkJoin(shown) : of([])).pipe(
            map((donations) => ({ count: ids.length, donations })),
          );
        }),
      ),
    { rows: ({ donations }) => donations },
  );

  protected readonly waiting = computed(() => {
    const data = this.requests.value();
    if (!data) return undefined;
    return {
      count: data.fresh.totalCount + data.held.totalCount,
      fresh: data.fresh.totalCount,
      held: data.held.totalCount,
      items: [...data.fresh.items, ...data.held.items].sort(byUrgency).slice(0, SHOWN),
    };
  });
  protected readonly ready = computed(() => {
    const data = this.requests.value()?.ready;
    return data && { count: data.totalCount, items: [...data.items].sort(byUrgency).slice(0, 4) };
  });
  protected readonly matrix = computed(() => {
    const units = this.stock.value();
    return (
      units &&
      COMPONENTS.map((component) => {
        const counts = countByGroup(units, component);
        const cells = BLOOD_GROUPS.map((group) => ({ group, count: counts.get(group) ?? 0 }));
        const expired = units.filter((unit) => unit.componentType === component && unit.isExpired);
        return {
          component,
          cells,
          total: cells.reduce((sum, cell) => sum + cell.count, 0),
          expired: expired.length,
          expiredGroups: [...new Set(expired.map((unit) => unit.bloodGroup))].join(', '),
        };
      })
    );
  });
  protected readonly expiring = computed(() => {
    const units = this.stock.value();
    if (!units) return undefined;
    const limit = addDays(today(), EXPIRES_SOON_DAYS);
    const items = units
      .filter((unit) => unit.expiryDate <= limit)
      .sort((a, b) => a.expiryDate.localeCompare(b.expiryDate));
    return {
      limit,
      count: items.length,
      expired: items.filter((unit) => unit.isExpired).length,
      items: items.slice(0, SHOWN),
    };
  });
}
