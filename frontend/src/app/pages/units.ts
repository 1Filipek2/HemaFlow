import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api } from '../core/api';
import { isIsoDate } from '../core/format';
import { listQuery } from '../core/list-query';
import { live } from '../core/live';
import { BLOOD_GROUPS, COMPONENTS, UNIT_STATUSES } from '../core/models';
import { PIPES } from '../core/pipes';
import { texts } from '../core/texts';
import { BloodGroup } from '../shared/blood-group';
import { Icon } from '../shared/icon';
import { DateFilter, Filter, Pager, SortHead, SortSelect } from '../shared/list-parts';
import { PageHeader } from '../shared/page-header';
import { SkeletonRows, State } from '../shared/state';
import { ComponentLabel, Expiry, UnitStatusTag } from '../shared/tags';

@Component({
  imports: [
    ...PIPES,
    BloodGroup,
    ComponentLabel,
    DateFilter,
    Expiry,
    Filter,
    Icon,
    PageHeader,
    Pager,
    RouterLink,
    SkeletonRows,
    SortHead,
    SortSelect,
    State,
    UnitStatusTag,
  ],
  templateUrl: './units.html',
  host: { class: 'page' },
})
export class Units {
  protected readonly t = texts;
  private readonly api = inject(Api);
  protected readonly query = listQuery();
  protected readonly fallback = 'expiryDate';
  protected readonly groups = BLOOD_GROUPS.map((group) => [group, group] as const);
  protected readonly components = COMPONENTS.map((c) => [c, texts.componentType[c]] as const);
  protected readonly statuses = UNIT_STATUSES.map((s) => [s, texts.unitStatus[s]] as const);
  protected readonly expiresBy = computed(() => {
    const value = this.query.get('expiresBy');
    return isIsoDate(value) ? value : '';
  });
  protected readonly list = live(
    () => ({
      bloodGroup: this.query.get('bloodGroup'),
      componentType: this.query.get('componentType'),
      status: this.query.get('status'),
      expiresBy: this.query.get('expiresBy'),
      sort: this.query.get('sort') || this.fallback,
      page: this.query.page(),
    }),
    (query) => this.api.units(query),
    { keep: true, rows: (result) => result.items },
  );
}
