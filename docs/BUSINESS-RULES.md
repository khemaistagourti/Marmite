# Marmite — Business Rules

> Document vivant.
>
> Toute règle métier validée doit être ajoutée ici avant ou pendant son implémentation.
> Une règle modifiée doit également entraîner la révision des tests concernés.

---

# 1. Principes généraux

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

## BR-204 — Une offre de repas possède une quantité disponible

Une offre de repas possède une quantité de portions disponibles.

Cette quantité représente les portions qui peuvent encore être affectées à des commandes.

La quantité disponible doit être strictement positive lors de la création d'une offre.

## BR-205 — Une réservation réduit la quantité disponible

Lorsqu'une ou plusieurs portions sont réservées sur une offre de repas, la quantité disponible est diminuée de la quantité réservée.

La quantité disponible ne doit jamais devenir négative.

## BR-206 — Une réservation supérieure à la disponibilité doit être refusée

Une quantité supérieure à la quantité actuellement disponible ne peut pas être réservée.

Une réservation refusée ne doit pas modifier la quantité disponible.

---

# 5. Commande

## BR-301 — Une commande possède un cycle de vie

Une commande ne doit pas être représentée uniquement par un booléen payé/non payé.

Elle possède différents états correspondant à son cycle de vie.

Les états actuellement définis sont :

- `Pending` ;
- `Confirmed` ;
- `ReadyForPickup` ;
- `Completed`.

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

## BR-304 — Une ligne de commande possède une quantité demandée

Chaque ligne de commande possède une quantité demandée.

Cette quantité représente le nombre de portions souhaitées par le client.

La quantité demandée doit être strictement supérieure à zéro.

## BR-305 — Une ligne de commande possède une quantité allouée

Chaque ligne de commande conserve la quantité de portions qui lui ont effectivement été allouées.

Lors de sa création, la quantité allouée est égale à zéro.

## BR-306 — Une allocation peut être partielle

Une ligne de commande peut être partiellement allouée.

Une allocation partielle ne rend pas automatiquement la commande prête à être remise.

Exemple :

- quantité demandée : 3 ;
- quantité allouée : 1 ;
- la ligne est partiellement satisfaite ;
- la commande reste `Pending`.

## BR-307 — Une allocation ne peut pas dépasser la quantité demandée

La quantité totale allouée à une ligne de commande ne doit jamais dépasser la quantité demandée.

Toute allocation qui ferait dépasser cette quantité doit être refusée.

Une allocation refusée ne doit pas modifier la quantité déjà allouée.

## BR-308 — Une allocation doit être strictement positive

Une allocation de zéro ou une quantité négative doit être refusée.

Une allocation refusée ne doit pas modifier la quantité déjà allouée.

## BR-309 — Une ligne est entièrement allouée lorsque les quantités correspondent

Une ligne de commande est considérée comme entièrement allouée lorsque :

`AllocatedQuantity == Quantity`.

Une ligne partiellement ou non allouée n'est pas considérée comme entièrement allouée.

## BR-310 — Une commande créée est en attente

Lorsqu'une commande est créée, son statut initial est `Pending`.

Une commande nouvellement créée ne doit pas être considérée comme confirmée.

## BR-311 — Une commande ne peut être confirmée que si toutes ses quantités sont allouées

Une commande `Pending` ne peut passer à `Confirmed` que lorsque toutes les quantités demandées ont été entièrement allouées.

Si une ligne de commande n'est pas entièrement allouée, la confirmation doit être refusée.

## BR-312 — Une confirmation réussie fait passer la commande à `Confirmed`

Lorsqu'une commande `Pending` est entièrement allouée et que la confirmation réussit, son statut devient `Confirmed`.

## BR-313 — Une commande déjà confirmée ne peut pas être reconfirmée

Une commande ne peut être confirmée que lorsqu'elle est dans l'état `Pending`.

Toute tentative de confirmation depuis un autre état doit être refusée.

## BR-314 — Une commande ne peut être prête à récupérer qu'après confirmation

Une commande ne peut passer à `ReadyForPickup` que depuis l'état `Confirmed`.

Une commande `Pending` ne peut pas être directement considérée comme `ReadyForPickup`.

## BR-315 — Une commande partiellement allouée ne peut pas être prête à récupérer

Une commande dont les quantités demandées ne sont pas entièrement allouées ne peut pas passer à `ReadyForPickup`.

La préparation ou la disponibilité physique d'un repas ne suffit pas à satisfaire cette règle.

## BR-316 — Le passage à `ReadyForPickup` est explicite

Le statut `ReadyForPickup` doit résulter d'une transition métier explicite.

Le simple fait qu'une commande soit confirmée ne doit pas automatiquement modifier son statut.

