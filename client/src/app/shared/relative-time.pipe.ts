import { Pipe, PipeTransform, inject } from '@angular/core';
import { LanguageService } from '../core/i18n/language.service';

const UNITS: [Intl.RelativeTimeFormatUnit, number][] = [
  ['day', 86_400_000],
  ['hour', 3_600_000],
  ['minute', 60_000],
];

/**
 * "in 20 minutes", "3 hours ago", in the current language. Impure so it follows language changes
 * and the clock; it only formats a date, so the cost is small.
 */
@Pipe({ name: 'relativeTime', pure: false })
export class RelativeTimePipe implements PipeTransform {
  private readonly language = inject(LanguageService);

  transform(value: string | Date | null | undefined): string {
    if (!value) return '';
    const diff = new Date(value).getTime() - Date.now();
    const format = new Intl.RelativeTimeFormat(this.language.current(), { numeric: 'auto' });

    for (const [unit, ms] of UNITS) {
      if (Math.abs(diff) >= ms) {
        return format.format(Math.round(diff / ms), unit);
      }
    }
    return format.format(0, 'minute');
  }
}
