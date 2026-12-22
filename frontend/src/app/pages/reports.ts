import { Component, computed, inject } from '@angular/core';
import { MatTooltip } from '@angular/material/tooltip';
import { Api } from '../core/api';
import { formatMonth, isIsoDate, monthStart, today } from '../core/format';
import { listQuery } from '../core/list-query';
import { live } from '../core/live';
import { MonthlyUsage } from '../core/models';
import { PIPES } from '../core/pipes';
import { plural, texts } from '../core/texts';
import { DateFilter, Filter } from '../shared/list-parts';
import { Icon } from '../shared/icon';
import { PageHeader } from '../shared/page-header';
import { SkeletonRows, State } from '../shared/state';

type Preset = keyof typeof texts.reports.presets;
const MAX_COLUMNS = 24;

interface Column {
  key: string;
  name: string;
  short: string;
  year: string;
  count: number;
}

function startOf(preset: Preset): string {
  if (preset === 'month') return monthStart(today());
  if (preset === 'quarter') return monthStart(today(), 2);
  if (preset === 'year') return `${today().slice(0, 4)}-01-01`;
  return monthStart(today(), 11);
}

function sum(rows: readonly MonthlyUsage[], field: 'unitCount' | 'volumeMl'): number {
  return rows.reduce((total, row) => total + row[field], 0);
}

@Component({
  imports: [...PIPES, DateFilter, Filter, Icon, MatTooltip, PageHeader, SkeletonRows, State],
  templateUrl: './reports.html',
  styleUrl: './reports.scss',
  host: { class: 'page' },
})
export class Reports {
  protected readonly t = texts;
  private readonly api = inject(Api);
  protected readonly query = listQuery();
  protected readonly today = today();
  protected readonly presets = Object.entries(texts.reports.presets) as [string, string][];
  protected readonly from = computed(() => this.date('from') || startOf('last12'));
  protected readonly to = computed(() => this.date('to') || this.today);
  protected readonly valid = computed(() => this.from() <= this.to());
  protected readonly preset = computed(
    () =>
      (Object.keys(texts.reports.presets) as Preset[]).find(
        (name) => startOf(name) === this.from() && this.to() === this.today,
      ) ?? '',
  );
  protected readonly usage = live(
    () => (this.valid() ? { from: this.from(), to: this.to() } : undefined),
    ({ from, to }) => this.api.usage(from, to),
    { keep: true },
  );
  protected readonly rows = computed(() => [...(this.usage.value() ?? [])].reverse());
  protected readonly units = computed(() => sum(this.rows(), 'unitCount'));
  protected readonly volume = computed(() => sum(this.rows(), 'volumeMl'));

  protected readonly yearly = computed(() => {
    const [fromYear, fromMonth] = this.from().split('-').map(Number);
    const [toYear, toMonth] = this.to().split('-').map(Number);
    return (toYear - fromYear) * 12 + toMonth - fromMonth + 1 > MAX_COLUMNS;
  });
  protected readonly columns = computed(() => (this.yearly() ? this.years() : this.months()));

  private years(): Column[] {
    const rows = this.rows();
    const last = Number(this.to().slice(0, 4));
    const first = Math.min(last, ...rows.map((row) => row.year));
    return Array.from({ length: last - first + 1 }, (_, index) => {
      const year = first + index;
      const count = sum(
        rows.filter((row) => row.year === year),
        'unitCount',
      );
      return { key: String(year), name: String(year), short: String(year), year: '', count };
    });
  }

  private months(): Column[] {
    const rows = this.rows();
    const result: Column[] = [];
    let cursor = monthStart(this.to());
    const first = monthStart(this.from());
    while (cursor >= first) {
      const [year, month] = cursor.split('-').map(Number);
      result.unshift({
        key: cursor,
        name: formatMonth(year, month),
        short: formatMonth(year, month, true),
        year: month === 1 || cursor === first ? String(year) : '',
        count: sum(
          rows.filter((row) => row.year === year && row.month === month),
          'unitCount',
        ),
      });
      cursor = monthStart(cursor, 1);
    }
    return result;
  }

  protected readonly top = computed(() => Math.max(1, ...this.columns().map((m) => m.count)));
  protected readonly hospitals = computed(() => {
    const byId = new Map<number, MonthlyUsage[]>();
    for (const row of this.rows())
      byId.set(row.hospitalId, [...(byId.get(row.hospitalId) ?? []), row]);
    return [...byId.values()]
      .map((rows) => ({
        id: rows[0].hospitalId,
        name: rows[0].hospitalName,
        count: sum(rows, 'unitCount'),
        volume: sum(rows, 'volumeMl'),
      }))
      .sort((a, b) => b.count - a.count);
  });

  private date(name: string): string {
    const value = this.query.get(name);
    return isIsoDate(value) ? value : '';
  }

  protected monthName(row: MonthlyUsage): string {
    return formatMonth(row.year, row.month);
  }

  protected describe(name: string, count: number): string {
    return `${name}: ${plural(count, texts.plural.units)}`;
  }

  protected choose(preset: string): void {
    if (!preset) return;
    this.query.setAll({ from: startOf(preset as Preset), to: null });
  }

  protected export(): void {
    const quote = (value: string | number) => {
      const text = String(value);
      const safe = /^[=+\-@]/.test(text) ? `'${text}` : text;
      return `"${safe.replaceAll('"', '""')}"`;
    };
    const lines = [
      [
        texts.reports.month,
        texts.common.hospital,
        texts.reports.units,
        `${texts.common.volume} (ml)`,
      ],
      ...this.rows().map((row) => [
        `${row.year}-${String(row.month).padStart(2, '0')}`,
        row.hospitalName,
        row.unitCount,
        row.volumeMl,
      ]),
    ].map((line) => line.map(quote).join(';'));
    const url = URL.createObjectURL(
      new Blob([`\uFEFF${lines.join('\r\n')}\r\n`], { type: 'text/csv;charset=utf-8' }),
    );
    const link = document.createElement('a');
    link.href = url;
    link.download = `${texts.reports.fileName}-${this.from()}-${this.to()}.csv`;
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  }
}
