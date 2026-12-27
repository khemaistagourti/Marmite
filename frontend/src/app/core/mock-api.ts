import { Injectable, inject } from '@angular/core';
import { Observable, defer, delay, of, throwError } from 'rxjs';
import { ApiError, toApiError } from './api-error';
import { MarmiteApi } from './api';
import { distanceKm } from './geo.service';
import {
  ActivityType,
  AdminCook,
  AdminStats,
  AdminUser,
  Allergen,
  AuthSession,
  AuthUser,
  ContainerType,
  CookAction,
  CookStatus,
  CreateOfferRequest,
  MealType,
  OfferDetail,
  OfferQuery,
  OfferSummary,
  OrderDto,
  OrderEvent,
  OrderStatus,
  PaymentMethod,
  PaymentProvider,
  PaymentStatus,
  PickupPoint,
  PickupWindow,
  RegisterRequest,
  Role,
  UserAction,
  UserStatus,
  UtensilType,
} from './models';
import { REQUIRED_CONTAINER } from './requirements';
import { COOK_ACTION_TARGET, COOK_TRANSITIONS, USER_ACTION_TARGET, USER_TRANSITIONS } from './transitions';
import { TokenStore } from './token-store';

// Délais de référence (BR-430, BR-432). En mode réel, c'est le serveur qui les applique (BR-439).
const NORMAL_WINDOW_MS = 30 * 60_000;
const LATE_WINDOW_MS = 4 * 60 * 60_000;

interface MUser {
  id: string;
  email: string;
  password: string;
  displayName: string;
  role: Role;
  status: UserStatus;
  cookId?: string;
  createdAt: string;
}

interface MCook {
  id: string;
  userId: string;
  businessName: string;
  activityType: ActivityType;
  address: string;
  latitude: number;
  longitude: number;
  registrationNumber?: string;
  status: CookStatus;
  createdAt: string;
}

interface MOffer {
  id: string;
  cookId: string;
  title: string;
  description: string;
  type: MealType;
  price: number;
  availableQuantity: number;
  allergens: Allergen[];
  storageInfo?: string;
  pickupPoint: PickupPoint;
  pickupWindow: PickupWindow;
  containers: ContainerType[];
  utensils: UtensilType[];
  withdrawn: boolean;
}

interface MOrder {
  id: string;
  customerId: string;
  offerId: string;
  cookId: string;
  quantity: number;
  allocated: number;
  unitPrice: number;
  status: OrderStatus;
  payment: PaymentStatus;
  pickupCode: string;
  createdAt: string;
  readyAt?: string;
  expiredAt?: string;
  refundedAt?: string;
  events: OrderEvent[];
}

function fail(code: string, message: string, status = 400): never {
  throw new ApiError(code, message, status);
}

/**
 * Implémentation en mémoire de l'API, pour la démo et les tests.
 * Elle applique les mêmes règles que le backend cible (BUSINESS-RULES.md) afin que le
 * parcours soit représentatif. Elle n'est pas une source de vérité : en production,
 * seul le serveur décide (BR-012, BR-620).
 */
@Injectable({ providedIn: 'root' })
export class MockMarmiteApi extends MarmiteApi {
  private readonly tokens = inject(TokenStore);

  /** Latence simulée en millisecondes (0 pour les tests). */
  latencyMs = 120;

  private offsetMs = 0;
  private seq = 100;
  private users: MUser[] = [];
  private cooks: MCook[] = [];
  private offers: MOffer[] = [];
  private orders: MOrder[] = [];

  constructor() {
    super();
    this.seed();
  }

  // ---------------------------------------------------------------- démo

  now(): Date {
    return new Date(Date.now() + this.offsetMs);
  }

  /** Avance l'horloge simulée (pour démontrer l'expiration à 30 min / 4 h). */
  advanceClock(minutes: number): void {
    this.offsetMs += minutes * 60_000;
    this.tickAll();
  }

  reset(): void {
    this.offsetMs = 0;
    this.seed();
  }

  // ---------------------------------------------------------------- utilitaires

