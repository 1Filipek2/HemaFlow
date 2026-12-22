import { Pipe, PipeTransform, inject } from '@angular/core';
import { Clock } from './clock';
import { formatDate, formatMoment, formatVolume, relativeDay, relativeMoment } from './format';
import { fill, plural } from './texts';

@Pipe({ name: 'day' })
export class DayPipe implements PipeTransform {
  transform = (date: string) => formatDate(date);
}

@Pipe({ name: 'moment' })
export class MomentPipe implements PipeTransform {
  transform = (instant: string) => formatMoment(instant);
}

@Pipe({ name: 'fromNow', pure: false })
export class FromNowPipe implements PipeTransform {
  private readonly clock = inject(Clock);

  transform(value: string): string {
    this.clock.tick();
    return value.length === 10 ? relativeDay(value) : relativeMoment(value);
  }
}

@Pipe({ name: 'volume' })
export class VolumePipe implements PipeTransform {
  transform = (ml: number) => formatVolume(ml);
}

@Pipe({ name: 'fill' })
export class FillPipe implements PipeTransform {
  transform = (text: string, values: Record<string, string | number>) => fill(text, values);
}

@Pipe({ name: 'plural' })
export class PluralPipe implements PipeTransform {
  transform = (count: number, forms: readonly string[]) => plural(count, forms);
}

export const PIPES = [DayPipe, MomentPipe, FromNowPipe, VolumePipe, FillPipe, PluralPipe] as const;
