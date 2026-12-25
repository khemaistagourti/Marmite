import { ApiError, toApiError } from './api-error';
import { formatDuration, formatPickupWindow, toLocalInput } from './format';
import { distanceKm } from './geo.service';
import { friendlyError } from './labels';
import { COOK_TRANSITIONS, USER_TRANSITIONS } from './transitions';
import { HttpErrorResponse } from '@angular/common/http';

describe('formatDuration', () => {
  it('formate minutes et secondes', () => {
    expect(formatDuration(0)).toBe('00:00');
    expect(formatDuration(30 * 60_000)).toBe('30:00');
    expect(formatDuration(65_000)).toBe('01:05');
  });

  it('ajoute les heures au-delà de 60 minutes', () => {
    expect(formatDuration(4 * 3_600_000)).toBe('4:00:00');
    expect(formatDuration(3_725_000)).toBe('1:02:05');
  });

  it('ne descend jamais sous zéro', () => {
    expect(formatDuration(-5000)).toBe('00:00');
  });
});

describe('toLocalInput', () => {
  it('produit une valeur datetime-local', () => {
    expect(toLocalInput(new Date(2026, 11, 6, 9, 5))).toBe('2026-12-06T09:05');
  });
});

describe('distanceKm', () => {
  it('vaut 0 pour un même point', () => {
    const p = { latitude: 48.85, longitude: 2.35 };
    expect(distanceKm(p, p)).toBeCloseTo(0, 5);
  });

  it('mesure Paris – Lyon à environ 392 km', () => {
    const paris = { latitude: 48.8566, longitude: 2.3522 };
    const lyon = { latitude: 45.764, longitude: 4.8357 };
    expect(distanceKm(paris, lyon)).toBeGreaterThan(385);
    expect(distanceKm(paris, lyon)).toBeLessThan(400);
  });
});

describe('erreurs', () => {
  it('normalise une réponse {Code, Message} du backend actuel', () => {
    const http = new HttpErrorResponse({
      status: 400,
      error: { Code: 'Order.InvalidStatus', Message: 'boom' },
    });
    const error = toApiError(http);
    expect(error.code).toBe('Order.InvalidStatus');
    expect(error.message).toBe('boom');
  });

  it('signale un serveur injoignable', () => {
    const error = toApiError(new HttpErrorResponse({ status: 0 }));
    expect(error.status).toBe(0);
    expect(error.message).toContain('injoignable');
  });

  it("n'affiche pas le message brut « Failed to fetch » du navigateur", () => {
    const error = toApiError(
      new HttpErrorResponse({ status: 0, error: new TypeError('Failed to fetch') }),
    );
    expect(error.message).not.toContain('Failed to fetch');
    expect(error.message).toContain('injoignable');
  });

  it('traduit les refus métier connus en français', () => {
    expect(friendlyError(new ApiError('Order.PaymentNotValidated', 'x'))).toContain('paiement');
    expect(friendlyError(new ApiError('Inconnu.Code', 'message serveur'))).toBe('message serveur');
  });
});

describe('transitions (miroir du domaine)', () => {
  it('suit CookStatusTransitions', () => {
    expect(COOK_TRANSITIONS['PendingValidation']).toEqual(['activate', 'reject']);
    expect(COOK_TRANSITIONS['Active']).toEqual(['suspend', 'deactivate']);
    expect(COOK_TRANSITIONS['Suspended']).toEqual(['activate', 'deactivate']);
    expect(COOK_TRANSITIONS['Rejected']).toEqual([]);
    expect(COOK_TRANSITIONS['Deactivated']).toEqual([]);
  });

  it('suit UserStatusTransitions', () => {
    expect(USER_TRANSITIONS['PendingVerification']).toEqual(['activate', 'deactivate']);
    expect(USER_TRANSITIONS['Active']).toEqual(['suspend', 'deactivate']);
    expect(USER_TRANSITIONS['Deactivated']).toEqual([]);
  });
});

describe('formatPickupWindow', () => {
  it('indique le jour quand le créneau tient dans la même journée', () => {
    const text = formatPickupWindow(new Date(2026, 11, 7, 12, 0), new Date(2026, 11, 7, 14, 30));
    expect(text).toMatch(/^le /);
    expect(text).toContain('12:00');
    expect(text).toContain('14:30');
  });

  it('indique les deux dates quand le créneau couvre plusieurs jours', () => {
    const text = formatPickupWindow(new Date(2026, 11, 6, 21, 11), new Date(2027, 0, 5, 21, 11));
    expect(text).toMatch(/^du .* au /);
    expect(text).not.toBe('du 21:11 au 21:11');
  });
});
