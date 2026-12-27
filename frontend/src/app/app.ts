import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AppEvents } from './core/app-events';
import { MarmiteApi } from './core/api';
import { AuthService } from './core/auth.service';
import { ROLE_LABELS } from './core/labels';
import { MockMarmiteApi } from './core/mock-api';
import { ToastService } from './core/toast.service';
import { ToastHost } from './shared/toast-host';

interface NavLink {
  path: string;
  label: string;
  exact?: boolean;
}

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ToastHost],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="site-header">
      <div class="container header-inner">
        <a routerLink="/" class="logo" aria-label="Marmite — accueil">
          <svg width="30" height="30" viewBox="0 0 32 32" aria-hidden="true">
            <ellipse cx="16" cy="9" rx="9" ry="3.2" fill="#e9a23b" />
            <path d="M5 11h22v9a8 8 0 0 1-8 8h-6a8 8 0 0 1-8-8z" fill="#c4472f" />
            <rect x="2" y="13" width="4" height="3" rx="1.5" fill="#9f3522" />
            <rect x="26" y="13" width="4" height="3" rx="1.5" fill="#9f3522" />
            <path d="M12 6c0-2 2-2 2-4M18 6c0-2 2-2 2-4" stroke="#e9a23b" stroke-width="1.6" fill="none" stroke-linecap="round" />
          </svg>
          Marmite
        </a>

        <nav class="site-nav" aria-label="Navigation principale">
          @for (link of links(); track link.path) {
            <a
              [routerLink]="link.path"
              routerLinkActive="active"
              [routerLinkActiveOptions]="{ exact: link.exact ?? false }"
              >{{ link.label }}</a
            >
          }
        </nav>

        <div class="user-box">
          @if (auth.user(); as user) {
            <span>{{ user.displayName }} · <span class="muted">{{ roleLabel() }}</span></span>
            <button type="button" class="btn btn-sm" (click)="auth.logout()">Déconnexion</button>
          } @else {
            <a routerLink="/login" class="btn btn-sm">Connexion</a>
            <a routerLink="/register" class="btn btn-sm btn-primary">Créer un compte</a>
          }
        </div>
      </div>
    </header>

    <main class="container">
      <router-outlet />
    </main>

    <footer class="site-footer">
      <div class="container">
        @if (mock) {
          <section class="demo-panel" aria-label="Mode démo">
            <strong>Mode démo</strong> — données fictives en mémoire, aucune API nécessaire.
            <p class="small" style="margin: 0.4rem 0">
              Comptes : <code>client&#64;marmite.test</code> / <code>demo1234</code> ·
              <code>vendeur&#64;marmite.test</code> / <code>demo1234</code> ·
              <code>admin&#64;marmite.test</code> / <code>admin1234</code>
            </p>
            <div class="row">
              <button type="button" class="btn btn-sm" (click)="advance(31)">
                Avancer l’horloge de 31 min
              </button>
              <button type="button" class="btn btn-sm" (click)="advance(4 * 60)">
                Avancer de 4 h
              </button>
              <button type="button" class="btn btn-sm btn-ghost" (click)="reset()">
                Réinitialiser les données
              </button>
            </div>
          </section>
        }
        <nav class="footer-links" aria-label="Informations">
          <a routerLink="/comment-ca-marche">Comment ça marche</a>
          <a routerLink="/devenir-vendeur">Devenir vendeur</a>
          <a routerLink="/affiche">Affiche à imprimer</a>
          <a routerLink="/faq">FAQ</a>
          <a routerLink="/mentions-legales">Mentions légales</a>
          <a routerLink="/confidentialite">Confidentialité</a>
          <a routerLink="/cookies">Cookies</a>
          <a routerLink="/cgu">Conditions d’utilisation</a>
        </nav>
        <p style="margin: 0.6rem 0 0">
          Marmite — des repas locaux à emporter, des surplus et des invendus près de chez vous.
        </p>
      </div>
    </footer>

    <app-toast-host />
  `,
})
export class App {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(MarmiteApi);
  private readonly events = inject(AppEvents);
  private readonly toasts = inject(ToastService);

  protected readonly mock = this.api instanceof MockMarmiteApi ? this.api : null;

  protected readonly roleLabel = computed(() => {
    const role = this.auth.role();
    return role ? ROLE_LABELS[role] : '';
  });

  protected readonly links = computed<NavLink[]>(() => {
    switch (this.auth.role()) {
      case 'Cook':
        return [
          { path: '/cook', label: 'Tableau de bord', exact: true },
          { path: '/cook/offers', label: 'Mes offres' },
          { path: '/cook/orders', label: 'Commandes' },
        ];
      case 'Admin':
        return [
          { path: '/admin', label: 'Tableau de bord', exact: true },
          { path: '/admin/cooks', label: 'Vendeurs' },
          { path: '/admin/users', label: 'Utilisateurs' },
          { path: '/admin/orders', label: 'Commandes' },
        ];
      case 'Customer':
        return [
          { path: '/', label: 'Offres autour de moi', exact: true },
          { path: '/orders', label: 'Mes commandes' },
        ];
      default:
        return [
          { path: '/', label: 'Offres autour de moi', exact: true },
          { path: '/comment-ca-marche', label: 'Comment ça marche' },
          { path: '/devenir-vendeur', label: 'Devenir vendeur' },
        ];
    }
  });

  protected advance(minutes: number): void {
    this.mock?.advanceClock(minutes);
    this.events.bump();
    this.toasts.info(`Horloge simulée avancée de ${minutes >= 60 ? minutes / 60 + ' h' : minutes + ' min'}.`);
  }

  protected reset(): void {
    this.mock?.reset();
    this.auth.logout();
    this.events.bump();
    this.toasts.info('Données de démonstration réinitialisées.');
  }
}
