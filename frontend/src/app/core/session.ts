import { Injectable, computed, inject, signal } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router } from '@angular/router';
import { LoginResult } from './models';

interface StoredSession extends LoginResult {
  email: string;
}

const KEY = 'hemaflow.session';

function read(): StoredSession | null {
  try {
    const stored = JSON.parse(sessionStorage.getItem(KEY) ?? 'null') as StoredSession | null;
    return stored?.accessToken && Date.parse(stored.expiresAt) > Date.now() ? stored : null;
  } catch {
    return null;
  }
}

@Injectable({ providedIn: 'root' })
export class Session {
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly current = signal<StoredSession | null>(read());

  readonly signedIn = computed(() => this.current() !== null);
  readonly token = computed(() => this.current()?.accessToken ?? null);
  readonly email = computed(() => this.current()?.email ?? '');
  readonly role = computed(() => this.current()?.role ?? null);
  readonly isLab = computed(() => this.role() === 'LabTechnician');
  readonly stationId = computed(() => this.current()?.bloodEstablishmentId ?? null);
  readonly hospitalId = computed(() => this.current()?.hospitalId ?? null);

  start(email: string, result: LoginResult): void {
    const session = { ...result, email };
    sessionStorage.setItem(KEY, JSON.stringify(session));
    this.current.set(session);
  }

  signOut(): void {
    this.clear();
    void this.router.navigate(['/login']);
  }

  expire(): void {
    if (!this.signedIn()) return;
    const returnUrl = this.router.url;
    this.clear();
    void this.router.navigate(['/login'], { queryParams: { returnUrl, expired: 1 } });
  }

  private clear(): void {
    sessionStorage.removeItem(KEY);
    this.current.set(null);
    this.dialog.closeAll();
    this.snackBar.dismiss();
  }
}
