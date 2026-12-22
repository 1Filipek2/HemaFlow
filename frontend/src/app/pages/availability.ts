import { Component, Signal, computed, inject } from '@angular/core';
import { Api } from '../core/api';
import { live } from '../core/live';
import { AvailabilityLevel, BLOOD_GROUPS, COMPONENTS } from '../core/models';
import { texts } from '../core/texts';
import { BloodDrop } from '../shared/blood-drop';
import { SkeletonRows, State } from '../shared/state';
import { ComponentLabel } from '../shared/tags';

@Component({
  selector: 'app-availability',
  imports: [BloodDrop, ComponentLabel, SkeletonRows, State],
  template: `
    @if (!missing()) {
      <section class="panel">
        <div class="panel-head">
          <div>
            <h2>{{ t.availability.title }}</h2>
            <p class="muted small">{{ t.availability.hint }}</p>
          </div>
        </div>
        @if (rows(); as components) {
          <div class="body">
            @for (row of components; track row.component) {
              <div>
                <p class="name"><app-component [value]="row.component" /></p>
                <ul>
                  @for (cell of row.cells; track cell.group) {
                    <li [class]="cell.level">
                      <app-drop [value]="cell.group" [component]="row.component" />
                      <strong>{{ t.availability.level[cell.level] }}</strong>
                    </li>
                  }
                </ul>
              </div>
            }
          </div>
        } @else if (levels.error(); as problem) {
          <app-state [error]="problem">
            <button class="btn" type="button" (click)="levels.reload()">
              {{ t.actions.retry }}
            </button>
          </app-state>
        } @else {
          <app-skeleton-rows [rows]="2" />
        }
      </section>
    }
  `,
  styles: `
    .body {
      display: grid;
      gap: 18px;
      padding: 4px var(--panel-pad) var(--panel-pad);
    }
    .name {
      margin-bottom: 8px;
      font-weight: 600;
    }
    ul {
      display: grid;
      grid-template-columns: repeat(8, 1fr);
      gap: 8px;
    }
    li {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      height: 62px;
      padding: 0 12px 0 8px;
      border-radius: var(--r-control);
      background: var(--canvas);
      color: var(--ink-2);
    }
    li strong {
      font-size: var(--text-sm);
      font-weight: 500;
    }
    .Low,
    .None {
      box-shadow: inset 0 0 0 1px currentColor;
    }
    .Low strong,
    .None strong {
      font-weight: 600;
    }
    .Low {
      background: var(--warn-soft);
      color: var(--warn-text);
    }
    .None {
      background: var(--danger-soft);
      color: var(--danger-text);
    }
    @media (max-width: 1299px) {
      ul {
        grid-template-columns: repeat(4, 1fr);
      }
    }
    @media (max-width: 719px) {
      ul {
        grid-template-columns: 1fr 1fr;
      }
    }
  `,
})
export class Availability {
  protected readonly t = texts;
  private readonly api = inject(Api);
  protected readonly missing: Signal<boolean> = computed(() => this.levels.error()?.status === 404);
  protected readonly levels = live(
    () => (this.missing() ? undefined : 'availability'),
    () => this.api.availability(),
  );
  protected readonly rows = computed(() => {
    const levels = this.levels.value();
    return (
      levels &&
      COMPONENTS.map((component) => ({
        component,
        cells: BLOOD_GROUPS.map((group) => ({
          group,
          level:
            levels.find((item) => item.componentType === component && item.bloodGroup === group)
              ?.level ?? ('None' satisfies AvailabilityLevel),
        })),
      }))
    );
  });
}
