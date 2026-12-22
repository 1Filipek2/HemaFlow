import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatDialogRef } from '@angular/material/dialog';
import {
  Observable,
  catchError,
  debounceTime,
  distinctUntilChanged,
  forkJoin,
  map,
  of,
  switchMap,
  tap,
} from 'rxjs';
import { Api } from '../core/api';
import { formatDate } from '../core/format';
import { Session } from '../core/session';
import { fill, texts } from '../core/texts';
import { BloodGroup } from '../shared/blood-group';
import { Icon, IconName } from '../shared/icon';
import { navigationFor } from './navigation';

interface Hit {
  url: string;
  text: string;
  detail?: string;
  icon: IconName;
  group?: string | null;
}

const plain = (text: string) => text.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();

@Component({
  imports: [BloodGroup, Icon],
  template: `
    <div class="box">
      <app-icon name="search" [size]="20" />
      <input
        type="text"
        role="combobox"
        autocomplete="off"
        spellcheck="false"
        aria-autocomplete="list"
        aria-controls="quick-results"
        aria-expanded="true"
        [attr.aria-activedescendant]="hits().length ? 'hit-' + active() : null"
        [attr.aria-label]="t.quick.title"
        [placeholder]="lab ? t.quick.placeholder : t.quick.placeholderHospital"
        [value]="text()"
        (input)="type($event)"
        (keydown)="key($event)"
      />
      <button
        class="btn icon quiet"
        type="button"
        [attr.aria-label]="t.actions.close"
        (click)="ref.close()"
      >
        <app-icon name="close" />
      </button>
    </div>
    <div class="results" id="quick-results" role="listbox" [attr.aria-label]="t.quick.title">
      @for (section of sections(); track section.name) {
        <div role="group" [attr.aria-label]="section.name">
          <h3>{{ section.name }}</h3>
          @for (hit of section.hits; track hit.url) {
            <div
              role="option"
              class="hit"
              [id]="'hit-' + hits().indexOf(hit)"
              [class.active]="hits()[active()] === hit"
              [attr.aria-selected]="hits()[active()] === hit"
              (click)="ref.close(hit.url)"
              (mousemove)="active.set(hits().indexOf(hit))"
            >
              <app-icon [name]="hit.icon" />
              <span class="text">{{ hit.text }}</span>
              @if (hit.detail) {
                <span class="muted small">{{ hit.detail }}</span>
              }
              @if (hit.group !== undefined) {
                <app-group [value]="hit.group" />
              }
            </div>
          }
        </div>
      } @empty {
        @if (!searching()) {
          <p class="none" role="status">
            <strong>{{ t.quick.none }}</strong><br />{{ t.quick.noneText }}
          </p>
        }
      }
      @if (searching()) {
        <p class="none" role="status">{{ t.app.loading }}</p>
      }
    </div>
    <p class="help muted small">{{ t.quick.help }}</p>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      height: 100%;
      max-height: 70vh;
    }
    .box {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 10px 10px 10px 20px;
      border-bottom: 1px solid var(--line);
      color: var(--ink-2);
    }
    input {
      flex: 1;
      min-width: 0;
      height: 40px;
      border: 0;
      outline: 0;
      background: none;
      color: var(--ink);
      font: inherit;
      font-size: 1.0625rem;
    }
    input::placeholder {
      color: var(--ink-2);
      opacity: 1;
    }
    .results {
      flex: 1;
      min-height: 280px;
      overflow: auto;
      padding: 8px;
    }
    h3 {
      padding: 10px 12px 4px;
      color: var(--ink-2);
      font-size: var(--text-sm);
      font-weight: 500;
    }
    .hit {
      display: flex;
      align-items: center;
      gap: 12px;
      min-height: 44px;
      padding: 6px 12px;
      border-radius: var(--r-control);
      cursor: pointer;
    }
    .hit app-icon {
      color: var(--ink-2);
    }
    .active {
      background: var(--sunken);
    }
    .text {
      margin-right: auto;
      font-weight: 500;
    }
    .none {
      padding: 32px 12px;
      text-align: center;
      color: var(--ink-2);
    }
    .help {
      padding: 10px 20px;
      border-top: 1px solid var(--line);
    }
    @media (max-width: 719px) {
      :host {
        max-height: 100dvh;
      }
      .help {
        display: none;
      }
    }
  `,
})
export class QuickSearch {
  protected readonly t = texts;
  protected readonly ref = inject<MatDialogRef<QuickSearch, string>>(MatDialogRef);
  private readonly api = inject(Api);
  private readonly session = inject(Session);
  protected readonly lab = this.session.isLab();
  protected readonly text = signal('');
  protected readonly active = signal(0);
  protected readonly searching = signal(false);