  private run<T>(fn: () => T): Observable<T> {
    const source = defer(() => {
      try {
        return of(fn());
      } catch (e) {
        return throwError(() => toApiError(e));
      }
    });
    return this.latencyMs > 0 ? source.pipe(delay(this.latencyMs)) : source;
  }

  private id(prefix: string): string {
    return `${prefix}-${++this.seq}`;
  }

  private iso(ms: number): string {
    return new Date(ms).toISOString();
  }

  private caller(): MUser | undefined {
    const token = this.tokens.token();
    if (!token?.startsWith('mock:')) {
      return undefined;
    }
    return this.users.find((u) => u.id === token.slice(5));
  }

  private requireUser(): MUser {
    return this.caller() ?? fail('Auth.Unauthorized', 'Connexion requise.', 401);
  }

  private requireRole(role: Role): MUser {
    const user = this.requireUser();
    if (user.role !== role) {
      fail('Auth.Forbidden', 'Action réservée à un autre rôle.', 403);
    }
    return user;
  }

  private cookOf(user: MUser): MCook {
    const cook = this.cooks.find((c) => c.id === user.cookId);
    return cook ?? fail('Cook.NotAuthorized', 'Profil vendeur introuvable.', 403);
  }

  private toAuthUser(user: MUser): AuthUser {
    const cook = user.cookId ? this.cooks.find((c) => c.id === user.cookId) : undefined;
    return {
      id: user.id,
      email: user.email,
      displayName: user.displayName,
      role: user.role,
      status: user.status,
      cookId: cook?.id,
      cookStatus: cook?.status,
    };
  }

  private session(user: MUser): AuthSession {
    return {
      accessToken: `mock:${user.id}`,
      expiresAt: this.iso(this.now().getTime() + 8 * 3_600_000),
      user: this.toAuthUser(user),
    };
  }

  // ---------------------------------------------------------------- authentification

  register(request: RegisterRequest): Observable<AuthSession> {
    return this.run(() => {
      const email = request.email.trim().toLowerCase();
      if (!email.includes('@') || !request.displayName.trim()) {
        fail('Auth.InvalidInput', 'E-mail et nom obligatoires.');
      }
      if (request.password.length < 8) {
        fail('Auth.WeakPassword', 'Mot de passe trop court.');
      }
      if (this.users.some((u) => u.email === email)) {
        fail('Auth.EmailAlreadyUsed', 'E-mail déjà utilisé.');
      }
      if (request.role === 'Cook' && !request.cook) {
        fail('Auth.CookDetailsRequired', 'Informations du commerce manquantes.');
      }

      const now = this.iso(this.now().getTime());
      const user: MUser = {
        id: this.id('u'),
        email,
        password: request.password,
        displayName: request.displayName.trim(),
        role: request.role,
        status: 'Active', // décision v1 : pas de vérification d'e-mail (cf. API-CONTRACT)
        createdAt: now,
      };

      if (request.role === 'Cook' && request.cook) {
        const cook: MCook = {
          id: this.id('c'),
          userId: user.id,
          ...request.cook,
          status: 'PendingValidation', // BR-101 : pas autorisé à vendre tant que non validé
          createdAt: now,
        };
        this.cooks.push(cook);
        user.cookId = cook.id;
      }

      this.users.push(user);
      return this.session(user);
    });
  }

  login(email: string, password: string): Observable<AuthSession> {
    return this.run(() => {
      const user = this.users.find(
        (u) => u.email === email.trim().toLowerCase() && u.password === password,
      );
      if (!user) {
        fail('Auth.InvalidCredentials', 'Identifiants invalides.', 401);
      }
      if (user.status === 'Deactivated') {
        fail('Auth.AccountDeactivated', 'Compte désactivé.', 403);
      }
      return this.session(user);
    });
  }

  me(): Observable<AuthUser> {
    return this.run(() => this.toAuthUser(this.requireUser()));
  }

  // ---------------------------------------------------------------- offres

