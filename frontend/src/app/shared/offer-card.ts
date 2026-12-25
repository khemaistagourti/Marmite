import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ALLERGEN_LABELS, MEAL_TYPE_LABELS } from '../core/labels';
import { OfferSummary } from '../core/models';
import { PickupWindowPipe } from './pickup-window.pipe';

@Component({
  selector: 'app-offer-card',
  imports: [RouterLink, CurrencyPipe, DecimalPipe, PickupWindowPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a class="card stack" [routerLink]="['/offers', offer().id]">
      <div class="row between">
        <span class="chip">{{ typeLabel() }}</span>
        @if (offer().distanceKm !== undefined) {
          <span class="muted small">{{ offer().distanceKm | number: '1.1-1' }} km</span>
        }
      </div>
      <div>
        <h3>{{ offer().title }}</h3>
        <p class="muted">{{ offer().cook.businessName }}</p>
      </div>
      <div class="row between">
        <span class="price">{{ offer().price | currency: 'EUR' }}</span>
        <span class="small" [class.muted]="offer().availableQuantity > 3">
          {{ offer().availableQuantity }} restante{{ offer().availableQuantity > 1 ? 's' : '' }}
        </span>
      </div>
      @if (allergens()) {
        <p class="small muted">Allergènes : {{ allergens() }}</p>
      }
      <p class="small muted">
        Retrait {{ offer().pickupWindow | pickupWindow }}
      </p>
    </a>
  `,
})
export class OfferCard {
  readonly offer = input.required<OfferSummary>();

  protected readonly typeLabel = computed(() => MEAL_TYPE_LABELS[this.offer().type]);
  protected readonly allergens = computed(() =>
    this.offer()
      .allergens.map((a) => ALLERGEN_LABELS[a])
      .join(', '),
  );
}
