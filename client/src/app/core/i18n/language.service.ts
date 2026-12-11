import { DOCUMENT } from '@angular/common';
import { Injectable, effect, inject, signal } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';

export type Language = 'en' | 'ar';
const STORAGE_KEY = 'hd.lang';

/** Current language. Switching to Arabic flips the whole layout to right-to-left. */
@Injectable({ providedIn: 'root' })
export class LanguageService {
  private readonly document = inject(DOCUMENT);
  private readonly transloco = inject(TranslocoService);

  readonly current = signal<Language>(this.initial());

  constructor() {
    effect(() => {
      const lang = this.current();
      this.transloco.setActiveLang(lang);
      this.document.documentElement.lang = lang;
      this.document.documentElement.dir = lang === 'ar' ? 'rtl' : 'ltr';
      localStorage.setItem(STORAGE_KEY, lang);
    });
  }

  toggle() {
    this.current.update((lang) => (lang === 'en' ? 'ar' : 'en'));
  }

  private initial(): Language {
    const saved = localStorage.getItem(STORAGE_KEY);
    if (saved === 'en' || saved === 'ar') return saved;
    return navigator.language.startsWith('ar') ? 'ar' : 'en';
  }
}
