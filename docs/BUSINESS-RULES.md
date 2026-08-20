# Marmite — Business Rules

> Document vivant.
>
> Toute règle métier validée doit être ajoutée ici avant ou pendant son implémentation.
> Une règle modifiée doit également entraîner la révision des tests concernés.

---

## 1. Principes généraux

### BR-001 — Le métier prime sur la technique

L'architecture technique ne doit pas imposer de règles métier.

Les règles métier doivent rester indépendantes de PostgreSQL, Docker, HTTP, Stripe, ou de tout autre fournisseur technique.

### BR-002 — Les règles validées doivent être testables

Toute règle métier importante doit pouvoir être exprimée sous forme de test automatisé.

### BR-003 — Les règles métier peuvent évoluer

Une règle peut être ajoutée, modifiée ou supprimée après discussion et validation.

Lorsqu'une règle évolue, le code et les tests concernés doivent être mis à jour.

---

# 2. Acteurs

Marmite distingue notamment :

- le client ;
- le cuisinier ;
- la plateforme ;
- les services de paiement ;
- les éventuels administrateurs ou opérateurs de la plateforme.

---

# 3. Cuisinier

## BR-101 — Un cuisinier doit être identifié

Chaque cuisinier possède une identité propre dans le système.

L'identité technique ne doit pas être confondue avec celle d'un client, d'une commande ou d'un repas.

## BR-102 — Un cuisinier possède un statut

Un cuisinier ne peut pas être considéré comme disponible uniquement parce que son compte existe.

Son statut détermine notamment s'il peut exercer son activité sur la plateforme.

## BR-103 — Un cuisinier non autorisé ne doit pas pouvoir vendre

Un cuisinier dont le statut ne permet pas l'activité ne doit pas pouvoir accepter de nouvelles commandes.

## BR-104 — La sécurité sanitaire est une priorité

Les règles permettant de protéger le client contre les risques sanitaires doivent être considérées comme des règles métier essentielles.

Elles ne doivent pas être contournables simplement pour faciliter un parcours utilisateur.

---

# 4. Préparation et remise du repas

## BR-201 — Un repas doit pouvoir être remis dans des conditions adaptées

Le cuisinier doit disposer du matériel nécessaire à la remise du repas au client.

## BR-202 — Contenant obligatoire

Lorsqu'un repas nécessite un contenant ou une assiette pour être remis au client, le cuisinier doit disposer d'un contenant adapté.

Un cuisinier ne doit pas pouvoir valider une remise s'il a préparé le repas mais ne dispose pas du contenant nécessaire.

Le contenant peut notamment être :

- une assiette ;
- un contenant alimentaire ;
- un contenant jetable ;
- ou une autre solution conforme aux règles applicables.

> Cette règle devra être précisée avec les contraintes sanitaires et réglementaires du marché ciblé.

## BR-203 — La préparation seule ne suffit pas

L'état « repas préparé » ne signifie pas automatiquement que le repas peut être remis au client.

La remise doit respecter toutes les conditions nécessaires.

---

# 5. Commande

## BR-301 — Une commande possède un cycle de vie

Une commande ne doit pas être représentée uniquement par un booléen payé/non payé.

Elle possède différents états correspondant à son cycle de vie.

## BR-302 — Une commande doit être traçable

Les événements importants d'une commande doivent pouvoir être retracés.

Exemples :

- création ;
- paiement ;
- acceptation ;
- préparation ;
- disponibilité ;
- validation ;
- remise ;
- annulation ;
- remboursement ;
- litige éventuel.

---
## BR-303 — Une commande ne peut pas contenir plus de portions réellement disponibles

La quantité demandée par le client représente la quantité souhaitée.

La quantité réellement affectée à une commande dépend des portions disponibles.

Si le client demande une quantité supérieure au nombre de portions disponibles, seules les portions réellement disponibles peuvent être affectées à la commande.

Exemple :

- le client demande 3 portions ;
- seulement 2 portions sont disponibles ;
- 2 portions peuvent être affectées à la commande ;
- la commande ne doit pas être considérée comme prête à être remise tant que la quantité attendue n'est pas satisfaite.

