import {
  Component,
  DestroyRef,
  Injectable,
  Type,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import {
  MAT_DIALOG_DATA,
  MatDialog,
  MatDialogActions,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import { Observable, filter, map, merge } from 'rxjs';
import { ApiError, toApiError } from '../core/errors';
import { texts } from '../core/texts';
import { Icon } from './icon';
import { Write } from './write';

const FIRST_FIELD = 'input:not(:disabled), textarea:not(:disabled)';

export interface ConfirmData<T> {
  title: string;
  text: string;
  confirm: string;
  cancel?: string;
  danger?: boolean;
  run?: () => Observable<T>;
}

@Component({
  imports: [MatDialogActions, MatDialogContent, MatDialogTitle, Icon, Write],
  template: `
    <h2 mat-dialog-title>{{ data.title }}</h2>
    <mat-dialog-content>
      <p>{{ data.text }}</p>
      @if (error(); as problem) {
        <p class="notice danger" role="alert"><app-icon name="alert" />{{ problem.text }}</p>
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button class="btn" type="button" [disabled]="busy()" (click)="ref.close()">
        {{ data.cancel ?? t.actions.cancel }}
      </button>
      @if (data.run) {
        <button
          class="btn"
          type="button"
          appWrite
          [busy]="busy()"
          [class]="data.danger ? 'danger' : 'primary'"
          (click)="confirm()"
        >
          {{ data.confirm }}
        </button>
      } @else {
        <button class="btn danger" type="button" (click)="ref.close(true)">
          {{ data.confirm }}
        </button>
      }
    </mat-dialog-actions>
  `,
  styles: `
    .notice {
      margin-top: var(--s4);
    }
  `,
})
class ConfirmDialog {
  protected readonly t = texts;
  protected readonly data = inject<ConfirmData<unknown>>(MAT_DIALOG_DATA);
  protected readonly ref = inject<MatDialogRef<ConfirmDialog, unknown>>(MatDialogRef);
  protected readonly busy = signal(false);
  protected readonly error = signal<ApiError | undefined>(undefined);

  protected confirm(): void {
    if (!this.data.run || this.busy()) return;
    this.busy.set(true);
    this.ref.disableClose = true;
    this.error.set(undefined);
    this.data.run().subscribe({
      next: (result) => this.ref.close({ result }),
      error: (problem: unknown) => {
        const failure = toApiError(problem);
        this.busy.set(false);
        this.ref.disableClose = false;
        if (failure.status === 409 || failure.status === 404) this.ref.close({ failure });
        else this.error.set(failure);
      },
    });
  }
}

export type ConfirmOutcome<T> = { result: T; failure?: never } | { failure: ApiError };

@Injectable({ providedIn: 'root' })
export class Dialogs {
  private readonly dialog = inject(MatDialog);
  private readonly frames: DialogFrame[] = [];

  register(frame: DialogFrame): () => void {
    this.frames.push(frame);
    return () => this.frames.splice(this.frames.indexOf(frame), 1);
  }

  closeInsteadOfLeaving(): boolean {
    const top = this.dialog.openDialogs.at(-1);
    if (!top) return false;
    const frame = this.frames.at(-1);
    if (frame) frame.leave();
    else if (!top.disableClose) top.close();
    return true;
  }

  open<R>(
    component: Type<unknown>,
    data: unknown,
    width = 560,
    autoFocus = FIRST_FIELD,
  ): Observable<R | undefined> {
    return this.dialog
      .open<unknown, unknown, R>(component, {
        data,
        width: `${width}px`,
        maxWidth: 'calc(100vw - 32px)',
        closeOnNavigation: false,
        panelClass: ['dialog', 'sheet'],
        autoFocus,
      })
      .afterClosed();
  }

  confirm<T>(data: ConfirmData<T>): Observable<ConfirmOutcome<T>> {
    return this.openConfirm<ConfirmOutcome<T>>(data).pipe(
      filter((outcome): outcome is ConfirmOutcome<T> => outcome !== undefined),
    );
  }

  ask(data: ConfirmData<never>): Observable<boolean> {
    return this.openConfirm<boolean>(data).pipe(map((answer) => answer === true));
  }

  private openConfirm<R>(data: ConfirmData<unknown>): Observable<R | undefined> {
    return this.dialog
      .open<ConfirmDialog, ConfirmData<unknown>, R>(ConfirmDialog, {
        data,
        role: 'alertdialog',
        width: '460px',
        maxWidth: 'calc(100vw - 32px)',
        closeOnNavigation: false,
        panelClass: 'dialog',
        autoFocus: 'first-tabbable',
      })
      .afterClosed();
  }
}

@Component({
  selector: 'app-dialog-frame',
  imports: [Icon, MatDialogActions, MatDialogContent, MatDialogTitle],
  template: `
    <header>
      <div>
        <h2 mat-dialog-title>{{ title() }}</h2>
        @if (subtitle()) {
          <p class="muted small">{{ subtitle() }}</p>
        }
      </div>
      <button
        class="btn icon quiet"
        type="button"
        [attr.aria-label]="t.actions.close"
        [disabled]="busy()"
        (click)="leave()"
      >
        <app-icon name="close" />
      </button>
    </header>
    <mat-dialog-content>
      <ng-content />
      @if (error(); as problem) {
        <p class="notice danger" role="alert"><app-icon name="alert" />{{ problem.text }}</p>
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button class="btn" type="button" [disabled]="busy()" (click)="leave()">
        {{ closeText() }}
      </button>
      <ng-content select="[action]" />
    </mat-dialog-actions>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      height: 100%;
      max-height: inherit;
    }
    header {
      display: flex;
      justify-content: space-between;
      gap: var(--s4);
      padding: 20px 16px 12px 24px;
    }
    h2 {
      padding: 0;
    }
    h2::before {
      display: none;
    }
    mat-dialog-content {
      flex: 1;
      padding-top: 6px !important;
    }
    .notice {
      margin-top: var(--s4);
    }
  `,
})
export class DialogFrame {
  protected readonly t = texts;
  private readonly ref = inject(MatDialogRef);
  private readonly dialogs = inject(Dialogs);
  readonly title = input.required<string>();
  readonly subtitle = input<string>();
  readonly busy = input(false);
  readonly dirty = input<() => boolean>(() => false);
  readonly done = input(false);
  readonly error = input<ApiError>();
  protected readonly closeText = computed(() =>
    this.done() ? texts.actions.close : texts.actions.cancel,
  );
  private asking = false;

  constructor() {
    this.ref.disableClose = true;
    inject(DestroyRef).onDestroy(this.dialogs.register(this));
    merge(
      this.ref.backdropClick(),
      this.ref.keydownEvents().pipe(filter((event) => event.key === 'Escape')),
    ).subscribe(() => this.leave());
  }

  leave(): void {
    if (this.busy() || this.asking) return;
    if (!this.dirty()()) {
      this.ref.close();
      return;
    }
    this.asking = true;
    this.dialogs
      .ask({
        title: texts.unsaved.title,
        text: texts.unsaved.text,
        confirm: texts.actions.discardChanges,
        cancel: texts.actions.keepEditing,
      })
      .subscribe((discard) => {
        this.asking = false;
        if (discard) this.ref.close();
      });
  }
}
