import { Injectable, effect, signal } from '@angular/core';

type Mode = 'light' | 'dark';
const KEY = 'hemaflow.theme';

@Injectable({ providedIn: 'root' })
export class Theme {
  readonly mode = signal<Mode>(localStorage.getItem(KEY) === 'dark' ? 'dark' : 'light');

  constructor() {
    effect(() => document.documentElement.setAttribute('data-theme', this.mode()));
  }

  toggle(): void {
    const next = this.mode() === 'dark' ? 'light' : 'dark';
    localStorage.setItem(KEY, next);
    this.mode.set(next);
  }
}
