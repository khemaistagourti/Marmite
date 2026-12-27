import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MarmiteApi } from '../../core/api';
import {
  COOK_STATUS_LABELS,
  ORDER_STATUS_LABELS,
  PAYMENT_STATUS_LABELS,
  ROLE_LABELS,
  friendlyError,
} from '../../core/labels';
import { AdminStats } from '../../core/models';

interface Row {
  label: string;
  value: number;
}

/** Libellé lisible d'une valeur renvoyée par l'API, ou la valeur brute si elle est inconnue. */
function rows(counts: Record<string, number>, labels: object): Row[] {
  const names = labels as Record<string, string>;
  return Object.entries(counts)
    .map(([key, value]) => ({ label: names[key] ?? key, value }))
    .sort((a, b) => b.value - a.value);
}

/** Chiffres clés pour l'administrateur : inscrits, vendeurs, offres publiées, commandes. */
@Component({
  selector: 'app-admin-dashboard-page',
  imports: [DatePipe, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="row between">
      <h1 style="margin: 0">Tableau de bord</h1>
      <button type="button" class="btn btn-sm" (click)="load()" [disabled]="loading()">
        {{ loading() ? 'Mise à jour…' : 'Actualiser' }}
      </button>
    </div>

    @if (error()) {
      <div class="alert bad">{{ error() }}</div>
    }

    @if (stats(); as s) {
      <p class="muted small">Chiffres au {{ s.generatedAt | date: 'dd/MM/yyyy HH:mm' }}.</p>

      <div class="grid">
        <div class="card stack">
          <span class="muted small">Inscrits</span>
          <strong class="big">{{ s.users.total }}</strong>
          <span class="small">
            dont {{ s.users.last7Days }} cette semaine
            @if (s.users.latestAt) {
              · dernier le {{ s.users.latestAt | date: 'dd/MM HH:mm' }}
            }
          </span>
        </div>
        <div class="card stack">
          <span class="muted small">Vendeurs</span>
          <strong class="big">{{ s.cooks.total }}</strong>
          <a routerLink="/admin/cooks" class="small">Voir et valider les vendeurs</a>
        </div>
        <div class="card stack">
          <span class="muted small">Offres publiées</span>
          <strong class="big">{{ s.offers.total }}</strong>
          <span class="small">
            {{ s.offers.active }} en cours · {{ s.offers.last7Days }} cette semaine
            @if (s.offers.latestAt) {
              · dernière le {{ s.offers.latestAt | date: 'dd/MM HH:mm' }}
            }
          </span>
        </div>
        <div class="card stack">
          <span class="muted small">Commandes</span>
          <strong class="big">{{ s.orders.total }}</strong>
          <span class="small">dont {{ s.orders.last7Days }} cette semaine</span>
        </div>
      </div>

      <div class="grid" style="margin-top: 1rem">
        <section class="card stack">
          <h2>Comptes par rôle</h2>
          @for (r of roles(); track r.label) {
            <div class="row between"><span>{{ r.label }}</span><strong>{{ r.value }}</strong></div>
          } @empty {
            <p class="muted small">Aucun compte.</p>
          }
        </section>
        <section class="card stack">
          <h2>Vendeurs par statut</h2>
          @for (r of cookStatuses(); track r.label) {
            <div class="row between"><span>{{ r.label }}</span><strong>{{ r.value }}</strong></div>
          } @empty {
            <p class="muted small">Aucun vendeur pour le moment.</p>
          }
        </section>
        <section class="card stack">
          <h2>Commandes par statut</h2>
          @for (r of orderStatuses(); track r.label) {
            <div class="row between"><span>{{ r.label }}</span><strong>{{ r.value }}</strong></div>
          } @empty {
            <p class="muted small">Aucune commande pour le moment.</p>
          }
        </section>
        <section class="card stack">
          <h2>Paiements</h2>
          @for (r of paymentStatuses(); track r.label) {
            <div class="row between"><span>{{ r.label }}</span><strong>{{ r.value }}</strong></div>
          } @empty {
            <p class="muted small">Aucun paiement pour le moment.</p>
          }
        </section>
      </div>

      <p class="muted small" style="margin-top: 1rem">
        Les visites du site ne sont pas comptées ici : elles viennent d’un outil de mesure
        d’audience.
      </p>
    } @else if (loading()) {
      <p class="empty"><span class="spinner"></span> Chargement…</p>
    }
  `,
  styles: `
    .big {
      font-size: 2.2rem;
      line-height: 1;
      font-family: Georgia, 'Times New Roman', serif;
    }
  `,
})
export class AdminDashboardPage {
  private readonly api = inject(MarmiteApi);

  protected readonly stats = signal<AdminStats | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected roles(): Row[] {
    return rows(this.stats()?.users.byRole ?? {}, ROLE_LABELS);
  }
  protected cookStatuses(): Row[] {
    return rows(this.stats()?.cooks.byStatus ?? {}, COOK_STATUS_LABELS);
  }
  protected orderStatuses(): Row[] {
    return rows(this.stats()?.orders.byStatus ?? {}, ORDER_STATUS_LABELS);
  }
  protected paymentStatuses(): Row[] {
    return rows(this.stats()?.orders.byPaymentStatus ?? {}, PAYMENT_STATUS_LABELS);
  }

  protected load(): void {
    this.loading.set(true);
    this.api.adminStats().subscribe({
      next: (stats) => {
        this.stats.set(stats);
        this.error.set(null);
        this.loading.set(false);
      },
      error: (e: unknown) => {
        this.error.set(friendlyError(e));
        this.loading.set(false);
      },
    });
  }
}
