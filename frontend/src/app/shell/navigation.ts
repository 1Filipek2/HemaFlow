import { Role } from '../core/models';
import { texts } from '../core/texts';
import { IconName } from '../shared/icon';

export interface NavigationLink {
  url: string;
  icon: IconName;
  text: string;
  lab?: boolean;
}

const LINKS: readonly NavigationLink[] = [
  { url: '/overview', icon: 'dashboard', text: texts.nav.overview },
  { url: '/requests', icon: 'requests', text: texts.nav.requests },
  { url: '/units', icon: 'stock', text: texts.nav.units, lab: true },
  { url: '/donors', icon: 'donors', text: texts.nav.donors, lab: true },
  { url: '/reports', icon: 'activity', text: texts.nav.reports, lab: true },
];

export function navigationFor(role: Role | null): readonly NavigationLink[] {
  return LINKS.filter((link) => !link.lab || role === 'LabTechnician');
}
