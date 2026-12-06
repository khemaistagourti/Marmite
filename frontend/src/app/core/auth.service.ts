import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, firstValueFrom, map, tap } from 'rxjs';
import { ApiError } from './api-error';
import { MarmiteApi } from './api';
import { AuthSession, AuthUser, RegisterRequest, Role } from './models';
import { TokenStore } from './token-store';

const STORAGE_KEY = 'marmite.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(MarmiteApi);
  private readonly tokens = inject(TokenStore);
  private readonly router = inject(Router);

  private readonly _session = signal<AuthSession | null>(null);

  readonly session = this._session.asReadonly();
  readonly user = computed(() => this._session()?.user ?? null);
  readonly role = computed<Role | null>(() => this.user()?.role ?? null);
  readonly isAuthenticated = computed(() => this.user() !== null);

  constructor() {
    const stored = this.readStorage();
    if (stored && Date.parse(stored.expiresAt) > Date.now()) {
      this._session.set(stored);
      this.tokens.token.set(stored.accessToken);
    }
  }

  login(email: string, password: string): Observable<AuthUser> {
    return this.api.login(email, password).pipe(
      tap((session) => this.setSession(session)),
      map((session) => session.user),
    );
  }

  register(request: RegisterRequest): Observable<AuthUser> {
    return this.api.register(request).pipe(
      tap((session) => this.setSession(session)),
      map((session) => session.user),
    );
  }

  logout(): void {
    this.clear();
    void this.router.navigateByUrl('/');
  }

  /** Vérifie la session auprès du serveur au démarrage (statut à jour, jeton encore valide). */
  async restore(): Promise<void> {
    if (!this._session()) {
      return;
    }
    try {
      await this.refreshUser();
    } catch (error) {
      // Une panne réseau ne doit pas déconnecter l'utilisateur ; un refus du serveur, si.
      if (error instanceof ApiError && [401, 403, 404].includes(error.status)) {
        this.clear();
      }
    }
  }

  /** Recharge le profil (ex. statut du vendeur modifié par un administrateur). */
  async refreshUser(): Promise<void> {
    const user = await firstValueFrom(this.api.me());
    const current = this._session();
    if (current) {
      this.setSession({ ...current, user });
    }
  }

  homeUrl(role: Role | null = this.role()): string {
    switch (role) {
      case 'Cook':
        return '/cook';
      case 'Admin':
        return '/admin';
      default:
        return '/';
    }
  }

  private setSession(session: AuthSession): void {
    this._session.set(session);
    this.tokens.token.set(session.accessToken);
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    } catch {
      /* stockage indisponible : session limitée à l'onglet */
    }
  }

  private clear(): void {
    this._session.set(null);
    this.tokens.token.set(null);
    try {
      localStorage.removeItem(STORAGE_KEY);
    } catch {
      /* ignoré */
    }
  }

  private readStorage(): AuthSession | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      return raw ? (JSON.parse(raw) as AuthSession) : null;
    } catch {
      return null;
    }
  }
}
