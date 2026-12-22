import { Injectable, signal } from '@angular/core';

const EVERY_MS = 30_000;

@Injectable({ providedIn: 'root' })
export class Clock {
  private readonly count = signal(0);
  readonly tick = this.count.asReadonly();

  constructor() {
    setInterval(() => this.count.update((value) => value + 1), EVERY_MS);
  }
}
