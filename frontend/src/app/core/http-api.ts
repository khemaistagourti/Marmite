import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, retry, throwError, timer } from 'rxjs';
import { toApiError } from './api-error';
import { MarmiteApi } from './api';
import { APP_CONFIG } from './config';
import {
  AdminCook,
  AdminStats,
  AdminUser,
  AuthSession,
  AuthUser,
  CookAction,
  CookStatus,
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
  UserStatus,
} from './models';

type Params = Record<string, string | number | undefined>;

/** Implémentation réelle : appelle l'API ASP.NET Core de Marmite. */
@Injectable({ providedIn: 'root' })
export class HttpMarmiteApi extends MarmiteApi {
  private readonly http = inject(HttpClient);
  private readonly base = inject(APP_CONFIG).apiBaseUrl.replace(/\/$/, '');

  private url(path: string): string {
    return `${this.base}/api/${path}`;
  }

  private params(values?: Params): HttpParams {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(values ?? {})) {
      if (value !== undefined && value !== '') {
        params = params.set(key, String(value));
      }
    }
    return params;
  }

  private get<T>(path: string, params?: Params): Observable<T> {
    return this.http.get<T>(this.url(path), { params: this.params(params) }).pipe(
      // L'API gratuite s'endort : son réveil dure environ une minute. Les lectures (sans effet
      // de bord) sont donc retentées quelques fois quand le serveur est injoignable.
      retry({
        count: 4,
        delay: (e: unknown) =>
          e instanceof HttpErrorResponse && e.status === 0
            ? timer(10_000)
            : throwError(() => e),
      }),
      catchError((e) => throwError(() => toApiError(e))),
    );
  }

  private post<T>(path: string, body: unknown = {}): Observable<T> {
    return this.http
      .post<T>(this.url(path), body)
      .pipe(catchError((e) => throwError(() => toApiError(e))));
  }

  private action(path: string, body: unknown = {}): Observable<void> {
    return this.post<unknown>(path, body).pipe(map(() => undefined));
  }

  register(request: RegisterRequest): Observable<AuthSession> {
    return this.post('auth/register', request);
  }
  login(email: string, password: string): Observable<AuthSession> {
    return this.post('auth/login', { email, password });
  }
  me(): Observable<AuthUser> {
    return this.get('auth/me');
  }

  listOffers(query: OfferQuery): Observable<OfferSummary[]> {
    return this.get('offers', { ...query });
  }
  getOffer(offerId: string): Observable<OfferDetail> {
    return this.get(`offers/${offerId}`);
  }
  cookOffers(): Observable<OfferDetail[]> {
    return this.get('cook/offers');
  }
  createOffer(request: CreateOfferRequest): Observable<OfferDetail> {
    return this.post('cook/offers', request);
  }
  withdrawOffer(offerId: string): Observable<void> {
    return this.action(`cook/offers/${offerId}/withdraw`);
  }

  createOrder(offerId: string, quantity: number): Observable<OrderDto> {
    return this.post('orders', { offerId, quantity });
  }
  myOrders(): Observable<OrderDto[]> {
    return this.get('orders/mine');
  }
  getOrder(orderId: string): Observable<OrderDto> {
    return this.get(`orders/${orderId}`);
  }
  orderEvents(orderId: string): Observable<OrderEvent[]> {
    return this.get(`orders/${orderId}/events`);
  }
  payOrder(orderId: string, method: PaymentMethod): Observable<void> {
    return this.action(`orders/${orderId}/pay`, { method });
  }
  paymentProvider(): Observable<PaymentProvider> {
    return this.get<{ provider: PaymentProvider }>('payments/config').pipe(map((c) => c.provider));
  }
  startCheckout(orderId: string, method: PaymentMethod): Observable<string> {
    return this.post<{ url: string }>(`orders/${orderId}/checkout`, { method }).pipe(
      map((r) => r.url),
    );
  }
  cancelOrder(orderId: string): Observable<void> {
    return this.action(`orders/${orderId}/cancel`);
  }
  cookOrders(status?: OrderStatus): Observable<OrderDto[]> {
    return this.get('cook/orders', { status });
  }
  allocate(orderId: string, quantity: number): Observable<void> {
    return this.action(`orders/${orderId}/allocate`, { quantity });
  }
  confirm(orderId: string): Observable<void> {
    return this.action(`orders/${orderId}/confirm`);
  }
  markReady(orderId: string): Observable<void> {
    return this.action(`orders/${orderId}/ready`);
  }
  complete(orderId: string, pickupCode: string): Observable<void> {
    return this.action(`orders/${orderId}/complete`, { pickupCode });
  }

  adminStats(): Observable<AdminStats> {
    return this.get('admin/stats');
  }
  adminCooks(status?: CookStatus): Observable<AdminCook[]> {
    return this.get('admin/cooks', { status });
  }
  adminCookAction(cookId: string, action: CookAction): Observable<void> {
    return this.action(`admin/cooks/${cookId}/${action}`);
  }
  adminUsers(status?: UserStatus): Observable<AdminUser[]> {
    return this.get('admin/users', { status });
  }
  adminUserAction(userId: string, action: UserAction): Observable<void> {
    return this.action(`admin/users/${userId}/${action}`);
  }
  adminOrders(filter?: {
    status?: OrderStatus;
    paymentStatus?: PaymentStatus;
  }): Observable<OrderDto[]> {
    return this.get('admin/orders', { ...filter });
  }
}
