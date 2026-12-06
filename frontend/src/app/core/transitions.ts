import { CookAction, CookStatus, UserAction, UserStatus } from './models';

/**
 * Miroir des transitions du domaine (CookStatusTransitions, UserStatusTransitions — BR-104).
 * Sert uniquement à n'afficher que les boutons pertinents : le serveur reste l'autorité (BR-623).
 */
export const COOK_TRANSITIONS: Record<CookStatus, CookAction[]> = {
  PendingValidation: ['activate', 'reject'],
  Active: ['suspend', 'deactivate'],
  Suspended: ['activate', 'deactivate'],
  Rejected: [],
  Deactivated: [],
};

export const USER_TRANSITIONS: Record<UserStatus, UserAction[]> = {
  PendingVerification: ['activate', 'deactivate'],
  Active: ['suspend', 'deactivate'],
  Suspended: ['activate', 'deactivate'],
  Deactivated: [],
};

export const COOK_ACTION_TARGET: Record<CookAction, CookStatus> = {
  activate: 'Active',
  reject: 'Rejected',
  suspend: 'Suspended',
  deactivate: 'Deactivated',
};

export const USER_ACTION_TARGET: Record<UserAction, UserStatus> = {
  activate: 'Active',
  suspend: 'Suspended',
  deactivate: 'Deactivated',
};

export const ACTION_LABELS: Record<CookAction | UserAction, string> = {
  activate: 'Activer',
  reject: 'Rejeter',
  suspend: 'Suspendre',
  deactivate: 'Désactiver',
};
