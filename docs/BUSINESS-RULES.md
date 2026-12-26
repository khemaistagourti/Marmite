# Marmite — Business Rules

> Version métier de référence : **1.0**
>
> Statut : **Baseline métier**
>
> Ce document constitue la référence fonctionnelle principale de Marmite.
>
> Toute fonctionnalité développée dans Marmite doit respecter ces règles.
>
> Toute nouvelle règle métier importante doit être ajoutée à ce document avant ou pendant son implémentation.
>
> Toute modification d'une règle existante doit être explicitement décidée et entraîner la révision du code et des tests concernés.

---

# 1. Vision de Marmite

## BR-001 — Marmite est une plateforme de valorisation de l'offre alimentaire locale

Marmite permet à différents acteurs alimentaires de proposer des repas ou produits alimentaires à des clients situés à proximité.

Marmite doit permettre notamment de valoriser :

- des repas préparés ;
- des surplus ;
- des invendus ;
- des créneaux de production moins chargés ;
- des repas à emporter ;
- des offres proposées à prix réduit lorsque le vendeur le souhaite ;
- des produits alimentaires artisanaux ou faits maison lorsque leur vente est autorisée.

Marmite ne doit pas être réduite à une simple plateforme de repas à bas prix.

---

## BR-002 — Marmite doit créer de la valeur pour le vendeur

Marmite doit être conçue comme un canal supplémentaire de vente.

La plateforme ne doit pas chercher à remplacer l'activité normale du vendeur.

Elle doit notamment permettre à un restaurant de :

- vendre des repas à emporter ;
- valoriser des portions supplémentaires ;
- vendre des invendus ;
- proposer des offres sur des périodes moins chargées ;
- proposer volontairement un prix différent pour une offre à emporter ;
- réduire le gaspillage ;
- générer un chiffre d'affaires supplémentaire.

---

## BR-003 — Le vendeur reste maître de son offre

Le vendeur détermine notamment :

- ce qu'il vend ;
- la quantité disponible ;
- le prix ;
- les créneaux disponibles ;
- le mode de remise ;
- les conditions pratiques de récupération.

Marmite ne doit pas imposer artificiellement une baisse de prix au vendeur.

---

## BR-004 — Une réduction de prix est une décision du vendeur

Un vendeur peut proposer une offre moins chère que son prix habituel.

Cette réduction peut notamment être justifiée par :

- la vente à emporter ;
- l'absence de service en salle ;
- un surplus ;
- une fin de service ;
- un risque d'invendu ;
- un créneau moins demandé ;
- une stratégie commerciale propre au vendeur.

Marmite ne doit pas considérer qu'un vendeur doit obligatoirement appliquer une réduction.

---

## BR-005 — Marmite doit permettre plusieurs types de vendeurs

Le modèle métier ne doit pas être limité aux restaurants.

Un vendeur peut notamment être :

- un restaurant ;
- un traiteur ;
- une boulangerie ou pâtisserie ;
- un professionnel alimentaire ;
- un artisan alimentaire ;
- un cuisinier ;
- un producteur ;
- ou tout autre acteur autorisé à proposer les produits concernés.

La possibilité de vendre des produits faits maison dépend du cadre applicable à l'activité et au produit concernés.

---

## BR-006 — Les produits faits maison peuvent faire partie de Marmite

Marmite peut permettre la vente de produits tels que :

- gâteaux ;
- pâtisseries ;
- glaces ;
- préparations culinaires ;
- autres produits alimentaires faits maison.

Cette possibilité n'est ouverte que lorsque le vendeur et le produit satisfont les conditions nécessaires à leur commercialisation.

Marmite ne doit donc pas considérer automatiquement qu'un particulier peut vendre n'importe quel aliment.

---

# 2. Principes généraux

## BR-010 — Le métier prime sur la technique

L'architecture technique ne doit pas imposer les règles métier.

Les règles métier doivent rester indépendantes de :

- PostgreSQL ;
- Docker ;
- HTTP ;
- ASP.NET ;
- Stripe ;
- ou de tout autre fournisseur technique.

---

## BR-011 — Les règles métier doivent être testables

Toute règle métier importante doit pouvoir être exprimée sous forme de test automatisé.

Une règle non testée doit être considérée comme insuffisamment sécurisée.

---

## BR-012 — Le serveur est la source de vérité métier

Une règle métier ne doit jamais dépendre uniquement de l'interface cliente.

Toute opération critique doit être contrôlée côté serveur.

---

## BR-013 — Une règle métier ne doit pas être contournée pour simplifier l'UX

Une règle concernant notamment :

- la sécurité ;
- l'identité ;
- la disponibilité ;
- le paiement ;
- la remise ;
- la sécurité alimentaire ;
- ou l'intégrité financière

ne doit pas être supprimée simplement parce qu'elle complique le parcours utilisateur.

---

## BR-014 — Les règles peuvent évoluer

Les règles métier peuvent évoluer lorsque Marmite évolue.

Toute évolution doit être volontaire, documentée et accompagnée des modifications de code et de tests nécessaires.

