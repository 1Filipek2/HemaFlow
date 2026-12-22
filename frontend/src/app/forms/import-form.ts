import { Component, inject, signal } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { Api } from '../core/api';
import { ApiError, toApiError } from '../core/errors';
import { ImportSummary } from '../core/models';
import { Refresh } from '../core/refresh';
import { fill, texts } from '../core/texts';
import { DialogFrame } from '../shared/dialogs';
import { Icon } from '../shared/icon';
import { Write } from '../shared/write';

const REASONS: readonly [RegExp, string][] = [
  [/^The row is empty/, texts.import.reasons.empty],
  [/^The row is not valid UTF-8/, texts.import.reasons.encoding],
  [/the row has (\d+)/, texts.import.reasons.columns],
  [/^A name can have/, texts.import.reasons.nameLength],
  [/^Invalid date of birth '(.*)'/, texts.import.reasons.date],
  [/^Invalid email/, texts.import.reasons.email],
  [/already exists/, texts.import.reasons.duplicate],
  [/^Invalid blood group '(.*)'/, texts.import.reasons.group],
  [/^The donor is (-?\d+) years/, texts.import.reasons.age],
  [/^First name and last name/, texts.import.reasons.name],
];

@Component({
  imports: [DialogFrame, Icon, Write],
  template: `
    <app-dialog-frame
      [title]="t.import.title"
      [busy]="busy()"
      [done]="!!summary()"
      [error]="error()"
    >
      @if (summary(); as result) {
        <dl class="totals" role="status">
          <div>
            <dt>{{ t.import.processed }}</dt>
            <dd>{{ result.processed }}</dd>
          </div>
          <div>
            <dt>{{ t.import.imported }}</dt>
            <dd>{{ result.imported }}</dd>
          </div>
          <div>
            <dt>{{ t.import.rejected }}</dt>
            <dd [class.bad]="result.rejected > 0">{{ result.rejected }}</dd>
          </div>
        </dl>
        @if (result.errors.length > 0) {
          <h3>{{ t.import.rejectedTitle }}</h3>
          <table class="data">
            <thead>
              <tr>
                <th scope="col">{{ t.import.line }}</th>
                <th scope="col">{{ t.import.reason }}</th>
              </tr>
            </thead>
            <tbody>
              @for (row of result.errors; track row.line) {
                <tr>
                  <td>{{ row.line }}</td>
                  <td>{{ explain(row.reason) }}</td>
                </tr>
              }
            </tbody>
          </table>
        } @else {
          <p>{{ t.import.allGood }}</p>
        }
      } @else {
        <p class="small muted">{{ t.import.intro }}</p>
        <code>firstName;lastName;dateOfBirth;bloodGroup;email</code>
        <label
          class="drop"
          [class.over]="over()"
          (dragover)="$event.preventDefault(); over.set(true)"
          (dragleave)="over.set(false)"
          (drop)="drop($event)"
        >
          <input type="file" accept=".csv,text/csv" [disabled]="busy()" (change)="choose($event)" />
          <app-icon name="upload" [size]="24" />
          @if (file(); as chosen) {
            <strong>{{ chosen.name }}</strong>
            <span class="link">{{ t.import.change }}</span>
          } @else {
            <strong>{{ t.import.choose }}</strong>
            <span class="muted small">{{ t.import.drop }}</span>
          }
        </label>
        @if (problem(); as text) {
          <p class="notice warn" role="alert"><app-icon name="alert" />{{ text }}</p>
        }
      }
      @if (summary()) {
        <button action class="btn primary" type="button" (click)="reset()">
          {{ t.import.another }}
        </button>
      } @else if (busy()) {
        <button action class="btn danger" type="button" (click)="stop()">
          {{ t.import.stop }}
        </button>
      } @else {
        <button
          action
          class="btn primary"
          type="button"
          appWrite
          [busy]="!file()"
          (click)="submit()"
        >
          {{ t.import.submit }}
        </button>
      }
    </app-dialog-frame>
  `,
  styles: `
    code {
      display: block;
      margin: 8px 0 16px;
      padding: 10px 12px;
      border-radius: var(--r-control);
      background: var(--sunken);
      font-size: var(--text-sm);
      overflow-wrap: anywhere;
    }
    .drop {
      display: grid;
      justify-items: center;
      gap: 6px;
      padding: 32px 16px;
      border: 1.5px dashed var(--line-strong);
      border-radius: var(--r-surface);
      text-align: center;
      cursor: pointer;
      overflow-wrap: anywhere;
    }
    .drop:hover,
    .over {
      background: var(--hover);
    }
    .drop:has(:focus-visible) {
      outline: 2px solid var(--info-text);
      outline-offset: 2px;
    }
    .drop input {
      position: absolute;
      opacity: 0;
      pointer-events: none;
    }
    .notice {
      margin-top: 16px;
    }
    .totals {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 16px;
      margin-bottom: 24px;
    }
    dt {
      color: var(--ink-2);
      font-size: var(--text-sm);
    }
    dd {
      font-size: var(--text-xl);
      font-weight: 600;
    }
    .bad {
      color: var(--danger-text);
    }
    td:first-child,
    th:first-child {
      width: 90px;
      padding-left: 0;
    }
  `,
})
export class ImportForm {
  protected readonly t = texts;
  private readonly api = inject(Api);
  private readonly refresh = inject(Refresh);
  private readonly ref = inject(MatDialogRef);
  private running: Subscription | undefined;
  protected readonly file = signal<File | undefined>(undefined);
  protected readonly over = signal(false);
  protected readonly busy = signal(false);
  protected readonly problem = signal<string | undefined>(undefined);
  protected readonly error = signal<ApiError | undefined>(undefined);
  protected readonly summary = signal<ImportSummary | undefined>(undefined);

