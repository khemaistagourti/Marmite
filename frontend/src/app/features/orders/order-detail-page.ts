import { CurrencyPipe, DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable, firstValueFrom } from 'rxjs';
import { MarmiteApi } from '../../core/api';
import { AppEvents } from '../../core/app-events';
import { AuthService } from '../../core/auth.service';
import { formatDuration, mapsLink } from '../../core/format';
import {
  EVENT_LABELS,
  PAYMENT_METHOD_LABELS,
  friendlyError,
  keysOf,
} from '../../core/labels';
import { OrderDto, OrderEvent, OrderStatus, PaymentMethod, PaymentProvider } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { StatusBadge } from '../../shared/status-badge';

const STEPS: { status: OrderStatus; label: string }[] = [
  { status: 'Pending', label: 'Créée' },
  { status: 'Confirmed', label: 'Confirmée' },
  { status: 'ReadyForPickup', label: 'Prête' },
  { status: 'Completed', label: 'Remise' },
];

/**
 * Détail d'une commande, adapté au rôle (client, vendeur, administrateur).
 * Les délais affichés viennent du serveur (serverTime + échéances) : l'interface ne décide
 * jamais seule qu'une commande est récupérable ou expirée.
 */
@Component({
  selector: 'app-order-detail-page',
  imports: [CurrencyPipe, DatePipe, FormsModule, RouterLink, StatusBadge],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <p><a [routerLink]="backLink()">← Retour</a></p>

    @if (loading() && !order()) {
      <p class="empty"><span class="spinner"></span> Chargement…</p>
    } @else if (error() && !order()) {
      <div class="alert bad">{{ error() }}</div>
    } @else if (order(); as o) {
      <div class="row between">
        <h1 style="margin: 0">{{ o.quantity }} × {{ o.offer.title }}</h1>
        <div class="row">
          <app-status-badge kind="order" [value]="o.status" />
          <app-status-badge kind="payment" [value]="o.paymentStatus" />
        </div>
      </div>
      <p class="muted">
        {{ o.cook.businessName }}
        @if (o.customer) {
          · client : {{ o.customer.displayName }}
        }
        · commande du {{ o.createdAt | date: 'dd/MM/yyyy à HH:mm' }}
      </p>

      @if (o.status !== 'Cancelled') {
        <ol class="steps" aria-label="Avancement">
          @for (step of steps; track step.status; let i = $index) {
            <li [class.done]="i < stepIndex()" [class.current]="i === stepIndex()">
              {{ step.label }}
            </li>
          }
        </ol>
      }

      <!-- Messages liés aux délais (le serveur reste l'autorité) -->
      @switch (o.status) {
        @case ('ReadyForPickup') {
          <div class="alert ok">
            <strong>Prête à récupérer.</strong>
            @if (normalRemaining() !== null && normalRemaining()! > 0) {
              Fenêtre normale de retrait : encore
              <span class="countdown">{{ fmt(normalRemaining()!) }}</span>
            } @else {
              La fenêtre normale de 30 minutes se termine : mise à jour en cours…
            }
          </div>
        }
        @case ('Expired') {
          @if (lateRemaining() !== null && lateRemaining()! > 0) {
            <div class="alert warn">
              <strong>Délai de 30 minutes dépassé.</strong> La commande reste récupérable encore
              <span class="countdown">{{ fmt(lateRemaining()!) }}</span>.
              @if (isCustomer()) {
                Le repas peut être refroidi ou de qualité diminuée : vous en assumez la
                responsabilité.
              } @else {
                Le vendeur peut conserver le repas, sous réserve des règles de conservation.
              }
            </div>
          } @else {
            <div class="alert bad">
              <strong>Récupération définitivement impossible.</strong> La fenêtre exceptionnelle de
              4 heures est dépassée. Le droit au paiement du vendeur est conservé.
            </div>
          }
        }
        @case ('Completed') {
          <div class="alert ok"><strong>Remise effectuée.</strong> Merci et bon appétit !</div>
        }
        @case ('Cancelled') {
          <div class="alert info">
            <strong>Commande annulée.</strong>
            @if (o.paymentStatus === 'Refunded') {
              Le paiement a été remboursé @if (o.refundedAt) { le {{ o.refundedAt | date: 'dd/MM à HH:mm' }} }.
            }
          </div>
        }
      }

      <div class="grid-2">
        <section class="card stack">
          <div>
            <h2>Récapitulatif</h2>
            <div class="row between"><span>Prix unitaire</span><span>{{ o.unitPrice | currency: 'EUR' }}</span></div>
            <div class="row between"><span>Quantité</span><span>{{ o.quantity }}</span></div>
            <div class="row between"><span>Allouée par le vendeur</span><span>{{ o.allocatedQuantity }} / {{ o.quantity }}</span></div>
            <div class="row between"><strong>Total</strong><strong class="price">{{ o.totalPrice | currency: 'EUR' }}</strong></div>
          </div>
          <div>
            <h2>Retrait</h2>
            <p style="margin: 0"><strong>{{ o.pickupPoint.label }}</strong></p>
            <p class="muted" style="margin: 0">{{ o.pickupPoint.address }}</p>
            <p class="small"><a [href]="mapLink()" target="_blank" rel="noopener">Voir sur la carte ↗</a></p>
          </div>
          @if (isCustomer() && o.pickupCode && showCode()) {
            <div>
              <h2>Votre code de retrait</h2>
              <div class="code-box" aria-label="Code de retrait">{{ o.pickupCode }}</div>
              <p class="muted small" style="margin-top: 0.5rem">
                Présentez ce code au vendeur. Il ne suffit pas à lui seul : la commande doit être
                prête et payée.
              </p>
            </div>
          }
        </section>

        @if (confirming()) {
          <div class="alert info" role="status">
            <span class="spinner"></span> Paiement en cours de confirmation par Stripe… cette page se met
            à jour toute seule.
          </div>
        }

        <section class="card stack">
          <h2>Actions</h2>

          @if (!actionable()) {
            <p class="muted">Aucune action disponible pour le moment.</p>
          }

          <!-- Client : paiement -->
          @if (canPay()) {
            <fieldset class="field">
              <legend>Moyen de paiement</legend>
              <div class="check-grid" style="margin-top: 0.25rem; flex-direction: column">
                @for (m of availableMethods(); track m) {
                  <label class="check">
                    <input type="radio" name="method" [value]="m" [checked]="method() === m" (change)="method.set(m)" />
                    {{ methodLabels[m] }}
                  </label>
                }
              </div>
            </fieldset>
            <button type="button" class="btn btn-primary" [disabled]="busy()" (click)="pay()">
              Payer {{ o.totalPrice | currency: 'EUR' }}
            </button>
            @if (provider() === 'Stripe') {
              <p class="muted small" style="margin: 0">
                Paiement sécurisé par Stripe : vous serez redirigé vers sa page de paiement.
                Marmite ne voit jamais votre carte.
              </p>
            } @else {
              <p class="muted small" style="margin: 0">
                Paiement simulé dans cette version : aucun débit réel.
              </p>
            }
          }

          <!-- Vendeur : préparation -->
          @if (isCook() && o.status === 'Pending') {
            <div class="stack">
              <p style="margin: 0">
                Quantité allouée : <strong>{{ o.allocatedQuantity }} / {{ o.quantity }}</strong>
              </p>
              @if (remainingToAllocate() > 0) {
                <div class="row">
                  <input
                    class="input"
                    style="width: 6rem"
                    type="number"
                    min="1"
                    [max]="remainingToAllocate()"
                    [ngModel]="allocValue()"
                    (ngModelChange)="allocInput.set($event)"
                  />
                  <button type="button" class="btn" [disabled]="busy()" (click)="allocate()">Allouer</button>
                </div>
              }
              <div class="row">
                <button type="button" class="btn btn-primary" [disabled]="busy()" (click)="acceptAll()">
                  Tout allouer et confirmer
                </button>
                <button type="button" class="btn" [disabled]="busy() || remainingToAllocate() > 0" (click)="confirm()">
                  Confirmer
                </button>
              </div>
            </div>
          }

          @if (isCook() && o.status === 'Confirmed') {
            <div class="stack">
              <button type="button" class="btn btn-primary" [disabled]="busy()" (click)="markReady()">
                Marquer comme prête
              </button>
              <p class="muted small" style="margin: 0">
                Le client disposera alors de 30 minutes pour venir récupérer sa commande.
              </p>
            </div>
          }

          @if (isCook() && (o.status === 'ReadyForPickup' || o.status === 'Expired')) {
            <form class="stack" (ngSubmit)="complete()">
              @if (o.paymentStatus !== 'Validated') {
                <div class="alert warn" style="margin: 0">
                  Le paiement n’est pas validé : la remise sera refusée par le serveur.
                </div>
              }
              <label class="field" style="margin: 0">
                <span>Code de retrait présenté par le client</span>
                <input
                  class="input"
                  name="code"
                  inputmode="numeric"
                  maxlength="6"
                  autocomplete="off"
                  [ngModel]="code()"
                  (ngModelChange)="code.set($event)"
                />
              </label>
              <button class="btn btn-primary" [disabled]="busy() || code().length < 6">
                Valider la remise
              </button>
            </form>
          }

          @if (canCancel()) {
            <button type="button" class="btn btn-danger" [disabled]="busy()" (click)="cancel()">
              Annuler la commande
            </button>
            <p class="muted small" style="margin: 0">
              Les quantités sont libérées ; une commande payée est remboursée.
            </p>
          }
        </section>
      </div>

      <section class="card" style="margin-top: 1rem">
        <h2>Historique</h2>
        <ul class="timeline">
          @for (e of timeline(); track $index) {
            <li>
              <strong>{{ eventLabel(e.type) }}</strong>
              <span class="muted"> · {{ e.at | date: 'dd/MM HH:mm:ss' }} · {{ e.actor }}</span>
            </li>
          }
        </ul>
      </section>
    }
  `,
})
export class OrderDetailPage {
  readonly id = input.required<string>();
  /** `?payment=success|cancelled` : retour de la page de paiement sécurisée. */
  readonly payment = input<string | undefined>();

  private readonly api = inject(MarmiteApi);
  private readonly auth = inject(AuthService);
  private readonly toasts = inject(ToastService);
  private readonly events = inject(AppEvents);

  protected readonly steps = STEPS;
  protected readonly methods = keysOf(PAYMENT_METHOD_LABELS);
  protected readonly methodLabels = PAYMENT_METHOD_LABELS;

  protected readonly order = signal<OrderDto | null>(null);
  protected readonly timeline = signal<OrderEvent[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);

  protected readonly method = signal<PaymentMethod>('Card');
  protected readonly provider = signal<PaymentProvider>('Fake');
  protected readonly confirming = signal(false);
  protected readonly availableMethods = computed(() =>
    this.provider() === 'Stripe' ? this.methods.filter((m) => m === 'Card') : this.methods,
  );
  protected readonly allocInput = signal<number | null>(null);
  protected readonly code = signal('');

  private destroyed = false;
  private readonly now = signal(Date.now());
  private readonly skewMs = signal(0);

  protected readonly isCustomer = computed(() => this.auth.role() === 'Customer');
  protected readonly isCook = computed(() => this.auth.role() === 'Cook');

  protected readonly backLink = computed(() => {
    switch (this.auth.role()) {
      case 'Cook':
        return '/cook/orders';
      case 'Admin':
        return '/admin/orders';
      default:
        return '/orders';
    }
  });

  protected readonly mapLink = computed(() => {
    const o = this.order();
    return o ? mapsLink(o.pickupPoint) : '';
  });

  protected readonly stepIndex = computed(() => {
    const status = this.order()?.status;
    if (status === 'Expired') {
      return STEPS.findIndex((s) => s.status === 'ReadyForPickup');
    }
    return STEPS.findIndex((s) => s.status === status);
  });

  protected readonly remainingToAllocate = computed(() => {
    const o = this.order();
    return o ? o.quantity - o.allocatedQuantity : 0;
  });
  protected readonly allocValue = computed(
    () => this.allocInput() ?? Math.max(1, this.remainingToAllocate()),
  );

  protected readonly showCode = computed(() => {
    const status = this.order()?.status;
    return status !== 'Completed' && status !== 'Cancelled';
  });

  protected readonly canPay = computed(() => {
    const o = this.order();
    return (
      this.isCustomer() &&
      !!o &&
      o.paymentStatus === 'Initiated' &&
      o.status !== 'Cancelled' &&
      o.status !== 'Completed'
    );
  });

  protected readonly canCancel = computed(() => {
    const o = this.order();
    return (
      (this.isCustomer() || this.isCook()) &&
      !!o &&
      (o.status === 'Pending' || o.status === 'Confirmed')
    );
  });

  protected readonly actionable = computed(() => {
    const o = this.order();
    if (!o) {
      return false;
    }
    return (
      this.canPay() ||
      this.canCancel() ||
      (this.isCook() && ['Pending', 'Confirmed', 'ReadyForPickup', 'Expired'].includes(o.status))
    );
  });

  private readonly serverNow = computed(() => this.now() + this.skewMs());

  protected readonly normalRemaining = computed(() => {
    const o = this.order();
    if (o?.status !== 'ReadyForPickup' || !o.normalWindowEndsAt) {
      return null;
    }
    return Date.parse(o.normalWindowEndsAt) - this.serverNow();
  });

  protected readonly lateRemaining = computed(() => {
    const o = this.order();
    if (o?.status !== 'Expired' || !o.lateWindowEndsAt) {
      return null;
    }
    return Date.parse(o.lateWindowEndsAt) - this.serverNow();
  });

  /** Vrai quand une échéance vient de passer : on redemande l'état au serveur. */
  private readonly windowElapsed = computed(() => {
    const normal = this.normalRemaining();
    const late = this.lateRemaining();
    return (normal !== null && normal <= 0) || (late !== null && late <= 0);
  });

  constructor() {
    effect(() => {
      this.id();
      this.events.refresh();
      untracked(() => void this.load(true));
    });

    // Mode de paiement décidé par le serveur ; en cas d'erreur on garde le paiement simulé.
    firstValueFrom(this.api.paymentProvider())
      .then((p) => this.provider.set(p))
      .catch(() => undefined);

    effect(() => {
      const outcome = this.payment();
      if (outcome === 'success') {
        untracked(() => void this.waitForPaymentConfirmation());
      } else if (outcome === 'cancelled') {
        untracked(() => this.toasts.info('Paiement annulé : vous pouvez réessayer quand vous voulez.'));
      }
    });

    effect(() => {
      if (this.windowElapsed()) {
        untracked(() => void this.load(false));
      }
    });

    let ticks = 0;
    const timer = setInterval(() => {
      this.now.set(Date.now());
      // Rafraîchissement périodique des commandes en cours (le serveur peut les avoir fait évoluer).
      if (++ticks % 15 === 0 && this.isActiveStatus()) {
        void this.load(false);
      }
    }, 1000);
    inject(DestroyRef).onDestroy(() => {
      this.destroyed = true;
      clearInterval(timer);
    });
  }

  protected fmt(ms: number): string {
    return formatDuration(ms);
  }

  protected eventLabel(type: string): string {
    return EVENT_LABELS[type] ?? type;
  }

  // ---------------------------------------------------------------- actions

  protected pay(): Promise<void> {
    if (this.provider() === 'Stripe') {
      return this.payOnline();
    }
    return this.act(() => this.api.payOrder(this.id(), this.method()), 'Paiement validé.');
  }

  /** Redirige vers la page de paiement sécurisée ; la commande n'est validée que par Stripe (webhook). */
  private async payOnline(): Promise<void> {
    this.busy.set(true);
    try {
      const url = await firstValueFrom(this.api.startCheckout(this.id(), this.method()));
      window.location.assign(url);
    } catch (e) {
      this.toasts.error(friendlyError(e));
      this.busy.set(false);
    }
  }

  /** Au retour de Stripe, le webhook peut arriver quelques secondes après : on patiente en vérifiant. */
  private async waitForPaymentConfirmation(): Promise<void> {
    this.confirming.set(true);
    try {
      for (let attempt = 0; attempt < 20 && !this.destroyed; attempt++) {
        await this.load(false);
        if (this.order()?.paymentStatus !== 'Initiated') {
          break;
        }
        await new Promise((resolve) => setTimeout(resolve, 2000));
      }
    } finally {
      this.confirming.set(false);
    }
    if (this.order()?.paymentStatus === 'Validated') {
      this.toasts.success('Paiement confirmé. Merci !');
    } else if (this.order()?.paymentStatus === 'Initiated') {
      this.toasts.info('Paiement en attente de confirmation : rechargez la page dans un instant.');
    }
  }

  protected cancel(): Promise<void> {
    if (!window.confirm('Annuler cette commande ?')) {
      return Promise.resolve();
    }
    return this.act(() => this.api.cancelOrder(this.id()), 'Commande annulée.');
  }

  protected async allocate(): Promise<void> {
    await this.act(() => this.api.allocate(this.id(), this.allocValue()), 'Quantité allouée.');
    this.allocInput.set(null);
  }

  protected confirm(): Promise<void> {
    return this.act(() => this.api.confirm(this.id()), 'Commande confirmée.');
  }

  protected async acceptAll(): Promise<void> {
    const remaining = this.remainingToAllocate();
    await this.act(async () => {
      if (remaining > 0) {
        await firstValueFrom(this.api.allocate(this.id(), remaining));
      }
      await firstValueFrom(this.api.confirm(this.id()));
    }, 'Commande acceptée et confirmée.');
  }

  protected markReady(): Promise<void> {
    return this.act(() => this.api.markReady(this.id()), 'Commande prête : le client est attendu.');
  }

  protected async complete(): Promise<void> {
    await this.act(
      () => this.api.complete(this.id(), this.code().trim()),
      'Remise enregistrée.',
    );
    this.code.set('');
  }

  private async act(
    action: () => Observable<void> | Promise<void>,
    success: string,
  ): Promise<void> {
    this.busy.set(true);
    try {
      const result = action();
      if (result instanceof Promise) {
        await result;
      } else {
        await firstValueFrom(result, { defaultValue: undefined });
      }
      this.toasts.success(success);
    } catch (e) {
      // Le serveur a refusé : on affiche son motif et on resynchronise l'état.
      this.toasts.error(friendlyError(e));
    } finally {
      this.busy.set(false);
      await this.load(false);
    }
  }

  private isActiveStatus(): boolean {
    const status = this.order()?.status;
    return !!status && status !== 'Completed' && status !== 'Cancelled';
  }

  private async load(first: boolean): Promise<void> {
    if (first) {
      this.loading.set(true);
    }
    try {
      const id = this.id();
      const [order, timeline] = await Promise.all([
        firstValueFrom(this.api.getOrder(id)),
        firstValueFrom(this.api.orderEvents(id)),
      ]);
      this.skewMs.set(Date.parse(order.serverTime) - Date.now());
      this.now.set(Date.now());
      this.order.set(order);
      this.timeline.set(timeline);
      this.error.set(null);
    } catch (e) {
      this.error.set(friendlyError(e));
    } finally {
      this.loading.set(false);
    }
  }
}