  private summary(offer: MOffer, from?: { latitude: number; longitude: number }): OfferSummary {
    const cook = this.cooks.find((c) => c.id === offer.cookId)!;
    return {
      id: offer.id,
      title: offer.title,
      type: offer.type,
      price: offer.price,
      availableQuantity: offer.availableQuantity,
      cook: { id: cook.id, businessName: cook.businessName, activityType: cook.activityType },
      pickupPoint: offer.pickupPoint,
      pickupWindow: offer.pickupWindow,
      allergens: offer.allergens,
      distanceKm: from ? distanceKm(from, offer.pickupPoint) : undefined,
    };
  }

  private detail(offer: MOffer): OfferDetail {
    return {
      ...this.summary(offer),
      description: offer.description,
      storageInfo: offer.storageInfo,
      containers: offer.containers,
      utensils: offer.utensils,
      withdrawn: offer.withdrawn,
    };
  }

  private isSellable(offer: MOffer): boolean {
    const cook = this.cooks.find((c) => c.id === offer.cookId);
    return !offer.withdrawn && offer.availableQuantity > 0 && cook?.status === 'Active';
  }

  listOffers(query: OfferQuery): Observable<OfferSummary[]> {
    return this.run(() => {
      if (!Number.isFinite(query.latitude) || !Number.isFinite(query.longitude)) {
        fail('Offers.LocationRequired', 'Position requise.');
      }
      const text = query.q?.trim().toLowerCase();
      return this.offers
        .filter((o) => this.isSellable(o)) // BR-103, BR-207
        .filter((o) => !query.type || o.type === query.type)
        .map((o) => this.summary(o, query))
        .filter((o) => (o.distanceKm ?? Infinity) <= query.radiusKm) // BR-231, BR-233
        .filter(
          (o) =>
            !text ||
            o.title.toLowerCase().includes(text) ||
            o.cook.businessName.toLowerCase().includes(text),
        )
        .sort((a, b) => (a.distanceKm ?? 0) - (b.distanceKm ?? 0));
    });
  }

  getOffer(offerId: string): Observable<OfferDetail> {
    return this.run(() => {
      const offer = this.offers.find((o) => o.id === offerId);
      return offer ? this.detail(offer) : fail('Offer.NotFound', 'Offre introuvable.', 404);
    });
  }

  cookOffers(): Observable<OfferDetail[]> {
    return this.run(() => {
      const cook = this.cookOf(this.requireRole('Cook'));
      return this.offers.filter((o) => o.cookId === cook.id).map((o) => this.detail(o));
    });
  }

  createOffer(request: CreateOfferRequest): Observable<OfferDetail> {
    return this.run(() => {
      const cook = this.cookOf(this.requireRole('Cook'));
      if (cook.status !== 'Active') {
        fail('Cook.NotAuthorized', 'Vendeur non autorisé à publier.', 403); // BR-103
      }
      if (
        !request.title.trim() ||
        !(request.availableQuantity > 0) ||
        !(request.price > 0) ||
        new Date(request.pickupWindow.to) <= new Date(request.pickupWindow.from)
      ) {
        fail('Offer.InvalidInput', 'Offre invalide.'); // BR-202
      }
      if (!request.containers.includes(REQUIRED_CONTAINER[request.type])) {
        fail('Offer.MissingSafetyRequirements', 'Contenant obligatoire manquant.'); // BR-112, BR-251
      }
      const offer: MOffer = {
        id: this.id('o'),
        cookId: cook.id,
        title: request.title.trim(),
        description: request.description.trim(),
        type: request.type,
        price: request.price,
        availableQuantity: request.availableQuantity,
        allergens: request.allergens,
        storageInfo: request.storageInfo?.trim() || undefined,
        pickupPoint: request.pickupPoint ?? {
          label: cook.businessName,
          address: cook.address,
          latitude: cook.latitude,
          longitude: cook.longitude,
        },
        pickupWindow: request.pickupWindow,
        containers: request.containers,
        utensils: request.utensils,
        withdrawn: false,
      };
      this.offers.push(offer);
      return this.detail(offer);
    });
  }

  withdrawOffer(offerId: string): Observable<void> {
    return this.run(() => {
      const cook = this.cookOf(this.requireRole('Cook'));
      const offer = this.offers.find((o) => o.id === offerId && o.cookId === cook.id);
      if (!offer) {
        fail('Offer.NotFound', 'Offre introuvable.', 404);
      }
      offer.withdrawn = true; // BR-671 ; les commandes engagées ne changent pas
    });
  }

