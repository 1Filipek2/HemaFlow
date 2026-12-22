import { Component, computed, inject, input } from '@angular/core';
import { DomSanitizer } from '@angular/platform-browser';
import * as lucide from 'lucide-static';

const ICONS = {
  activity: lucide.ChartColumn,
  add: lucide.Plus,
  alert: lucide.TriangleAlert,
  back: lucide.ArrowLeft,
  ban: lucide.Ban,
  calendar: lucide.CalendarDays,
  check: lucide.Check,
  clock: lucide.Clock,
  close: lucide.X,
  dashboard: lucide.LayoutDashboard,
  donors: lucide.UsersRound,
  down: lucide.ArrowDown,
  download: lucide.Download,
  edit: lucide.Pencil,
  eye: lucide.Eye,
  eyeOff: lucide.EyeOff,
  file: lucide.FileUp,
  flask: lucide.FlaskConical,
  history: lucide.History,
  hospital: lucide.Hospital,
  info: lucide.Info,
  left: lucide.ChevronLeft,
  logout: lucide.LogOut,
  moon: lucide.Moon,
  more: lucide.Ellipsis,
  offline: lucide.WifiOff,
  print: lucide.Printer,
  redCells: lucide.Droplet,
  plasma: lucide.Droplets,
  refresh: lucide.RefreshCw,
  requests: lucide.ClipboardList,
  right: lucide.ChevronRight,
  search: lucide.Search,
  siren: lucide.Siren,
  stock: lucide.Refrigerator,
  sun: lucide.Sun,
  trash: lucide.Trash2,
  unlock: lucide.PackageCheck,
  up: lucide.ArrowUp,
  upload: lucide.Upload,
  urgent: lucide.ChevronsUp,
  user: lucide.CircleUserRound,
} as const;

export type IconName = keyof typeof ICONS;

@Component({
  selector: 'app-icon',
  template: '',
  host: { 'aria-hidden': 'true', '[innerHTML]': 'svg()', '[style.--size.px]': 'size()' },
  styles: `
    :host {
      display: inline-flex;
      flex: none;
      width: var(--size);
      height: var(--size);
    }
    :host ::ng-deep svg {
      width: 100%;
      height: 100%;
    }
  `,
})
export class Icon {
  private readonly sanitizer = inject(DomSanitizer);
  readonly name = input.required<IconName>();
  readonly size = input(18);
  protected readonly svg = computed(() =>
    this.sanitizer.bypassSecurityTrustHtml(ICONS[this.name()]),
  );
}
