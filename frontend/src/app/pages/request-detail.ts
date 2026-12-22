import {
  Component,
  computed,
  effect,
  inject,
  input,
  numberAttribute,
  signal,
  untracked,
} from '@angular/core';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { MatTooltip } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { Api } from '../core/api';
import { compatibleGroups, countByGroup } from '../core/blood';
import { Directory } from '../core/directory';
import { ApiError, toApiError } from '../core/errors';
import { live } from '../core/live';
import { BloodRequest, RequestStatus } from '../core/models';
import { PIPES } from '../core/pipes';
import { Refresh } from '../core/refresh';
import { Session } from '../core/session';
import { fill, lookup, plural, texts } from '../core/texts';
import { RequestForm } from '../forms/request-form';
import { BloodDrop } from '../shared/blood-drop';
import { BloodGroup } from '../shared/blood-group';
import { Dialogs } from '../shared/dialogs';
import { History, historyOf } from '../shared/history';
import { Icon } from '../shared/icon';
import { PageHeader } from '../shared/page-header';
import { SkeletonRows, State } from '../shared/state';
import {
  ComponentLabel,
  Expiry,
  PriorityLabel,
  RequestStatusTag,
  UnitStatusTag,
} from '../shared/tags';
import { Toast } from '../shared/toast';
import { Write } from '../shared/write';

interface Step {
  status: RequestStatus;
  at?: string;
  state: 'done' | 'now' | 'next';
}

@Component({
  imports: [
    ...PIPES,
    BloodDrop,
    BloodGroup,
    ComponentLabel,
    Expiry,
    History,
    Icon,
    MatMenu,
    MatMenuItem,
    MatMenuTrigger,
    MatTooltip,
    PageHeader,
    PriorityLabel,
    RequestStatusTag,
    RouterLink,
    SkeletonRows,
    State,
    UnitStatusTag,
    Write,
  ],
  templateUrl: './request-detail.html',
  styleUrl: './request-detail.scss',
  host: { class: 'page' },
})
export class RequestDetail {
  protected readonly t = texts;
  protected readonly session = inject(Session);
  protected readonly directory = inject(Directory);
  private readonly api = inject(Api);
  private readonly dialogs = inject(Dialogs);
  private readonly refresh = inject(Refresh);
  private readonly toast = inject(Toast);
  readonly id = input.required({ transform: numberAttribute });
  protected readonly busy = signal(false);

  protected readonly request = live(
    () => this.id(),
    (id) => this.api.request(id),
  );
  protected readonly history = historyOf('blood-requests', this.id);
  protected readonly units = live(
    () => {
      const request = this.request.value();
      return this.session.isLab() && request
        ? { request: request.id, ids: request.allocatedUnitIds }
        : undefined;
    },
    ({ ids }) => (ids.length > 0 ? forkJoin(ids.map((id) => this.api.unit(id))) : of([])),
  );
  protected readonly allocatedUnits = computed(() => {
    const ids = this.request.value()?.allocatedUnitIds;
    const units = this.units.value();
    return ids && units?.length === ids.length && units.every((unit) => ids.includes(unit.id))
      ? units
      : undefined;
  });
  private readonly printing = signal<number | undefined>(undefined);
  protected readonly stock = live(
    () => {
      const request = this.request.value();
      return this.session.isLab() && request && this.isWaiting(request)
        ? request.componentType
        : undefined;
    },
    (componentType) => this.api.allUnits({ componentType, status: 'Available' }),
  );

  protected readonly title = computed(() => fill(texts.requests.one, { id: this.id() }));
  protected readonly preview = computed(() => {
    const request = this.request.value();
    const units = this.stock.value();
    if (!request || !units || !this.isWaiting(request)) return undefined;
    const counts = countByGroup(units, request.componentType);
    const groups = compatibleGroups(request.componentType, request.patientBloodGroup).map(
      (group) => ({ group, count: counts.get(group) ?? 0 }),
    );
    const total = groups.reduce((sum, item) => sum + item.count, 0);
    const enough = total >= request.quantity;
    return {
      groups,
      enough,
      text: fill(enough ? texts.request.previewEnough : texts.request.previewShort, {
        count: plural(total, texts.plural.units),
        needed: request.quantity,
      }),
    };
  });
  protected readonly editable = computed(() => {
    const status = this.request.value()?.status;
    return !this.session.isLab() && !!status && status !== 'Issued' && status !== 'Cancelled';
  });
  protected readonly cancellable = computed(() => {
    const status = this.request.value()?.status;
    return !!status && status !== 'Issued' && status !== 'Cancelled';
  });
  protected readonly steps = computed(() => {
    const request = this.request.value();
    return request ? this.stepsOf(request) : [];
  });