  // ---------------------------------------------------------------- commandes

  private tickAll(): void {
    const now = this.now().getTime();
    for (const order of this.orders) {
      if (order.status === 'ReadyForPickup' && order.readyAt) {
        const limit = Date.parse(order.readyAt) + NORMAL_WINDOW_MS;
        if (now >= limit) {
          order.status = 'Expired'; // BR-431
          order.expiredAt = this.iso(limit);
          this.log(order, 'OrderExpired', 'system', limit);
        }
      }
    }
  }

  private log(order: MOrder, type: string, actor: string, at?: number): void {
    order.events.push({ type, actor, at: this.iso(at ?? this.now().getTime()) });
  }

  private toOrderDto(order: MOrder, viewer: MUser): OrderDto {
    const offer = this.offers.find((o) => o.id === order.offerId)!;
    const cook = this.cooks.find((c) => c.id === order.cookId)!;
    const customer = this.users.find((u) => u.id === order.customerId)!;
    return {
      id: order.id,
      status: order.status,
      paymentStatus: order.payment,
      quantity: order.quantity,
      allocatedQuantity: order.allocated,
      unitPrice: order.unitPrice,
      totalPrice: Math.round(order.unitPrice * order.quantity * 100) / 100,
      offer: { id: offer.id, title: offer.title, type: offer.type },
      cook: { id: cook.id, businessName: cook.businessName },
      pickupPoint: offer.pickupPoint,
      customer: viewer.role === 'Customer' ? undefined : { displayName: customer.displayName },
      pickupCode: viewer.id === order.customerId ? order.pickupCode : undefined, // BR-403
      createdAt: order.createdAt,
      readyForPickupAt: order.readyAt,
      normalWindowEndsAt: order.readyAt
        ? this.iso(Date.parse(order.readyAt) + NORMAL_WINDOW_MS)
        : undefined,
      expiredAt: order.expiredAt,
      lateWindowEndsAt: order.expiredAt
        ? this.iso(Date.parse(order.expiredAt) + LATE_WINDOW_MS)
        : undefined,
      refundedAt: order.refundedAt,
      serverTime: this.iso(this.now().getTime()),
    };
  }

  private visibleOrder(orderId: string): { order: MOrder; viewer: MUser } {
    const viewer = this.requireUser();
    this.tickAll();
    const order = this.orders.find((o) => o.id === orderId);
    if (!order) {
      fail('Order.NotFound', 'Commande introuvable.', 404);
    }
    const allowed =
      viewer.role === 'Admin' ||
      order.customerId === viewer.id ||
      (viewer.role === 'Cook' && order.cookId === viewer.cookId);
    if (!allowed) {
      fail('Auth.Forbidden', 'Accès refusé.', 403); // BR-622
    }
    return { order, viewer };
  }

  private cookOrder(orderId: string): { order: MOrder; viewer: MUser } {
    const viewer = this.requireRole('Cook');
    const found = this.visibleOrder(orderId);
    if (found.order.cookId !== viewer.cookId) {
      fail('Auth.Forbidden', 'Cette commande ne concerne pas votre commerce.', 403);
    }
    return found;
  }

