import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { MarmiteApi } from '../../core/api';
import { AppEvents } from '../../core/app-events';
import { AuthService } from '../../core/auth.service';
import { MEAL_TYPE_LABELS, friendlyError } from '../../core/labels';
import { OfferDetail } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { PickupWindowPipe } from '../../shared/pickup-window.pipe';

@Component({
  selector: 'app-cook-offers-page',
  imports: [CurrencyPipe, RouterLink, PickupWindowPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="row between">
      <h1 style="margin: 0">Mes offres</h1>
      @if (canSell()) {
        <a routerLink="/cook/offers/new" class="btn btn-primary">Nouvelle offre</a>
      } @else {
        <button type="button" class="btn" disabled>Nouvelle offre</button>
      }
    </div>
    <p class="muted">Vous choisissez ce que vous vendez, les quantités, le prix et les créneaux.</p>

    @if (!canSell()) {
      <div class="alert warn">
        Votre commerce n’est pas (ou plus) autorisé à vendre : vous ne pouvez pas publier de
        nouvelle offre.
      </div>
    }

    @if (error()) {
      <div class="alert bad">{{ error() }}</div>
    }

    @if (loading()) {
      <p class="empty"><span class="spinner"></span> Chargement…</p>
    } @else if (!offers().length) {
      <div class="empty card">
        <h2>Aucune offre pour le moment</h2>
        <p>Publiez un surplus, un plat du jour ou une fin de service.</p>
      </div>
    } @else {
      <div class="table-wrap">
        <table class="table">
          <thead>
            <tr>
              <th>Offre</th>
              <th>Type</th>
              <th>Prix</th>
              <th>Quantité</th>
              <th>Retrait</th>
              <th>État</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            @for (o of offers(); track o.id) {
              <tr>
                <td><strong>{{ o.title }}</strong></td>
                <td>{{ typeLabels[o.type] }}</td>
                <td>{{ o.price | currency: 'EUR' }}</td>
                <td>{{ o.availableQuantity }}</td>
                <td>{{ o.pickupWindow | pickupWindow }}</td>
                <td>
                  @if (o.withdrawn) {
                    <span class="badge neutral">Retirée</span>
                  } @else if (o.availableQuantity <= 0) {
                    <span class="badge warn">Épuisée</span>
                  } @else {
                    <span class="badge ok">En ligne</span>
                  }
                </td>
                <td>
                  @if (!o.withdrawn) {
                    <button type="button" class="btn btn-sm" [disabled]="busy()" (click)="withdraw(o)">
                      Retirer
                    </button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }
  `,
})
export class CookOffersPage {
  private readonly api = inject(MarmiteApi);
  private readonly auth = inject(AuthService);
  private readonly events = inject(AppEvents);
  private readonly toasts = inject(ToastService);

  protected readonly typeLabels = MEAL_TYPE_LABELS;
  protected readonly offers = signal<OfferDetail[]>([]);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly canSell = computed(() => this.auth.user()?.cookStatus === 'Active');

  constructor() {
    effect(() => {
      this.events.refresh();
      untracked(() => void this.load());
    });
  }

  protected async withdraw(offer: OfferDetail): Promise<void> {
    if (!window.confirm(`Retirer « ${offer.title} » ? Les commandes déjà engagées restent valables.`)) {
      return;
    }
    this.busy.set(true);
    try {
      await firstValueFrom(this.api.withdrawOffer(offer.id));
      this.toasts.success('Offre retirée.');
      await this.load();
    } catch (e) {
      this.toasts.error(friendlyError(e));
    } finally {
      this.busy.set(false);
    }
  }

  private async load(): Promise<void> {
    try {
      this.offers.set(await firstValueFrom(this.api.cookOffers()));
      this.error.set(null);
    } catch (e) {
      this.error.set(friendlyError(e));
    } finally {
      this.loading.set(false);
    }
  }
}
