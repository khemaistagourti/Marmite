import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { MarmiteApi } from '../../core/api';
import { AppEvents } from '../../core/app-events';
import { ORDER_STATUS_LABELS, PAYMENT_STATUS_LABELS, friendlyError, keysOf } from '../../core/labels';
import { OrderDto, OrderStatus, PaymentStatus } from '../../core/models';
import { StatusBadge } from '../../shared/status-badge';

@Component({
  selector: 'app-admin-orders-page',
  imports: [CurrencyPipe, DatePipe, FormsModule, RouterLink, StatusBadge],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Supervision des commandes</h1>
    <div class="toolbar">
      <label class="field">
        <span>Statut de la commande</span>
        <select class="input" [ngModel]="status()" (ngModelChange)="status.set($event)">
          <option value="">Tous</option>
          @for (s of orderStatuses; track s) {
            <option [value]="s">{{ orderLabels[s] }}</option>
          }
        </select>
      </label>
      <label class="field">
        <span>Paiement</span>
        <select class="input" [ngModel]="payment()" (ngModelChange)="payment.set($event)">
          <option value="">Tous</option>
          @for (s of paymentStatuses; track s) {
            <option [value]="s">{{ paymentLabels[s] }}</option>
          }
        </select>
      </label>
    </div>

    @if (error()) {
      <div class="alert bad">{{ error() }}</div>
    }

    @if (loading() && !orders().length) {
      <p class="empty"><span class="spinner"></span> Chargement…</p>
    } @else if (!orders().length) {
      <div class="empty card"><p>Aucune commande pour ces filtres.</p></div>
    } @else {
      <div class="table-wrap">
        <table class="table">
          <thead>
            <tr><th>Date</th><th>Offre</th><th>Vendeur</th><th>Client</th><th>Total</th><th>Commande</th><th>Paiement</th><th></th></tr>
          </thead>
          <tbody>
            @for (o of orders(); track o.id) {
              <tr>
                <td>{{ o.createdAt | date: 'dd/MM HH:mm' }}</td>
                <td>{{ o.quantity }} × {{ o.offer.title }}</td>
                <td>{{ o.cook.businessName }}</td>
                <td>{{ o.customer?.displayName }}</td>
                <td>{{ o.totalPrice | currency: 'EUR' }}</td>
                <td><app-status-badge kind="order" [value]="o.status" /></td>
                <td><app-status-badge kind="payment" [value]="o.paymentStatus" /></td>
                <td><a class="btn btn-sm" [routerLink]="['/orders', o.id]">Historique</a></td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }
  `,
})
export class AdminOrdersPage {
  private readonly api = inject(MarmiteApi);
  private readonly events = inject(AppEvents);

  protected readonly orderStatuses = keysOf(ORDER_STATUS_LABELS);
  protected readonly paymentStatuses = keysOf(PAYMENT_STATUS_LABELS);
  protected readonly orderLabels = ORDER_STATUS_LABELS;
  protected readonly paymentLabels = PAYMENT_STATUS_LABELS;

  protected readonly status = signal<OrderStatus | ''>('');
  protected readonly payment = signal<PaymentStatus | ''>('');
  protected readonly orders = signal<OrderDto[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  constructor() {
    effect(() => {
      const status = this.status();
      const payment = this.payment();
      this.events.refresh();
      untracked(() => void this.load(status, payment));
    });
  }

  private async load(status: OrderStatus | '', payment: PaymentStatus | ''): Promise<void> {
    try {
      this.orders.set(
        await firstValueFrom(
          this.api.adminOrders({ status: status || undefined, paymentStatus: payment || undefined }),
        ),
      );
      this.error.set(null);
    } catch (e) {
      this.error.set(friendlyError(e));
    } finally {
      this.loading.set(false);
    }
  }
}