  createOrder(offerId: string, quantity: number): Observable<OrderDto> {
    return this.run(() => {
      const user = this.requireRole('Customer');
      if (user.status !== 'Active') {
        fail('User.NotActive', 'Compte non actif.', 403); // BR-023
      }
      const offer = this.offers.find((o) => o.id === offerId);
      if (!offer || offer.withdrawn) {
        fail('Offer.NotFound', 'Offre introuvable.', 404);
      }
      const cook = this.cooks.find((c) => c.id === offer.cookId)!;
      if (cook.status !== 'Active') {
        fail('Cook.NotAuthorized', 'Vendeur non autorisé.', 403); // BR-207
      }
      if (!Number.isInteger(quantity) || quantity <= 0) {
        fail('MealOffer.InvalidQuantity', 'Quantité invalide.'); // BR-206
      }
      if (quantity > offer.availableQuantity) {
        fail('MealOffer.InsufficientQuantity', 'Quantité insuffisante.'); // BR-205
      }
      offer.availableQuantity -= quantity; // BR-203

      const now = this.now().getTime();
      const order: MOrder = {
        id: this.id('ord'),
        customerId: user.id,
        offerId: offer.id,
        cookId: cook.id,
        quantity,
        allocated: 0, // BR-303
        unitPrice: offer.price,
        status: 'Pending', // BR-301
        payment: 'Initiated',
        pickupCode: String(Math.floor(100000 + Math.random() * 900000)), // BR-401
        createdAt: this.iso(now),
        events: [],
      };
      this.log(order, 'OrderCreated', user.displayName, now);
      this.orders.push(order);
      return this.toOrderDto(order, user);
    });
  }

  myOrders(): Observable<OrderDto[]> {
    return this.run(() => {
      const user = this.requireRole('Customer');
      this.tickAll();
      return this.orders
        .filter((o) => o.customerId === user.id)
        .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
        .map((o) => this.toOrderDto(o, user));
    });
  }

  getOrder(orderId: string): Observable<OrderDto> {
    return this.run(() => {
      const { order, viewer } = this.visibleOrder(orderId);
      return this.toOrderDto(order, viewer);
    });
  }

  orderEvents(orderId: string): Observable<OrderEvent[]> {
    return this.run(() => [...this.visibleOrder(orderId).order.events]);
  }

  payOrder(orderId: string, _method: PaymentMethod): Observable<void> {
    return this.run(() => {
      const { order, viewer } = this.visibleOrder(orderId);
      if (order.customerId !== viewer.id) {
        fail('Auth.Forbidden', 'Seul le client peut payer.', 403);
      }
      if (order.status === 'Cancelled' || order.status === 'Completed') {
        fail('Order.InvalidStatus', 'Commande non payable.');
      }
      if (order.payment !== 'Initiated') {
        fail('Order.InvalidPaymentStatus', 'Paiement déjà traité.');
      }
      order.payment = 'Validated';
      this.log(order, 'PaymentValidated', viewer.displayName);
    });
  }

  paymentProvider(): Observable<PaymentProvider> {
    return this.run((): PaymentProvider => 'Fake');
  }

  startCheckout(_orderId: string, _method: PaymentMethod): Observable<string> {
    return this.run((): string =>
      fail('Payment.CheckoutUnavailable', 'Le paiement en ligne est indisponible en démonstration.'),
    );
  }

  cancelOrder(orderId: string): Observable<void> {
    return this.run(() => {
      const { order, viewer } = this.visibleOrder(orderId);
      const isOwner = order.customerId === viewer.id;
      const isCook = viewer.role === 'Cook' && order.cookId === viewer.cookId;
      if (!isOwner && !isCook) {
        fail('Auth.Forbidden', 'Annulation non autorisée.', 403);
      }
      if (order.status !== 'Pending' && order.status !== 'Confirmed') {
        fail('Order.CannotCancel', 'Annulation impossible.'); // BR-437
      }
      const offer = this.offers.find((o) => o.id === order.offerId)!;
      offer.availableQuantity += order.quantity; // BR-542
      order.status = 'Cancelled';
      this.log(order, 'OrderCancelled', viewer.displayName);
      if (order.payment === 'Validated') {
        order.payment = 'Refunded'; // BR-541
        order.refundedAt = this.iso(this.now().getTime());
        this.log(order, 'PaymentRefunded', 'system');
      }
    });
  }

  cookOrders(status?: OrderStatus): Observable<OrderDto[]> {
    return this.run(() => {
      const viewer = this.requireRole('Cook');
      this.tickAll();
      return this.orders
        .filter((o) => o.cookId === viewer.cookId && (!status || o.status === status))
        .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
        .map((o) => this.toOrderDto(o, viewer));
    });
  }

