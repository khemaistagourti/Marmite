# Marmite — Contrat d'API v1 (cible)

> Ce document décrit l'API **que le frontend Angular attend**. Il est aligné sur `BUSINESS-RULES.md`.
> Le backend actuel n'en implémente qu'une partie : voir `BACKEND-PLAN.md` pour les écarts.
> Le frontend peut tourner **sans backend** grâce au mode démo (`environment.useMock = true`), qui implémente ce même contrat en mémoire.

## Conventions

- JSON en `camelCase`. Énumérations sérialisées en **chaînes** (`JsonStringEnumConverter`).
- Dates en ISO 8601 UTC. Montants en euros (`decimal`).
- Authentification : `Authorization: Bearer <JWT>`. Claims : `sub` (userId), `role` (`Customer` | `Cook` | `Admin`), `cookId` (si `Cook`).
- Erreurs : `{ "code": "Order.InvalidStatus", "message": "…" }` (format déjà utilisé par le backend).
  - `401` non authentifié · `403` rôle ou statut insuffisant (BR-023) · `404` introuvable · `400` règle métier refusée · `409` conflit de concurrence (BR-711).
- **Le serveur est l'autorité** (BR-012, BR-439) : le frontend n'applique aucune règle de délai ; il affiche `serverTime` et les échéances fournies.

## Énumérations

| Nom | Valeurs |
|---|---|
| `Role` | `Customer`, `Cook`, `Admin` |
| `UserStatus` | `PendingVerification`, `Active`, `Suspended`, `Deactivated` |
| `CookStatus` | `PendingValidation`, `Active`, `Suspended`, `Rejected`, `Deactivated` |
| `ActivityType` | `Restaurant`, `Caterer`, `Bakery`, `Artisan`, `HomeCook`, `Producer`, `Other` (BR-005) |
| `MealType` | `MainDish`, `Soup`, `Salad`, `Dessert`, `Bakery`, `Beverage` |
| `ContainerType` | `FoodBox`, `SoupContainer`, `Cup`, `Bag`, `Other` |
| `UtensilType` | `Fork`, `Spoon`, `Knife`, `Napkin` |
| `Allergen` | `Gluten`, `Crustaceans`, `Eggs`, `Fish`, `Peanuts`, `Soy`, `Milk`, `Nuts`, `Celery`, `Mustard`, `Sesame`, `Sulphites`, `Lupin`, `Molluscs` |
| `OrderStatus` | `Pending`, `Confirmed`, `ReadyForPickup`, `Expired`, `Completed`, `Cancelled` |
| `PaymentStatus` | `Initiated`, `Validated`, `Failed`, `Refunded`, `RequiresIntervention` |
| `PaymentMethod` | `Card`, `MealVoucher` (BR-520, BR-521) |

## Authentification

| Méthode | Route | Rôle | Corps → Réponse |
|---|---|---|---|
| POST | `/api/auth/register` | public | `RegisterRequest` → `201 AuthSession` |
| POST | `/api/auth/login` | public | `{ email, password }` → `AuthSession` |
| GET | `/api/auth/me` | connecté | → `AuthUser` |

```ts
RegisterRequest { email, password, displayName, role: 'Customer' | 'Cook',
                  cook?: { businessName, activityType, address, latitude, longitude, registrationNumber? } }
AuthUser        { id, email, displayName, role, status, cookId?, cookStatus? }
AuthSession     { accessToken, expiresAt, user: AuthUser }
```

Décision v1 : un `Customer` est `Active` dès l'inscription ; un `Cook` a un compte `Active` mais un profil vendeur `PendingValidation` tant que l'administrateur ne l'a pas validé (BR-101, BR-102). L'administrateur est créé par seed.

## Offres

| Méthode | Route | Rôle | Description |
|---|---|---|---|
| GET | `/api/offers?latitude&longitude&radiusKm=5&type&q` | public | Offres **locales** triées par distance (BR-231/232). `latitude`/`longitude` obligatoires (`Offers.LocationRequired`). Exclut les vendeurs non `Active` et les offres sans quantité (BR-103, BR-207). |
| GET | `/api/offers/{offerId}` | public | `OfferDetail` |
| GET | `/api/cook/offers` | `Cook` | Offres du vendeur connecté |
| POST | `/api/cook/offers` | `Cook` (Active) | Crée une offre. `403 Cook.NotAuthorized` si vendeur non actif (BR-103). `400 Offer.MissingSafetyRequirements` si contenant obligatoire manquant (BR-112, BR-251). |
| POST | `/api/cook/offers/{offerId}/withdraw` | `Cook` | Retire l'offre (BR-671). Les commandes engagées ne sont pas modifiées. |

