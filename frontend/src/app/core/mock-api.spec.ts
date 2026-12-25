import { TestBed } from '@angular/core/testing';
import { Observable, firstValueFrom } from 'rxjs';
import { ApiError } from './api-error';
import { MockMarmiteApi } from './mock-api';
import { CreateOfferRequest } from './models';
import { TokenStore } from './token-store';

const BASTILLE = { latitude: 48.8531, longitude: 2.3692, radiusKm: 5 };
const CUSTOMER = 'u-demo';
const COOK = 'u-cook-1'; // Chez Mireille (actif)
const OTHER_COOK = 'u-cook-2';
const PENDING_COOK = 'u-cook-4';
const ADMIN = 'u-admin';

function setup() {
  const api = TestBed.inject(MockMarmiteApi);
  api.latencyMs = 0;
  api.reset();
  const tokens = TestBed.inject(TokenStore);
  const as = (userId: string) => tokens.token.set(`mock:${userId}`);
  return { api, as };
}

const run = <T>(source: Observable<T>) => firstValueFrom(source);

async function expectFailure(source: Observable<unknown>, code: string, status?: number) {
  let error: unknown;
  try {
    await firstValueFrom(source);
  } catch (e) {
    error = e;
  }
  expect(error, `une erreur ${code} était attendue`).toBeInstanceOf(ApiError);
  expect((error as ApiError).code).toBe(code);
  if (status !== undefined) {
    expect((error as ApiError).status).toBe(status);
  }
}

const validOffer = (overrides: Partial<CreateOfferRequest> = {}): CreateOfferRequest => ({
  title: 'Gratin dauphinois',
  description: 'Maison',
  type: 'MainDish',
  availableQuantity: 4,
  price: 7,
  allergens: ['Milk'],
  pickupWindow: {
    from: new Date(Date.now() + 60_000).toISOString(),
    to: new Date(Date.now() + 3_600_000).toISOString(),
  },
  containers: ['FoodBox'],
  utensils: ['Fork'],
  ...overrides,
});