Une commande partiellement satisfaite ne doit donc pas pouvoir être considérée comme `ReadyForPickup`.
# 6. Paiement

## BR-401 — Le paiement est effectué avant la remise

Le client doit avoir effectué le paiement avant de se présenter au cuisinier pour récupérer son repas.

## BR-402 — La validation du code confirme l'autorisation de remise

Le client présente un code de validation au cuisinier.

La validation du code permet de vérifier que la remise du repas est autorisée.

## BR-403 — Le cuisinier ne doit pas accepter un code invalide

Un code invalide, expiré, déjà utilisé ou associé à une commande non éligible à la remise ne doit pas permettre la remise du repas.

## BR-404 — Un code de remise doit être à usage contrôlé

Une même autorisation de remise ne doit pas pouvoir être utilisée plusieurs fois pour récupérer plusieurs fois le même repas.

---

# 7. Moyens de paiement

## BR-501 — Carte bancaire

Marmite doit pouvoir accepter un paiement par carte bancaire.

## BR-502 — Carte restaurant

Marmite doit prévoir la possibilité d'accepter un paiement par carte restaurant lorsque le moyen de paiement et le cadre réglementaire le permettent.

Le paiement doit rester entièrement informatisé.

Aucun ticket papier ne doit être nécessaire au fonctionnement normal du parcours.

## BR-503 — Le moyen de paiement ne change pas le processus de remise

Quel que soit le moyen de paiement utilisé, le cuisinier doit pouvoir vérifier l'autorisation de remise selon le même principe métier.

Le paiement étant effectué avant la présentation au cuisinier, celui-ci ne doit pas avoir à encaisser le client au moment de la remise.

---

# 8. Traçabilité

## BR-601 — Les opérations importantes doivent être traçables

Marmite doit conserver les informations nécessaires permettant de comprendre ce qui s'est passé lors d'une commande.

## BR-602 — Les événements critiques ne doivent pas être silencieux

Les opérations ayant un impact financier, sanitaire ou opérationnel important doivent laisser une trace exploitable.

---

# 9. Sécurité

## BR-701 — La sécurité ne doit pas dépendre du client

Les contrôles critiques doivent être effectués côté serveur.

## BR-702 — Une validation côté interface ne constitue pas une validation métier

Le fait qu'une application cliente affiche une action comme autorisée ne signifie pas que l'opération est réellement autorisée.

Le serveur doit appliquer les règles métier.

---

# 10. Évolution des règles

## BR-801 — Toute nouvelle règle validée doit être documentée

Lorsqu'une nouvelle règle métier est validée, elle doit être ajoutée à ce document.

## BR-802 — Une modification de règle doit être explicitement décidée

Une règle existante ne doit pas être modifiée uniquement pour résoudre un problème technique.

La modification doit être discutée et validée.

## BR-803 — Les tests doivent suivre les règles

Lorsqu'une règle métier change, les tests correspondants doivent être créés, modifiés ou supprimés.

---

# 11. Règles à préciser

Cette section contient les sujets identifiés mais qui nécessitent encore une décision métier.

- Conditions exactes d'éligibilité d'un cuisinier.
- Vérifications sanitaires nécessaires.
- Documents éventuellement nécessaires pour un cuisinier.
- Conditions permettant de passer de `PendingValidation` à `Active`.
- Conditions exactes de suspension.
- Gestion des annulations.
- Gestion des remboursements.
- Gestion des repas non récupérés.
- Durée de validité d'une commande.
- Durée de validité d'un code de remise.
- Gestion d'un code déjà utilisé.
- Gestion des litiges.
- Système de notation et réputation.
- Quantité maximale de repas qu'un cuisinier peut préparer.
- Gestion des disponibilités.
- Gestion des allergies et informations alimentaires.
- Gestion des incidents sanitaires.
- Conditions exactes d'utilisation de la carte restaurant.
- Commissions de la plateforme.
- Gestion des frais.
- Gestion fiscale et obligations réglementaires.