---

# 3. Utilisateurs et identité

## BR-020 — Chaque utilisateur possède une identité propre

Chaque utilisateur possède une identité unique dans Marmite.

L'identité d'un utilisateur ne doit pas être confondue avec :

- une commande ;
- un repas ;
- une offre ;
- un paiement ;
- un vendeur.

---

## BR-021 — Un compte ne suffit pas à obtenir tous les droits

La création d'un compte ne signifie pas automatiquement que l'utilisateur peut exercer toutes les fonctionnalités.

Les droits dépendent notamment :

- du rôle ;
- du statut ;
- de la vérification ;
- des règles applicables à l'activité.

---

## BR-022 — Les utilisateurs doivent être vérifiables

Marmite doit disposer d'un mécanisme permettant de vérifier l'identité et les informations nécessaires des utilisateurs avant de leur accorder les actions sensibles.

Le niveau de vérification dépend du rôle et des fonctionnalités utilisées.

---

## BR-023 — Un utilisateur non autorisé ne doit pas pouvoir effectuer une opération protégée

Un utilisateur dont le compte ou le statut ne permet pas une opération ne doit pas pouvoir la réaliser.

Cette règle doit être contrôlée côté serveur.

---

## BR-024 — Marmite peut suspendre un utilisateur

Lorsqu'un utilisateur ne respecte plus les règles applicables à Marmite, la plateforme doit pouvoir limiter ou suspendre son accès aux fonctionnalités concernées.

Une suspension doit notamment pouvoir empêcher :

- la création de nouvelles offres ;
- l'acceptation de nouvelles commandes ;
- ou toute autre opération présentant un risque.

---

## BR-025 — La suspension protège les autres utilisateurs

Une mesure de suspension peut être prise lorsqu'elle est nécessaire pour protéger :

- les clients ;
- les vendeurs ;
- la sécurité alimentaire ;
- les paiements ;
- la plateforme ;
- ou l'intégrité du système.

---

# 4. Vendeurs alimentaires

## BR-100 — Un vendeur doit être identifié

Chaque vendeur possède une identité propre dans le système.

---

## BR-101 — Un vendeur possède un statut

Un vendeur possède un statut déterminant s'il peut exercer son activité sur Marmite.

Le compte créé n'est pas automatiquement considéré comme autorisé à vendre.

---

## BR-102 — Un vendeur doit être vérifié avant de vendre

Un vendeur doit satisfaire les contrôles nécessaires avant de pouvoir publier ou accepter des offres commerciales.

Les contrôles peuvent dépendre :

- de son type d'activité ;
- de sa localisation ;
- de la nature des produits ;
- du cadre applicable à son activité.

---

## BR-103 — Un vendeur non autorisé ne peut pas vendre

Un vendeur dont le statut ne permet pas l'activité ne doit pas pouvoir :

- créer une nouvelle offre active ;
- augmenter sa disponibilité ;
- accepter de nouvelles commandes ;
- ou effectuer une opération commerciale réservée aux vendeurs autorisés.

---

## BR-104 — Le statut du vendeur peut évoluer

Le statut d'un vendeur peut évoluer notamment entre :

- validation en cours ;
- actif ;
- suspendu ;
- rejeté ;
- désactivé.

Les transitions doivent être contrôlées par les règles métier.

---

## BR-105 — Une violation des règles peut entraîner une suspension

Lorsqu'un vendeur ne respecte pas les règles applicables, Marmite doit pouvoir :

- suspendre temporairement son activité ;
- désactiver certaines fonctionnalités ;
- empêcher de nouvelles ventes ;
- ou désactiver définitivement son activité lorsque cela est nécessaire.

---

## BR-106 — Une suspension ne doit pas supprimer automatiquement l'historique

La suspension d'un vendeur ne doit pas supprimer les informations nécessaires à :

- la traçabilité ;
- l'historique des commandes ;
- les paiements ;
- les remboursements ;
- les litiges ;
- les contrôles de sécurité.

---

# 5. Sécurité alimentaire

## BR-110 — La sécurité alimentaire est une priorité

Les règles permettant de protéger le client contre les risques sanitaires sont des règles métier essentielles.

---

## BR-111 — Un vendeur doit respecter les obligations applicables à son activité

Marmite ne doit autoriser une activité alimentaire que lorsque le vendeur respecte les obligations applicables à son activité et aux produits proposés.

---

## BR-112 — La plateforme doit pouvoir bloquer une offre présentant un risque

Lorsqu'une offre présente un risque identifié pour les utilisateurs ou ne respecte pas les conditions nécessaires, Marmite doit pouvoir empêcher sa publication ou sa vente.

---

## BR-113 — Une règle sanitaire ne peut pas être contournée par l'utilisateur

Un utilisateur ne doit pas pouvoir contourner une règle sanitaire simplement en :

- modifiant une requête ;
- appelant directement une API ;
- utilisant une autre interface ;
- ou répétant une opération.

---

# 6. Offres alimentaires

