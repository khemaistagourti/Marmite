import { Observable } from 'rxjs';
import {
  AdminCook,
  AdminStats,
  AdminUser,
  AuthSession,
  AuthUser,
  CookAction,
  CreateOfferRequest,
  OfferDetail,
  OfferQuery,
  OfferSummary,
  OrderDto,
  OrderEvent,
  OrderStatus,
  PaymentMethod,
  PaymentProvider,
  PaymentStatus,
  RegisterRequest,
  UserAction,
  CookStatus,
  UserStatus,
} from './models';

/**
 * Contrat d'accès à l'API Marmite (voir docs/API-CONTRACT.md).
 * Deux implémentations : HttpMarmiteApi (réelle) et MockMarmiteApi (démo).
 * Toutes les règles métier restent côté serveur (BR-012) : le frontend ne fait
 * que transmettre les intentions de l'utilisateur et afficher les refus.
 */
export abstract class MarmiteApi {
  // Authentification
  abstract register(request: RegisterRequest): Observable<AuthSession>;
  abstract login(email: string, password: string): Observable<AuthSession>;
  abstract me(): Observable<AuthUser>;

  // Offres
  abstract listOffers(query: OfferQuery): Observable<OfferSummary[]>;
  abstract getOffer(offerId: string): Observable<OfferDetail>;
  abstract cookOffers(): Observable<OfferDetail[]>;
  abstract createOffer(request: CreateOfferRequest): Observable<OfferDetail>;
  abstract withdrawOffer(offerId: string): Observable<void>;

  // Commandes
  abstract createOrder(offerId: string, quantity: number): Observable<OrderDto>;
  abstract myOrders(): Observable<OrderDto[]>;
  abstract getOrder(orderId: string): Observable<OrderDto>;
  abstract orderEvents(orderId: string): Observable<OrderEvent[]>;
  abstract payOrder(orderId: string, method: PaymentMethod): Observable<void>;
  /** Paiement simulé ou en ligne ? Décidé par le serveur (BR-522). */
  abstract paymentProvider(): Observable<PaymentProvider>;
  /** Ouvre la page de paiement sécurisée : renvoie l'adresse vers laquelle rediriger le client. */
  abstract startCheckout(orderId: string, method: PaymentMethod): Observable<string>;
  abstract cancelOrder(orderId: string): Observable<void>;
  abstract cookOrders(status?: OrderStatus): Observable<OrderDto[]>;
  abstract allocate(orderId: string, quantity: number): Observable<void>;
  abstract confirm(orderId: string): Observable<void>;
  abstract markReady(orderId: string): Observable<void>;
  abstract complete(orderId: string, pickupCode: string): Observable<void>;

  // Administration
  abstract adminStats(): Observable<AdminStats>;
  abstract adminCooks(status?: CookStatus): Observable<AdminCook[]>;
  abstract adminCookAction(cookId: string, action: CookAction): Observable<void>;
  abstract adminUsers(status?: UserStatus): Observable<AdminUser[]>;
  abstract adminUserAction(userId: string, action: UserAction): Observable<void>;
  abstract adminOrders(filter?: {
    status?: OrderStatus;
    paymentStatus?: PaymentStatus;
  }): Observable<OrderDto[]>;
}
