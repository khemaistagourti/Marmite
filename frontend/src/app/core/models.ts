// Types alignés sur docs/API-CONTRACT.md

export type Role = 'Customer' | 'Cook' | 'Admin';
export type UserStatus = 'PendingVerification' | 'Active' | 'Suspended' | 'Deactivated';
export type CookStatus = 'PendingValidation' | 'Active' | 'Suspended' | 'Rejected' | 'Deactivated';
export type ActivityType =
  | 'Restaurant'
  | 'Caterer'
  | 'Bakery'
  | 'Artisan'
  | 'HomeCook'
  | 'Producer'
  | 'Other';
export type MealType = 'MainDish' | 'Soup' | 'Salad' | 'Dessert' | 'Bakery' | 'Beverage';
export type ContainerType = 'FoodBox' | 'SoupContainer' | 'Cup' | 'Bag' | 'Other';
export type UtensilType = 'Fork' | 'Spoon' | 'Knife' | 'Napkin';
export type Allergen =
  | 'Gluten'
  | 'Crustaceans'
  | 'Eggs'
  | 'Fish'
  | 'Peanuts'
  | 'Soy'
  | 'Milk'
  | 'Nuts'
  | 'Celery'
  | 'Mustard'
  | 'Sesame'
  | 'Sulphites'
  | 'Lupin'
  | 'Molluscs';
export type OrderStatus =
  | 'Pending'
  | 'Confirmed'
  | 'ReadyForPickup'
  | 'Expired'
  | 'Completed'
  | 'Cancelled';
export type PaymentStatus = 'Initiated' | 'Validated' | 'Failed' | 'Refunded' | 'RequiresIntervention';
export type PaymentMethod = 'Card' | 'MealVoucher';
/** Mode de paiement actif côté serveur : simulé (`Fake`) ou page de paiement Stripe. */
export type PaymentProvider = 'Fake' | 'Stripe';

export interface AuthUser {
  id: string;
  email: string;
  displayName: string;
  role: Role;
  status: UserStatus;
  cookId?: string;
  cookStatus?: CookStatus;
}

export interface AuthSession {
  accessToken: string;
  expiresAt: string;
  user: AuthUser;
}

export interface CookProfileInput {
  businessName: string;
  activityType: ActivityType;
  address: string;
  latitude: number;
  longitude: number;
  registrationNumber?: string;
}

export interface RegisterRequest {
  email: string;
  password: string;
  displayName: string;
  role: 'Customer' | 'Cook';
  cook?: CookProfileInput;
}

export interface PickupPoint {
  label: string;
  address: string;
  latitude: number;
  longitude: number;
}

export interface PickupWindow {
  from: string;
  to: string;
}

export interface CookRef {
  id: string;
  businessName: string;
  activityType: ActivityType;
}

export interface OfferSummary {
  id: string;
  title: string;
  type: MealType;
  price: number;
  availableQuantity: number;
  cook: CookRef;
  pickupPoint: PickupPoint;
  pickupWindow: PickupWindow;
  allergens: Allergen[];
  distanceKm?: number;
}

export interface OfferDetail extends OfferSummary {
  description: string;
  storageInfo?: string;
  containers: ContainerType[];
  utensils: UtensilType[];
  withdrawn?: boolean;
}

export interface CreateOfferRequest {
  title: string;
  description: string;
  type: MealType;
  availableQuantity: number;
  price: number;
  allergens: Allergen[];
  storageInfo?: string;
  pickupPoint?: PickupPoint;
  pickupWindow: PickupWindow;
  containers: ContainerType[];
  utensils: UtensilType[];
}

export interface OfferQuery {
  latitude: number;
  longitude: number;
  radiusKm: number;
  type?: MealType;
  q?: string;
}

export interface OrderDto {
  id: string;
  status: OrderStatus;
  paymentStatus: PaymentStatus;
  quantity: number;
  allocatedQuantity: number;
  unitPrice: number;
  totalPrice: number;
  offer: { id: string; title: string; type: MealType };
  cook: { id: string; businessName: string };
  pickupPoint: PickupPoint;
  customer?: { displayName: string };
  pickupCode?: string;
  createdAt: string;
  readyForPickupAt?: string;
  normalWindowEndsAt?: string;
  expiredAt?: string;
  lateWindowEndsAt?: string;
  refundedAt?: string;
  serverTime: string;
}

export interface OrderEvent {
  type: string;
  at: string;
  actor: string;
}

export interface AdminCook {
  id: string;
  userId: string;
  businessName: string;
  activityType: ActivityType;
  address: string;
  registrationNumber?: string;
  status: CookStatus;
  createdAt: string;
}

export interface AdminUser {
  id: string;
  email: string;
  displayName: string;
  role: Role;
  status: UserStatus;
  createdAt: string;
}

export type CookAction = 'activate' | 'reject' | 'suspend' | 'deactivate';
export type UserAction = 'activate' | 'suspend' | 'deactivate';

/** Chiffres clés affichés dans le tableau de bord administrateur. */
export interface AdminStats {
  generatedAt: string;
  users: {
    total: number;
    last7Days: number;
    latestAt: string | null;
    byRole: Record<string, number>;
    byStatus: Record<string, number>;
  };
  cooks: { total: number; byStatus: Record<string, number> };
  offers: {
    total: number;
    active: number;
    withdrawn: number;
    last7Days: number;
    latestAt: string | null;
  };
  orders: {
    total: number;
    last7Days: number;
    byStatus: Record<string, number>;
    byPaymentStatus: Record<string, number>;
  };
}