## BR-200 — Une offre représente une possibilité réelle de vente

Une offre Marmite doit représenter un produit ou repas réellement disponible à la vente.

---

## BR-201 — Une offre possède une quantité disponible

Une offre possède une quantité de portions ou d'unités disponibles.

Cette quantité représente les unités pouvant encore être affectées à des commandes.

---

## BR-202 — La quantité disponible doit être strictement positive

Une offre active doit posséder une quantité disponible strictement supérieure à zéro.

---

## BR-203 — Une réservation réduit la disponibilité

Lorsqu'une quantité est réservée, la quantité disponible est diminuée de la quantité réservée.

---

## BR-204 — La disponibilité ne doit jamais devenir négative

Une opération de réservation ne doit jamais conduire une offre à une quantité disponible négative.

---

## BR-205 — Une réservation supérieure à la disponibilité doit être refusée

Une quantité supérieure à la disponibilité actuelle ne peut pas être réservée.

Une réservation refusée ne doit pas modifier la disponibilité.

---

## BR-206 — La quantité demandée doit être positive

Une réservation ou allocation de quantité zéro ou négative doit être refusée.

---

## BR-207 — Une offre d'un vendeur suspendu ne peut plus recevoir de nouvelles commandes

Lorsqu'un vendeur devient non autorisé, ses offres ne doivent plus pouvoir accepter de nouvelles ventes.

Les commandes déjà engagées doivent être traitées selon leur propre état et les règles d'annulation/remboursement applicables.

---

# 7. Prix et modèle économique

## BR-220 — Le vendeur définit le prix de son offre

Le prix d'une offre est déterminé par le vendeur dans les limites des règles applicables.

---

## BR-221 — Marmite ne fixe pas un prix minimum artificiel

Marmite ne doit pas imposer au vendeur un prix artificiellement bas uniquement pour rendre l'offre plus attractive.

---

## BR-222 — Une offre à emporter peut être moins chère

Un vendeur peut proposer un prix inférieur pour une offre à emporter.

Cette différence peut notamment correspondre à l'économie réalisée sur :

- le service en salle ;
- la place occupée ;
- certains coûts opérationnels.

---

## BR-223 — Le vendeur peut utiliser Marmite pour écouler un surplus

Un vendeur peut utiliser Marmite pour proposer à prix réduit des produits ou repas qu'il risque de ne pas vendre autrement.

---

## BR-224 — Marmite doit préserver l'intérêt économique du vendeur

Le système de prix doit permettre au vendeur de décider librement si une offre Marmite est économiquement intéressante pour lui.

---

# 8. Géographie et proximité

## BR-230 — Marmite privilégie les offres locales

Marmite est conçue autour de la proximité entre le vendeur et le client.

---

## BR-231 — Rayon local par défaut

Le rayon de référence pour proposer une offre à un client est de **5 kilomètres** autour du point de retrait de l'offre.

Ce rayon constitue la règle locale par défaut de Marmite.

---

## BR-232 — Le rayon est calculé à partir du point de retrait

La distance pertinente est calculée entre :

- la localisation du client ;
- et le point où le repas ou produit doit être récupéré.

---

## BR-233 — Une offre hors périmètre ne doit pas être présentée comme locale

Une offre située au-delà du périmètre applicable ne doit pas être présentée au client comme une offre disponible localement.

---

## BR-234 — Le périmètre doit pouvoir évoluer

Le rayon de 5 km constitue la règle de référence initiale.

> Décision produit du 26/12/2026 (lancement) : l'interface propose 1, 2, 3, 5 et 10 km, avec 10 km par défaut, partout en France, et le plafond configuré de l'API est de 10 km (`Offers__MaxRadiusKm`). La règle de référence de 5 km reste celle du code par défaut (BR-231).

L'architecture doit permettre une évolution future du rayon sans remettre en cause le reste du domaine métier.

---

# 9. Préparation et conditionnement

## BR-250 — Un repas doit pouvoir être remis dans des conditions adaptées

Le vendeur doit disposer du matériel nécessaire à la remise du produit ou du repas.

---

## BR-251 — Contenant obligatoire lorsque nécessaire

Lorsqu'un repas nécessite un contenant pour être remis au client, un contenant adapté doit être disponible.

---

## BR-252 — Ustensiles requis

Lorsqu'un repas nécessite des ustensiles pour être consommé correctement, les ustensiles nécessaires peuvent faire partie des exigences de l'offre.

---

## BR-253 — Les exigences de remise peuvent être définies par l'offre

Une offre peut indiquer les éléments nécessaires à sa remise, notamment :

- contenant ;
- assiette ;
- couverts ;
- autres éléments nécessaires.

---

## BR-254 — La préparation seule ne suffit pas

Un repas considéré comme préparé n'est pas automatiquement considéré comme disponible pour remise.

Toutes les conditions nécessaires doivent être satisfaites.

---

# 10. Commande

## BR-300 — Une commande possède un cycle de vie

Une commande n'est pas représentée uniquement par un état payé/non payé.

Elle possède un cycle de vie métier.

