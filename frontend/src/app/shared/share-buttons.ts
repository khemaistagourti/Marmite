import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { facebookLink, shareUrl, whatsappLink } from '../core/share';
import { ToastService } from '../core/toast.service';

/**
 * Boutons de partage sans service tiers : liens WhatsApp et Facebook, copie du lien.
 * `path` est le chemin public à partager (ex. « /devenir-vendeur »).
 */
@Component({
  selector: 'app-share-buttons',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="row">
      <a class="btn btn-sm" [href]="whatsapp()" target="_blank" rel="noopener">WhatsApp</a>
      <a class="btn btn-sm" [href]="facebook()" target="_blank" rel="noopener">Facebook</a>
      <button type="button" class="btn btn-sm btn-ghost" (click)="copy()">Copier le lien</button>
    </div>
  `,
})
export class ShareButtons {
  private readonly toasts = inject(ToastService);

  readonly text = input.required<string>();
  readonly path = input.required<string>();

  protected whatsapp(): string {
    return whatsappLink(this.text(), this.path());
  }

  protected facebook(): string {
    return facebookLink(this.path());
  }

  protected async copy(): Promise<void> {
    try {
      await navigator.clipboard.writeText(shareUrl(this.path(), 'lien'));
      this.toasts.success('Lien copié.');
    } catch {
      this.toasts.error('Impossible de copier le lien. Copiez-le depuis la barre d’adresse.');
    }
  }
}
