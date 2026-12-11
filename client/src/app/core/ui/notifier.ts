import { Injectable, inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';

export type NoticeKind = 'success' | 'info' | 'warning' | 'error';

/** Short messages at the bottom of the screen, such as "Saved" or "Ticket #12 was assigned to you". */
@Injectable({ providedIn: 'root' })
export class Notifier {
  private readonly snackBar = inject(MatSnackBar);
  private readonly router = inject(Router);
  private readonly transloco = inject(TranslocoService);

  show(
    message: string,
    kind: NoticeKind = 'info',
    options: { openUrl?: string; duration?: number } = {},
  ) {
    const ref = this.snackBar.open(
      message,
      options.openUrl ? this.transloco.translate('common.open') : undefined,
      {
        duration: options.duration ?? (kind === 'error' ? 6000 : 4000),
        panelClass: `notice-${kind}`,
        horizontalPosition: 'end',
      },
    );
    if (options.openUrl) {
      const url = options.openUrl;
      ref.onAction().subscribe(() => void this.router.navigateByUrl(url));
    }
  }
}
