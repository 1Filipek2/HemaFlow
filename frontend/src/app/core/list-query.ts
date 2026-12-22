import { computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';

export function listQuery() {
  const router = inject(Router);
  const route = inject(ActivatedRoute);
  const params = toSignal(route.queryParamMap, { initialValue: route.snapshot.queryParamMap });
  const navigate = (changes: Record<string, string | null>, replaceUrl = false) =>
    void router.navigate([], {
      relativeTo: route,
      queryParams: changes,
      queryParamsHandling: 'merge',
      replaceUrl,
    });

  return {
    get: (name: string) => params().get(name) ?? '',
    page: computed(() => Math.max(1, Math.trunc(Number(params().get('page'))) || 1)),
    filtered: computed(() => params().keys.some((name) => name !== 'page' && name !== 'sort')),
    set: (name: string, value: string) => navigate({ [name]: value || null, page: null }),
    setAll: (changes: Record<string, string | null>) => navigate(changes),
    drop: (name: string) => navigate({ [name]: null }, true),
    goTo: (page: number) => navigate({ page: page > 1 ? String(page) : null }),
    clear: () =>
      void router.navigate([], { relativeTo: route, queryParams: { sort: params().get('sort') } }),
  };
}

export type ListQuery = ReturnType<typeof listQuery>;
