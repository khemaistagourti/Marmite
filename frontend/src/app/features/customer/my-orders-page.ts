import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, signal, untracked } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { MarmiteApi } from '../../core/api';
import { AppEvents } from '../../core/app-events';
import { friendlyError } from '../../core/labels';
import { OrderDto } from '../../core/models';
import { StatusBadge } from '../../shared/status-badge';

@Component({
  selector: 'app-my-orders-page',
  imports: [CurrencyPipe, DatePipe, RouterLink, StatusBadge],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Mes commandes</h1>

    @if (loading() && !orders().length) {
      <p class="empty"><span class="spinner"></span> Chargement…</p>
    } @else if (error()) {
      <div class="alert bad">{{ error() }}</div>
    } @else if (!orders().length) {
      <div class="empty card">
        <h2>Pas encore de commande</h2>
        <p>Découvrez les offres autour de vous.</p>
        <a routerLink="/" class="btn btn-primary">Voir les offres</a>
      </div>
    } @else {
      <div class="stack">
        @for (o of orders(); track o.id) {
          <a class="card" [routerLink]="['/orders', o.id]">
            <div class="row between">
              <h3 style="margin: 0">{{ o.quantity }} × {{ o.offer.title }}</h3>
              <span class="price">{{ o.totalPrice | currency: 'EUR' }}</span>
            </div>
            <p class="muted" style="margin: 0.15rem 0 0.5rem">
              {{ o.cook.businessName }} · commandé le {{ o.createdAt | date: 'dd/MM à HH:mm' }}
            </p>
            <div class="row">
              <app-status-badge kind="order" [value]="o.status" />
              <app-status-badge kind="payment" [value]="o.paymentStatus" />
              @if (o.paymentStatus === 'Initiated' && o.status !== 'Cancelled') {
                <strong class="small" style="color: var(--brand-dark)">→ À payer</strong>
              }
              @if (o.status === 'ReadyForPickup') {
                <strong class="small" style="color: var(--ok)">→ Prête, à récupérer</strong>
              }
            </div>
          </a>
        }
      </div>
    }
  `,
})
export class MyOrdersPage {
  private readonly api = inject(MarmiteApi);
  private readonly events = inject(AppEvents);

  protected readonly orders = signal<OrderDto[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  constructor() {
    effect(() => {
      this.events.refresh();
      untracked(() => void this.load());
    });
  }

  private async load(): Promise<void> {
    try {
      this.orders.set(await firstValueFrom(this.api.myOrders()));
      this.error.set(null);
    } catch (e) {
      this.error.set(friendlyError(e));
    } finally {
      this.loading.set(false);
    }
  }
}
