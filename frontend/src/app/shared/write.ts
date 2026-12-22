import { Directive, inject, input } from '@angular/core';
import { Connection } from '../core/connection';

@Directive({
  selector: 'button[appWrite]',
  host: { '[disabled]': 'busy() || !connection.online()', '[attr.aria-busy]': 'busy()' },
})
export class Write {
  protected readonly connection = inject(Connection);
  readonly busy = input(false);
}