describe('MockMarmiteApi — règles métier (BUSINESS-RULES.md)', () => {
  describe('offres et proximité', () => {
    it('ne propose que les offres à moins de 5 km, triées par distance (BR-231, BR-233)', async () => {
      const { api } = setup();
      const offers = await run(api.listOffers(BASTILLE));

      expect(offers.length).toBe(6);
      expect(offers.some((o) => o.title.includes('ferme'))).toBe(false);
      const distances = offers.map((o) => o.distanceKm ?? 0);
      expect(distances).toEqual([...distances].sort((a, b) => a - b));
      expect(Math.max(...distances)).toBeLessThanOrEqual(5);
    });

    it('exige une position pour lister les offres locales', async () => {
      const { api } = setup();
      await expectFailure(
        api.listOffers({ latitude: NaN, longitude: NaN, radiusKm: 5 }),
        'Offers.LocationRequired',
      );
    });

    it('un vendeur en attente de validation ne peut pas publier (BR-102, BR-103)', async () => {
      const { api, as } = setup();
      as(PENDING_COOK);
      await expectFailure(api.createOffer(validOffer()), 'Cook.NotAuthorized', 403);
    });

    it('refuse une offre sans contenant obligatoire (BR-112, BR-251)', async () => {
      const { api, as } = setup();
      as(COOK);
      await expectFailure(
        api.createOffer(validOffer({ type: 'Soup', containers: ['FoodBox'] })),
        'Offer.MissingSafetyRequirements',
      );
    });

    it('publie une offre valide, visible ensuite dans les offres locales', async () => {
      const { api, as } = setup();
      as(COOK);
      const offer = await run(api.createOffer(validOffer()));
      expect(offer.availableQuantity).toBe(4);

      const offers = await run(api.listOffers(BASTILLE));
      expect(offers.some((o) => o.id === offer.id)).toBe(true);
    });

    it('une offre retirée ou d’un vendeur suspendu disparaît des offres (BR-207)', async () => {
      const { api, as } = setup();
      as(ADMIN);
      await run(api.adminCookAction('c-1', 'suspend'));

      as(CUSTOMER);
      const offers = await run(api.listOffers(BASTILLE));
      expect(offers.some((o) => o.cook.id === 'c-1')).toBe(false);
      await expectFailure(api.createOrder('o-1', 1), 'Cook.NotAuthorized', 403);
    });
  });

  describe('commande et disponibilité', () => {
    it('une réservation réduit la disponibilité (BR-203)', async () => {
      const { api, as } = setup();
      as(CUSTOMER);
      const before = (await run(api.getOffer('o-1'))).availableQuantity;
      await run(api.createOrder('o-1', 3));
      expect((await run(api.getOffer('o-1'))).availableQuantity).toBe(before - 3);
    });

    it('refuse une quantité supérieure à la disponibilité sans rien modifier (BR-205, BR-712)', async () => {
      const { api, as } = setup();
      as(CUSTOMER);
      const before = (await run(api.getOffer('o-1'))).availableQuantity;
      await expectFailure(api.createOrder('o-1', before + 1), 'MealOffer.InsufficientQuantity');
      expect((await run(api.getOffer('o-1'))).availableQuantity).toBe(before);
    });

    it('refuse une quantité nulle ou négative (BR-206)', async () => {
      const { api, as } = setup();
      as(CUSTOMER);
      await expectFailure(api.createOrder('o-1', 0), 'MealOffer.InvalidQuantity');
      await expectFailure(api.createOrder('o-1', -2), 'MealOffer.InvalidQuantity');
    });

    it('une commande naît Pending, non allouée, avec un code à 6 chiffres (BR-301, BR-303, BR-401)', async () => {
      const { api, as } = setup();
      as(CUSTOMER);
      const order = await run(api.createOrder('o-1', 2));
      expect(order.status).toBe('Pending');
      expect(order.paymentStatus).toBe('Initiated');
      expect(order.allocatedQuantity).toBe(0);
      expect(order.pickupCode).toMatch(/^\d{6}$/);
    });

    it('seuls les clients peuvent commander (BR-622)', async () => {
      const { api, as } = setup();
      as(COOK);
      await expectFailure(api.createOrder('o-1', 1), 'Auth.Forbidden', 403);
    });
  });

  describe('allocation, confirmation, préparation', () => {
    async function pendingOrder() {
      const { api, as } = setup();
      as(CUSTOMER);
      const order = await run(api.createOrder('o-1', 3));
      as(COOK);
      return { api, as, order };
    }

    it('refuse une allocation qui dépasse la quantité et conserve l’existant (BR-305, BR-306)', async () => {
      const { api, order } = await pendingOrder();
      await run(api.allocate(order.id, 2));
      await expectFailure(api.allocate(order.id, 2), 'OrderLine.AllocationExceedsQuantity');
      expect((await run(api.getOrder(order.id))).allocatedQuantity).toBe(2);
    });

    it('refuse une allocation nulle (BR-206)', async () => {
      const { api, order } = await pendingOrder();
      await expectFailure(api.allocate(order.id, 0), 'OrderLine.InvalidAllocationQuantity');
    });

    it('refuse de confirmer une commande partiellement allouée (BR-320, BR-321)', async () => {
      const { api, order } = await pendingOrder();
      await run(api.allocate(order.id, 1));
      await expectFailure(api.confirm(order.id), 'Order.LineNotFullyAllocated');
    });

    it('confirme une commande entièrement allouée, une seule fois (BR-322, BR-323)', async () => {
      const { api, order } = await pendingOrder();
      await run(api.allocate(order.id, 3));
      await run(api.confirm(order.id));
      expect((await run(api.getOrder(order.id))).status).toBe('Confirmed');
      await expectFailure(api.confirm(order.id), 'Order.InvalidStatus');
    });

    it('une commande Pending ne peut pas devenir prête (BR-341)', async () => {
      const { api, order } = await pendingOrder();
      await expectFailure(api.markReady(order.id), 'Order.InvalidStatus');
    });

    it('un autre vendeur ne peut pas agir sur cette commande (BR-622)', async () => {
      const { api, as, order } = await pendingOrder();
      as(OTHER_COOK);
      await expectFailure(api.allocate(order.id, 1), 'Auth.Forbidden', 403);
    });
  });

  describe('code de retrait, paiement et remise', () => {
    async function readyOrder(pay: boolean) {
      const { api, as } = setup();
      as(CUSTOMER);
      const created = await run(api.createOrder('o-2', 2));
      if (pay) {
        await run(api.payOrder(created.id, 'Card'));
      }
      as(COOK);
      await run(api.allocate(created.id, 2));
      await run(api.confirm(created.id));
      await run(api.markReady(created.id));
      as(CUSTOMER);
      const code = (await run(api.getOrder(created.id))).pickupCode as string;
      as(COOK);
      return { api, as, id: created.id, code };
    }

    it('le code de retrait n’est visible que du client propriétaire (BR-403)', async () => {
      const { api, as, id } = await readyOrder(true);
      as(COOK);
      expect((await run(api.getOrder(id))).pickupCode).toBeUndefined();
      as(ADMIN);
      expect((await run(api.getOrder(id))).pickupCode).toBeUndefined();
      as(CUSTOMER);
      expect((await run(api.getOrder(id))).pickupCode).toBeDefined();
    });

    it('refuse la remise d’une commande non payée même prête avec le bon code (BR-501, BR-503)', async () => {
      const { api, id, code } = await readyOrder(false);
      await expectFailure(api.complete(id, code), 'Order.PaymentNotValidated');
    });

    it('refuse un code invalide (BR-404)', async () => {
      const { api, id, code } = await readyOrder(true);
      const wrong = code === '000000' ? '111111' : '000000';
      await expectFailure(api.complete(id, wrong), 'Order.InvalidPickupCode');
    });

    it('remet la commande avec le bon code puis refuse de la remettre deux fois (BR-423, BR-405)', async () => {
      const { api, id, code } = await readyOrder(true);
      await run(api.complete(id, code));
      expect((await run(api.getOrder(id))).status).toBe('Completed');
      await expectFailure(api.complete(id, code), 'Order.InvalidStatus');
    });

    it('le paiement ne peut être validé qu’une fois (BR-540)', async () => {
      const { api, as } = setup();
      as(CUSTOMER);
      const order = await run(api.createOrder('o-2', 1));
      await run(api.payOrder(order.id, 'MealVoucher'));
      await expectFailure(api.payOrder(order.id, 'Card'), 'Order.InvalidPaymentStatus');
    });
  });

  describe('retrait tardif : 30 minutes puis 4 heures (BR-430 à BR-440)', () => {
    async function readyPaid() {
      const { api, as } = setup();
      as(CUSTOMER);
      const created = await run(api.createOrder('o-2', 1));
      await run(api.payOrder(created.id, 'Card'));
      as(COOK);
      await run(api.allocate(created.id, 1));
      await run(api.confirm(created.id));
      await run(api.markReady(created.id));
      as(CUSTOMER);
      const code = (await run(api.getOrder(created.id))).pickupCode as string;
      as(COOK);
      return { api, as, id: created.id, code };
    }

    it('reste ReadyForPickup avant 30 minutes', async () => {
      const { api, id } = await readyPaid();
      api.advanceClock(29);
      expect((await run(api.getOrder(id))).status).toBe('ReadyForPickup');
    });

    it('passe à Expired après 30 minutes, avec les échéances fournies par le serveur (BR-431, BR-439)', async () => {
      const { api, id } = await readyPaid();
      api.advanceClock(31);
      const order = await run(api.getOrder(id));
      expect(order.status).toBe('Expired');
      expect(order.expiredAt).toBeDefined();
      const window = Date.parse(order.lateWindowEndsAt!) - Date.parse(order.expiredAt!);
      expect(window).toBe(4 * 3_600_000);
    });

    it('permet encore la remise pendant les 4 heures suivantes avec le bon code (BR-432, BR-435)', async () => {
      const { api, id, code } = await readyPaid();
      api.advanceClock(31 + 3 * 60);
      await run(api.complete(id, code));
      expect((await run(api.getOrder(id))).status).toBe('Completed');
    });

    it('rend la récupération impossible après 4 heures, sans toucher au paiement (BR-436, BR-437, BR-438)', async () => {
      const { api, id, code } = await readyPaid();
      api.advanceClock(30 + 4 * 60 + 5);
      await expectFailure(api.complete(id, code), 'Order.PickupWindowExpired');
      const order = await run(api.getOrder(id));
      expect(order.paymentStatus).toBe('Validated');
      expect(order.status).toBe('Expired');
    });
  });

  describe('annulation et remboursement (BR-541, BR-542)', () => {
    it('libère la quantité et rembourse une commande payée', async () => {
      const { api, as } = setup();
      as(CUSTOMER);
      const before = (await run(api.getOffer('o-1'))).availableQuantity;
      const order = await run(api.createOrder('o-1', 2));
      await run(api.payOrder(order.id, 'Card'));
      await run(api.cancelOrder(order.id));

      const cancelled = await run(api.getOrder(order.id));
      expect(cancelled.status).toBe('Cancelled');
      expect(cancelled.paymentStatus).toBe('Refunded');
      expect(cancelled.refundedAt).toBeDefined();
      expect((await run(api.getOffer('o-1'))).availableQuantity).toBe(before);

      const events = (await run(api.orderEvents(order.id))).map((e) => e.type);
      expect(events).toContain('PaymentRefunded');
    });

    it('refuse d’annuler une commande déjà prête (BR-437)', async () => {
      const { api, as } = setup();
      as(CUSTOMER);
      const order = await run(api.createOrder('o-1', 1));
      as(COOK);
      await run(api.allocate(order.id, 1));
      await run(api.confirm(order.id));
      await run(api.markReady(order.id));
      as(CUSTOMER);
      await expectFailure(api.cancelOrder(order.id), 'Order.CannotCancel');
    });
  });

  describe('traçabilité (BR-600 à BR-602)', () => {
    it('journalise chaque étape importante de la commande', async () => {
      const { api, as } = setup();
      as(CUSTOMER);
      const order = await run(api.createOrder('o-1', 1));
      await run(api.payOrder(order.id, 'Card'));
      as(COOK);
      await run(api.allocate(order.id, 1));
      await run(api.confirm(order.id));
      await run(api.markReady(order.id));

      const types = (await run(api.orderEvents(order.id))).map((e) => e.type);
      expect(types).toEqual([
        'OrderCreated',
        'PaymentValidated',
        'LineAllocated',
        'OrderConfirmed',
        'OrderReadyForPickup',
      ]);
    });
  });

  describe('droits et administration (BR-021, BR-023, BR-104, BR-622)', () => {
    it('refuse les appels sans session (401) et avec un mauvais rôle (403)', async () => {
      const { api, as } = setup();
      as('inconnu');
      await expectFailure(api.myOrders(), 'Auth.Unauthorized', 401);
      as(CUSTOMER);
      await expectFailure(api.cookOrders(), 'Auth.Forbidden', 403);
      await expectFailure(api.adminCooks(), 'Auth.Forbidden', 403);
      as(COOK);
      await expectFailure(api.adminUsers(), 'Auth.Forbidden', 403);
    });

    it('un client ne peut pas lire la commande d’un autre (BR-622)', async () => {
      const { api, as } = setup();
      as(CUSTOMER);
      const order = await run(api.createOrder('o-1', 1));
      const intruder = await run(
        api.register({ email: 'autre@test.fr', password: 'motdepasse', displayName: 'Autre', role: 'Customer' }),
      );
      as(intruder.user.id);
      await expectFailure(api.getOrder(order.id), 'Auth.Forbidden', 403);
    });

    it('valide un vendeur en attente, qui peut alors publier (BR-102)', async () => {
      const { api, as } = setup();
      as(ADMIN);
      await run(api.adminCookAction('c-4', 'activate'));
      as(PENDING_COOK);
      const offer = await run(api.createOffer(validOffer()));
      expect(offer.id).toBeDefined();
    });

    it('contrôle les transitions de statut (BR-104, BR-623)', async () => {
      const { api, as } = setup();
      as(ADMIN);
      await run(api.adminCookAction('c-4', 'reject'));
      await expectFailure(api.adminCookAction('c-4', 'activate'), 'Cook.InvalidStatusTransition');
      await expectFailure(api.adminCookAction('c-1', 'reject'), 'Cook.InvalidStatusTransition');
    });

    it('un compte suspendu ne peut plus commander, mais son historique reste (BR-024, BR-106)', async () => {
      const { api, as } = setup();
      as(CUSTOMER);
      const order = await run(api.createOrder('o-1', 1));
      as(ADMIN);
      await run(api.adminUserAction(CUSTOMER, 'suspend'));

      as(CUSTOMER);
      await expectFailure(api.createOrder('o-1', 1), 'User.NotActive', 403);
      expect((await run(api.getOrder(order.id))).id).toBe(order.id);
    });
  });

  describe('inscription et connexion', () => {
    it('un vendeur inscrit est en attente de validation (BR-101)', async () => {
      const { api } = setup();
      const session = await run(
        api.register({
          email: 'nouveau.vendeur@test.fr',
          password: 'motdepasse',
          displayName: 'Léa',
          role: 'Cook',
          cook: {
            businessName: 'Chez Léa',
            activityType: 'HomeCook',
            address: '1 rue X',
            latitude: 48.85,
            longitude: 2.35,
          },
        }),
      );
      expect(session.user.role).toBe('Cook');
      expect(session.user.cookStatus).toBe('PendingValidation');
    });

    it('refuse un e-mail déjà utilisé et un mot de passe trop court', async () => {
      const { api } = setup();
      await expectFailure(
        api.register({ email: 'client@marmite.test', password: 'motdepasse', displayName: 'X', role: 'Customer' }),
        'Auth.EmailAlreadyUsed',
      );
      await expectFailure(
        api.register({ email: 'new@test.fr', password: 'court', displayName: 'X', role: 'Customer' }),
        'Auth.WeakPassword',
      );
    });

    it('refuse des identifiants invalides', async () => {
      const { api } = setup();
      await expectFailure(api.login('client@marmite.test', 'faux'), 'Auth.InvalidCredentials', 401);
    });
  });
});
