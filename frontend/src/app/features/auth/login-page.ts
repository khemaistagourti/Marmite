import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { MarmiteApi } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { friendlyError } from '../../core/labels';
import { MockMarmiteApi } from '../../core/mock-api';

@Component({
  selector: 'app-login-page',
  imports: [FormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="card" style="max-width: 440px; margin: 1.5rem auto">
      <h1>Connexion</h1>

      @if (error()) {
        <div class="alert bad" role="alert">{{ error() }}</div>
      }

      <form (ngSubmit)="submit()" #form="ngForm">
        <label class="field">
          <span>Adresse e-mail</span>
          <input
            class="input"
            type="email"
            name="email"
            autocomplete="username"
            required
            [ngModel]="email()"
            (ngModelChange)="email.set($event)"
          />
        </label>
        <label class="field">
          <span>Mot de passe</span>
          <input
            class="input"
            type="password"
            name="password"
            autocomplete="current-password"
            required
            [ngModel]="password()"
            (ngModelChange)="password.set($event)"
          />
        </label>
        <button class="btn btn-primary" style="width: 100%" [disabled]="busy() || form.invalid">
          {{ busy() ? 'Connexion…' : 'Se connecter' }}
        </button>
      </form>

      @if (isMock) {
        <div class="stack" style="margin-top: 1.25rem">
          <p class="muted small" style="margin: 0">Démo : connexion rapide</p>
          <div class="row">
            <button type="button" class="btn btn-sm" (click)="quick('client@marmite.test', 'demo1234')">Client</button>
            <button type="button" class="btn btn-sm" (click)="quick('vendeur@marmite.test', 'demo1234')">Vendeur</button>
            <button type="button" class="btn btn-sm" (click)="quick('nouveau@marmite.test', 'demo1234')">Vendeur en attente</button>
            <button type="button" class="btn btn-sm" (click)="quick('admin@marmite.test', 'admin1234')">Admin</button>
          </div>
        </div>
      }

      <p class="muted" style="margin: 1.25rem 0 0">
        Pas encore de compte ? <a routerLink="/register">Créer un compte</a>
      </p>
    </div>
  `,
})
export class LoginPage {
  readonly returnUrl = input<string>();

  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly isMock = inject(MarmiteApi) instanceof MockMarmiteApi;

  protected readonly email = signal('');
  protected readonly password = signal('');
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected submit(): void {
    void this.signIn(this.email(), this.password());
  }

  protected quick(email: string, password: string): void {
    void this.signIn(email, password);
  }

  private async signIn(email: string, password: string): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const user = await firstValueFrom(this.auth.login(email, password));
      const target = this.safeReturnUrl();
      await this.router.navigateByUrl(target ?? this.auth.homeUrl(user.role));
    } catch (e) {
      this.error.set(friendlyError(e));
    } finally {
      this.busy.set(false);
    }
  }

  /** N'autorise que les chemins internes (évite une redirection ouverte). */
  private safeReturnUrl(): string | null {
    const url = this.returnUrl();
    return url && url.startsWith('/') && !url.startsWith('//') ? url : null;
  }
}
