import { BLOOD_GROUPS, BloodUnit, ComponentType } from './models';

export const LOW_STOCK_MAX = 3;
export const EXPIRES_SOON_DAYS = 7;

const abo = (group: string) => group.slice(0, -1);
const isPositive = (group: string) => group.endsWith('+');

export function isCompatible(
  component: ComponentType,
  patient: string | null,
  donor: string,
): boolean {
  const from = abo(donor);
  if (component === 'RedCells') {
    if (patient === null) return donor === 'O-';
    const to = abo(patient);
    const suits = from === 'O' || from === to || to === 'AB';
    return suits && (isPositive(patient) || !isPositive(donor));
  }
  if (patient === null) return from === 'AB';
  const to = abo(patient);
  return from === 'AB' || from === to || to === 'O';
}

export function compatibleGroups(component: ComponentType, patient: string | null): string[] {
  return BLOOD_GROUPS.filter((group) => isCompatible(component, patient, group));
}

export function countByGroup(units: readonly BloodUnit[], component: ComponentType) {
  const counts = new Map<string, number>(BLOOD_GROUPS.map((group) => [group, 0]));
  for (const unit of units) {
    if (unit.componentType === component && unit.status === 'Available' && !unit.isExpired)
      counts.set(unit.bloodGroup, (counts.get(unit.bloodGroup) ?? 0) + 1);
  }
  return counts;
}
