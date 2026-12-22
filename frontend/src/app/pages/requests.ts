import { Component, computed, effect, inject, untracked } from '@angular/core';
import { MatTooltip } from '@angular/material/tooltip';
import { Router, RouterLink } from '@angular/router';
import { Api } from '../core/api';
import { Directory } from '../core/directory';
import { listQuery } from '../core/list-query';
import { live } from '../core/live';
import { BloodRequest, COMPONENTS, PRIORITIES, REQUEST_STATUSES } from '../core/models';
import { PIPES } from '../core/pipes';
import { Refresh } from '../core/refresh';
import { Session } from '../core/session';
import { fill, texts } from '../core/texts';
import { RequestForm } from '../forms/request-form';
import { BloodGroup } from '../shared/blood-group';
import { Dialogs } from '../shared/dialogs';
import { Icon } from '../shared/icon';
import { Filter, Pager, SortHead, SortSelect } from '../shared/list-parts';
import { PageHeader } from '../shared/page-header';
import { SkeletonRows, State } from '../shared/state';
import { ComponentLabel, PriorityLabel, RequestStatusTag } from '../shared/tags';
import { Toast } from '../shared/toast';
import { Write } from '../shared/write';

const pairs = <K extends string>(keys: readonly K[], names: Record<K, string>) =>
  keys.map((key) => [key, names[key]] as const);

@Component({
  imports: [
    ...PIPES,
    BloodGroup,
    ComponentLabel,
    Filter,
    Icon,
    MatTooltip,
    PageHeader,
    Pager,
    PriorityLabel,
    RequestStatusTag,
    RouterLink,
    SkeletonRows,
    SortHead,
    SortSelect,
    State,
    Write,
  ],
  templateUrl: './requests.html',
  host: { class: 'page' },
})
export class Requests {
  protected readonly t = texts;
  protected readonly session = inject(Session);
  private readonly api = inject(Api);
  private readonly directory = inject(Directory);
  private readonly dialogs = inject(Dialogs);
  private readonly refresh = inject(Refresh);
  private readonly router = inject(Router);
  private readonly toast = inject(Toast);
  protected readonly query = listQuery();
  protected readonly fallback = '-createdAt';
  protected readonly statuses = pairs(REQUEST_STATUSES, texts.requestStatus);
  protected readonly priorities = pairs(PRIORITIES, texts.priority);
  protected readonly components = pairs(COMPONENTS, texts.componentType);
  protected readonly hospitals = computed(() =>
    this.directory.ownHospitals().map((h) => [String(h.id), h.name] as const),
  );
  protected readonly list = live(
    () => ({
      status: this.query.get('status'),
      priority: this.query.get('priority'),
      componentType: this.query.get('componentType'),
      hospitalId: this.query.get('hospitalId'),
      sort: this.query.get('sort') || this.fallback,
      page: this.query.page(),
    }),
    (query) => this.api.requests(query),
    { keep: true, rows: (result) => result.items },
  );

  constructor() {
    effect(() => {
      if (this.query.get('open') !== 'new' || this.session.isLab()) return;
      untracked(() => {
        this.query.drop('open');
        this.create();
      });
    });
  }

  protected create(): void {
    this.dialogs.open<BloodRequest>(RequestForm, null).subscribe((request) => {
      if (!request) return;
      this.refresh.now();
      this.toast.ok(fill(texts.request.createdToast, { id: request.id }));
      void this.router.navigate(['/requests', request.id]);
    });
  }
}
