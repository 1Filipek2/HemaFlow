import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { texts } from '../core/texts';
import { State } from '../shared/state';

@Component({
  imports: [RouterLink, State],
  template: `
    <section class="panel">
      <app-state icon="search" [page]="true" [title]="t.notFound.title" [text]="t.notFound.text">
        <a class="btn primary" routerLink="/overview">{{ t.notFound.home }}</a>
      </app-state>
    </section>
  `,
})
export class NotFound {
  protected readonly t = texts;
}
