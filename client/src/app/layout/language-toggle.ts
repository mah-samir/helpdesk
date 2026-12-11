import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Button } from 'primeng/button';
import { LanguageService } from '../core/i18n/language.service';

@Component({
  selector: 'hd-language-toggle',
  imports: [Button],
  template: `<p-button
    [label]="language.current() === 'en' ? 'العربية' : 'English'"
    icon="pi pi-globe"
    [text]="true"
    severity="secondary"
    size="small"
    (onClick)="language.toggle()"
  />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LanguageToggle {
  protected readonly language = inject(LanguageService);
}
