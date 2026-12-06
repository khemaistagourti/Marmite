import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { APP_CONFIG } from './config';
import { AuthService } from './auth.service';
import { TokenStore } from './token-store';

/** Ajoute le jeton aux appels vers l'API et déconnecte si le serveur répond 401. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const base = inject(APP_CONFIG).apiBaseUrl.replace(/\/$/, '');
  const token = inject(TokenStore).token();
  const auth = inject(AuthService);

  if (!request.url.startsWith(base)) {
    return next(request);
  }

  const authorized = token
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authorized).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401 && token) {
        auth.logout();
      }
      return throwError(() => error);
    }),
  );
};
