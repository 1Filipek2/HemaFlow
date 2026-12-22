import { Injectable, signal } from '@angular/core';

const EVERY_MS = 30_000;
const AFTER_RETURN_MS = 5_000;

@Injectable({ providedIn: 'root' })
export class Refresh {
  private readonly count = signal(0);
  private last = Date.now();
  private paused = false;

  readonly tick = this.count.asReadonly();

  constructor() {
    setInterval(() => this.whenOlderThan(EVERY_MS), 1000);
    document.addEventListener('visibilitychange', () => this.whenOlderThan(AFTER_RETURN_MS));
  }

  now(): void {
    this.last = Date.now();
    this.count.update((value) => value + 1);
  }

  pause(paused: boolean): void {
    this.paused = paused;
  }

  private whenOlderThan(age: number): void {
    if (document.hidden || this.paused || Date.now() - this.last < age) return;
    this.now();
  }
}