Les états actuellement définis sont :

- `Pending`
- `Confirmed`
- `ReadyForPickup`
- `Expired`
- `Completed`
- `Cancelled` (voir BR-543)

`Expired` n'est pas immédiatement terminal : une récupération tardive reste possible pendant 4 heures après son déclenchement.

---

## BR-301 — Une commande nouvellement créée est `Pending`

Lorsqu'une commande est créée, son état initial est `Pending`.

---

## BR-302 — Une commande possède une quantité demandée

Chaque ligne de commande possède une quantité demandée strictement supérieure à zéro.

---

## BR-303 — Une commande possède une quantité allouée

La quantité allouée représente la quantité réellement affectée à la commande.

Lors de la création, cette quantité est égale à zéro.

---

## BR-304 — Une allocation peut être partielle

Une ligne de commande peut être partiellement allouée.

Une allocation partielle ne rend pas automatiquement la commande prête à être récupérée.

---

## BR-305 — Une allocation ne peut pas dépasser la quantité demandée

La quantité totale allouée ne doit jamais dépasser la quantité demandée.

Toute allocation qui provoquerait ce dépassement doit être refusée.

---

## BR-306 — Une allocation invalide ne modifie pas l'état existant

Lorsqu'une allocation est refusée, la quantité déjà allouée doit rester inchangée.

---

## BR-307 — Une ligne est entièrement allouée lorsque les quantités correspondent

Une ligne est entièrement allouée lorsque :

`AllocatedQuantity == Quantity`

---

# 11. Confirmation de commande

## BR-320 — Une commande ne peut être confirmée que si elle est entièrement allouée

Une commande `Pending` ne peut passer à `Confirmed` que lorsque toutes les quantités demandées sont entièrement allouées.

---

## BR-321 — Une commande partiellement allouée ne peut pas être confirmée

Si une quantité manque, la confirmation doit être refusée.

---

## BR-322 — Une confirmation réussie fait passer la commande à `Confirmed`

Lorsqu'une commande `Pending` est entièrement allouée et que la confirmation réussit, son statut devient `Confirmed`.

---

## BR-323 — Une commande déjà confirmée ne peut pas être reconfirmée

Une confirmation n'est autorisée que depuis `Pending`.

---

# 12. Préparation et disponibilité

## BR-340 — Une commande doit être confirmée avant d'être prête

La transition valide est :

`Pending → Confirmed → ReadyForPickup`

---

## BR-341 — Une commande `Pending` ne peut pas devenir `ReadyForPickup`

Une commande ne peut pas contourner la confirmation.

---

## BR-342 — Une commande partiellement allouée ne peut pas être prête

La disponibilité physique d'une partie du repas ne suffit pas.

La commande doit être entièrement satisfaite avant de devenir prête à récupérer.

---

## BR-343 — Le passage à `ReadyForPickup` est explicite

Le statut `ReadyForPickup` résulte d'une transition métier explicite.

Le simple fait d'avoir confirmé une commande ne doit pas automatiquement la rendre prête.

---

# 13. Code de remise

## BR-400 — Une commande possède un code de remise

Une commande possède un code permettant d'identifier l'autorisation de remise au client.

---

## BR-401 — Le code est généré lors de la création

Le code de remise est généré lors de la création de la commande.

---

## BR-402 — Le client présente le code lors de la récupération

Le client présente le code au vendeur afin de permettre la vérification de la remise.

---

## BR-403 — Le code seul ne suffit pas

La possession du code ne constitue pas à elle seule une autorisation de remise.

Le système doit également vérifier :

- l'existence de la commande ;
- son état ;
- son paiement ;
- son éligibilité à la remise ;
- et toute autre condition nécessaire.

---

## BR-404 — Un code invalide ne permet pas la remise

Un code invalide, inexistant, définitivement expiré ou déjà utilisé ne doit pas permettre la remise.

Un code associé à une commande `Expired` peut encore permettre la remise pendant la fenêtre exceptionnelle de 4 heures, si toutes les autres conditions métier sont satisfaites.

---

## BR-405 — Un code ne peut pas être utilisé deux fois

Une même commande ne doit pas pouvoir être récupérée plusieurs fois grâce au même code.

---

# 14. Remise du repas

## BR-420 — La remise ne peut avoir lieu que pour une commande éligible

Une remise est autorisée uniquement lorsque toutes les conditions métier sont satisfaites.

---

## BR-421 — Une commande doit être prête avant remise

Une commande doit être dans un état permettant la remise.

Une commande `ReadyForPickup` peut être remise normalement.

Une commande `Expired` peut encore être remise pendant la fenêtre exceptionnelle de 4 heures si toutes les autres conditions métier sont satisfaites.

Une commande définitivement expirée ne peut plus être remise.

---

## BR-422 — Le vendeur doit pouvoir vérifier l'autorisation

Le vendeur doit disposer d'un moyen fiable de vérifier que la remise est autorisée.

---

## BR-423 — La remise clôt le parcours opérationnel

Après une remise réussie, la commande passe à :

