import { HttpErrorResponse } from '@angular/common/http';

/** Erreur normalisée renvoyée par l'API ({ code, message }). */
export class ApiError extends Error {
  constructor(
    readonly code: string,
    message: string,
    readonly status = 400,
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

interface ErrorBody {
  code?: string;
  message?: string;
  Code?: string;
  Message?: string;
  title?: string;
}

function defaultMessage(status: number): string {
  switch (status) {
    case 0:
      return 'Le serveur est injoignable. Vérifiez votre connexion.';
    case 401:
      return 'Connexion requise.';
    case 403:
      return "Vous n'avez pas le droit d'effectuer cette action.";
    case 404:
      return 'Élément introuvable.';
    default:
      return status >= 500 ? 'Erreur du serveur. Réessayez plus tard.' : 'Requête refusée.';
  }
}

export function toApiError(err: unknown): ApiError {
  if (err instanceof ApiError) {
    return err;
  }
  if (err instanceof HttpErrorResponse) {
    const body = (typeof err.error === 'object' ? err.error : null) as ErrorBody | null;
    const code = body?.code ?? body?.Code ?? `Http.${err.status}`;
    const message = body?.message ?? body?.Message ?? body?.title ?? defaultMessage(err.status);
    return new ApiError(code, message, err.status);
  }
  return new ApiError('Unknown', 'Une erreur inattendue est survenue.', 0);
}
