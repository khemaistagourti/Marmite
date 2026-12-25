import { ApiError } from './api-error';
import {
  ActivityType,
  Allergen,
  ContainerType,
  CookStatus,
  MealType,
  OrderStatus,
  PaymentMethod,
  PaymentStatus,
  Role,
  UserStatus,
  UtensilType,
} from './models';

export type Tone = 'ok' | 'warn' | 'bad' | 'info' | 'neutral';

export function keysOf<T extends string>(record: Record<T, string>): T[] {
  return Object.keys(record) as T[];
}

export const ROLE_LABELS: Record<Role, string> = {
  Customer: 'Client',
  Cook: 'Vendeur',
  Admin: 'Administrateur',
};

export const USER_STATUS_LABELS: Record<UserStatus, string> = {
  PendingVerification: 'Vérification en cours',
  Active: 'Actif',
  Suspended: 'Suspendu',
  Deactivated: 'Désactivé',
};

export const COOK_STATUS_LABELS: Record<CookStatus, string> = {
  PendingValidation: 'Validation en cours',
  Active: 'Actif',
  Suspended: 'Suspendu',
  Rejected: 'Rejeté',
  Deactivated: 'Désactivé',
};

export const ACTIVITY_LABELS: Record<ActivityType, string> = {
  Restaurant: 'Restaurant',
  Caterer: 'Traiteur',
  Bakery: 'Boulangerie / pâtisserie',
  Artisan: 'Artisan alimentaire',
  HomeCook: 'Cuisinier',
  Producer: 'Producteur',
  Other: 'Autre',
};

export const MEAL_TYPE_LABELS: Record<MealType, string> = {
  MainDish: 'Plat',
  Soup: 'Soupe',
  Salad: 'Salade',
  Dessert: 'Dessert',
  Bakery: 'Boulangerie',
  Beverage: 'Boisson',
};

export const CONTAINER_LABELS: Record<ContainerType, string> = {
  FoodBox: 'Boîte repas',
  SoupContainer: 'Contenant à soupe',
  Cup: 'Gobelet',
  Bag: 'Sachet',
  Other: 'Autre contenant',
};

export const UTENSIL_LABELS: Record<UtensilType, string> = {
  Fork: 'Fourchette',
  Spoon: 'Cuillère',
  Knife: 'Couteau',
  Napkin: 'Serviette',
};

export const ALLERGEN_LABELS: Record<Allergen, string> = {
  Gluten: 'Gluten',
  Crustaceans: 'Crustacés',
  Eggs: 'Œufs',
  Fish: 'Poisson',
  Peanuts: 'Arachides',
  Soy: 'Soja',
  Milk: 'Lait',
  Nuts: 'Fruits à coque',
  Celery: 'Céleri',
  Mustard: 'Moutarde',
  Sesame: 'Sésame',
  Sulphites: 'Sulfites',
  Lupin: 'Lupin',
  Molluscs: 'Mollusques',
};

export const ORDER_STATUS_LABELS: Record<OrderStatus, string> = {
  Pending: 'En attente',
  Confirmed: 'Confirmée',
  ReadyForPickup: 'Prête à récupérer',
  Expired: 'Délai dépassé',
  Completed: 'Remise effectuée',
  Cancelled: 'Annulée',
};

export const PAYMENT_STATUS_LABELS: Record<PaymentStatus, string> = {
  Initiated: 'À payer',
  Validated: 'Payée',
  Failed: 'Paiement échoué',
  Refunded: 'Remboursée',
  RequiresIntervention: 'Intervention requise',
};

export const PAYMENT_METHOD_LABELS: Record<PaymentMethod, string> = {
  Card: 'Carte bancaire',
  MealVoucher: 'Carte / titre restaurant',
};

/** Libellés des événements du journal de commande (BR-602). */
export const EVENT_LABELS: Record<string, string> = {
  OrderCreated: 'Commande créée',
  LineAllocated: 'Quantité allouée',
  OrderConfirmed: 'Commande confirmée',
  OrderReadyForPickup: 'Commande prête à récupérer',
  OrderExpired: 'Délai de 30 minutes dépassé',
  OrderCompleted: 'Remise effectuée',
  OrderCancelled: 'Commande annulée',
  PaymentValidated: 'Paiement validé',
  PaymentRefunded: 'Paiement remboursé',
  PaymentRequiresIntervention: 'Paiement à vérifier',
};