  constructor() {
    this.ref.afterClosed().subscribe(() => {
      this.busy.set(false);
      this.running?.unsubscribe();
    });
  }

  protected choose(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.accept(input.files?.[0]);
    input.value = '';
  }

  protected drop(event: DragEvent): void {
    event.preventDefault();
    this.over.set(false);
    if (!this.busy()) this.accept(event.dataTransfer?.files[0]);
  }

  protected async submit(): Promise<void> {
    const file = this.file();
    if (!file) return;
    this.busy.set(true);
    this.error.set(undefined);
    this.problem.set(undefined);
    const content = await file.arrayBuffer().catch(() => undefined);
    if (!this.busy()) return;
    if (!content) {
      this.busy.set(false);
      this.file.set(undefined);
      this.problem.set(texts.import.fileChanged);
      return;
    }
    const copy = new File([content], file.name, { type: 'text/csv' });
    this.running = this.api.importDonors(copy).subscribe({
      next: (summary) => {
        this.busy.set(false);
        this.summary.set(summary);
        this.refresh.now();
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        const failure = toApiError(problem);
        if (failure.code === 'INVALID_INPUT') this.problem.set(texts.import.badHeader);
        else this.error.set(failure);
      },
    });
  }

  protected stop(): void {
    this.running?.unsubscribe();
    this.busy.set(false);
    this.problem.set(texts.import.stopped);
    this.refresh.now();
  }

  protected reset(): void {
    this.summary.set(undefined);
    this.file.set(undefined);
  }

  protected explain(reason: string): string {
    for (const [pattern, text] of REASONS) {
      const match = pattern.exec(reason);
      if (match) return fill(text, { value: match[1] ?? '' });
    }
    return reason;
  }

  private accept(file: File | undefined): void {
    this.error.set(undefined);
    this.problem.set(undefined);
    if (!file) return;
    if (/\.csv$/i.test(file.name)) this.file.set(file);
    else this.problem.set(texts.import.notCsv);
  }
}