  allocate(orderId: string, quantity: number): Observable<void> {
    return this.run(() => {
      const { order, viewer } = this.cookOrder(orderId);
      if (order.status !== 'Pending') {
        fail('Order.InvalidStatus', 'Allocation impossible.');
      }
      if (!Number.isInteger(quantity) || quantity <= 0) {
        fail('OrderLine.InvalidAllocationQuantity', 'Quantité invalide.'); // BR-206
      }
      if (order.allocated + quantity > order.quantity) {
        fail('OrderLine.AllocationExceedsQuantity', 'Dépassement.'); // BR-305/306
      }
      order.allocated += quantity;
      this.log(order, 'LineAllocated', viewer.displayName);
    });
  }

  confirm(orderId: string): Observable<void> {
    return this.run(() => {
      const { order, viewer } = this.cookOrder(orderId);
      if (order.status !== 'Pending') {
        fail('Order.InvalidStatus', 'Confirmation impossible.'); // BR-323
      }
      if (order.allocated < order.quantity) {
        fail('Order.LineNotFullyAllocated', 'Allocation incomplète.'); // BR-320/321
      }
      order.status = 'Confirmed';
      this.log(order, 'OrderConfirmed', viewer.displayName);
    });
  }

  markReady(orderId: string): Observable<void> {
    return this.run(() => {
      const { order, viewer } = this.cookOrder(orderId);
      if (order.status !== 'Confirmed') {
        fail('Order.InvalidStatus', 'Doit être confirmée.'); // BR-340/341
      }
      order.status = 'ReadyForPickup';
      order.readyAt = this.iso(this.now().getTime());
      this.log(order, 'OrderReadyForPickup', viewer.displayName);
    });
  }

  complete(orderId: string, pickupCode: string): Observable<void> {
    return this.run(() => {
      const { order, viewer } = this.cookOrder(orderId);
      if (order.status !== 'ReadyForPickup' && order.status !== 'Expired') {
        fail('Order.InvalidStatus', 'Remise impossible.'); // BR-421
      }
      if (order.payment !== 'Validated') {
        fail('Order.PaymentNotValidated', 'Paiement non validé.'); // BR-501/503
      }
      if (pickupCode.trim() !== order.pickupCode) {
        fail('Order.InvalidPickupCode', 'Code invalide.'); // BR-404
      }
      if (
        order.status === 'Expired' &&
        order.expiredAt &&
        this.now().getTime() > Date.parse(order.expiredAt) + LATE_WINDOW_MS
      ) {
        fail('Order.PickupWindowExpired', 'Fenêtre dépassée.'); // BR-436
      }
      order.status = 'Completed'; // BR-423 ; un code ne sert qu'une fois (BR-405)
      this.log(order, 'OrderCompleted', viewer.displayName);
    });
  }

  // ---------------------------------------------------------------- administration

  private toAdminCook(cook: MCook): AdminCook {
    return {
      id: cook.id,
      userId: cook.userId,
      businessName: cook.businessName,
      activityType: cook.activityType,
      address: cook.address,
      registrationNumber: cook.registrationNumber,
      status: cook.status,
      createdAt: cook.createdAt,
    };
  }

  adminStats(): Observable<AdminStats> {
    return this.run(() => {
      this.requireRole('Admin');
      const now = this.now().getTime();
      const weekAgo = now - 7 * 24 * 3_600_000;
      const count = <T>(items: T[], key: (item: T) => string): Record<string, number> => {
        const result: Record<string, number> = {};
        for (const item of items) {
          result[key(item)] = (result[key(item)] ?? 0) + 1;
        }
        return result;
      };
      const newest = (dates: string[]): string | null =>
        dates.length ? dates.reduce((a, b) => (a > b ? a : b)) : null;

      return {
        generatedAt: new Date(now).toISOString(),
        users: {
          total: this.users.length,
          last7Days: this.users.filter((u) => Date.parse(u.createdAt) >= weekAgo).length,
          latestAt: newest(this.users.map((u) => u.createdAt)),
          byRole: count(this.users, (u) => u.role),
          byStatus: count(this.users, (u) => u.status),
        },
        cooks: { total: this.cooks.length, byStatus: count(this.cooks, (c) => c.status) },
        offers: {
          total: this.offers.length,
          active: this.offers.filter((o) => !o.withdrawn && o.availableQuantity > 0).length,
          withdrawn: this.offers.filter((o) => o.withdrawn).length,
          last7Days: this.offers.length,
          latestAt: null,
        },
        orders: {
          total: this.orders.length,
          last7Days: this.orders.filter((o) => Date.parse(o.createdAt) >= weekAgo).length,
          byStatus: count(this.orders, (o) => o.status),
          byPaymentStatus: count(this.orders, (o) => o.payment),
        },
      };
    });
  }

