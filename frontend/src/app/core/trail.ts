import { Injectable, inject } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';

export type ListName = 'requests' | 'units' | 'donors';

@Injectable({ providedIn: 'root' })
export class Trail {
  private readonly router = inject(Router);
  private readonly visited = new Map<string, string>();

  constructor() {
    this.router.events.subscribe((event) => {
      if (!(event instanceof NavigationEnd)) return;
      const [path] = event.urlAfterRedirects.split('?');
      if (path === '/login') this.visited.clear();
      else this.visited.set(path, event.urlAfterRedirects);
    });
  }

  listUrl(name: ListName) {
    return this.router.parseUrl(this.visited.get(`/${name}`) ?? `/${name}`);
  }
}
