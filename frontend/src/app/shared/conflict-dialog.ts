import { Component, inject } from '@angular/core';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import { texts } from '../core/texts';
import { Icon } from './icon';
import { Write } from './write';

export interface Difference {
  label: string;
  current: string;
  mine: string;
  changedByOther: boolean;
  changedByMe: boolean;
}

export interface ConflictData {
  closed: boolean;
  differences: Difference[];
}

export type ConflictChoice = 'current' | 'mine';

@Component({
  imports: [Icon, MatDialogActions, MatDialogContent, MatDialogTitle, Write],
  template: `
    <h2 mat-dialog-title>{{ t.conflict.title }}</h2>
    <mat-dialog-content>
      <p>{{ data.closed ? t.conflict.closed : t.conflict.text }}</p>
      @if (data.differences.length > 0) {
        <table>
          <thead>
            <tr>
              <th scope="col">{{ t.conflict.field }}</th>
              <th scope="col">{{ t.conflict.current }}</th>
              <th scope="col">{{ t.conflict.mine }}</th>
            </tr>
          </thead>
          <tbody>
            @for (row of data.differences; track row.label) {
              <tr>
                <th scope="row">{{ row.label }}</th>
                <td [attr.data-label]="t.conflict.current">
                  <span [class.new]="row.changedByOther">{{ row.current }}</span>
                  @if (row.changedByOther) {
                    <span class="by small">{{ t.conflict.changedByOther }}</span>
                  }
                </td>
                <td [attr.data-label]="t.conflict.mine">
                  @if (row.changedByMe) {
                    <span class="mine">{{ row.mine }}</span>
                  } @else {
                    <span class="muted small">{{ t.conflict.untouched }}</span>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      } @else if (!data.closed) {
        <p class="notice"><app-icon name="info" />{{ t.conflict.same }}</p>
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      @if (data.closed) {
        <button class="btn primary" type="button" (click)="ref.close()">
          {{ t.actions.close }}
        </button>
      } @else {
        <button class="btn" type="button" (click)="ref.close('current')">
          {{ t.conflict.useCurrent }}
        </button>
        <button class="btn primary" type="button" appWrite (click)="ref.close('mine')">
          {{ t.conflict.keepMine }}
        </button>
      }
    </mat-dialog-actions>
  `,
  styles: `
    table {
      width: 100%;
      margin-top: var(--s4);
      border-collapse: collapse;
      table-layout: fixed;
    }
    th,
    td {
      padding: 10px 12px 10px 0;
      border-bottom: 1px solid var(--line);
      text-align: left;
      vertical-align: top;
      overflow-wrap: anywhere;
    }
    thead th,
    tbody th {
      color: var(--ink-2);
      font-size: var(--text-sm);
      font-weight: 500;
    }
    td {
      color: var(--ink);
    }
    .new,
    .mine {
      font-weight: 600;
    }
    .by {
      display: block;
      color: var(--info-text);
    }
    .notice {
      margin-top: var(--s4);
    }
    @media (max-width: 719px) {
      thead {
        display: none;
      }
      tr {
        display: grid;
        grid-template-columns: 1fr 1fr;
        padding: 10px 0;
        border-bottom: 1px solid var(--line);
      }
      tbody th {
        grid-column: 1 / -1;
      }
      th,
      td {
        padding: 2px 8px 2px 0;
        border: 0;
      }
      td::before {
        display: block;
        color: var(--ink-2);
        content: attr(data-label);
        font-size: var(--text-xs);
        font-weight: 400;
      }
      mat-dialog-actions {
        flex-direction: column-reverse;
        align-items: stretch;
        gap: var(--s2);
      }
    }
  `,
})
export class ConflictDialog {
  protected readonly t = texts;
  protected readonly data = inject<ConflictData>(MAT_DIALOG_DATA);
  protected readonly ref = inject<MatDialogRef<ConflictDialog, ConflictChoice>>(MatDialogRef);
}
