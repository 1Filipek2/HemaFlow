import { Component, inject, input, isDevMode, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { Router } from '@angular/router';
import { Api } from '../core/api';
import { ApiError, toApiError } from '../core/errors';
import { Session } from '../core/session';
import { texts } from '../core/texts';
import { problemOf } from '../shared/edit-form';
import { Icon } from '../shared/icon';

const DEMO = [
  'laborant1.ba@hemaflow.local',
  'laborant2.ba@hemaflow.local',
  'laborant.ke@hemaflow.local',
  'nemocnica.ba@hemaflow.local',
  'nemocnica.mt@hemaflow.local',
  'nemocnica.ke@hemaflow.local',
];

@Component({
  imports: [Icon, MatFormFieldModule, MatInput, ReactiveFormsModule],
  template: `
    <main>
      <div class="brand">
        <img src="favicon.svg" alt="" width="44" height="44" />
        <div>
          <h1>{{ t.app.name }}</h1>
          <p class="muted small">{{ t.login.intro }}</p>
        </div>
      </div>
      <form class="panel" [formGroup]="form" (ngSubmit)="submit()">
        <h2>{{ t.login.title }}</h2>
        @if (expired()) {
          <p class="notice"><app-icon name="info" />{{ t.login.expired }}</p>
        }
        <mat-form-field>
          <mat-label>{{ t.login.email }}</mat-label>
          <input matInput type="email" formControlName="email" autocomplete="username" />
          <mat-error>{{ problemOf(form.controls.email) }}</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>{{ t.login.password }}</mat-label>
          <input
            #password
            matInput
            formControlName="password"
            autocomplete="current-password"
            [type]="visible() ? 'text' : 'password'"
          />
          <button
            matSuffix
            class="btn icon quiet"
            type="button"
            [attr.aria-label]="visible() ? t.login.hidePassword : t.login.showPassword"
            (click)="visible.set(!visible())"
          >
            <app-icon [name]="visible() ? 'eyeOff' : 'eye'" />
          </button>
          <mat-error>{{ problemOf(form.controls.password) }}</mat-error>
        </mat-form-field>
        @if (error(); as problem) {
          <p class="notice danger" role="alert"><app-icon name="alert" />{{ problem.text }}</p>
        }
        <button class="btn primary" type="submit" [disabled]="busy()">
          {{ busy() ? t.login.submitting : t.login.submit }}
        </button>
      </form>
      @if (dev) {
        <section>
          <h2 class="small">{{ t.login.demo }}</h2>
          <p class="muted small">{{ t.login.demoHint }}</p>
          <div class="accounts">
            @for (email of demo; track email) {
              <button class="btn compact" type="button" (click)="use(email, password)">
                {{ email.split('@')[0] }}
              </button>
            }
          </div>
        </section>
      }
    </main>
  `,
  styles: `
    main {
      display: grid;
      align-content: center;
      gap: var(--s5);
      width: min(420px, 100% - 32px);
      min-height: 100dvh;
      margin: 0 auto;
      padding: 32px 0;
    }
    .brand {
      display: flex;
      align-items: center;
      gap: 14px;
    }
    form {
      display: grid;
      gap: 18px;
      padding: 24px;
    }
    .btn.primary {
      min-height: 46px;
    }
    .accounts {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 8px;
      margin-top: 10px;
    }
    .accounts .btn {
      padding: 0 4px;
      font-size: var(--text-xs);
    }
  `,
})
export class Login {
  protected readonly t = texts;
  protected readonly problemOf = problemOf;
  protected readonly dev = isDevMode();
  protected readonly demo = DEMO;
  private readonly api = inject(Api);
  private readonly session = inject(Session);
  private readonly router = inject(Router);
  readonly returnUrl = input<string>();
  readonly expired = input<string>();
  protected readonly visible = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal<ApiError | undefined>(undefined);
  protected readonly form = new FormGroup({
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email, Validators.maxLength(200)],
    }),
    password: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(100)],
    }),
  });

  protected use(email: string, password: HTMLInputElement): void {
    this.form.controls.email.setValue(email);
    password.focus();
  }

  protected submit(): void {
    if (this.busy()) return;
    this.form.markAllAsTouched();
    if (this.form.invalid) return;
    const { email, password } = this.form.getRawValue();
    this.busy.set(true);
    this.error.set(undefined);
    this.api.login(email.trim(), password).subscribe({
      next: (result) => {
        this.session.start(email.trim(), result);
        const target = this.returnUrl();
        void this.router.navigateByUrl(target?.startsWith('/') ? target : '/overview');
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        this.error.set(toApiError(problem));
      },
    });
  }
}
