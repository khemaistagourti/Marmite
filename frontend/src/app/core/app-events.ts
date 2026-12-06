import { Injectable, signal } from '@angular/core';

/** Petit bus pour demander aux écrans de recharger leurs données. */
@Injectable({ providedIn: 'root' })
export class AppEvents {
  readonly refresh = signal(0);

  bump(): void {
    this.refresh.update((n) => n + 1);
  }
}
