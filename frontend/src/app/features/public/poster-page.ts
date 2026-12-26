import { ChangeDetectionStrategy, Component, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { toDataURL } from 'qrcode';
import { shareUrl } from '../../core/share';

/**
 * Affiche A4 à imprimer (hall d'immeuble, boulangerie, travail…) avec un QR code vers
 * l'inscription vendeur. Le lien porte un suivi UTM « affiche » pour compter les scans.
 */
@Component({
  selector: 'app-poster-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="no-print stack">
      <h1>Affiche à imprimer</h1>
      <p>
        Imprimez cette affiche (format A4) et collez-la à la boulangerie, chez un commerçant, dans
        le hall de votre immeuble ou au travail. Le QR code mène directement à l’inscription
        vendeur.
      </p>
      <div class="row">
        <button type="button" class="btn btn-primary" (click)="print()">
          Imprimer l’affiche
        </button>
        <a routerLink="/devenir-vendeur" class="btn">Retour</a>
      </div>
    </div>

    <section class="poster" aria-label="Affiche Marmite">
      <p class="kicker">Tu cuisines ?</p>
      <h2>Vends tes portions à tes voisins</h2>
      <p class="lead">
        Tu choisis le plat, le prix et le créneau. Retrait sur place, à moins de 10 km de chez toi.
        Inscription gratuite pendant la bêta.
      </p>
      @if (qr(); as src) {
        <img
          class="qr"
          [src]="src"
          width="260"
          height="260"
          alt="QR code vers marmite-voisin.fr/devenir-vendeur"
        />
      }
      <p class="scan">Scanne pour t’inscrire</p>
      <p class="url">marmite-voisin.fr</p>
      <p class="brand">Marmite</p>
    </section>
  `,
  styles: `
    .poster {
      margin: 1.5rem auto 0;
      max-width: 620px;
      padding: 2.5rem 2rem;
      border-radius: 16px;
      background: #faf5ee;
      color: #2b2119;
      text-align: center;
      border: 1px solid #e6dccd;
    }
    .kicker {
      margin: 0;
      color: #c4472f;
      font-weight: 700;
      letter-spacing: 0.12em;
      text-transform: uppercase;
    }
    h2 {
      margin: 0.4rem 0 0.8rem;
      font-family: Georgia, 'Times New Roman', serif;
      font-size: 2.4rem;
      line-height: 1.1;
    }
    .lead {
      margin: 0 auto 1.2rem;
      max-width: 30rem;
      font-size: 1.1rem;
    }
    .qr {
      display: block;
      margin: 0 auto;
      background: #fff;
      padding: 0.5rem;
      border-radius: 8px;
    }
    .scan {
      margin: 0.8rem 0 0;
      font-weight: 700;
    }
    .url {
      margin: 0.2rem 0 0;
      color: #c4472f;
      font-size: 1.3rem;
      font-weight: 700;
    }
    .brand {
      margin: 1.4rem 0 0;
      font-family: Georgia, 'Times New Roman', serif;
      font-size: 1.8rem;
      font-weight: 700;
      color: #c4472f;
    }
    @media print {
      .poster {
        margin: 0;
        max-width: none;
        min-height: 100vh;
        border: 0;
        border-radius: 0;
        padding-top: 4rem;
      }
      h2 {
        font-size: 3.2rem;
      }
    }
  `,
})
export class PosterPage implements OnInit {
  protected readonly qr = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    this.qr.set(
      await toDataURL(shareUrl('/devenir-vendeur', 'affiche'), {
        errorCorrectionLevel: 'M',
        margin: 1,
        width: 520,
      }),
    );
  }

  protected print(): void {
    window.print();
  }
}
