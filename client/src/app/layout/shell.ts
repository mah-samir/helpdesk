import { BreakpointObserver } from '@angular/cdk/layout';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatSidenav, MatSidenavContainer, MatSidenavContent } from '@angular/material/sidenav';
import { MatTooltip } from '@angular/material/tooltip';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { map } from 'rxjs';
import { AuthService } from '../core/auth/auth.service';
import { RealtimeService } from '../core/realtime/realtime.service';
import { Notifier } from '../core/ui/notifier';
import { LanguageToggle } from './language-toggle';

interface NavItem {
  link: string;
  icon: string;
  label: string;
}

@Component({
  selector: 'hd-shell',
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    TranslocoPipe,
    MatSidenavContainer,
    MatSidenav,
    MatSidenavContent,
    MatIconButton,
    MatIcon,
    MatTooltip,
    LanguageToggle,
  ],
  templateUrl: './shell.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Shell {
  protected readonly auth = inject(AuthService);
  protected readonly realtime = inject(RealtimeService);
  private readonly notifier = inject(Notifier);
  private readonly transloco = inject(TranslocoService);

  /** Side menu stays open on wide screens and slides over the page on phones. */
  protected readonly wide = toSignal(
    inject(BreakpointObserver)
      .observe('(min-width: 1024px)')
      .pipe(map((state) => state.matches)),
    { initialValue: true },
  );
  protected readonly menuOpen = signal(false);
  protected readonly dark = signal(document.documentElement.classList.contains('dark'));

  protected readonly initials = computed(() =>
    (this.auth.user()?.fullName ?? '?')
      .split(' ')
      .map((part) => part[0])
      .slice(0, 2)
      .join('')
      .toUpperCase(),
  );

  protected readonly nav = computed<NavItem[]>(() => {
    if (!this.auth.isStaff()) {
      return [
        { link: '/my-tickets', icon: 'confirmation_number', label: 'nav.myTickets' },
        { link: '/tickets/new', icon: 'add', label: 'nav.newTicket' },
      ];
    }
    const items: NavItem[] = [
      { link: '/tickets', icon: 'inbox', label: 'nav.queue' },
      { link: '/dashboard', icon: 'bar_chart', label: 'nav.dashboard' },
    ];
    if (this.auth.isAdmin()) {
      items.push(
        { link: '/team', icon: 'group', label: 'nav.team' },
        { link: '/settings', icon: 'settings', label: 'nav.settings' },
      );
    }
    return items;
  });

  constructor() {
    // Personal notifications (assigned to you, deadline at risk) show wherever you are.
    this.realtime.notification$.pipe(takeUntilDestroyed(inject(DestroyRef))).subscribe((n) => {
      const text = this.transloco.translate(`notifications.${n.type}`, { number: n.ticketNumber });
      this.notifier.show(
        `${text}: ${n.subject}`,
        n.type === 'sla_breached' ? 'error' : n.type === 'sla_at_risk' ? 'warning' : 'info',
        {
          openUrl: `/tickets/${n.ticketId}`,
          duration: 8000,
        },
      );
    });
  }

  protected toggleDark() {
    this.dark.update((dark) => !dark);
    document.documentElement.classList.toggle('dark', this.dark());
    localStorage.setItem('hd.dark', String(this.dark()));
  }

  protected logout() {
    this.auth.logout().subscribe();
  }
}
