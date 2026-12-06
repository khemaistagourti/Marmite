import { CurrencyPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { MarmiteApi } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { mapsLink } from '../../core/format';
import {
  ALLERGEN_LABELS,
  CONTAINER_LABELS,
  MEAL_TYPE_LABELS,
  UTENSIL_LABELS,
  friendlyError,
} from '../../core/labels';
import { OfferDetail } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { PickupWindowPipe } from '../../shared/pickup-window.pipe';

@Component({
  selector: 'app-offer-detail-page',
  imports: [CurrencyPipe, RouterLink, PickupWindowPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <p><a routerLink="/">← Toutes les offres</a></p>

    @if (loading()) {
      <p class="empty"><span class="spinner"></span> Chargement…</p>
    } @else if (error()) {
      <div class="alert bad">{{ error() }}</div>
    } @else if (offer(); as o) {
      <div class="grid-2">
        <article class="card stack">
          <div>
            <span class="chip">{{ typeLabel() }}</span>
            <h1 style="margin-top: 0.5rem">{{ o.title }}</h1>
            <p class="muted">
              par <strong>{{ o.cook.businessName }}</strong>
            </p>
          </div>

          <p>{{ o.description }}</p>

          <section>
            <h2>Allergènes</h2>
            @if (o.allergens.length) {
              <div class="row">
                @for (a of o.allergens; track a) {
                  <span class="badge warn">{{ allergenLabels[a] }}</span>
                }
              </div>
            } @else {
              <p class="muted">Le vendeur n’a déclaré aucun allergène pour cette offre.</p>
            }
          </section>

          @if (o.storageInfo) {
            <section>
              <h2>Conservation</h2>
              <p>{{ o.storageInfo }}</p>
            </section>
          }

          <section>
            <h2>Remise</h2>
            <p>
              Fourni :
              @for (c of o.containers; track c; let last = $last) {
                {{ containerLabels[c] }}{{ last && !o.utensils.length ? '' : ', ' }}
              }
              @for (u of o.utensils; track u; let last = $last) {
                {{ utensilLabels[u] }}{{ last ? '' : ', ' }}
              }
            </p>
          </section>
        </article>

        <aside class="card stack">
          <section>
            <h2>Point de retrait</h2>
            <p style="margin: 0">
              <strong>{{ o.pickupPoint.label }}</strong>
            </p>
            <p class="muted" style="margin: 0">{{ o.pickupPoint.address }}</p>
            <p class="small">
              <a [href]="mapLink()" target="_blank" rel="noopener">Voir sur la carte ↗</a>
              @if (o.distanceKm !== undefined) {
                · à {{ o.distanceKm }} km
              }
            </p>
            <p>
              Retrait {{ o.pickupWindow | pickupWindow }}
            </p>
          </section>

          <section>
            <div class="row between">
              <span class="price">{{ o.price | currency: 'EUR' }} <span class="muted small">/ portion</span></span>
              <span class="small">{{ o.availableQuantity }} disponible{{ o.availableQuantity > 1 ? 's' : '' }}</span>
            </div>
          </section>

          @if (o.withdrawn || o.availableQuantity <= 0) {
            <div class="alert warn">Cette offre n’est plus disponible.</div>
          } @else if (!auth.isAuthenticated()) {
            <a class="btn btn-primary" routerLink="/login" [queryParams]="{ returnUrl: '/offers/' + o.id }">
              Connectez-vous pour commander
            </a>
          } @else if (auth.role() !== 'Customer') {
            <div class="alert info">Seuls les comptes clients peuvent commander.</div>
          } @else {
            <div class="stack">
              <div class="row between">
                <span class="qty" role="group" aria-label="Quantité">
                  <button type="button" aria-label="Moins" (click)="change(-1)" [disabled]="qty() <= 1">−</button>
                  <output>{{ qty() }}</output>
                  <button type="button" aria-label="Plus" (click)="change(1)" [disabled]="qty() >= o.availableQuantity">+</button>
                </span>
                <strong>{{ o.price * qty() | currency: 'EUR' }}</strong>
              </div>
              <button type="button" class="btn btn-primary" style="width: 100%" [disabled]="ordering()" (click)="order()">
                {{ ordering() ? 'Réservation…' : 'Commander et réserver' }}
              </button>
              <p class="muted small" style="margin: 0">
                Vous réglez ensuite en ligne ; aucun paiement n’est demandé au vendeur lors du
                retrait. Un code de retrait vous sera remis.
              </p>
            </div>
          }
        </aside>
      </div>
    }
  `,
})
export class OfferDetailPage {
  readonly id = input.required<string>();

  private readonly api = inject(MarmiteApi);
  private readonly router = inject(Router);
  private readonly toasts = inject(ToastService);
  protected readonly auth = inject(AuthService);

  protected readonly allergenLabels = ALLERGEN_LABELS;
  protected readonly containerLabels = CONTAINER_LABELS;
  protected readonly utensilLabels = UTENSIL_LABELS;

  protected readonly offer = signal<OfferDetail | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly qty = signal(1);
  protected readonly ordering = signal(false);

  protected readonly typeLabel = computed(() => {
    const o = this.offer();
    return o ? MEAL_TYPE_LABELS[o.type] : '';
  });
  protected readonly mapLink = computed(() => {
    const o = this.offer();
    return o ? mapsLink(o.pickupPoint) : '';
  });

  constructor() {
    effect(() => {
      const id = this.id();
      untracked(() => void this.load(id));
    });
  }

  protected change(delta: number): void {
    const max = this.offer()?.availableQuantity ?? 1;
    this.qty.update((q) => Math.min(max, Math.max(1, q + delta)));
  }

  protected async order(): Promise<void> {
    const offer = this.offer();
    if (!offer) {
      return;
    }
    this.ordering.set(true);
    try {
      const order = await firstValueFrom(this.api.createOrder(offer.id, this.qty()));
      this.toasts.success('Commande créée. Il ne reste qu’à la payer.');
      await this.router.navigate(['/orders', order.id]);
    } catch (e) {
      this.toasts.error(friendlyError(e));
      await this.load(offer.id);
    } finally {
      this.ordering.set(false);
    }
  }

  private async load(id: string): Promise<void> {
    this.loading.set(true);
    try {
      const offer = await firstValueFrom(this.api.getOffer(id));
      this.offer.set(offer);
      this.qty.set(Math.min(this.qty(), Math.max(1, offer.availableQuantity)));
      this.error.set(null);
    } catch (e) {
      this.error.set(friendlyError(e));
    } finally {
      this.loading.set(false);
    }
  }
}
