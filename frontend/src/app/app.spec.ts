import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { App } from './app';
import { routes } from './app.routes';
import { MarmiteApi } from './core/api';
import { AuthService } from './core/auth.service';
import { APP_CONFIG } from './core/config';
import { MockMarmiteApi } from './core/mock-api';

function configure() {
  localStorage.clear();
  TestBed.configureTestingModule({
    imports: [App],
    providers: [
      provideRouter(routes),
      provideHttpClient(),
      { provide: APP_CONFIG, useValue: { apiBaseUrl: 'http://api.test', useMock: true } },
      { provide: MarmiteApi, useExisting: MockMarmiteApi },
    ],
  });
  TestBed.inject(MockMarmiteApi).latencyMs = 0;
}

async function render(url: string) {
  const fixture = TestBed.createComponent(App);
  await TestBed.inject(Router).navigateByUrl(url);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('App', () => {
  beforeEach(configure);

  it('affiche le menu visiteur et la zone de démonstration', async () => {
    const el = await render('/');
    expect(el.querySelector('.logo')?.textContent).toContain('Marmite');
    expect(el.textContent).toContain('Offres autour de moi');
    expect(el.textContent).toContain('Mode démo');
    expect(el.textContent).toContain('Connexion');
  });

  it('liste les offres locales sur la page d’accueil', async () => {
    const el = await render('/');
    expect(el.querySelectorAll('app-offer-card').length).toBe(6);
  });

  it('adapte le menu au rôle vendeur et le redirige vers son espace', async () => {
    const auth = TestBed.inject(AuthService);
    await firstValueFrom(auth.login('vendeur@marmite.test', 'demo1234'));
    const el = await render('/');
    expect(TestBed.inject(Router).url).toBe('/cook');
    expect(el.textContent).toContain('Espace vendeur');
    expect(el.textContent).toContain('Mes offres');
  });

  it('empêche un client d’ouvrir l’administration', async () => {
    const auth = TestBed.inject(AuthService);
    await firstValueFrom(auth.login('client@marmite.test', 'demo1234'));
    await render('/admin/cooks');
    expect(TestBed.inject(Router).url).toBe('/');
  });

  it('montre la validation en cours à un vendeur non encore validé', async () => {
    const auth = TestBed.inject(AuthService);
    await firstValueFrom(auth.login('nouveau@marmite.test', 'demo1234'));
    const el = await render('/cook');
    expect(el.textContent).toContain('Validation en cours');
  });

  it('affiche une page 404 pour une adresse inconnue', async () => {
    const el = await render('/nimporte-quoi');
    expect(el.textContent).toContain('Page introuvable');
  });
});