  adminCooks(status?: CookStatus): Observable<AdminCook[]> {
    return this.run(() => {
      this.requireRole('Admin');
      return this.cooks
        .filter((c) => !status || c.status === status)
        .map((c) => this.toAdminCook(c));
    });
  }

  adminCookAction(cookId: string, action: CookAction): Observable<void> {
    return this.run(() => {
      this.requireRole('Admin');
      const cook = this.cooks.find((c) => c.id === cookId);
      if (!cook) {
        fail('Cook.NotFound', 'Vendeur introuvable.', 404);
      }
      if (!COOK_TRANSITIONS[cook.status].includes(action)) {
        fail('Cook.InvalidStatusTransition', 'Transition interdite.'); // BR-104
      }
      cook.status = COOK_ACTION_TARGET[action];
    });
  }

  adminUsers(status?: UserStatus): Observable<AdminUser[]> {
    return this.run(() => {
      this.requireRole('Admin');
      return this.users
        .filter((u) => !status || u.status === status)
        .map((u) => ({
          id: u.id,
          email: u.email,
          displayName: u.displayName,
          role: u.role,
          status: u.status,
          createdAt: u.createdAt,
        }));
    });
  }

  adminUserAction(userId: string, action: UserAction): Observable<void> {
    return this.run(() => {
      this.requireRole('Admin');
      const user = this.users.find((u) => u.id === userId);
      if (!user) {
        fail('User.NotFound', 'Utilisateur introuvable.', 404);
      }
      if (!USER_TRANSITIONS[user.status].includes(action)) {
        fail('User.InvalidStatusTransition', 'Transition interdite.');
      }
      user.status = USER_ACTION_TARGET[action]; // BR-024 ; l'historique est conservé (BR-106)
    });
  }

  adminOrders(filter?: {
    status?: OrderStatus;
    paymentStatus?: PaymentStatus;
  }): Observable<OrderDto[]> {
    return this.run(() => {
      const viewer = this.requireRole('Admin');
      this.tickAll();
      return this.orders
        .filter((o) => !filter?.status || o.status === filter.status)
        .filter((o) => !filter?.paymentStatus || o.payment === filter.paymentStatus)
        .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
        .map((o) => this.toOrderDto(o, viewer));
    });
  }

  // ---------------------------------------------------------------- données de démonstration

