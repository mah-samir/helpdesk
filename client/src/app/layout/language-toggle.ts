import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { LanguageService } from '../core/i18n/language.service';

@Component({
  selector: 'hd-language-toggle',
  imports: [MatButton, MatIcon],
  template: `<button matButton type="button" (click)="language.toggle()">
    <mat-icon>translate</mat-icon>
    {{ language.current() === 'en' ? 'العربية' : 'English' }}
  </button>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LanguageToggle {
  protected readonly language = inject(LanguageService);
}
