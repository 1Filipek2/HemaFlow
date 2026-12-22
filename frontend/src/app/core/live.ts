import { DestroyRef, Signal, effect, inject, signal, untracked } from '@angular/core';
import { Observable, Subscription } from 'rxjs';
import { ApiError, toApiError } from './errors';
import { Refresh } from './refresh';

export interface Live<T> {
  readonly value: Signal<T | undefined>;
  readonly error: Signal<ApiError | undefined>;
  readonly switching: Signal<boolean>;
  readonly refreshFailed: Signal<boolean>;
  readonly loadedAt: Signal<Date | undefined>;
  readonly changed: Signal<ReadonlySet<number>>;
  reload(): void;
}

export interface LiveOptions<T> {
  keep?: boolean;
  rows?: (value: T) => readonly { id: number }[];
}

const MARK_MS = 8000;

export function live<K, T>(
  key: () => K | undefined,
  load: (key: K) => Observable<T>,
  options: LiveOptions<T> = {},
): Live<T> {
  const refresh = inject(Refresh);
  const value = signal<T | undefined>(undefined);
  const error = signal<ApiError | undefined>(undefined);
  const switching = signal(false);
  const refreshFailed = signal(false);
  const loadedAt = signal<Date | undefined>(undefined);
  const changed = signal<ReadonlySet<number>>(new Set());
  const again = signal(0);
  let loadedKey: string | undefined;
  let running: Subscription | undefined;
  let marks: ReturnType<typeof setTimeout> | undefined;

  const findChanged = (before: T, after: T): ReadonlySet<number> => {
    if (!options.rows) return new Set();
    const known = new Map(options.rows(before).map((row) => [row.id, JSON.stringify(row)]));
    return new Set(
      options
        .rows(after)
        .filter((row) => known.get(row.id) !== JSON.stringify(row))
        .map((row) => row.id),
    );
  };

  const run = (current: K) => {
    const serial = JSON.stringify(current);
    const quiet = serial === loadedKey;
    running?.unsubscribe();
    if (!quiet) {
      error.set(undefined);
      if (options.keep && value() !== undefined) switching.set(true);
      else value.set(undefined);
    }
    running = load(current).subscribe({
      next: (result) => {
        const before = value();
        if (quiet && before !== undefined) {
          const marked = findChanged(before, result);
          if (marked.size > 0) {
            changed.set(marked);
            clearTimeout(marks);
            marks = setTimeout(() => changed.set(new Set()), MARK_MS);
          }
        } else {
          changed.set(new Set());
        }
        loadedKey = serial;
        value.set(result);
        error.set(undefined);
        switching.set(false);
        refreshFailed.set(false);
        loadedAt.set(new Date());
      },
      error: (problem: unknown) => {
        const failure = toApiError(problem);
        switching.set(false);
        if (quiet && (failure.offline || failure.status >= 500)) {
          refreshFailed.set(true);
          return;
        }
        loadedKey = undefined;
        value.set(undefined);
        error.set(failure);
      },
    });
  };

  effect(() => {
    const current = key();
    refresh.tick();
    again();
    untracked(() => {
      if (current !== undefined) run(current);
    });
  });

  inject(DestroyRef).onDestroy(() => {
    running?.unsubscribe();
    clearTimeout(marks);
  });

  return {
    value,
    error,
    switching,
    refreshFailed,
    loadedAt,
    changed,
    reload: () => again.update((count) => count + 1),
  };
}