## BR-317 — Une commande doit être confirmée avant d'être prête à récupérer

La transition valide du cycle de commande est :

`Pending → Confirmed → ReadyForPickup`.

Une transition directe :

`Pending → ReadyForPickup`

n'est pas autorisée.

## BR-318 — Une commande prête à récupérer doit pouvoir être identifiée

Lorsqu'une commande est prête à être récupérée, son état doit permettre au système et au cuisinier de savoir qu'elle peut entrer dans le parcours de remise.

---

# 6. Code de remise

## BR-401 — Une commande possède un code de remise

Une commande possède un code permettant d'identifier l'autorisation de remise au client.

Le code est généré lors de la création de la commande.

## BR-402 — Le code de remise doit être présenté lors de la récupération

Le client présente un code de validation au cuisinier.

La validation du code permet de vérifier que la remise du repas est autorisée.

## BR-403 — Le code de remise ne constitue pas à lui seul une autorisation

La possession d'un code ne doit pas suffire à autoriser la remise.

Le système doit également vérifier que la commande est dans un état permettant la remise.

## BR-404 — Un code invalide ne doit pas permettre la remise

Un code invalide, inexistant, expiré, déjà utilisé ou associé à une commande non éligible à la remise ne doit pas permettre la remise du repas.

## BR-405 — Un code de remise doit être à usage contrôlé

Une même autorisation de remise ne doit pas pouvoir être utilisée plusieurs fois pour récupérer plusieurs fois le même repas.

---

# 7. Paiement

## BR-501 — Le paiement est effectué avant la remise

Le client doit avoir effectué le paiement avant de se présenter au cuisinier pour récupérer son repas.

## BR-502 — La validation du code confirme l'autorisation de remise

Le client présente un code de validation au cuisinier.

La validation du code permet de vérifier que la remise du repas est autorisée.

## BR-503 — Le cuisinier ne doit pas accepter un paiement non autorisé

Une commande dont le paiement n'est pas valide ne doit pas pouvoir être remise au client.

## BR-504 — Une commande non éligible ne doit pas pouvoir être remise

Même si un paiement a été effectué, une commande qui n'est pas dans un état autorisant la remise ne doit pas pouvoir être remise.

---

# 8. Moyens de paiement

## BR-601 — Carte bancaire

Marmite doit pouvoir accepter un paiement par carte bancaire.

## BR-602 — Carte restaurant

Marmite doit prévoir la possibilité d'accepter un paiement par carte restaurant lorsque le moyen de paiement et le cadre réglementaire le permettent.

Le paiement doit rester entièrement informatisé.

Aucun ticket papier ne doit être nécessaire au fonctionnement normal du parcours.

## BR-603 — Le moyen de paiement ne change pas le processus de remise

Quel que soit le moyen de paiement utilisé, le cuisinier doit pouvoir vérifier l'autorisation de remise selon le même principe métier.

Le paiement étant effectué avant la présentation au cuisinier, celui-ci ne doit pas avoir à encaisser le client au moment de la remise.

---

# 9. Traçabilité

## BR-701 — Les opérations importantes doivent être traçables

Marmite doit conserver les informations nécessaires permettant de comprendre ce qui s'est passé lors d'une commande.

## BR-702 — Les événements critiques ne doivent pas être silencieux

Les opérations ayant un impact financier, sanitaire ou opérationnel important doivent laisser une trace exploitable.

---

# 10. Sécurité

## BR-801 — La sécurité ne doit pas dépendre du client

Les contrôles critiques doivent être effectués côté serveur.

## BR-802 — Une validation côté interface ne constitue pas une validation métier

Le fait qu'une application cliente affiche une action comme autorisée ne signifie pas que l'opération est réellement autorisée.

Le serveur doit appliquer les règles métier.

---

# 11. Évolution des règles

## BR-901 — Toute nouvelle règle validée doit être documentée

Lorsqu'une nouvelle règle métier est validée, elle doit être ajoutée à ce document.

## BR-902 — Une modification de règle doit être explicitement décidée

Une règle existante ne doit pas être modifiée uniquement pour résoudre un problème technique.

La modification doit être discutée et validée.

## BR-903 — Les tests doivent suivre les règles

Lorsqu'une règle métier change, les tests correspondants doivent être créés, modifiés ou supprimés.

---

# 12. Règles à préciser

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
- Gestion d'une commande comportant plusieurs lignes.
- Gestion d'une commande partiellement disponible.
- Comportement en cas d'échec d'allocation après une réservation.
- Libération d'une quantité réservée lorsqu'une commande est annulée.
- Concurrence entre plusieurs réservations simultanées.