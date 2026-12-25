import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { MarmiteApi } from '../../core/api';
import { AppEvents } from '../../core/app-events';
import { AuthService } from '../../core/auth.service';
import { ROLE_LABELS, USER_STATUS_LABELS, friendlyError, keysOf } from '../../core/labels';
import { AdminUser, UserAction, UserStatus } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { ACTION_LABELS, USER_TRANSITIONS } from '../../core/transitions';
import { StatusBadge } from '../../shared/status-badge';

@Component({
  selector: 'app-admin-users-page',
  imports: [DatePipe, FormsModule, StatusBadge],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="row between">
      <h1 style="margin: 0">Utilisateurs</h1>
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
      La suspension d’un compte protège les autres utilisateurs ; elle ne supprime ni commandes, ni
      paiements, ni traces.
    </p>

    @if (error()) {
      <div class="alert bad">{{ error() }}</div>
    }

    @if (loading() && !users().length) {
      <p class="empty"><span class="spinner"></span> Chargement…</p>
    } @else if (!users().length) {
      <div class="empty card"><p>Aucun utilisateur pour ce filtre.</p></div>
    } @else {
      <div class="table-wrap">
        <table class="table">
          <thead>
            <tr><th>Nom</th><th>E-mail</th><th>Rôle</th><th>Statut</th><th>Inscrit le</th><th>Actions</th></tr>
          </thead>
          <tbody>
            @for (u of users(); track u.id) {
              <tr>
                <td><strong>{{ u.displayName }}</strong></td>
                <td>{{ u.email }}</td>
                <td>{{ roleLabels[u.role] }}</td>
                <td><app-status-badge kind="user" [value]="u.status" /></td>
                <td>{{ u.createdAt | date: 'dd/MM/yyyy' }}</td>
                <td>
                  <div class="row">
                    @for (action of actionsFor(u); track action) {
                      <button
                        type="button"
                        class="btn btn-sm"
                        [class.btn-primary]="action === 'activate'"
                        [class.btn-danger]="action !== 'activate'"
                        [disabled]="busyId() === u.id"
                        (click)="apply(u, action)"
                      >
                        {{ actionLabels[action] }}
                      </button>
                    }
                    @if (!actionsFor(u).length) {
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
export class AdminUsersPage {
  private readonly api = inject(MarmiteApi);
  private readonly auth = inject(AuthService);
  private readonly events = inject(AppEvents);
  private readonly toasts = inject(ToastService);

  protected readonly statuses = keysOf(USER_STATUS_LABELS);
  protected readonly statusLabels = USER_STATUS_LABELS;
  protected readonly roleLabels = ROLE_LABELS;
  protected readonly actionLabels = ACTION_LABELS;

  protected readonly status = signal<UserStatus | ''>('');
  protected readonly users = signal<AdminUser[]>([]);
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

  protected actionsFor(user: AdminUser): UserAction[] {
    // On évite de proposer à l'administrateur de se suspendre lui-même (le serveur reste l'autorité).
    return user.id === this.auth.user()?.id ? [] : USER_TRANSITIONS[user.status];
  }

  protected async apply(user: AdminUser, action: UserAction): Promise<void> {
    if (action !== 'activate' && !window.confirm(`${this.actionLabels[action]} le compte de ${user.displayName} ?`)) {
      return;
    }
    this.busyId.set(user.id);
    try {
      await firstValueFrom(this.api.adminUserAction(user.id, action));
      this.toasts.success(`Compte de ${user.displayName} : action effectuée.`);
    } catch (e) {
      this.toasts.error(friendlyError(e));
    } finally {
      this.busyId.set(null);
      await this.load(this.status());
    }
  }

  private async load(status: UserStatus | ''): Promise<void> {
    try {
      this.users.set(await firstValueFrom(this.api.adminUsers(status || undefined)));
      this.error.set(null);
    } catch (e) {
      this.error.set(friendlyError(e));
    } finally {
      this.loading.set(false);
    }
  }
}