```ts
PickupPoint     { label, address, latitude, longitude }
OfferSummary    { id, title, type, price, availableQuantity, cook: { id, businessName, activityType },
                  pickupPoint, pickupWindow: { from, to }, allergens: Allergen[], distanceKm? }
OfferDetail     = OfferSummary & { description, storageInfo?, containers: ContainerType[], utensils: UtensilType[] }
CreateOfferRequest { title, description, type, availableQuantity, price, allergens, storageInfo?,
                     pickupPoint?, pickupWindow: { from, to }, containers, utensils }
```

## Commandes

| Méthode | Route | Rôle | Description |
|---|---|---|---|
| POST | `/api/orders` | `Customer` | `{ offerId, quantity }` → `201 OrderDto` (statut `Pending`, paiement `Initiated`, code de retrait généré — BR-301, BR-401) |
| GET | `/api/orders/mine` | `Customer` | Mes commandes |
| GET | `/api/orders/{orderId}` | propriétaire / vendeur concerné / admin | `OrderDto`. `pickupCode` **uniquement pour le client propriétaire** (BR-403). |
| GET | `/api/orders/{orderId}/events` | idem | Journal `OrderEvent[]` (BR-602) |
| POST | `/api/orders/{orderId}/pay` | `Customer` propriétaire | `{ method }` → `OrderDto`. **Paiement simulé en v1** (refusé avec `Payment.UseCheckout` quand Stripe est actif) ; branchable sur un PSP (BR-010). |
| POST | `/api/orders/{orderId}/checkout` | `Customer` propriétaire | `{ method: "Card" }` → `{ url }` : page de paiement sécurisée du prestataire (rediriger le client). Disponible seulement avec `Payments__Provider=Stripe` ; retour sur `/orders/{id}?payment=success\|cancelled`. Le paiement n'est validé que par le webhook (BR-524). |
| GET | `/api/payments/config` | public | `{ provider: "Fake" \| "Stripe" }` : le front sait s'il faut rediriger. |
| POST | `/api/payments/stripe/webhook` | signature Stripe (pas de jeton) | Confirmation de paiement : `400` si la signature est absente, fausse ou trop ancienne ; `200` sinon (idempotent, BR-524). |
| POST | `/api/orders/{orderId}/cancel` | client ou vendeur | Autorisé en `Pending`/`Confirmed` ; libère la quantité et rembourse si payé (BR-541, BR-542). Refusé ensuite (BR-437). |
| GET | `/api/cook/orders?status` | `Cook` | Commandes du vendeur |
| POST | `/api/orders/{orderId}/allocate` | `Cook` concerné | `{ quantity }` (BR-304..306) |
| POST | `/api/orders/{orderId}/confirm` | `Cook` concerné | Exige allocation complète (BR-320/321) |
| POST | `/api/orders/{orderId}/ready` | `Cook` concerné | `Confirmed → ReadyForPickup` (BR-340..343) |
| POST | `/api/orders/{orderId}/complete` | `Cook` concerné | `{ pickupCode }` : code, statut (`ReadyForPickup` ou `Expired` < 4 h), paiement validé (BR-403, BR-421, BR-501) |

```ts
OrderDto { id, status, paymentStatus, quantity, allocatedQuantity, unitPrice, totalPrice,
           offer: { id, title, type }, cook: { id, businessName }, pickupPoint,
           customer?: { displayName },            // vue vendeur / admin
           pickupCode?,                           // vue client propriétaire uniquement
           createdAt, readyForPickupAt?, normalWindowEndsAt?, expiredAt?, lateWindowEndsAt?, refundedAt?,
           serverTime }                           // horloge serveur pour les comptes à rebours
OrderEvent { type, at, actor }
```

**Expiration (BR-430..436).** Un service d'arrière-plan passe `ReadyForPickup → Expired` après 30 min ; une remise reste possible 4 h après `expiredAt`. Au-delà : `Order.PickupWindowExpired`. Le droit au paiement du vendeur est conservé (BR-437/438).

## Administration (`Admin`)

| Méthode | Route | Description |
|---|---|---|
| GET | `/api/admin/cooks?status` | `AdminCook[]` |
| POST | `/api/admin/cooks/{cookId}/activate` · `reject` · `suspend` · `deactivate` | Transitions contrôlées (BR-104) |
| GET | `/api/admin/users?status` | `AdminUser[]` |
| POST | `/api/admin/users/{userId}/activate` · `suspend` · `deactivate` | BR-024/025 |
| GET | `/api/admin/orders?status&paymentStatus` | Supervision (BR-600) |

```ts
AdminCook { id, userId, businessName, activityType, address, registrationNumber?, status, createdAt }
AdminUser { id, email, displayName, role, status, createdAt }
```

Une suspension **ne supprime aucun historique** (BR-106).

## Santé

`GET /api/health` (déjà présent).
