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
