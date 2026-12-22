import { Component, computed, inject } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { MatTooltip } from '@angular/material/tooltip';
import { Title } from '@angular/platform-browser';
import {
  ActivationEnd,
  NavigationEnd,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { filter, map, startWith } from 'rxjs';
import { Connection } from '../core/connection';
import { Directory } from '../core/directory';
import { Session } from '../core/session';
import { texts } from '../core/texts';
import { Trail } from '../core/trail';
import { Theme } from '../core/theme';
import { Dialogs } from '../shared/dialogs';
import { Icon } from '../shared/icon';
import { State } from '../shared/state';
import { navigationFor } from './navigation';
import { QuickSearch } from './quick-search';

@Component({
  selector: 'app-shell',
  imports: [
    Icon,
    MatMenu,
    MatMenuItem,
    MatMenuTrigger,
    MatTooltip,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
    State,
  ],
  templateUrl: './shell.html',
  styleUrl: './shell.scss',
  host: { '(document:keydown)': 'shortcut($event)' },
})
export class Shell {
  protected readonly t = texts;
  protected readonly session = inject(Session);
  protected readonly connection = inject(Connection);
  protected readonly directory = inject(Directory);
  protected readonly theme = inject(Theme);
  private readonly router = inject(Router);
  private readonly dialogs = inject(Dialogs);
  private readonly pageTitle = inject(Title);
  private readonly trail = inject(Trail);
  private searching = false;

  protected readonly links = computed(() => navigationFor(this.session.role()));
  protected readonly themeText = computed(() =>
    this.theme.mode() === 'dark' ? texts.nav.toLight : texts.nav.toDark,
  );
  private readonly requiredRole = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd || event instanceof ActivationEnd),
      map(() => this.readRole()),
      startWith(this.readRole()),
    ),
  );
  protected readonly allowed = computed(() => {
    const role = this.requiredRole();
    return !role || role === this.session.role();
  });

  constructor() {
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() =>
        setTimeout(() => {
          if (!this.allowed())
            this.pageTitle.setTitle(`${texts.forbidden.title} | ${texts.app.name}`);
        }),
      );
  }

  protected shortcut(event: KeyboardEvent): void {
    if (!(event.ctrlKey || event.metaKey) || event.key.toLowerCase() !== 'k') return;
    event.preventDefault();
    this.search();
  }

  protected search(): void {
    if (this.searching || document.querySelector('.cdk-overlay-container mat-dialog-container'))
      return;
    this.searching = true;
    this.dialogs.open<string>(QuickSearch, null, 600).subscribe((url) => {
      this.searching = false;
      if (url) void this.router.navigateByUrl(url);
    });
  }

  protected skip(event: Event, main: HTMLElement): void {
    event.preventDefault();
    main.focus();
  }

  private readRole(): string | undefined {
    let route = this.router.routerState.snapshot.root;
    while (route.firstChild) route = route.firstChild;
    return route.data['role'] as string | undefined;
  }
}
