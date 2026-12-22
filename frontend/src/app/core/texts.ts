import sk from '../../i18n/sk.json';

export const texts = sk;

export function fill(text: string, values: Record<string, string | number>): string {
  return text.replace(/\{(\w+)\}/g, (_, key: string) => String(values[key] ?? ''));
}

export function plural(count: number, forms: readonly string[]): string {
  const form = count === 1 ? forms[0] : count >= 2 && count <= 4 ? forms[1] : forms[2];
  return `${count.toLocaleString('sk-SK')}\u00a0${form}`;
}

export function lookup(dictionary: object, key: string): string | undefined {
  const value = (dictionary as Record<string, unknown>)[key];
  return typeof value === 'string' ? value : undefined;
}