  private readonly records = toSignal(
    toObservable(this.text).pipe(
      map((text) => text.trim()),
      distinctUntilChanged(),
      tap((text) => this.searching.set(this.isWorthSearching(text))),
      debounceTime(200),
      switchMap((text) => (this.isWorthSearching(text) ? this.find(text) : of([]))),
      tap(() => this.searching.set(false)),
      takeUntilDestroyed(),
    ),
    { initialValue: [] as Hit[] },
  );

  protected readonly sections = computed(() => {
    const words = plain(this.text().trim());
    const matches = (hit: Hit) => plain(hit.text).includes(words);
    const pages = navigationFor(this.session.role()).filter((link) => matches(link));
    return [
      { name: texts.quick.records, hits: words ? this.records() : [] },
      { name: texts.quick.actions, hits: this.actions().filter(matches) },
      { name: texts.quick.pages, hits: pages as Hit[] },
    ].filter((section) => section.hits.length > 0);
  });
  protected readonly hits = computed(() => this.sections().flatMap((section) => section.hits));

  protected type(event: Event): void {
    this.text.set((event.target as HTMLInputElement).value);
    this.active.set(0);
  }

  protected key(event: KeyboardEvent): void {
    const count = this.hits().length;
    if (event.key === 'Enter') {
      const hit = this.hits()[this.active()];
      if (hit && !this.searching()) this.ref.close(hit.url);
    } else if (count > 0 && (event.key === 'ArrowDown' || event.key === 'ArrowUp')) {
      event.preventDefault();
      const step = event.key === 'ArrowDown' ? 1 : -1;
      this.active.update((index) => (index + step + count) % count);
      document.getElementById(`hit-${this.active()}`)?.scrollIntoView({ block: 'nearest' });
    }
  }

  private isWorthSearching(text: string): boolean {
    return /^\d+$/.test(text) || (this.lab && text.length >= 2);
  }

  private actions(): Hit[] {
    return this.lab
      ? [
          { url: '/donors?open=new', text: texts.donors.new, icon: 'add' },
          { url: '/donors?open=import', text: texts.donors.import, icon: 'file' },
        ]
      : [{ url: '/requests?open=new', text: texts.requests.new, icon: 'add' }];
  }

  private find(text: string): Observable<Hit[]> {
    if (/^\d+$/.test(text)) return this.byNumber(Number(text));
    const words = plain(text).split(/\s+/);
    const longest = [...text.split(/\s+/)].sort((a, b) => b.length - a.length)[0];
    return this.api.donors({ search: longest, pageSize: 100 }).pipe(
      map((result) =>
        result.items
          .filter((donor) =>
            words.every((word) => plain(`${donor.firstName} ${donor.lastName}`).includes(word)),
          )
          .slice(0, 8)
          .map((donor): Hit => ({
            url: `/donors/${donor.id}`,
            text: `${donor.firstName} ${donor.lastName}`,
            detail: formatDate(donor.dateOfBirth),
            icon: 'user',
            group: donor.bloodGroup,
          })),
      ),
      catchError(() => of([])),
    );
  }

  private byNumber(id: number): Observable<Hit[]> {
    if (id > 2_147_483_647) return of([]);
    const request = this.api.request(id).pipe(
      map((found): Hit[] => [
        {
          url: `/requests/${id}`,
          text: fill(texts.requests.one, { id }),
          detail: texts.requestStatus[found.status],
          icon: 'requests',
          group: found.patientBloodGroup,
        },
      ]),
      catchError(() => of<Hit[]>([])),
    );
    const unit = this.lab
      ? this.api.unit(id).pipe(
          map((found): Hit[] => [
            {
              url: `/units/${id}`,
              text: fill(texts.units.one, { id }),
              detail: `${texts.componentType[found.componentType]}, ${texts.unitStatus[found.status]}`,
              icon: 'stock',
              group: found.bloodGroup,
            },
          ]),
          catchError(() => of<Hit[]>([])),
        )
      : of<Hit[]>([]);
    return forkJoin([request, unit]).pipe(map((found) => found.flat()));
  }
}
