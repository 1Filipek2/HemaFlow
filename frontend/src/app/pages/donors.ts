import {
  Component,
  DestroyRef,
  ElementRef,
  computed,
  effect,
  inject,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Api } from '../core/api';
import { Directory } from '../core/directory';
import { ageOn, today } from '../core/format';
import { listQuery } from '../core/list-query';
import { live } from '../core/live';
import { BLOOD_GROUPS, Donor } from '../core/models';
import { PIPES } from '../core/pipes';
import { Refresh } from '../core/refresh';
import { fill, texts } from '../core/texts';
import { DonorForm } from '../forms/donor-form';
import { ImportForm } from '../forms/import-form';
import { BloodGroup } from '../shared/blood-group';
import { Dialogs } from '../shared/dialogs';
import { Icon } from '../shared/icon';
import { Filter, Pager, SortHead, SortSelect } from '../shared/list-parts';
import { PageHeader } from '../shared/page-header';
import { SkeletonRows, State } from '../shared/state';
import { EligibilityTag } from '../shared/tags';
import { Toast } from '../shared/toast';
import { Write } from '../shared/write';

@Component({
  imports: [
    ...PIPES,
    BloodGroup,
    EligibilityTag,
    Filter,
    Icon,
    PageHeader,
    Pager,
    RouterLink,
    SkeletonRows,
    SortHead,
    SortSelect,
    State,
    Write,
  ],
  templateUrl: './donors.html',
  host: { class: 'page' },
})
export class Donors {
  protected readonly t = texts;
  protected readonly directory = inject(Directory);
  private readonly api = inject(Api);
  private readonly dialogs = inject(Dialogs);
  private readonly refresh = inject(Refresh);
  private readonly router = inject(Router);
  private readonly toast = inject(Toast);
  protected readonly query = listQuery();
  protected readonly fallback = 'lastName';
  protected readonly groups = BLOOD_GROUPS.map((group) => [group, group] as const);
  protected readonly eligible = [
    ['true', texts.donors.eligibleYes],
    ['false', texts.donors.eligibleNo],
  ] as const;
  protected readonly stations = computed(() =>
    this.directory.stations().map((s) => [String(s.id), s.name] as const),
  );
  protected readonly choosing = signal(false);
  private readonly searchField = viewChild.required<ElementRef<HTMLInputElement>>('searchField');
  private typing: ReturnType<typeof setTimeout> | undefined;
  protected readonly list = live(
    () => ({
      search: this.query.get('search'),
      bloodGroup: this.query.get('bloodGroup'),
      eligible: this.query.get('eligible'),
      bloodEstablishmentId: this.query.get('station'),
      sort: this.query.get('sort') || this.fallback,
      page: this.query.page(),
    }),
    (query) => this.api.donors(query),
    { keep: true, rows: (result) => result.items },
  );

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.typing));
    effect(() => {
      const text = this.query.get('search');
      const field = this.searchField().nativeElement;
      if (this.typing === undefined && field.value.trim() !== text) field.value = text;
    });
    effect(() => {
      const open = this.query.get('open');
      if (!open) return;
      untracked(() => {
        this.query.drop('open');
        this.choosing.set(open === 'donation');
        if (open === 'donation') setTimeout(() => this.searchField().nativeElement.focus());
        if (open === 'new') this.create();
        if (open === 'import') this.importFile();
      });
    });
  }

  protected age(donor: Donor): number {
    return ageOn(donor.dateOfBirth, today());
  }

  protected search(event: Event): void {
    const text = (event.target as HTMLInputElement).value.trim();
    clearTimeout(this.typing);
    this.typing = setTimeout(() => {
      this.typing = undefined;
      this.query.set('search', text);
    }, 300);
  }

  protected create(): void {
    this.dialogs.open<Donor>(DonorForm, null).subscribe((donor) => {
      if (!donor) return;
      this.refresh.now();
      this.toast.ok(fill(texts.donor.created, { name: `${donor.firstName} ${donor.lastName}` }));
      void this.router.navigate(['/donors', donor.id]);
    });
  }

  protected importFile(): void {
    this.dialogs.open(ImportForm, null, 640, 'first-tabbable').subscribe();
  }
}
