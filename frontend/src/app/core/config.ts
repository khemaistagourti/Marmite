import { InjectionToken } from '@angular/core';

export interface AppConfig {
  /** URL de base de l'API Marmite (sans slash final). */
  apiBaseUrl: string;
  /** Mode démo : données fictives en mémoire, aucune API nécessaire. */
  useMock: boolean;
}

export const DEFAULT_CONFIG: AppConfig = {
  apiBaseUrl: 'http://localhost:5034',
  useMock: true,
};

export const APP_CONFIG = new InjectionToken<AppConfig>('APP_CONFIG');

/** Rayon local de référence (BR-231). Doit pouvoir évoluer (BR-234). */
export const LOCAL_RADIUS_KM = 5;

/**
 * Recherche « autour de moi » : de 1 à 10 km, 10 km par défaut pendant le lancement
 * (peu de vendeurs au départ). L'API garde 5 km comme règle de référence (BR-231) et
 * plafonne à la valeur configurée (BR-234).
 */
export const SEARCH_RADII_KM = [1, 2, 3, 5, 10];
export const DEFAULT_SEARCH_RADIUS_KM = 10;