const ORDER_TONES: Record<OrderStatus, Tone> = {
  Pending: 'warn',
  Confirmed: 'info',
  ReadyForPickup: 'ok',
  Expired: 'bad',
  Completed: 'ok',
  Cancelled: 'neutral',
};

const PAYMENT_TONES: Record<PaymentStatus, Tone> = {
  Initiated: 'warn',
  Validated: 'ok',
  Failed: 'bad',
  Refunded: 'info',
  RequiresIntervention: 'bad',
};

const ACCOUNT_TONES: Record<string, Tone> = {
  PendingVerification: 'warn',
  PendingValidation: 'warn',
  Active: 'ok',
  Suspended: 'bad',
  Rejected: 'bad',
  Deactivated: 'neutral',
};

export type BadgeKind = 'order' | 'payment' | 'cook' | 'user';

export function badgeLabel(kind: BadgeKind, value: string): string {
  const table: Record<BadgeKind, Record<string, string>> = {
    order: ORDER_STATUS_LABELS,
    payment: PAYMENT_STATUS_LABELS,
    cook: COOK_STATUS_LABELS,
    user: USER_STATUS_LABELS,
  };
  return table[kind][value] ?? value;
}

export function badgeTone(kind: BadgeKind, value: string): Tone {
  if (kind === 'order') {
    return ORDER_TONES[value as OrderStatus] ?? 'neutral';
  }
  if (kind === 'payment') {
    return PAYMENT_TONES[value as PaymentStatus] ?? 'neutral';
  }
  return ACCOUNT_TONES[value] ?? 'neutral';
}

/** Messages lisibles pour les refus métier renvoyés par le serveur. */
const ERROR_MESSAGES: Record<string, string> = {
  'Auth.InvalidCredentials': 'E-mail ou mot de passe incorrect.',
  'Auth.EmailAlreadyUsed': 'Un compte existe déjà avec cet e-mail.',
  'Auth.WeakPassword': 'Le mot de passe doit contenir au moins 8 caractères.',
  'Auth.AccountDeactivated': 'Ce compte a été désactivé.',
  'Auth.CookDetailsRequired': 'Les informations du commerce sont obligatoires pour un vendeur.',
  'Offers.LocationRequired': 'Indiquez votre position pour voir les offres autour de vous.',
  'Offer.NotFound': 'Cette offre n’existe plus.',
  'Offer.MissingSafetyRequirements':
    'Un contenant adapté est obligatoire pour ce type de repas (sécurité alimentaire).',
  'Offer.InvalidInput': 'Vérifiez les informations de l’offre.',
  'Cook.NotAuthorized':
    'Ce vendeur n’est pas (ou plus) autorisé à vendre : validation en cours ou compte suspendu.',
  'User.NotActive': 'Votre compte ne permet pas cette opération pour le moment.',
  'MealOffer.InsufficientQuantity': 'La quantité demandée dépasse la disponibilité.',
  'MealOffer.InvalidQuantity': 'La quantité doit être supérieure à zéro.',
  'Order.NotFound': 'Commande introuvable.',
  'Order.InvalidStatus': 'Cette action n’est pas possible dans l’état actuel de la commande.',
  'Order.LineNotFullyAllocated': 'La commande doit être entièrement allouée avant confirmation.',
  'Order.PaymentNotValidated': 'Le paiement n’est pas validé : la remise est impossible.',
  'Order.InvalidPaymentStatus': 'Le paiement ne peut pas être modifié dans son état actuel.',
  'Order.InvalidPickupCode': 'Code de retrait invalide.',
  'Order.PickupWindowExpired':
    'La fenêtre de récupération est dépassée : la commande n’est plus récupérable.',
  'Order.CannotCancel': 'Une commande prête ne peut plus être annulée.',
  'OrderLine.AllocationExceedsQuantity': 'L’allocation dépasse la quantité demandée.',
  'OrderLine.InvalidAllocationQuantity': 'La quantité allouée doit être supérieure à zéro.',
  'Cook.InvalidStatusTransition': 'Cette transition de statut n’est pas autorisée.',
  'User.InvalidStatusTransition': 'Cette transition de statut n’est pas autorisée.',
  'Auth.Forbidden': 'Vous n’avez pas le droit d’effectuer cette action.',
  'Auth.Unauthorized': 'Connexion requise.',
};

export function friendlyError(error: unknown): string {
  if (error instanceof ApiError) {
    return ERROR_MESSAGES[error.code] ?? error.message;
  }
  return 'Une erreur inattendue est survenue.';
}
