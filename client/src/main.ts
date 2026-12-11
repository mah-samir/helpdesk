import { bootstrapApplication } from '@angular/platform-browser';
import { App } from './app/app';
import { appConfig } from './app/app.config';

// Apply the saved theme before Angular starts, so the page doesn't flash light first.
if (localStorage.getItem('hd.dark') === 'true') {
  document.documentElement.classList.add('dark');
}

bootstrapApplication(App, appConfig).catch((err) => console.error(err));