  private seed(): void {
    const now = this.now().getTime();
    const created = this.iso(now - 7 * 24 * 3_600_000);
    const window: PickupWindow = {
      from: this.iso(now),
      to: this.iso(now + 4 * 3_600_000),
    };

    const user = (
      id: string,
      email: string,
      displayName: string,
      role: Role,
      password = 'demo1234',
      cookId?: string,
    ): MUser => ({ id, email, password, displayName, role, status: 'Active', cookId, createdAt: created });

    const cook = (
      id: string,
      userId: string,
      businessName: string,
      activityType: ActivityType,
      address: string,
      latitude: number,
      longitude: number,
      status: CookStatus = 'Active',
    ): MCook => ({
      id,
      userId,
      businessName,
      activityType,
      address,
      latitude,
      longitude,
      registrationNumber: undefined,
      status,
      createdAt: created,
    });

    this.users = [
      user('u-admin', 'admin@marmite.test', 'Admin Marmite', 'Admin', 'admin1234'),
      user('u-demo', 'client@marmite.test', 'Camille Client', 'Customer'),
      user('u-cook-1', 'vendeur@marmite.test', 'Mireille Durand', 'Cook', 'demo1234', 'c-1'),
      user('u-cook-2', 'boulangerie@marmite.test', 'Paul Fournier', 'Cook', 'demo1234', 'c-2'),
      user('u-cook-3', 'nadia@marmite.test', 'Nadia Benali', 'Cook', 'demo1234', 'c-3'),
      user('u-cook-4', 'nouveau@marmite.test', 'Hugo Lambert', 'Cook', 'demo1234', 'c-4'),
      user('u-cook-5', 'ferme@marmite.test', 'Ferme du Plateau', 'Cook', 'demo1234', 'c-5'),
    ];

    this.cooks = [
      cook('c-1', 'u-cook-1', 'Chez Mireille', 'Restaurant', '12 rue de la Roquette, 75011 Paris', 48.8545, 2.3711),
      cook('c-2', 'u-cook-2', 'Boulangerie Les Petits Fours', 'Bakery', '5 rue de Belleville, 75019 Paris', 48.8712, 2.3771),
      cook('c-3', 'u-cook-3', 'Nadia Home Cuisine', 'HomeCook', '8 rue des Rosiers, 75004 Paris', 48.8581, 2.3598),
      cook('c-4', 'u-cook-4', 'Traiteur du Canal', 'Caterer', '40 quai de Valmy, 75010 Paris', 48.8711, 2.3655, 'PendingValidation'),
      cook('c-5', 'u-cook-5', 'Ferme du Plateau', 'Producer', '3 route de Saclay, 91120 Palaiseau', 48.7132, 2.2467),
    ];

    const offer = (
      id: string,
      cookId: string,
      title: string,
      description: string,
      type: MealType,
      price: number,
      availableQuantity: number,
      allergens: Allergen[],
      containers: ContainerType[],
      utensils: UtensilType[],
      storageInfo?: string,
    ): MOffer => {
      const c = this.cooks.find((x) => x.id === cookId)!;
      return {
        id,
        cookId,
        title,
        description,
        type,
        price,
        availableQuantity,
        allergens,
        storageInfo,
        pickupPoint: {
          label: c.businessName,
          address: c.address,
          latitude: c.latitude,
          longitude: c.longitude,
        },
        pickupWindow: window,
        containers,
        utensils,
        withdrawn: false,
      };
    };

    this.offers = [
      offer('o-1', 'c-1', 'Bœuf bourguignon et purée', 'Mijoté pendant 4 h, purée maison au beurre.', 'MainDish', 9.5, 8, ['Milk', 'Celery', 'Sulphites'], ['FoodBox'], ['Fork'], 'À consommer dans les 2 heures, ou au réfrigérateur sous 24 h.'),
      offer('o-2', 'c-1', 'Velouté de potimarron', 'Soupe du jour, crème et noisettes torréfiées.', 'Soup', 4.5, 12, ['Milk', 'Nuts'], ['SoupContainer'], ['Spoon'], 'À réchauffer. Se conserve 48 h au réfrigérateur.'),
      offer('o-3', 'c-2', 'Sachet de viennoiseries (3 pièces)', 'Les invendus du soir à prix doux.', 'Bakery', 2, 15, ['Gluten', 'Eggs', 'Milk'], ['Bag'], ['Napkin']),
      offer('o-4', 'c-2', 'Tarte aux pommes (part)', 'Pâte sablée, pommes fondantes.', 'Dessert', 2.5, 10, ['Gluten', 'Eggs', 'Milk'], ['FoodBox'], []),
      offer('o-5', 'c-3', 'Couscous végétarien', 'Semoule, légumes de saison et pois chiches.', 'MainDish', 8, 6, ['Gluten', 'Celery'], ['FoodBox'], ['Fork']),
      offer('o-6', 'c-3', 'Salade de lentilles', 'Lentilles vertes, échalotes, vinaigrette moutarde.', 'Salad', 5.5, 5, ['Mustard'], ['FoodBox'], ['Fork']),
      offer('o-7', 'c-5', 'Salade de saison de la ferme', 'Hors périmètre local : ne s’affiche pas à moins de 5 km.', 'Salad', 6, 10, [], ['FoodBox'], ['Fork']),
    ];

    this.orders = [];
  }
}
