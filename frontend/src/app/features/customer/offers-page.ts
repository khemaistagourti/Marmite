import { ChangeDetectionStrategy, Component, effect, inject, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MarmiteApi } from '../../core/api';
import { AppEvents } from '../../core/app-events';
import { GeoService, PRESET_PLACES } from '../../core/geo.service';
import { LOCAL_RADIUS_KM } from '../../core/config';
import { MEAL_TYPE_LABELS, friendlyError, keysOf } from '../../core/labels';
import { MealType, OfferSummary } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { AddressPicker } from '../../shared/address-picker';
import { OfferCard } from '../../shared/offer-card';
import { ShareButtons } from '../../shared/share-buttons';

@Component({
  selector: 'app-offers-page',
  imports: [FormsModule, RouterLink, OfferCard, AddressPicker, ShareButtons],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="hero">
      <h1>Des repas faits près de chez vous</h1>
      <p>
        Restaurants, boulangeries, traiteurs et cuisiniers locaux proposent leurs portions, leurs
        invendus et leurs créneaux calmes. Retrait sur place, paiement en ligne.
      </p>
    </section>

    <div class="card stack">
      <div class="toolbar">
        <label class="field">
          <span>Autour de</span>
          <select
            class="input"
            [ngModel]="geo.location().label"
            (ngModelChange)="selectPreset($event)"
          >
            @for (place of presets; track place.label) {
              <option [value]="place.label">{{ place.label }}</option>
            }
            @if (!isPreset(geo.location().label)) {
              <option [value]="geo.location().label">{{ geo.location().label }}</option>
            }
          </select>
        </label>
        <div class="field" style="min-width: 16rem">
          <span>Ou une adresse</span>
          <app-address-picker placeholder="Ex. 10 rue de Rivoli, Paris" (picked)="geo.set($event)" />
        </div>
        <button type="button" class="btn" (click)="locate()">📍 Ma position</button>
        <label class="field" style="min-width: 8rem">
          <span>Rayon</span>
          <select class="input" [ngModel]="radius()" (ngModelChange)="radius.set(+$event)">
            @for (km of radii; track km) {
              <option [ngValue]="km">{{ km }} km</option>
            }
          </select>
        </label>
      </div>

      <div class="row">
        <button type="button" class="chip-btn" [class.on]="type() === ''" (click)="type.set('')">
          Tout
        </button>
        @for (t of types; track t) {
          <button type="button" class="chip-btn" [class.on]="type() === t" (click)="type.set(t)">
            {{ typeLabels[t] }}
          </button>
        }
        <form class="row" style="margin-left: auto" (ngSubmit)="q.set(draft())">
          <input
            class="input"
            style="width: 13rem"
            name="q"
            placeholder="Plat, vendeur…"
            [ngModel]="draft()"
            (ngModelChange)="draft.set($event)"
          />
          <button class="btn btn-sm">Rechercher</button>
        </form>
      </div>
    </div>

    <section style="margin-top: 1.25rem" aria-live="polite">
      @if (loading() && !offers().length) {
        <p class="empty"><span class="spinner"></span> Recherche des offres…</p>
      } @else if (error()) {
        <div class="alert bad">{{ error() }}</div>
      } @else if (!offers().length) {
        <div class="empty card">
          <h2>Aucune offre à moins de {{ radius() }} km</h2>
          <p>
            Essayez un autre lieu ou un autre filtre. Seules les offres retirables à proximité sont
            présentées comme locales.
          </p>
          <p>
            Marmite démarre : les premiers cuisiniers arrivent. Un voisin cuisine de bons plats ?
            Aidez-le à nous rejoindre, ou lancez-vous vous-même.
          </p>
          <div class="stack" style="align-items: center">
            <a routerLink="/devenir-vendeur" class="btn btn-primary">Je cuisine : devenir vendeur</a>
            <app-share-buttons
              text="Tu cuisines de bons plats ? Vends tes portions à tes voisins, à moins de 5 km de chez toi, sur Marmite (gratuit pendant la bêta) :"
              path="/devenir-vendeur"
            />
          </div>
        </div>
      } @else {
        <p class="muted">
          {{ offers().length }} offre{{ offers().length > 1 ? 's' : '' }} à moins de
          {{ radius() }} km de « {{ geo.location().label }} »
        </p>
        <div class="grid">
          @for (offer of offers(); track offer.id) {
            <app-offer-card [offer]="offer" />
          }
        </div>
      }
    </section>
  `,
})
export class OffersPage {
  private readonly api = inject(MarmiteApi);
  private readonly events = inject(AppEvents);
  private readonly toasts = inject(ToastService);
  protected readonly geo = inject(GeoService);

  protected readonly presets = PRESET_PLACES;
  protected readonly types = keysOf(MEAL_TYPE_LABELS);
  protected readonly typeLabels = MEAL_TYPE_LABELS;
  protected readonly radii = [1, 2, 3, LOCAL_RADIUS_KM];

  protected readonly radius = signal(LOCAL_RADIUS_KM);
  protected readonly type = signal<MealType | ''>('');
  protected readonly q = signal('');
  protected readonly draft = signal('');

  protected readonly offers = signal<OfferSummary[]>([]);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  private requestId = 0;

  constructor() {
    effect(() => {
      const location = this.geo.location();
      const radiusKm = this.radius();
      const type = this.type();
      const q = this.q();
      this.events.refresh();
      untracked(() => this.load(location, radiusKm, type, q));
    });
  }

  protected isPreset(label: string): boolean {
    return this.presets.some((p) => p.label === label);
  }

  protected selectPreset(label: string): void {
    const place = this.presets.find((p) => p.label === label);
    if (place) {
      this.geo.set(place);
    }
  }

  protected locate(): void {
    this.geo.locate().catch((e: Error) => this.toasts.error(e.message));
  }

  private load(
    location: { latitude: number; longitude: number },
    radiusKm: number,
    type: MealType | '',
    q: string,
  ): void {
    const id = ++this.requestId;
    this.loading.set(true);
    this.api
      .listOffers({
        latitude: location.latitude,
        longitude: location.longitude,
        radiusKm,
        type: type || undefined,
        q: q || undefined,
      })
      .subscribe({
        next: (offers) => {
          if (id === this.requestId) {
            this.offers.set(offers);
            this.error.set(null);
            this.loading.set(false);
          }
        },
        error: (e: unknown) => {
          if (id === this.requestId) {
            this.error.set(friendlyError(e));
            this.loading.set(false);
          }
        },
      });
  }
}
