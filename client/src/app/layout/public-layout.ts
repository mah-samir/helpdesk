import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { LanguageToggle } from './language-toggle';

@Component({
  selector: 'hd-public-layout',
  imports: [RouterOutlet, LanguageToggle, TranslocoPipe],
  template: `
    <div class="min-h-screen bg-surface-50 dark:bg-surface-950 flex flex-col">
      <header class="flex items-center justify-between px-6 py-4">
        <span class="flex items-center gap-2 text-lg font-semibold text-primary">
          <i class="pi pi-inbox text-xl"></i> {{ 'app.name' | transloco }}
        </span>
        <hd-language-toggle />
      </header>
      <main class="flex-1 flex items-start sm:items-center justify-center px-4 pb-12">
        <div class="w-full max-w-md">
          <router-outlet />
        </div>
      </main>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PublicLayout {}
