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
      return 'Le serveur est injoignable pour le moment (il se réveille peut-être). Réessayez dans une minute.';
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
    // Statut 0 = le navigateur n'a pas pu joindre le serveur (réveil de l'hébergement gratuit,
    // coupure réseau) : le corps est alors une TypeError « Failed to fetch », à ne pas afficher.
    const body = (
      err.status !== 0 && typeof err.error === 'object' ? err.error : null
    ) as ErrorBody | null;
    const code = body?.code ?? body?.Code ?? `Http.${err.status}`;
    const message = body?.message ?? body?.Message ?? body?.title ?? defaultMessage(err.status);
    return new ApiError(code, message, err.status);
  }
  return new ApiError('Unknown', 'Une erreur inattendue est survenue.', 0);
}