`Completed`

---

# 15. Paiement

## BR-500 — Le paiement est effectué avant la remise

Le client doit avoir effectué le paiement avant de récupérer son repas ou produit lorsque l'offre est soumise au paiement préalable.

---

## BR-501 — Une commande non payée ne peut pas être remise

Une commande dont le paiement n'est pas validé ne doit pas pouvoir être remise.

---

## BR-502 — Le paiement et l'état de commande sont deux notions différentes

Le fait qu'une commande soit payée ne signifie pas automatiquement qu'elle peut être remise.

La commande doit également être dans un état permettant la remise.

---

## BR-503 — Une commande prête mais non payée ne peut pas être remise

`ReadyForPickup` ne suffit pas à autoriser la remise si le paiement requis n'est pas validé.

---

## BR-504 — Le vendeur ne doit normalement pas encaisser le client lors du retrait

Lorsque le paiement préalable est utilisé, le vendeur ne doit pas avoir à encaisser le client au moment de la remise.

---

# 16. Moyens de paiement

## BR-520 — Carte bancaire

Marmite doit pouvoir accepter un paiement par carte bancaire.

---

## BR-521 — Carte restaurant

Marmite doit prévoir la possibilité d'accepter les cartes ou titres restaurant lorsque le moyen de paiement et le cadre applicable le permettent.

---

## BR-522 — Le paiement doit être informatisé

Le parcours normal de paiement ne doit pas nécessiter de ticket papier.

---

## BR-523 — Le moyen de paiement ne change pas la logique de remise

Quel que soit le moyen de paiement, le vendeur doit pouvoir vérifier l'autorisation de remise selon le même principe métier.

---

# 17. Annulation, remboursement et incidents financiers

## BR-540 — Une commande ne doit pas être considérée comme définitivement réglée uniquement par son paiement

Le système doit distinguer au minimum :

- paiement initié ;
- paiement validé ;
- paiement échoué ;
- paiement remboursé ;
- situation nécessitant une intervention.

---

## BR-541 — Un remboursement doit être traçable

Toute opération de remboursement doit être enregistrée et associée à la commande concernée.

---

## BR-542 — Une commande annulée doit libérer les ressources lorsque cela est applicable

Lorsqu'une commande est annulée avant la consommation définitive des portions, les quantités réservées doivent pouvoir être réintégrées selon les règles applicables.

---

# 18. Traçabilité

## BR-600 — Les opérations importantes doivent être traçables

Marmite doit conserver les informations nécessaires permettant de comprendre ce qui s'est passé.

---

## BR-601 — Les événements critiques doivent laisser une trace

Les opérations ayant un impact :

- financier ;
- sanitaire ;
- commercial ;
- ou opérationnel

doivent laisser une trace exploitable.

---

## BR-602 — Les événements de commande doivent être traçables

Les événements importants peuvent notamment inclure :

- création ;
- allocation ;
- réservation ;
- paiement ;
- confirmation ;
- préparation ;
- disponibilité ;
- remise ;
- annulation ;
- remboursement ;
- suspension ;
- litige.

---

# 19. Sécurité technique au service des règles métier

## BR-620 — Les contrôles critiques sont effectués côté serveur

Les contrôles critiques ne doivent jamais être laissés uniquement à l'application cliente.

---

## BR-621 — Une validation côté interface n'est pas une validation métier

Le fait que l'interface affiche une action comme autorisée ne signifie pas que l'opération est autorisée.

Le serveur doit appliquer les règles métier.

---

## BR-622 — Une API directe ne doit pas permettre de contourner une règle

Un utilisateur ne doit pas pouvoir contourner les règles en appelant directement les endpoints.

---

## BR-623 — Les transitions d'état sont contrôlées

Chaque transition métier doit vérifier que l'état actuel permet la transition demandée.

---

# 20. Protection du client

## BR-650 — Le client doit recevoir une information suffisante sur l'offre

Une offre doit fournir les informations nécessaires pour permettre au client de comprendre ce qu'il achète.

---

## BR-651 — Les informations alimentaires importantes doivent être accessibles

Lorsque cela est nécessaire, Marmite doit permettre de présenter les informations pertinentes relatives au produit.

Cela inclut notamment, lorsque applicable :

- composition ;
- allergènes ;
- informations particulières ;
- conditions de conservation ;
- informations nécessaires à la remise.

---

## BR-652 — Marmite ne doit pas masquer une information importante pour faciliter une vente

Une information importante pour la sécurité ou la compréhension de l'offre ne doit pas être volontairement masquée.

---

# 21. Protection des restaurateurs et vendeurs

## BR-670 — Marmite ne doit pas opposer artificiellement la plateforme au vendeur

La plateforme doit rechercher un équilibre entre :

- intérêt du client ;
- intérêt du vendeur ;
- viabilité économique ;
- réduction du gaspillage ;
- qualité du service.

---

## BR-671 — Le vendeur doit pouvoir choisir ses offres

Un restaurant ou vendeur ne doit pas être obligé de publier toutes ses offres sur Marmite.

