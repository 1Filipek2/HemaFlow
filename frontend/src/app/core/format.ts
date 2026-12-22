import { texts } from './texts';

const ZONE = 'Europe/Bratislava';
const dayInZone = new Intl.DateTimeFormat('sv-SE', { timeZone: ZONE });
const moment = new Intl.DateTimeFormat('sk-SK', {
  timeZone: ZONE,
  day: 'numeric',
  month: 'numeric',
  year: 'numeric',
  hour: 'numeric',
  minute: '2-digit',
});
const clock = new Intl.DateTimeFormat('sk-SK', {
  timeZone: ZONE,
  hour: 'numeric',
  minute: '2-digit',
  second: '2-digit',
});
const monthName = new Intl.DateTimeFormat('sk-SK', { timeZone: 'UTC', month: 'long' });
const monthShort = new Intl.DateTimeFormat('sk-SK', { timeZone: 'UTC', month: 'short' });
const relative = new Intl.RelativeTimeFormat('sk-SK', { numeric: 'auto' });

export const NBSP = '\u00a0';

export function today(): string {
  return dayInZone.format(new Date());
}

export function dayNumber(date: string): number {
  return Math.round(Date.parse(`${date}T00:00:00Z`) / 86_400_000);
}

export function addDays(date: string, days: number): string {
  return new Date((dayNumber(date) + days) * 86_400_000).toISOString().slice(0, 10);
}

export function monthStart(date: string, monthsBack = 0): string {
  const [year, month] = date.split('-').map(Number);
  return new Date(Date.UTC(year, month - 1 - monthsBack, 1)).toISOString().slice(0, 10);
}

export function formatDate(date: string): string {
  const [year, month, day] = date.split('-').map(Number);
  return `${day}.${NBSP}${month}.${NBSP}${year}`;
}

export function formatMoment(instant: string): string {
  return moment.format(new Date(instant));
}

export function formatClock(time: Date): string {
  return clock.format(time);
}

export function formatMonth(year: number, month: number, short = false): string {
  const name = (short ? monthShort : monthName).format(new Date(Date.UTC(year, month - 1, 1)));
  return short ? name : `${name} ${year}`;
}

export function relativeDay(date: string): string {
  const days = dayNumber(date) - dayNumber(today());
  if (days === 0) return texts.common.today;
  if (days === 1) return texts.common.tomorrow;
  if (days === -1) return texts.common.yesterday;
  if (Math.abs(days) < 60) return relative.format(days, 'day');
  if (Math.abs(days) < 730) return relative.format(Math.round(days / 30.44), 'month');
  return relative.format(Math.round(days / 365.25), 'year');
}

export function relativeMoment(instant: string): string {
  const minutes = Math.round((Date.parse(instant) - Date.now()) / 60_000);
  if (Math.abs(minutes) < 60) return relative.format(minutes, 'minute');
  if (Math.abs(minutes) < 12 * 60) return relative.format(Math.round(minutes / 60), 'hour');
  return relativeDay(dayInZone.format(new Date(instant)));
}

export function ageOn(birth: string, date: string): number {
  const years = Number(date.slice(0, 4)) - Number(birth.slice(0, 4));
  return date.slice(5) < birth.slice(5) ? years - 1 : years;
}

export function formatNumber(value: number): string {
  return value.toLocaleString('sk-SK');
}

export function formatVolume(ml: number): string {
  return ml >= 10_000
    ? `${(ml / 1000).toLocaleString('sk-SK', { maximumFractionDigits: 1 })}${NBSP}l`
    : `${formatNumber(ml)}${NBSP}ml`;
}

export function isoFromLocal(date: Date): string {
  const pad = (value: number) => String(value).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

export function localFromIso(date: string): Date {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(year, month - 1, day);
}

export function isIsoDate(value: string): boolean {
  return /^\d{4}-\d{2}-\d{2}$/.test(value) && !Number.isNaN(Date.parse(value));
}
