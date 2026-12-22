import { HttpBackend, HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Refresh } from './refresh';
import { toApiError } from './errors';

const PROBE_EVERY_MS = 4000;

@Injectable({ providedIn: 'root' })
export class Connection {
  private readonly refresh = inject(Refresh);
  private readonly probeHttp = new HttpClient(inject(HttpBackend));
  private readonly state = signal(true);
  private timer: ReturnType<typeof setTimeout> | undefined;

  readonly online = this.state.asReadonly();

  constructor() {
    addEventListener('offline', () => this.lost());
    addEventListener('online', () => this.probe());
  }

  lost(): void {
    if (!this.state()) return;
    this.state.set(false);
    this.refresh.pause(true);
    this.schedule();
  }

  private schedule(): void {
    clearTimeout(this.timer);
    this.timer = setTimeout(() => this.probe(), PROBE_EVERY_MS);
  }

  private probe(): void {
    if (this.state()) return;
    clearTimeout(this.timer);
    this.probeHttp.get('/api/hospitals').subscribe({
      next: () => this.restored(),
      error: (error: unknown) => (toApiError(error).offline ? this.schedule() : this.restored()),
    });
  }

  private restored(): void {
    this.state.set(true);
    this.refresh.pause(false);
    this.refresh.now();
  }
}