---

## BR-672 — Le vendeur contrôle sa disponibilité

Le vendeur peut déterminer les quantités qu'il souhaite rendre disponibles sur Marmite.

---

## BR-673 — Le vendeur contrôle ses créneaux

Le vendeur peut définir les périodes pendant lesquelles une offre peut être récupérée.

---

## BR-674 — Marmite doit favoriser les ventes supplémentaires

Lorsqu'un restaurant possède des capacités inutilisées, des surplus ou des invendus, Marmite doit permettre de transformer ces ressources en ventes supplémentaires lorsque le vendeur le souhaite.

---

# 22. Proximité et retrait

## BR-690 — Le modèle de proximité est central

Marmite privilégie les échanges alimentaires locaux et les circuits courts de récupération.

---

## BR-691 — Le point de retrait est déterminant

Chaque offre destinée à un retrait physique doit posséder un point de retrait identifiable.

---

## BR-692 — Le client doit connaître le lieu de récupération

Le client doit pouvoir connaître le lieu nécessaire à la récupération de son offre avant de finaliser son parcours.

---

## BR-693 — Le rayon de référence est de 5 km

Par défaut, une offre locale est destinée aux clients situés dans un rayon de 5 km autour de son point de retrait.

---

# 23. Intégrité des quantités

## BR-710 — Une quantité vendue doit correspondre à une disponibilité réelle

Marmite ne doit pas permettre de vendre davantage de portions que la quantité réellement disponible.

---

## BR-711 — Deux réservations concurrentes ne doivent pas provoquer une survente

Les réservations concurrentes doivent être traitées de manière à garantir que la quantité disponible ne devienne jamais négative.

---

## BR-712 — Une réservation refusée ne modifie pas la disponibilité

Toute opération refusée doit laisser l'état métier inchangé.

---

## BR-713 — Une allocation refusée ne modifie pas l'allocation existante

Une erreur d'allocation ne doit pas corrompre la quantité déjà allouée.

---

# 23 bis. Retrait tardif, absence du client et expiration

## BR-430 — Fenêtre normale de retrait de 30 minutes

Lorsqu'une commande atteint `ReadyForPickup`, le client dispose d'une fenêtre normale de **30 minutes** pour se présenter et récupérer son repas ou produit.

---

## BR-431 — Passage à `Expired` après 30 minutes

Si le client ne s'est pas présenté dans les 30 minutes suivant le passage à `ReadyForPickup`, la commande passe à :

`Expired`

`Expired` ne signifie pas immédiatement que la récupération est définitivement impossible.

---

## BR-432 — Une commande `Expired` reste récupérable pendant 4 heures

Après le passage à `Expired`, le client dispose d'une fenêtre exceptionnelle supplémentaire de **4 heures** pendant laquelle il peut encore se présenter.

Si le client se présente pendant cette fenêtre, la récupération peut encore être autorisée si toutes les autres conditions métier sont satisfaites, notamment la validation du code de remise et du paiement.

---

## BR-433 — Le client est responsable de son retard

Le client est responsable de son retard lorsqu'il se présente après la fenêtre normale de 30 minutes.

Il accepte notamment le risque que le repas soit :

- froid ;
- de qualité diminuée ;
- ou dans des conditions différentes de celles prévues au moment normal du retrait.

Le vendeur n'est pas considéré comme responsable de cette dégradation lorsqu'elle résulte du retard du client.

---

## BR-434 — `Expired` ne signifie pas destruction automatique du repas

Le passage à `Expired` ne constitue pas une instruction automatique de jeter le repas.

Le vendeur peut conserver le repas pendant la fenêtre exceptionnelle de 4 heures, sous réserve des règles de sécurité alimentaire, de conservation et de qualité qui lui sont applicables.

---

## BR-435 — Récupération tardive possible pendant les 4 heures

Pendant les 4 heures suivant le passage à `Expired`, un client qui se présente avec un code de remise valide peut encore récupérer sa commande lorsque les autres conditions de remise sont satisfaites.

Le parcours peut alors être :

```text
ReadyForPickup
    ↓
30 minutes sans retrait
    ↓
Expired
    ↓
Client se présente dans les 4 heures
    ↓
Validation du code
    ↓
Remise
    ↓
Completed
```

---

## BR-436 — Après 4 heures, la récupération devient définitivement impossible

Lorsque la fenêtre exceptionnelle de 4 heures est dépassée, la commande devient définitivement non récupérable.

Aucune remise ne doit alors être autorisée sur la base du seul code de remise.

---

## BR-437 — Le vendeur conserve son droit au paiement

Le retard ou la non-présentation du client ne supprime pas automatiquement le droit du vendeur au paiement.

Cette règle s'applique également lorsque la commande devient définitivement non récupérable après expiration de la fenêtre de 4 heures.

Le vendeur ne doit donc pas perdre automatiquement son paiement parce que le client est en retard ou ne se présente pas.

---

## BR-438 — Le statut opérationnel et le paiement sont distincts

