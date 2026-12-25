import { ChangeDetectionStrategy, Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { MarmiteApi } from '../../core/api';
import { AppEvents } from '../../core/app-events';
import { AuthService } from '../../core/auth.service';
import { friendlyError } from '../../core/labels';
import { OfferDetail, OrderDto } from '../../core/models';
import { StatusBadge } from '../../shared/status-badge';

@Component({
  selector: 'app-cook-dashboard-page',
  imports: [RouterLink, StatusBadge],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Espace vendeur</h1>
    <p class="muted">
      Bonjour {{ auth.user()?.displayName }}.
      @if (cookStatus(); as status) {
        Statut de votre commerce : <app-status-badge kind="cook" [value]="status" />
      }
    </p>

    @switch (cookStatus()) {
      @case ('PendingValidation') {
        <div class="alert warn">
          <strong>Validation en cours.</strong> L’équipe Marmite vérifie votre profil. Tant qu’il
          n’est pas validé, vous ne pouvez ni publier d’offre ni accepter de commande.
        </div>
      }
      @case ('Suspended') {
        <div class="alert bad">
          <strong>Activité suspendue.</strong> Vos offres ne reçoivent plus de nouvelles commandes
          et vous ne pouvez pas en publier. Votre historique de commandes est conservé.
        </div>
      }
      @case ('Rejected') {
        <div class="alert bad">
          <strong>Profil rejeté.</strong> Vous ne pouvez pas vendre sur Marmite avec ce profil.
        </div>
      }
      @case ('Deactivated') {
        <div class="alert info"><strong>Activité désactivée.</strong> Aucune nouvelle vente possible.</div>
      }
    }

    @if (error()) {
      <div class="alert bad">{{ error() }}</div>
    }

    <div class="grid">
      <a class="card" routerLink="/cook/orders">
        <p class="muted" style="margin: 0">Commandes à traiter</p>
        <p class="price" style="font-size: 2rem; margin: 0">{{ toProcess() }}</p>
        <p class="small muted" style="margin: 0">à allouer, confirmer ou préparer</p>
      </a>
      <a class="card" routerLink="/cook/orders">
        <p class="muted" style="margin: 0">À remettre</p>
        <p class="price" style="font-size: 2rem; margin: 0">{{ toHandOver() }}</p>
        <p class="small muted" style="margin: 0">prêtes ou en retard, en attente du client</p>
      </a>
      <a class="card" routerLink="/cook/offers">
        <p class="muted" style="margin: 0">Offres en ligne</p>
        <p class="price" style="font-size: 2rem; margin: 0">{{ liveOffers() }}</p>
        <p class="small muted" style="margin: 0">{{ offers().length }} offre(s) au total</p>
      </a>
    </div>

    <div class="row" style="margin-top: 1.25rem">
      @if (canSell()) {
        <a routerLink="/cook/offers/new" class="btn btn-primary">Publier une offre</a>
      } @else {
        <button type="button" class="btn" disabled>Publier une offre</button>
        <span class="muted small">Disponible une fois votre profil validé.</span>
      }
    </div>
  `,
})
export class CookDashboardPage {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(MarmiteApi);
  private readonly events = inject(AppEvents);

  protected readonly orders = signal<OrderDto[]>([]);
  protected readonly offers = signal<OfferDetail[]>([]);
  protected readonly error = signal<string | null>(null);

  protected readonly cookStatus = computed(() => this.auth.user()?.cookStatus ?? null);
  protected readonly canSell = computed(() => this.cookStatus() === 'Active');
  protected readonly toProcess = computed(
    () => this.orders().filter((o) => o.status === 'Pending' || o.status === 'Confirmed').length,
  );
  protected readonly toHandOver = computed(
    () => this.orders().filter((o) => o.status === 'ReadyForPickup' || o.status === 'Expired').length,
  );
  protected readonly liveOffers = computed(
    () => this.offers().filter((o) => !o.withdrawn && o.availableQuantity > 0).length,
  );

  constructor() {
    effect(() => {
      this.events.refresh();
      untracked(() => void this.load());
    });
  }

  private async load(): Promise<void> {
    try {
      await this.auth.refreshUser();
      const [orders, offers] = await Promise.all([
        firstValueFrom(this.api.cookOrders()),
        firstValueFrom(this.api.cookOffers()),
      ]);
      this.orders.set(orders);
      this.offers.set(offers);
      this.error.set(null);
    } catch (e) {
      this.error.set(friendlyError(e));
    }
  }
}
