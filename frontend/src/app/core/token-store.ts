import { Injectable, signal } from '@angular/core';

/** Conserve le jeton d'accès courant (lu par l'intercepteur HTTP et par le mode démo). */
@Injectable({ providedIn: 'root' })
export class TokenStore {
  readonly token = signal<string | null>(null);
}