Le statut opérationnel de la commande et son statut financier sont deux notions distinctes.

Le passage à `Expired`, puis l'expiration définitive de la récupération, ne doivent pas être interprétés comme une annulation automatique du paiement du vendeur.

Les règles précises de capture, transfert, commission et remboursement sont traitées séparément dans le modèle financier.

---

## BR-439 — Le serveur est l'autorité pour les délais

Les délais de 30 minutes et de 4 heures doivent être calculés et contrôlés côté serveur.

Le frontend peut afficher :

- le temps restant ;
- l'état `Expired` ;
- la fenêtre exceptionnelle restante ;
- les conséquences du retard.

Mais le frontend ne peut pas décider lui-même qu'une commande est encore récupérable ou définitivement expirée.

---

## BR-440 — La récupération tardive ne constitue pas une nouvelle réservation

Une récupération effectuée pendant la fenêtre exceptionnelle de 4 heures ne crée pas une nouvelle réservation.

Il s'agit de la récupération tardive de la commande existante.

---

# 23 ter. Comptes, rôles et autorisations (v1)

> Règles ajoutées le 6 décembre 2026 pour la première version complète (backend + frontend).
> Elles précisent BR-020 à BR-025 et BR-620 à BR-623 ; elles ne les remplacent pas.

## BR-030 — Trois rôles

Marmite distingue trois rôles :

- `Customer` : commande et récupère des repas ;
- `Cook` : vendeur (BR-005), publie des offres et remet les commandes de son commerce ;
- `Admin` : valide, suspend et supervise.

Le rôle est contrôlé côté serveur à chaque opération (BR-620).

---

## BR-031 — Inscription

- Un client est `Active` dès son inscription.
- Un vendeur obtient un compte `Active` mais son profil vendeur reste `PendingValidation` tant qu'un administrateur ne l'a pas validé (BR-101, BR-102).
- Un administrateur ne peut pas être créé par l'inscription publique : il est créé par configuration au démarrage.
- Une adresse e-mail ne peut être utilisée que pour un seul compte.

---

## BR-032 — Secrets d'authentification

Un mot de passe n'est jamais stocké ni journalisé en clair : seul un condensé salé est conservé.
Une session repose sur un jeton signé à durée de vie limitée.
Les secrets (clé de signature, chaîne de connexion, mot de passe administrateur) ne sont jamais écrits dans les journaux ni dans le code (BR-013).

---

## BR-033 — Le statut du compte est revérifié à chaque requête

Un utilisateur suspendu ou désactivé perd immédiatement l'accès, même avec un jeton encore valide (BR-023, BR-024).
Un vendeur dont le profil n'est pas `Active` ne peut ni publier d'offre ni traiter de commande (BR-103).

---

## BR-034 — Cloisonnement des données

- Un client ne voit que ses propres commandes.
- Un vendeur ne voit et ne traite que les commandes de son commerce.
- Un administrateur supervise toutes les commandes (BR-600).
- Un accès à la ressource d'un autre est refusé (BR-622), sans révéler si elle existe.

---

# 23 quater. Commande : rattachement, réservation, annulation et paiement (v1)

## BR-410 — Une commande est rattachée à un client, un vendeur et une offre