  protected readonly nextStep = computed(() => {
    const status = this.request.value()?.status;
    if (!status) return undefined;
    return lookup(this.session.isLab() ? texts.request.nextLab : texts.overview.next, status);
  });

  constructor() {
    effect(() => {
      const request = this.request.value();
      const wanted = this.printing();
      if (wanted === undefined || !request) return;
      if (wanted !== this.id()) untracked(() => this.printing.set(undefined));
      else if (request.status === 'Issued' && this.allocatedUnits())
        untracked(() => {
          this.printing.set(undefined);
          setTimeout(() => window.print());
        });
    });
  }

  protected isWaiting(request: BloodRequest): boolean {
    return request.status === 'New' || request.status === 'OnHold';
  }

  protected allocate(id = this.id()): void {
    if (this.busy()) return;
    this.busy.set(true);
    this.api.allocate(id).subscribe({
      next: (request) => {
        this.busy.set(false);
        this.refresh.now();
        if (request.status === 'Allocated')
          this.toast.ok(texts.request.allocated, texts.request.issue, () => this.issue(request));
        else this.toast.warn(texts.request.shortage);
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        this.explain(toApiError(problem), id);
      },
    });
  }

  protected issue(request: BloodRequest): void {
    this.dialogs
      .confirm({
        title: fill(texts.request.issueTitle, { id: request.id }),
        text: fill(texts.request.issueText, {
          hospital: request.hospitalName,
          count: plural(request.quantity, texts.plural.units),
        }),
        confirm: texts.request.issue,
        run: () => this.api.issue(request.id),
      })
      .subscribe((outcome) => {
        this.refresh.now();
        if (outcome.failure) this.toast.error(outcome.failure.text);
        else
          this.toast.ok(fill(texts.request.issued, { id: request.id }), texts.request.print, () =>
            this.print(request.id),
          );
      });
  }

  protected cancel(request: BloodRequest): void {
    this.dialogs
      .confirm({
        title: fill(texts.request.cancelTitle, { id: request.id }),
        text: request.status === 'Allocated' ? texts.request.cancelUnits : texts.request.cancelText,
        confirm: texts.request.cancel,
        cancel: texts.request.keep,
        danger: true,
        run: () => this.api.cancelRequest(request.id),
      })
      .subscribe((outcome) => {
        this.refresh.now();
        if (outcome.failure) this.toast.error(outcome.failure.text);
        else this.toast.ok(fill(texts.request.cancelled, { id: request.id }));
      });
  }

  protected edit(request: BloodRequest): void {
    this.dialogs.open<BloodRequest>(RequestForm, request).subscribe((saved) => {
      if (!saved) return;
      this.refresh.now();
      this.toast.ok(texts.request.updated);
    });
  }

  protected print(id: number): void {
    this.printing.set(id);
  }

  private explain(failure: ApiError, id: number): void {
    this.refresh.now();
    if (failure.code === 'BLOOD_UNIT_TAKEN')
      this.toast.warn(texts.request.taken, texts.request.allocateAgain, () => this.allocate(id));
    else this.toast.error(failure.text);
  }

  private stepsOf(request: BloodRequest): Step[] {
    const at = (status: RequestStatus) =>
      this.history.live
        .value()
        ?.items.find(
          (entry) =>
            entry.action === 'Updated' &&
            entry.changes.some((change) => change.field === 'Status' && change.newValue === status),
        )?.changedAt;
    const { status } = request;
    const created: Step = {
      status: 'New',
      at: request.createdAt,
      state: status === 'New' ? 'now' : 'done',
    };
    if (status === 'Cancelled')
      return [created, { status: 'Cancelled', at: at('Cancelled'), state: 'now' }];
    const held: Step[] =
      status === 'OnHold' ? [{ status: 'OnHold', at: at('OnHold'), state: 'now' }] : [];
    const allocated: Step = {
      status: 'Allocated',
      at: status === 'Allocated' || status === 'Issued' ? at('Allocated') : undefined,
      state: status === 'Allocated' ? 'now' : status === 'Issued' ? 'done' : 'next',
    };
    const issued: Step = {
      status: 'Issued',
      at: request.issuedAt ?? undefined,
      state: status === 'Issued' ? 'now' : 'next',
    };
    return [created, ...held, allocated, issued];
  }
}
