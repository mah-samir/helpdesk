import { signal } from '@angular/core';
import { Language, LanguageService } from '../app/core/i18n/language.service';
import { CurrentUser, Role, Session } from '../app/core/api/models';

/** A LanguageService without Transloco, for tests that only need the current language. */
export function fakeLanguage(lang: Language = 'en') {
  return { provide: LanguageService, useValue: { current: signal(lang) } };
}

export function session(role: Role = 'Agent', accessToken = 'token-1'): Session {
  const user: CurrentUser = {
    id: 'u1',
    email: 'sara@acme.test',
    fullName: 'Sara Adel',
    role,
    tenantId: 't1',
    tenantName: 'Acme',
    tenantSlug: 'acme',
  };
  return { accessToken, accessTokenExpiresAt: new Date(Date.now() + 900_000).toISOString(), user };
}
