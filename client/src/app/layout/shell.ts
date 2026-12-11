import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { MessageService } from 'primeng/api';
import { Avatar } from 'primeng/avatar';
import { Button } from 'primeng/button';
import { Drawer } from 'primeng/drawer';
import { Tooltip } from 'primeng/tooltip';
import { AuthService } from '../core/auth/auth.service';
import { RealtimeService } from '../core/realtime/realtime.service';
import { LanguageToggle } from './language-toggle';

interface NavItem {
  link: string;
  icon: string;
  label: string;
}

@Component({
  selector: 'hd-shell',
  imports: [NgTemplateOutlet, RouterOutlet, RouterLink, RouterLinkActive, TranslocoPipe, Button, Avatar, Drawer, Tooltip, LanguageToggle],
  templateUrl: './shell.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Shell {
  protected readonly auth = inject(AuthService);
  protected readonly realtime = inject(RealtimeService);
  private readonly messages = inject(MessageService);
  private readonly transloco = inject(TranslocoService);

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
        { link: '/my-tickets', icon: 'pi-ticket', label: 'nav.myTickets' },
        { link: '/tickets/new', icon: 'pi-plus', label: 'nav.newTicket' },
      ];
    }
    const items: NavItem[] = [
      { link: '/tickets', icon: 'pi-inbox', label: 'nav.queue' },
      { link: '/dashboard', icon: 'pi-chart-bar', label: 'nav.dashboard' },
    ];
    if (this.auth.isAdmin()) {
      items.push(
        { link: '/team', icon: 'pi-users', label: 'nav.team' },
        { link: '/settings', icon: 'pi-cog', label: 'nav.settings' },
      );
    }
    return items;
  });

  constructor() {
    // Personal notifications (assigned to you, deadline at risk) show as toasts wherever you are.
    this.realtime.notification$.pipe(takeUntilDestroyed(inject(DestroyRef))).subscribe((n) => {
      this.messages.add({
        severity: n.type === 'sla_breached' ? 'error' : n.type === 'sla_at_risk' ? 'warn' : 'info',
        summary: this.transloco.translate(`notifications.${n.type}`, { number: n.ticketNumber }),
        detail: n.subject,
        life: 8000,
        data: n.ticketId,
      });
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
