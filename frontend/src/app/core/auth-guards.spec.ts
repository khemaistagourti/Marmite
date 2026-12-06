import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { MarmiteApi } from './api';
import { AuthService } from './auth.service';
import { authGuard, guestGuard, homeGuard, roleGuard } from './guards';
import { MockMarmiteApi } from './mock-api';
import { TokenStore } from './token-store';

const route = {} as ActivatedRouteSnapshot;
const state = (url: string) => ({ url }) as RouterStateSnapshot;

function configure() {
  localStorage.clear();
  TestBed.configureTestingModule({
    providers: [provideRouter([]), { provide: MarmiteApi, useExisting: MockMarmiteApi }],
  });
  TestBed.inject(MockMarmiteApi).latencyMs = 0;
  return TestBed.inject(AuthService);
}

const guard = (fn: typeof authGuard, url = '/x') =>
  TestBed.runInInjectionContext(() => fn(route, state(url)));

const asPath = (result: unknown) => TestBed.inject(Router).serializeUrl(result as UrlTree);

describe('AuthService', () => {
  it('ouvre une session, la conserve et la ferme', async () => {
    const auth = configure();
    expect(auth.isAuthenticated()).toBe(false);

    const user = await firstValueFrom(auth.login('client@marmite.test', 'demo1234'));
    expect(user.role).toBe('Customer');
    expect(auth.isAuthenticated()).toBe(true);
    expect(TestBed.inject(TokenStore).token()).toBe('mock:u-demo');
    expect(localStorage.getItem('marmite.session')).toContain('mock:u-demo');

    auth.logout();
    expect(auth.isAuthenticated()).toBe(false);
    expect(TestBed.inject(TokenStore).token()).toBeNull();
    expect(localStorage.getItem('marmite.session')).toBeNull();
  });

  it('refuse des identifiants invalides sans ouvrir de session', async () => {
    const auth = configure();
    await expect(firstValueFrom(auth.login('client@marmite.test', 'faux'))).rejects.toThrow();
    expect(auth.isAuthenticated()).toBe(false);
  });

  it('restore() abandonne une session que le serveur ne reconnaît plus', async () => {
    const auth = configure();
    await firstValueFrom(auth.login('client@marmite.test', 'demo1234'));
    TestBed.inject(TokenStore).token.set('mock:utilisateur-supprime');
    await auth.restore();
    expect(auth.isAuthenticated()).toBe(false);
  });

  it('indique l’espace d’accueil de chaque rôle', () => {
    const auth = configure();
    expect(auth.homeUrl('Customer')).toBe('/');
    expect(auth.homeUrl('Cook')).toBe('/cook');
    expect(auth.homeUrl('Admin')).toBe('/admin');
  });
});

describe('guards', () => {
  it('authGuard renvoie vers la connexion en gardant l’adresse demandée', () => {
    configure();
    expect(asPath(guard(authGuard, '/orders/12'))).toBe('/login?returnUrl=%2Forders%2F12');
  });

  it('roleGuard bloque un client sur l’espace vendeur et le renvoie chez lui', async () => {
    const auth = configure();
    await firstValueFrom(auth.login('client@marmite.test', 'demo1234'));
    expect(asPath(guard(roleGuard('Cook')))).toBe('/');
    expect(guard(roleGuard('Customer'))).toBe(true);
  });

  it('roleGuard laisse passer le bon rôle', async () => {
    const auth = configure();
    await firstValueFrom(auth.login('admin@marmite.test', 'admin1234'));
    expect(guard(roleGuard('Admin'))).toBe(true);
    expect(asPath(guard(roleGuard('Cook')))).toBe('/admin');
  });

  it('guestGuard renvoie un utilisateur connecté vers son espace', async () => {
    const auth = configure();
    expect(guard(guestGuard)).toBe(true);
    await firstValueFrom(auth.login('vendeur@marmite.test', 'demo1234'));
    expect(asPath(guard(guestGuard))).toBe('/cook');
  });

  it('homeGuard redirige vendeurs et administrateurs vers leur espace', async () => {
    const auth = configure();
    expect(guard(homeGuard)).toBe(true);
    await firstValueFrom(auth.login('vendeur@marmite.test', 'demo1234'));
    expect(asPath(guard(homeGuard))).toBe('/cook');
  });
});
