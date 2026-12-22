import { Component, Injectable, inject } from '@angular/core';
import { NavigationStart, Router } from '@angular/router';
import { MAT_SNACK_BAR_DATA, MatSnackBar, MatSnackBarRef } from '@angular/material/snack-bar';
import { texts } from '../core/texts';
import { Icon } from './icon';

interface ToastData {
  text: string;
  kind: 'ok' | 'warn' | 'danger';
  action?: string;
}

@Component({
  imports: [Icon],
  template: `
    <app-icon
      [class]="data.kind"
      [name]="data.kind === 'ok' ? 'check' : data.kind === 'warn' ? 'clock' : 'alert'"
    />
    <span>{{ data.text }}</span>
    @if (data.action) {
      <button class="btn compact" type="button" (click)="ref.dismissWithAction()">
        {{ data.action }}
      </button>
    }
    <button
      class="btn icon compact quiet"
      type="button"
      [attr.aria-label]="t.actions.close"
      (click)="ref.dismiss()"
    >
      <app-icon name="close" [size]="16" />
    </button>
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      gap: var(--s3);
      font-size: var(--text-md);
      line-height: 1.45;
    }
    span {
      flex: 1;
    }
    .btn {
      flex: none;
    }
    .btn.icon {
      width: 34px;
      margin-right: -8px;
    }
    .ok {
      color: var(--ok-text);
    }
    .warn {
      color: var(--warn-text);
    }
    .danger {
      color: var(--danger-text);
    }
  `,
})
class ToastContent {
  protected readonly t = texts;
  protected readonly data = inject<ToastData>(MAT_SNACK_BAR_DATA);
  protected readonly ref = inject<MatSnackBarRef<ToastContent>>(MatSnackBarRef);
}

@Injectable({ providedIn: 'root' })
export class Toast {
  private readonly bar = inject(MatSnackBar);
  private readonly router = inject(Router);
  private withAction: MatSnackBarRef<ToastContent> | undefined;

  constructor() {
    const pathOf = (url: string) => url.split('?')[0];
    this.router.events.subscribe((event) => {
      if (event instanceof NavigationStart && pathOf(event.url) !== pathOf(this.router.url))
        this.withAction?.dismiss();
    });
  }

  ok(text: string, action?: string, run?: () => void): void {
    this.show({ text, kind: 'ok', action }, action ? 9000 : 5000, run);
  }

  warn(text: string, action?: string, run?: () => void): void {
    this.show({ text, kind: 'warn', action }, 10000, run);
  }

  error(text: string, action?: string, run?: () => void): void {
    this.show({ text, kind: 'danger', action }, 12000, run);
  }

  private show(data: ToastData, duration: number, run?: () => void): void {
    const ref = this.bar.openFromComponent(ToastContent, {
      data,
      duration,
      politeness: data.kind === 'ok' ? 'polite' : 'assertive',
    });
    this.withAction = run ? ref : undefined;
    if (run) ref.onAction().subscribe(run);
  }
}
