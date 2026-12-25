import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { MarmiteApi } from '../../core/api';
import { AppEvents } from '../../core/app-events';
import { friendlyError } from '../../core/labels';
import { OrderDto, OrderStatus } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { StatusBadge } from '../../shared/status-badge';

type Tab = 'todo' | 'pickup' | 'done';

const TAB_STATUSES: Record<Tab, OrderStatus[]> = {
  todo: ['Pending', 'Confirmed'],
  pickup: ['ReadyForPickup', 'Expired'],
  done: ['Completed', 'Cancelled'],
};

const TAB_LABELS: Record<Tab, string> = {
  todo: 'À traiter',
  pickup: 'À remettre',
  done: 'Terminées',
};

@Component({
  selector: 'app-cook-orders-page',
  imports: [CurrencyPipe, DatePipe, RouterLink, StatusBadge],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Commandes</h1>

    <div class="row" role="tablist" style="margin-bottom: 1rem">
      @for (t of tabs; track t) {
        <button type="button" role="tab" class="chip-btn" [class.on]="tab() === t" (click)="tab.set(t)">
          {{ tabLabels[t] }} ({{ count(t) }})
        </button>
      }
    </div>

    @if (error()) {
      <div class="alert bad">{{ error() }}</div>
    }

    @if (loading() && !orders().length) {
      <p class="empty"><span class="spinner"></span> Chargement…</p>
    } @else if (!visible().length) {
      <div class="empty card"><p>Aucune commande dans cette catégorie.</p></div>
    } @else {
      <div class="stack">
        @for (o of visible(); track o.id) {
          <div class="card">
            <div class="row between">
              <a [routerLink]="['/orders', o.id]"><h3 style="margin: 0">{{ o.quantity }} × {{ o.offer.title }}</h3></a>
              <span class="price">{{ o.totalPrice | currency: 'EUR' }}</span>
            </div>
            <p class="muted" style="margin: 0.15rem 0 0.5rem">
              {{ o.customer?.displayName }} · {{ o.createdAt | date: 'dd/MM HH:mm' }} · allouée
              {{ o.allocatedQuantity }}/{{ o.quantity }}
            </p>
            <div class="row between">
              <div class="row">
                <app-status-badge kind="order" [value]="o.status" />
                <app-status-badge kind="payment" [value]="o.paymentStatus" />
              </div>
              <div class="row">
                @if (o.status === 'Pending') {
                  <button type="button" class="btn btn-primary btn-sm" [disabled]="busyId() === o.id" (click)="accept(o)">Accepter</button>
                }
                @if (o.status === 'Confirmed') {
                  <button type="button" class="btn btn-primary btn-sm" [disabled]="busyId() === o.id" (click)="ready(o)">Marquer prête</button>
                }
                @if (o.status === 'ReadyForPickup' || o.status === 'Expired') {
                  <a class="btn btn-primary btn-sm" [routerLink]="['/orders', o.id]">Remettre</a>
                }
                <a class="btn btn-sm" [routerLink]="['/orders', o.id]">Détail</a>
              </div>
            </div>
          </div>
        }
      </div>
    }
  `,
})
export class CookOrdersPage {
  private readonly api = inject(MarmiteApi);
  private readonly events = inject(AppEvents);
  private readonly toasts = inject(ToastService);

  protected readonly tabs: Tab[] = ['todo', 'pickup', 'done'];
  protected readonly tabLabels = TAB_LABELS;

  protected readonly tab = signal<Tab>('todo');
  protected readonly orders = signal<OrderDto[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly busyId = signal<string | null>(null);

  protected readonly visible = computed(() =>
    this.orders().filter((o) => TAB_STATUSES[this.tab()].includes(o.status)),
  );

  constructor() {
    effect(() => {
      this.events.refresh();
      untracked(() => void this.load());
    });
  }

  protected count(tab: Tab): number {
    return this.orders().filter((o) => TAB_STATUSES[tab].includes(o.status)).length;
  }

  /** Alloue le reste puis confirme : le serveur vérifie chaque étape (BR-305, BR-320). */
  protected async accept(order: OrderDto): Promise<void> {
    await this.run(order, async () => {
      const remaining = order.quantity - order.allocatedQuantity;
      if (remaining > 0) {
        await firstValueFrom(this.api.allocate(order.id, remaining));
      }
      await firstValueFrom(this.api.confirm(order.id));
    }, 'Commande acceptée.');
  }

  protected async ready(order: OrderDto): Promise<void> {
    await this.run(order, () => firstValueFrom(this.api.markReady(order.id)), 'Commande prête : le client est attendu.');
  }

  private async run(order: OrderDto, action: () => Promise<unknown>, success: string): Promise<void> {
    this.busyId.set(order.id);
    try {
      await action();
      this.toasts.success(success);
    } catch (e) {
      this.toasts.error(friendlyError(e));
    } finally {
      this.busyId.set(null);
      await this.load();
    }
  }

  private async load(): Promise<void> {
    try {
      this.orders.set(await firstValueFrom(this.api.cookOrders()));
      this.error.set(null);
    } catch (e) {
      this.error.set(friendlyError(e));
    } finally {
      this.loading.set(false);
    }
  }
}
