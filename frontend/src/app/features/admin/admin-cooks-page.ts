import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { MarmiteApi } from '../../core/api';
import { AppEvents } from '../../core/app-events';
import { ACTIVITY_LABELS, COOK_STATUS_LABELS, friendlyError, keysOf } from '../../core/labels';
import { AdminCook, CookAction, CookStatus } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { ACTION_LABELS, COOK_TRANSITIONS } from '../../core/transitions';
import { StatusBadge } from '../../shared/status-badge';

@Component({
  selector: 'app-admin-cooks-page',
  imports: [DatePipe, FormsModule, StatusBadge],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="row between">
      <h1 style="margin: 0">Vendeurs</h1>
      <label class="row">
        <span class="muted small">Statut</span>
        <select class="input" style="width: auto" [ngModel]="status()" (ngModelChange)="status.set($event)">
          <option value="">Tous</option>
          @for (s of statuses; track s) {
            <option [value]="s">{{ statusLabels[s] }}</option>
          }
        </select>
      </label>
    </div>
    <p class="muted">
      Un vendeur doit être vérifié avant de vendre. Une suspension bloque les nouvelles offres et
      commandes mais conserve tout l’historique.
    </p>

    @if (error()) {
      <div class="alert bad">{{ error() }}</div>
    }

    @if (loading() && !cooks().length) {
      <p class="empty"><span class="spinner"></span> Chargement…</p>
    } @else if (!cooks().length) {
      <div class="empty card"><p>Aucun vendeur pour ce filtre.</p></div>
    } @else {
      <div class="table-wrap">
        <table class="table">
          <thead>
            <tr><th>Commerce</th><th>Activité</th><th>Adresse</th><th>SIRET</th><th>Statut</th><th>Inscrit le</th><th>Actions</th></tr>
          </thead>
          <tbody>
            @for (c of cooks(); track c.id) {
              <tr>
                <td><strong>{{ c.businessName }}</strong></td>
                <td>{{ activityLabels[c.activityType] }}</td>
                <td>{{ c.address }}</td>
                <td>{{ c.registrationNumber ?? '—' }}</td>
                <td><app-status-badge kind="cook" [value]="c.status" /></td>
                <td>{{ c.createdAt | date: 'dd/MM/yyyy' }}</td>
                <td>
                  <div class="row">
                    @for (action of actionsFor(c); track action) {
                      <button
                        type="button"
                        class="btn btn-sm"
                        [class.btn-primary]="action === 'activate'"
                        [class.btn-danger]="action !== 'activate'"
                        [disabled]="busyId() === c.id"
                        (click)="apply(c, action)"
                      >
                        {{ actionLabels[action] }}
                      </button>
                    }
                    @if (!actionsFor(c).length) {
                      <span class="muted small">—</span>
                    }
                  </div>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }
  `,
})
export class AdminCooksPage {
  private readonly api = inject(MarmiteApi);
  private readonly events = inject(AppEvents);
  private readonly toasts = inject(ToastService);

  protected readonly statuses = keysOf(COOK_STATUS_LABELS);
  protected readonly statusLabels = COOK_STATUS_LABELS;
  protected readonly activityLabels = ACTIVITY_LABELS;
  protected readonly actionLabels = ACTION_LABELS;

  protected readonly status = signal<CookStatus | ''>('PendingValidation');
  protected readonly cooks = signal<AdminCook[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly busyId = signal<string | null>(null);

  constructor() {
    effect(() => {
      const status = this.status();
      this.events.refresh();
      untracked(() => void this.load(status));
    });
  }

  protected actionsFor(cook: AdminCook): CookAction[] {
    return COOK_TRANSITIONS[cook.status];
  }

  protected async apply(cook: AdminCook, action: CookAction): Promise<void> {
    const label = this.actionLabels[action].toLowerCase();
    if (action !== 'activate' && !window.confirm(`${this.actionLabels[action]} « ${cook.businessName} » ?`)) {
      return;
    }
    this.busyId.set(cook.id);
    try {
      await firstValueFrom(this.api.adminCookAction(cook.id, action));
      this.toasts.success(`Vendeur « ${cook.businessName} » : action « ${label} » effectuée.`);
    } catch (e) {
      this.toasts.error(friendlyError(e));
    } finally {
      this.busyId.set(null);
      await this.load(this.status());
    }
  }

  private async load(status: CookStatus | ''): Promise<void> {
    try {
      this.cooks.set(await firstValueFrom(this.api.adminCooks(status || undefined)));
      this.error.set(null);
    } catch (e) {
      this.error.set(friendlyError(e));
    } finally {
      this.loading.set(false);
    }
  }
}