Une commande connaît son client, le vendeur (déduit de l'offre) et l'offre commandée.

---

## BR-411 — L'identifiant de commande n'est pas le code de remise

Une commande est identifiée par un identifiant technique non devinable.
Le code de remise (BR-400) ne sert jamais à identifier ni à retrouver une commande (BR-403, BR-622).

---

## BR-412 — Le code de remise n'est visible que par le client propriétaire

Le vendeur et l'administrateur n'ont pas accès au code : le vendeur le reçoit du client (BR-402).

---

## BR-413 — Le code est généré de manière imprévisible

Le code de remise est tiré d'une source aléatoire cryptographique (BR-401).

---

## BR-406 — Les essais de code sont limités

Après **5** codes invalides sur une même commande, la remise est bloquée (`Order.PickupCodeLocked`) : une intervention est nécessaire.
Chaque essai invalide est enregistré (BR-601).

---

## BR-414 — La quantité est réservée dès la création de la commande

La création d'une commande réserve la quantité demandée sur l'offre, dans la même opération (BR-203, BR-710, BR-711).
Une commande n'est possible que si le vendeur est `Active` (BR-207), l'offre n'est pas retirée et la quantité demandée est disponible (BR-205).
Une commande refusée ne modifie pas la disponibilité (BR-712).

---

## BR-415 — Le prix est figé à la création

Le prix unitaire de la commande est celui de l'offre au moment de la création ; une modification ultérieure de l'offre ne change pas une commande existante.

---

## BR-543 — Annulation d'une commande

Une commande peut être annulée uniquement en `Pending` ou `Confirmed`, par le client propriétaire ou par le vendeur concerné.
Une commande `ReadyForPickup`, `Expired` ou `Completed` ne peut plus être annulée : la préparation est engagée et le droit au paiement du vendeur est conservé (BR-437).
L'annulation passe la commande à `Cancelled`.

---

## BR-544 — Conséquences d'une annulation

Lorsqu'une commande est annulée :

- la quantité réservée est restituée à l'offre (BR-542) ;
- si le paiement était validé, il est remboursé et le remboursement est tracé (BR-541) ;
- un paiement non encore validé n'est pas exigible.

---

## BR-505 — Paiement simulé en v1

En v1, le paiement est simulé derrière une abstraction `IPaymentGateway` : aucun débit réel n'est effectué.
Un prestataire réel pourra être branché sans modifier les règles métier (BR-010).
Seul le client propriétaire peut payer, une seule fois, tant que la commande n'est ni annulée ni terminée.

---

## BR-441 — L'expiration automatique est portée par le serveur

Un traitement serveur périodique fait passer à `Expired` les commandes `ReadyForPickup` dont la fenêtre normale est écoulée (BR-431).
La date d'expiration enregistrée est l'**échéance théorique** (`ReadyForPickupAt` + 30 min), pas l'instant d'exécution du traitement, afin que la fenêtre de 4 heures (BR-432) ne dépende pas de la fréquence du traitement (BR-439).
Une remise tentée avant l'exécution du traitement applique la même règle.

---

# 23 quinquies. Offres et recherche (v1)

## BR-235 — Recherche des offres locales

La liste des offres locales exige la position du client (BR-232) et ne renvoie que des offres :

- dans le rayon demandé, par défaut 5 km (BR-231), plafonné à une valeur configurable (BR-234) ;
- dont le vendeur est `Active` (BR-103, BR-207) ;
- non retirées et avec une quantité disponible strictement positive (BR-202) ;
- triées de la plus proche à la plus éloignée.

---

## BR-675 — Retrait d'une offre

Un vendeur peut retirer une offre (BR-671). Les commandes déjà engagées ne sont pas modifiées.

---

## BR-676 — Publication d'une offre

Une offre n'est publiée que si :

- le vendeur est `Active` (BR-103) ;
- les contenants obligatoires pour le type de repas sont fournis (BR-112, BR-251) ;
- quantité et prix sont strictement positifs (BR-202, BR-220) ;
- le créneau de retrait est cohérent (début avant fin) (BR-673) ;
- un point de retrait identifiable est connu (BR-691) : par défaut l'adresse du vendeur.

---

## BR-677 — Créneau de retrait terminé

Une offre dont le créneau de retrait est terminé :

- n'apparaît plus dans la recherche (BR-235) ;
- ne peut plus être commandée (erreur `Offer.PickupWindowEnded`).

Les commandes déjà passées ne sont pas modifiées (BR-675).

---

# 24. Cycle global d'une commande

Le cycle métier de référence est :

```text
Création
   ↓
Pending
   ↓
Allocation
   ↓
Quantité entièrement allouée
   ↓
Confirmed
   ↓
Préparation
   ↓
ReadyForPickup
   ↓
Paiement validé
   ↓
Validation du code
   ↓
Remise
   ↓
Completed
```

### Branche de retrait tardif

```text
ReadyForPickup
   ↓
30 minutes sans retrait
   ↓
Expired
   ├── Client se présente dans les 4 heures
   │      ↓
   │   Validation du code
   │      ↓
   │   Remise
   │      ↓
   │   Completed
   │
   └── 4 heures dépassées
          ↓
       Récupération définitivement impossible
          ↓
       Droit au paiement du vendeur conservé
```

`Expired` décrit donc une situation opérationnelle de retard ou de non-présentation. Il ne constitue pas, à lui seul, une annulation financière de la commande.

### Branche d'annulation (v1)

```text
Pending / Confirmed
   ↓
Annulation (client ou vendeur)
   ↓
Cancelled
   ├── quantité restituée à l'offre
   └── paiement validé → remboursé (tracé)
```

---

## BR-524 — Le paiement en ligne est confirmé par le prestataire, jamais par le navigateur

Quand un prestataire de paiement réel est activé (`Payments__Provider=Stripe`), le client règle sur la page sécurisée du prestataire : Marmite ne voit ni ne stocke aucune donnée de carte.

Une commande n'est marquée payée (`Validated`) que lorsque le prestataire le confirme par un message **signé** (webhook). Un client ne peut jamais se déclarer payé : l'appel de paiement simulé est refusé dans ce mode (`Payment.UseCheckout`).

La confirmation est idempotente (un même message reçu deux fois ne paie pas deux fois). Un paiement qui arrive pour une commande qui ne peut plus le recevoir (annulée, terminée, inconnue) est **remboursé automatiquement** et tracé dans le journal de la commande (`PaymentRequiresIntervention`, `PaymentRefunded`). Un remboursement qui échoue fait refuser la confirmation pour que le prestataire la renvoie.

Périmètre v1 du paiement en ligne : carte bancaire uniquement (BR-520) ; carte restaurant (BR-521) reste à brancher. La répartition des fonds entre plateforme et vendeurs n'est pas incluse (voir `LAUNCH-PLAN.md`).

