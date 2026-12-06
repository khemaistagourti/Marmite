import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { App } from '../../app';
import { routes } from '../../app.routes';
import { MarmiteApi } from '../../core/api';
import { AppEvents } from '../../core/app-events';
import { AuthService } from '../../core/auth.service';
import { APP_CONFIG } from '../../core/config';
import { MockMarmiteApi } from '../../core/mock-api';

describe('Suivi de commande (OrderDetailPage)', () => {
  let api: MockMarmiteApi;
  let auth: AuthService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter(routes, withComponentInputBinding()),
        provideHttpClient(),
        { provide: APP_CONFIG, useValue: { apiBaseUrl: 'http://api.test', useMock: true } },
        { provide: MarmiteApi, useExisting: MockMarmiteApi },
      ],
    });
    api = TestBed.inject(MockMarmiteApi);
    api.latencyMs = 0;
    auth = TestBed.inject(AuthService);
  });

  /** Laisse les promesses du composant se résoudre, puis rafraîchit la vue. */
  async function settle(fixture: { detectChanges(): void; whenStable(): Promise<unknown> }) {
    for (let i = 0; i < 3; i++) {
      fixture.detectChanges();
      await fixture.whenStable();
      await new Promise((resolve) => setTimeout(resolve, 0));
    }
    fixture.detectChanges();
  }

  async function open(id: string) {
    const fixture = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl(`/orders/${id}`);
    await settle(fixture);
    return fixture;
  }

  const text = (fixture: { nativeElement: unknown }) => (fixture.nativeElement as HTMLElement).textContent ?? '';

  it('montre au client son code de retrait et le bouton de paiement', async () => {
    await firstValueFrom(auth.login('client@marmite.test', 'demo1234'));
    const order = await firstValueFrom(api.createOrder('o-1', 2));
    const fixture = await open(order.id);

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.code-box')?.textContent?.trim()).toBe(order.pickupCode);
    expect(text(fixture)).toContain('Payer');
    expect(text(fixture)).toContain('Paiement simulé');
    expect(text(fixture)).toContain('Annuler la commande');
  });

  it('ne montre jamais le code de retrait au vendeur, mais le formulaire de remise une fois la commande prête', async () => {
    await firstValueFrom(auth.login('client@marmite.test', 'demo1234'));
    const order = await firstValueFrom(api.createOrder('o-1', 1));
    await firstValueFrom(api.payOrder(order.id, 'Card'));
    auth.logout();

    await firstValueFrom(auth.login('vendeur@marmite.test', 'demo1234'));
    await firstValueFrom(api.allocate(order.id, 1));
    await firstValueFrom(api.confirm(order.id));
    await firstValueFrom(api.markReady(order.id));

    const fixture = await open(order.id);
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.code-box')).toBeNull();
    expect(text(fixture)).not.toContain(order.pickupCode!);
    expect(text(fixture)).toContain('Valider la remise');
    expect(text(fixture)).toContain('Prête à récupérer');
  });

  it('affiche la fenêtre exceptionnelle de 4 h puis l’impossibilité de récupérer, selon l’horloge du serveur', async () => {
    await firstValueFrom(auth.login('client@marmite.test', 'demo1234'));
    const order = await firstValueFrom(api.createOrder('o-1', 1));
    await firstValueFrom(api.payOrder(order.id, 'Card'));
    auth.logout();
    await firstValueFrom(auth.login('vendeur@marmite.test', 'demo1234'));
    await firstValueFrom(api.allocate(order.id, 1));
    await firstValueFrom(api.confirm(order.id));
    await firstValueFrom(api.markReady(order.id));

    const fixture = await open(order.id);
    expect(text(fixture)).toContain('Fenêtre normale de retrait');

    api.advanceClock(31);
    TestBed.inject(AppEvents).bump();
    await settle(fixture);
    expect(text(fixture)).toContain('Délai de 30 minutes dépassé');
    expect(text(fixture)).toContain('reste récupérable');

    api.advanceClock(4 * 60);
    TestBed.inject(AppEvents).bump();
    await settle(fixture);
    expect(text(fixture)).toContain('Récupération définitivement impossible');
    expect(text(fixture)).toContain('droit au paiement du vendeur est conservé');
  });

  it('refuse l’accès à un autre client (le serveur décide)', async () => {
    await firstValueFrom(auth.login('client@marmite.test', 'demo1234'));
    const order = await firstValueFrom(api.createOrder('o-1', 1));
    auth.logout();
    await firstValueFrom(
      auth.register({ email: 'intrus@test.fr', password: 'motdepasse', displayName: 'Intrus', role: 'Customer' }),
    );
    const fixture = await open(order.id);
    expect(text(fixture)).toContain('pas le droit');
  });
});
