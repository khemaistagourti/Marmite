# Marmite — Business Rules

> Document vivant.
>
> Toute règle métier validée doit être ajoutée ici avant ou pendant son implémentation.
> Une règle modifiée doit également entraîner la révision des tests concernés.
>
> Les règles métier sont prioritaires sur les choix techniques.
> Toute règle critique doit être contrôlée côté serveur.

---

# 1. Principes généraux

## BR-001 — Le métier prime sur la technique

L'architecture technique ne doit pas imposer de règles métier.

Les règles métier doivent rester indépendantes de PostgreSQL, Docker, HTTP,
Stripe, ou de tout autre fournisseur technique.

## BR-002 — Les règles validées doivent être testables

Toute règle métier importante doit pouvoir être exprimée sous forme de test automatisé.

## BR-003 — Les règles métier peuvent évoluer

Une règle peut être ajoutée, modifiée ou supprimée après discussion et validation.

Lorsqu'une règle évolue, le code et les tests concernés doivent être mis à jour.

## BR-004 — Les règles critiques doivent être appliquées côté serveur

Une règle métier critique ne doit jamais dépendre uniquement de l'application cliente.

La validation côté interface ne constitue pas une validation métier.

---

# 2. Acteurs

Marmite distingue notamment :

- le client ;
- le cuisinier maison ;
- le restaurant ou professionnel de restauration ;
- la plateforme ;
- les services de paiement ;
- les administrateurs ou opérateurs de la plateforme.

Un même utilisateur peut éventuellement avoir plusieurs capacités métier,
mais les autorisations doivent toujours être contrôlées selon son état et son rôle.

---

# 3. Utilisateur et identité

## BR-101 — Chaque utilisateur possède une identité propre

Chaque utilisateur doit être identifié de manière unique dans le système.

L'identité technique ne doit pas être confondue avec :

- une commande ;
- un repas ;
- une réservation ;
- un cuisinier ;
- un restaurant ;
- ou un paiement.

## BR-102 — Un utilisateur doit être vérifié avant l'accès aux fonctionnalités sensibles

Les fonctionnalités présentant un risque financier, sanitaire ou opérationnel
doivent être accessibles uniquement à un utilisateur satisfaisant les conditions
de vérification requises.

La vérification doit être effectuée côté serveur.

## BR-103 — Une identité non vérifiée ne doit pas pouvoir contourner les contrôles

La création d'un compte ne signifie pas automatiquement que toutes les fonctionnalités
sont accessibles.

Les contrôles d'identité, de rôle et d'état doivent être effectués avant toute
opération sensible.

## BR-104 — Un utilisateur peut perdre son autorisation

Une autorisation accordée précédemment ne doit pas être considérée comme permanente.

Si une condition métier nécessaire n'est plus satisfaite, l'accès aux opérations
concernées doit être bloqué.

## BR-105 — Les changements d'état d'un utilisateur doivent être traçables

Les changements importants concernant l'autorisation d'un utilisateur doivent
pouvoir être retracés.

---

# 4. Cuisinier maison

## BR-201 — Un cuisinier doit être identifié

Chaque cuisinier possède une identité propre dans le système.

## BR-202 — Un cuisinier doit être vérifié avant de vendre

Un cuisinier ne doit pas pouvoir proposer ou vendre des repas avant d'avoir satisfait
aux conditions de validation requises par Marmite.

## BR-203 — Un cuisinier possède un statut

Un cuisinier ne peut pas être considéré comme disponible uniquement parce que
son compte existe.

Son statut détermine notamment s'il peut exercer son activité sur la plateforme.

Les statuts actuellement utilisés dans le domaine comprennent notamment :

- `PendingValidation` ;
- `Active` ;
- `Rejected` ;
- `Suspended` ;
- `Deactivated`.

## BR-204 — Un cuisinier en attente de validation ne peut pas vendre

Un cuisinier dont le statut est `PendingValidation` ne doit pas pouvoir :

- publier une offre commercialisable ;
- accepter de nouvelles commandes ;
- remettre des repas au nom de Marmite.

## BR-205 — Seul un cuisinier autorisé peut vendre

Un cuisinier doit être dans un état autorisant explicitement son activité
pour pouvoir proposer des repas ou accepter de nouvelles commandes.

## BR-206 — Un cuisinier rejeté ne peut pas vendre

Un cuisinier dont la validation a été rejetée ne doit pas pouvoir exercer son activité
commerciale tant qu'une nouvelle autorisation valide n'a pas été accordée.

## BR-207 — Un cuisinier suspendu ne peut pas poursuivre son activité

Lorsqu'un cuisinier est suspendu, les nouvelles opérations commerciales doivent
être bloquées.

Notamment :

- création de nouvelles offres ;
- acceptation de nouvelles commandes ;
- nouvelles remises de repas.

Les opérations déjà engagées doivent être traitées selon les règles d'annulation,
de remboursement et de continuité définies par la plateforme.

## BR-208 — Un cuisinier désactivé ne peut pas exercer son activité

Un cuisinier `Deactivated` ne doit pas pouvoir exercer son activité sur la plateforme.

## BR-209 — La réactivation doit être explicite

Un cuisinier suspendu ou désactivé ne doit pas redevenir actif simplement parce
qu'une condition technique est redevenue vraie.

La réactivation doit résulter d'une transition métier explicitement autorisée.

## BR-210 — La sécurité sanitaire est une priorité

Les règles permettant de protéger le client contre les risques sanitaires sont
des règles métier essentielles.

Elles ne doivent pas être contournables simplement pour faciliter le parcours utilisateur.

## BR-211 — Les conditions de validation d'un cuisinier doivent être vérifiées

Avant l'activation d'un cuisinier, Marmite doit pouvoir vérifier les conditions
d'éligibilité définies par la plateforme.

Les documents, justificatifs et contrôles sanitaires exacts restent à préciser
dans les règles métier détaillées.

## BR-212 — Une violation grave peut entraîner une suspension

Lorsqu'un cuisinier ne respecte plus une règle métier critique, notamment une règle
de sécurité, de conformité ou de sécurité sanitaire, la plateforme doit pouvoir
suspendre son activité.

---

# 5. Restaurant et professionnel de restauration

## BR-213 — Un restaurant peut proposer des repas sur Marmite

Marmite n'est pas exclusivement réservée aux cuisiniers maison.

Un restaurant ou professionnel de restauration peut s'inscrire sur la plateforme
et proposer des repas aux clients.

## BR-214 — Un restaurant doit être identifié par une entreprise vérifiable

Un restaurant professionnel doit fournir les informations permettant d'identifier
l'entreprise qui exploite l'activité.

Le **SIREN** constitue l'identifiant de référence de l'entreprise.

## BR-215 — Le SIREN doit être vérifié avant l'activation commerciale

Un restaurant ne doit pas pouvoir vendre sur Marmite tant que les informations
d'entreprise nécessaires n'ont pas été vérifiées.

La simple saisie d'un SIREN ne constitue pas à elle seule une validation.

La plateforme doit pouvoir vérifier que :

- le SIREN existe ;
- l'entreprise correspond aux informations déclarées ;
- l'activité est compatible avec l'utilisation prévue de Marmite ;
- l'entreprise n'est pas dans un état empêchant son activité.

## BR-216 — Un restaurant possède un statut d'activité

Un restaurant professionnel doit posséder un statut déterminant s'il peut exercer
son activité sur Marmite.

Les statuts doivent au minimum permettre de représenter :

- `PendingValidation` ;
- `Active` ;
- `Rejected` ;
- `Suspended` ;
- `Deactivated`.

## BR-217 — Un restaurant en attente de validation ne peut pas vendre

Un restaurant dont le statut est `PendingValidation` ne doit pas pouvoir :

- publier une offre commercialisable ;
- accepter de nouvelles commandes ;
- effectuer de nouvelles remises au nom de Marmite.

## BR-218 — Un restaurant suspendu ne peut pas poursuivre son activité commerciale

Lorsqu'un restaurant est suspendu, les nouvelles opérations commerciales doivent
être bloquées.

Les opérations déjà engagées doivent être traitées selon les règles d'annulation,
de remboursement et de continuité définies par la plateforme.

## BR-219 — Un restaurant désactivé ne peut pas exercer son activité

Un restaurant `Deactivated` ne doit pas pouvoir proposer ou vendre de repas
sur Marmite.

## BR-220 — La réactivation d'un restaurant doit être explicite

Un restaurant suspendu ou désactivé ne doit pas redevenir actif automatiquement.

Une réactivation doit résulter d'une transition métier explicitement autorisée.

## BR-221 — Un restaurant reste soumis aux règles critiques de Marmite

Le fait d'être un restaurant professionnel ne dispense pas du respect des règles
critiques de Marmite.

Les règles concernant notamment :

- sécurité alimentaire ;
- disponibilité des repas ;
- paiement ;
- réservation ;
- remise ;
- traçabilité ;
- conformité ;
- sécurité

restent applicables.

## BR-222 — Les règles de sécurité doivent être adaptées au mode de service

Les contraintes applicables à un restaurant dépendent du mode de service proposé.

Marmite distingue notamment :

- consommation sur place ;
- commande à emporter ;
- commande avec remise ou livraison.

Les règles spécifiques à chaque mode doivent être contrôlées côté serveur.

## BR-223 — La consommation sur place est un mode de service distinct

Un restaurant peut proposer la consommation du repas sur place.

Dans ce cas, le client se rend au restaurant et la règle de périmètre de 5 km
applicable aux services géolocalisés de remise/livraison ne s'applique pas de la
même manière.

La consommation sur place doit être représentée comme un mode de service métier
distinct et ne doit pas être implémentée comme une exception cachée.

## BR-224 — Un restaurant peut proposer plusieurs modes de service

Un restaurant peut, selon son éligibilité et sa configuration :

- proposer uniquement la consommation sur place ;
- proposer uniquement la vente à emporter ;
- proposer un service géolocalisé ;
- ou proposer plusieurs modes simultanément.

Chaque mode de service doit respecter ses propres conditions métier.

## BR-225 — Les règles de contenant dépendent du mode de service

Pour une consommation sur place, le restaurant peut utiliser sa propre vaisselle
et ses propres équipements.

Un contenant à emporter n'est donc pas obligatoire lorsque le repas est consommé
sur place.

Pour une commande à emporter ou nécessitant une remise au client, les règles
relatives au conditionnement et au contenant doivent être respectées.

## BR-226 — Une entreprise suspendue ne peut pas contourner sa suspension

Un restaurant suspendu ne doit pas pouvoir créer un nouveau compte ou utiliser
un autre profil afin de continuer son activité sur Marmite lorsque la nouvelle
activité correspond à la même entreprise ou à une activité interdite par la
décision de suspension.

---

# 6. Localisation et périmètre de service

## BR-301 — Un fournisseur de repas possède une localisation de service

Une offre de repas doit être associée à une localisation permettant de déterminer
où le repas peut être préparé et remis.

Cette règle s'applique au cuisinier maison comme au restaurant lorsque le mode
de service nécessite une localisation.

## BR-302 — Le client possède une localisation exploitable

Le système doit pouvoir déterminer la localisation pertinente du client lorsqu'une
règle de distance doit être appliquée.

## BR-303 — Une offre de repas est limitée à un périmètre géographique

Une offre ne doit être proposée ou réservée que lorsqu'elle respecte le périmètre
géographique autorisé par Marmite.

## BR-304 — Le périmètre de service est de 5 km

Le périmètre métier de référence pour le service est de **5 kilomètres**.

La distance doit être calculée entre les positions pertinentes du service,
notamment la localisation du fournisseur de repas et celle du client.

## BR-305 — Une offre hors périmètre ne doit pas être réservée

Lorsqu'une offre se trouve au-delà du périmètre autorisé, la réservation doit être
refusée.

Une validation effectuée uniquement par l'interface ne suffit pas.

## BR-306 — Le contrôle de distance doit être effectué côté serveur

Le client ne doit pas pouvoir modifier ou contourner le calcul de distance.

Le serveur doit effectuer le contrôle avant d'autoriser une opération soumise
à la règle de périmètre.

## BR-307 — La distance doit utiliser des coordonnées fiables

Le calcul du périmètre doit utiliser des coordonnées géographiques valides.

Les conditions exactes concernant :

- la précision ;
- la géolocalisation manuelle ;
- la géolocalisation automatique ;
- les coordonnées manquantes ;
- les changements de localisation ;

restent à préciser.

## BR-308 — La consommation sur place n'est pas soumise au périmètre de livraison

Lorsqu'un client choisit explicitement de consommer sur place dans un restaurant,
la distance entre le domicile du client et le restaurant ne doit pas empêcher
la réservation.

Le restaurant constitue alors le lieu de consommation.

---

# 7. Préparation et remise du repas

## BR-401 — Un repas doit pouvoir être remis dans des conditions adaptées

Le fournisseur du repas doit disposer du matériel nécessaire à la remise du repas
dans le mode de service choisi.

## BR-402 — Contenant obligatoire lorsque le service l'exige

Lorsqu'un repas nécessite un contenant ou une assiette pour être remis au client,
le fournisseur doit disposer d'un contenant adapté.

Un fournisseur ne doit pas pouvoir valider une remise s'il a préparé le repas mais
ne dispose pas du contenant nécessaire.

Le contenant peut notamment être :

- une assiette ;
- un contenant alimentaire ;
- un contenant jetable ;
- ou une autre solution conforme aux règles applicables.

Les contraintes sanitaires et réglementaires précises restent à définir.

## BR-403 — La préparation seule ne suffit pas

L'état « repas préparé » ne signifie pas automatiquement que le repas peut être
remis au client.

La remise doit respecter toutes les conditions nécessaires.

## BR-404 — Une offre de repas possède une quantité disponible

Une offre de repas possède une quantité de portions disponibles.

Cette quantité représente les portions qui peuvent encore être affectées
à des commandes.

La quantité disponible doit être strictement positive lors de la création
d'une offre.

## BR-405 — Une réservation réduit la quantité disponible

Lorsqu'une ou plusieurs portions sont réservées sur une offre de repas,
la quantité disponible est diminuée de la quantité réservée.

La quantité disponible ne doit jamais devenir négative.

## BR-406 — Une réservation supérieure à la disponibilité doit être refusée

Une quantité supérieure à la quantité actuellement disponible ne peut pas être réservée.

Une réservation refusée ne doit pas modifier la quantité disponible.

---

# 8. Portions de repas

## BR-501 — Une portion appartient à une offre de repas

Chaque portion doit pouvoir être reliée à l'offre de repas dont elle provient.

## BR-502 — Une portion possède un cycle de vie

Une portion doit posséder un état permettant de connaître sa situation dans
le processus de préparation, réservation et remise.

Les états exacts doivent rester alignés avec le modèle métier implémenté.

## BR-503 — Une portion réservée ne peut pas être réservée une seconde fois

Une portion déjà affectée à une réservation ne doit pas pouvoir être attribuée
à une autre réservation.

## BR-504 — Une portion doit respecter les conditions de son offre

Une portion ne doit pas pouvoir être utilisée indépendamment des règles applicables
à l'offre de repas à laquelle elle appartient.

---

# 9. Commande

## BR-601 — Une commande possède un cycle de vie

Une commande ne doit pas être représentée uniquement par un booléen payé/non payé.

Elle possède différents états correspondant à son cycle de vie.

Les états actuellement définis sont :

- `Pending` ;
- `Confirmed` ;
- `ReadyForPickup` ;
- `Completed`.

## BR-602 — Une commande doit être traçable

Les événements importants d'une commande doivent pouvoir être retracés.

Exemples :

- création ;
- paiement ;
- allocation ;
- confirmation ;
- préparation ;
- disponibilité ;
- remise ;
- annulation ;
- remboursement ;
- litige éventuel.

## BR-603 — Une ligne de commande possède une quantité demandée

Chaque ligne de commande possède une quantité demandée.

Cette quantité représente le nombre de portions souhaitées par le client.

La quantité demandée doit être strictement supérieure à zéro.

## BR-604 — Une ligne de commande possède une quantité allouée

Chaque ligne de commande conserve la quantité de portions qui lui ont effectivement
été allouées.

Lors de sa création, la quantité allouée est égale à zéro.

## BR-605 — Une allocation peut être partielle

Une ligne de commande peut être partiellement allouée.

Une allocation partielle ne rend pas automatiquement la commande prête à être remise.

## BR-606 — Une allocation ne peut pas dépasser la quantité demandée

La quantité totale allouée à une ligne de commande ne doit jamais dépasser
la quantité demandée.

Toute allocation qui ferait dépasser cette quantité doit être refusée.

Une allocation refusée ne doit pas modifier la quantité déjà allouée.

## BR-607 — Une allocation doit être strictement positive

Une allocation de zéro ou une quantité négative doit être refusée.

## BR-608 — Une ligne est entièrement allouée lorsque les quantités correspondent

Une ligne de commande est considérée comme entièrement allouée lorsque :

`AllocatedQuantity == Quantity`.

## BR-609 — Une commande créée est en attente

Lorsqu'une commande est créée, son statut initial est `Pending`.

## BR-610 — Une commande ne peut être confirmée que si toutes ses quantités sont allouées

Une commande `Pending` ne peut passer à `Confirmed` que lorsque toutes les quantités
demandées ont été entièrement allouées.

## BR-611 — Une commande déjà confirmée ne peut pas être reconfirmée

Une commande ne peut être confirmée que lorsqu'elle est dans l'état `Pending`.

## BR-612 — Une commande ne peut être prête à récupérer qu'après confirmation

Une commande ne peut passer à `ReadyForPickup` que depuis l'état `Confirmed`.

## BR-613 — Une commande partiellement allouée ne peut pas être prête à récupérer

Une commande dont les quantités demandées ne sont pas entièrement allouées ne peut
pas passer à `ReadyForPickup`.

## BR-614 — Le passage à `ReadyForPickup` est explicite

Le statut `ReadyForPickup` doit résulter d'une transition métier explicite.

Le simple fait qu'une commande soit confirmée ne doit pas automatiquement modifier
son statut.

## BR-615 — Le cycle normal de commande est contrôlé

Le parcours normal est :

`Pending → Confirmed → ReadyForPickup → Completed`

Les transitions directes qui contournent une étape métier obligatoire sont interdites.

---

# 10. Code de remise

## BR-701 — Une commande possède un code de remise

Une commande possède un code permettant d'identifier l'autorisation de remise au client.

Le code est généré lors de la création de la commande.

## BR-702 — Le code de remise doit être présenté lors de la récupération

Le client présente un code de validation au fournisseur du repas.

La validation du code permet de vérifier que la remise du repas est autorisée.

## BR-703 — Le code de remise ne constitue pas à lui seul une autorisation

La possession d'un code ne doit pas suffire à autoriser la remise.

Le système doit également vérifier que la commande est dans un état permettant la remise.

## BR-704 — Un code invalide ne doit pas permettre la remise

Un code invalide, inexistant, expiré, déjà utilisé ou associé à une commande
non éligible à la remise ne doit pas permettre la remise du repas.

## BR-705 — Un code de remise est à usage contrôlé

Une même autorisation de remise ne doit pas pouvoir être utilisée plusieurs fois
pour récupérer plusieurs fois le même repas.

## BR-706 — La remise complète la commande

Après une remise réussie et valide, la commande passe à `Completed`.

---

# 11. Paiement

## BR-801 — Le paiement est effectué avant la remise

Le client doit avoir effectué le paiement avant de récupérer son repas.

## BR-802 — Une commande non payée ne peut pas être remise

Une commande dont le paiement requis n'est pas validé ne doit pas pouvoir être
remise au client.

## BR-803 — Le paiement doit être autorisé avant la remise

La plateforme doit disposer d'une confirmation exploitable indiquant que le paiement
est autorisé ou finalisé selon le moyen de paiement utilisé.

## BR-804 — Le cuisinier ne doit pas encaisser le client au moment de la remise

Le parcours normal ne nécessite pas que le fournisseur encaisse directement le client
lors de la récupération.

## BR-805 — Le paiement ne contourne aucune autre règle métier

Un paiement valide ne rend pas automatiquement une commande éligible à la remise.

Les autres conditions doivent toujours être satisfaites :

- commande éligible ;
- état correct ;
- code valide ;
- repas disponible ;
- règles de sécurité respectées.

---

# 12. Moyens de paiement

## BR-901 — Carte bancaire

Marmite doit pouvoir accepter un paiement par carte bancaire.

## BR-902 — Carte restaurant

Marmite doit prévoir la possibilité d'accepter un paiement par carte restaurant
lorsque le moyen de paiement et le cadre réglementaire le permettent.

Le paiement doit rester entièrement informatisé.

## BR-903 — Le moyen de paiement ne change pas le processus de remise

Quel que soit le moyen de paiement utilisé, le fournisseur du repas doit pouvoir
vérifier l'autorisation de remise selon le même principe métier.

---

# 13. Réservations et concurrence

## BR-1001 — Une réservation doit être atomique

Une réservation doit garantir que deux réservations concurrentes ne peuvent pas
consommer la même quantité disponible.

## BR-1002 — Une réservation refusée ne modifie pas l'état métier

Lorsqu'une réservation échoue, aucune quantité ne doit être consommée.

## BR-1003 — Une réservation doit respecter simultanément les règles métier

Avant d'autoriser une réservation, le système doit vérifier notamment :

- l'offre existe ;
- l'offre est réservable ;
- le fournisseur est autorisé ;
- la quantité demandée est valide ;
- la quantité disponible est suffisante ;
- le client est éligible ;
- la distance autorisée est respectée lorsque le mode de service l'exige ;
- le mode de service choisi est disponible.

---

# 14. Traçabilité

## BR-1101 — Les opérations importantes doivent être traçables

Marmite doit conserver les informations nécessaires permettant de comprendre
ce qui s'est passé lors d'une commande.

## BR-1102 — Les événements critiques ne doivent pas être silencieux

Les opérations ayant un impact :

- financier ;
- sanitaire ;
- commercial ;
- ou opérationnel

doivent laisser une trace exploitable.

## BR-1103 — Les changements de statut importants doivent être traçables

Les changements concernant notamment :

- un utilisateur ;
- un cuisinier ;
- un restaurant ;
- une commande ;
- un paiement ;
- une réservation

doivent pouvoir être audités lorsque cela est nécessaire.

---

# 15. Sécurité

## BR-1201 — La sécurité ne doit pas dépendre du client

Les contrôles critiques doivent être effectués côté serveur.

## BR-1202 — Une validation côté interface ne constitue pas une validation métier

Le fait qu'une application cliente affiche une action comme autorisée ne signifie
pas que l'opération est réellement autorisée.

Le serveur doit appliquer les règles métier.

## BR-1203 — Les autorisations doivent être revérifiées au moment de l'opération

Une autorisation obtenue précédemment ne doit pas être considérée comme suffisante
si l'état métier de l'utilisateur, du fournisseur, de la commande ou de l'offre
a changé.

## BR-1204 — Une suspension doit être immédiatement prise en compte

Lorsqu'un fournisseur est suspendu, les nouvelles opérations sensibles doivent
être refusées même si une autorisation avait été obtenue avant la suspension.

---

# 16. Annulation, remboursement et incidents

## BR-1250 — Une commande peut nécessiter une annulation

Marmite doit pouvoir représenter l'annulation d'une commande lorsqu'une condition
métier l'exige.

## BR-1251 — Une annulation ne doit pas laisser une quantité consommée à tort

Lorsqu'une commande annulée libère des portions encore disponibles à la vente,
les quantités concernées doivent être restaurées selon les règles métier définies.

## BR-1252 — Un remboursement doit correspondre à l'état réel de la commande

Un remboursement ne doit pas être effectué uniquement sur la base d'une action
du client.

Il doit être cohérent avec l'état de la commande, du paiement et de l'annulation.

## BR-1253 — Les incidents doivent être traçables

Les annulations, remboursements, échecs de paiement, litiges et incidents critiques
doivent être enregistrés afin de permettre leur analyse ultérieure.

---

# 17. Réputation et conformité

## BR-1300 — Marmite peut évaluer la qualité du service

La plateforme peut permettre aux clients d'évaluer les fournisseurs de repas.

## BR-1301 — Les évaluations ne doivent pas être manipulables

Les mécanismes de notation ne doivent pas permettre facilement :

- de fausses évaluations ;
- l'auto-évaluation ;
- la multiplication artificielle des évaluations ;
- ou la suppression arbitraire d'avis légitimes.

## BR-1302 — Une mauvaise qualité répétée peut entraîner une action métier

Une accumulation d'incidents ou de mauvaises évaluations peut déclencher
une procédure de contrôle, de suspension ou de désactivation selon les règles
de la plateforme.

Une sanction automatique ne doit toutefois pas remplacer les règles de contrôle
prévues par Marmite.

---

# 18. Règles spécifiques aux modes de service

## BR-1350 — Une offre doit déclarer son mode de service

Une offre de repas doit permettre de déterminer comment le client recevra
ou consommera le repas.

Les modes envisagés sont notamment :

- `OnSite` ;
- `TakeAway` ;
- `Delivery` ou service géolocalisé équivalent.

## BR-1351 — Les conditions de l'offre dépendent de son mode de service

Les règles applicables à une offre doivent être déterminées à partir de son mode
de service.

Par exemple :

- `OnSite` : le client consomme dans l'établissement ;
- `TakeAway` : le repas doit être conditionné pour être emporté ;
- `Delivery` : les règles de localisation et de remise doivent être respectées.

## BR-1352 — Le mode de service ne permet pas de contourner les règles communes

Quel que soit le mode de service, les règles communes concernant notamment :

- l'autorisation du fournisseur ;
- la sécurité ;
- la disponibilité ;
- le paiement ;
- la traçabilité

restent obligatoires.

---

# 19. Évolution des règles

## BR-1401 — Toute nouvelle règle validée doit être documentée

Lorsqu'une nouvelle règle métier est validée, elle doit être ajoutée à ce document.

## BR-1402 — Une modification de règle doit être explicitement décidée

Une règle existante ne doit pas être modifiée uniquement pour résoudre un problème
technique.

La modification doit être discutée et validée.

## BR-1403 — Les tests doivent suivre les règles

Lorsqu'une règle métier change, les tests correspondants doivent être créés,
modifiés ou supprimés.

---

# 20. Règles à préciser

Cette section contient uniquement les sujets identifiés mais qui nécessitent
encore une décision métier précise.

## Utilisateur / identité

- méthode exacte de vérification d'identité ;
- documents nécessaires ;
- âge minimum éventuel ;
- gestion d'un compte bloqué ;
- gestion d'une identité frauduleuse ;
- récupération de compte ;
- règles exactes de suppression de compte ;
- gestion des comptes multiples ;
- lien entre identité personnelle et activité professionnelle.

## Cuisinier maison

- documents obligatoires ;
- contrôles sanitaires précis ;
- conditions exactes de passage `PendingValidation → Active` ;
- conditions exactes de rejet ;
- conditions exactes de suspension ;
- durée d'une suspension ;
- conditions de réactivation ;
- gestion des récidives ;
- règles précises en cas d'incident sanitaire ;
- règles fiscales et administratives applicables.

## Restaurant / professionnel

- documents complémentaires au SIREN ;
- vérification automatique ou manuelle du SIREN ;
- vérification de l'activité déclarée ;
- documents sanitaires et administratifs obligatoires ;
- conditions exactes de passage `PendingValidation → Active` ;
- gestion des établissements multiples d'une même entreprise ;
- gestion des changements de SIREN ;
- gestion d'une entreprise fermée ou inactive ;
- gestion des sanctions administratives ;
- conditions exactes de suspension ;
- conditions de réactivation.

## Modes de service

- liste définitive des modes de service ;
- règles précises de consommation sur place ;
- réservation d'une table éventuelle ;
- durée d'une réservation sur place ;
- fonctionnement du retrait à emporter ;
- fonctionnement de la livraison ;
- responsabilité du transport ;
- conditions de remise pour chaque mode.

## Géolocalisation

- comportement lorsque la localisation du client est inconnue ;
- comportement lorsque la localisation du fournisseur est inconnue ;
- précision minimale des coordonnées ;
- possibilité de définir manuellement une localisation ;
- comportement lorsqu'un utilisateur change de localisation ;
- règle exacte de calcul de distance ;
- gestion des cas limites autour des 5 km ;
- adresse de retrait versus localisation du domicile ;
- zones urbaines où une distance à vol d'oiseau n'est pas représentative.

## Repas

- quantité maximale par offre ;
- durée de disponibilité d'une offre ;
- heure limite de réservation ;
- règles de conservation ;
- température et sécurité alimentaire ;
- informations obligatoires sur les ingrédients ;
- gestion des allergènes ;
- règles concernant les contenants ;
- règles concernant les ustensiles ;
- photos et informations obligatoires ;
- règles concernant les portions ;
- conditions d'étiquetage.

## Réservations

- expiration d'une réservation ;
- annulation par le client ;
- annulation par le fournisseur ;
- libération automatique des quantités ;
- comportement après échec d'allocation ;
- concurrence entre réservations simultanées ;
- réservation d'une quantité partielle ;
- délai maximal avant retrait.

## Commandes

- commande comportant plusieurs lignes ;
- commande partiellement disponible ;
- annulation ;
- remboursement ;
- expiration ;
- commande non récupérée ;
- transfert ou remplacement d'une commande ;
- litiges ;
- commande en retard ;
- commande partiellement remise.

## Code de remise

- durée de validité ;
- comportement après expiration ;
- nombre maximal de tentatives ;
- comportement en cas de code compromis ;
- procédure de remplacement ;
- procédure lorsque le client n'a plus accès à son code.

## Paiement

- autorisation vs capture ;
- remboursement total ;
- remboursement partiel ;
- paiement échoué ;
- paiement annulé ;
- litige bancaire ;
- commissions ;
- frais ;
- fiscalité ;
- règles précises concernant la carte restaurant ;
- comportement lorsque le paiement est autorisé mais non capturé ;
- gestion des doubles paiements.

## Réputation

- notation du fournisseur ;
- notation du client ;
- impact des évaluations ;
- gestion des abus ;
- seuils pouvant entraîner une suspension ;
- droit de réponse ;
- traitement des signalements.

---

# 21. Règle de développement du projet

## BR-1501 — Une fonctionnalité métier doit être développée à partir des règles

Avant d'implémenter un nouveau module :

1. identifier les Business Rules concernées ;
2. vérifier qu'elles sont suffisamment précises ;
3. ajouter toute règle validée manquante dans ce document ;
4. implémenter le domaine ;
5. ajouter les tests unitaires ;
6. ajouter les tests d'intégration ;
7. exécuter le build ;
8. exécuter les tests ;
9. exécuter `git diff --check` ;
10. vérifier le `git status` ;
11. commit ;
12. push.

## BR-1502 — Un module n'est pas considéré terminé tant que les tests ne passent pas

Le workflow de référence est :

`Business Rules → Domain → Application → API/Persistence → Unit Tests → Integration Tests → Build → Commit → Push`

Une fonctionnalité ne doit pas être déclarée terminée lorsqu'elle compile seulement.

## BR-1503 — Un problème technique ne doit pas entraîner une modification silencieuse de la règle métier

Si l'implémentation est difficile, on adapte l'implémentation.

On ne modifie pas la règle métier uniquement pour faire passer un test ou simplifier
le code.

## BR-1504 — Un module doit être livré de manière atomique

Pour chaque module :

1. règles métier identifiées ;
2. règles manquantes ajoutées ;
3. implémentation terminée ;
4. tests unitaires verts ;
5. tests d'intégration verts ;
6. build vert ;
7. `git diff --check` vert ;
8. working tree propre ;
9. commit explicite ;
10. push confirmé.

Un module ne doit pas être considéré comme terminé si une de ces étapes critiques
échoue.

---

# 22. Philosophie métier Marmite

## BR-1601 — La confiance est une condition fondamentale de la plateforme

Marmite doit privilégier la confiance et la sécurité plutôt que la facilité
d'inscription ou de vente.

## BR-1602 — Les contrôles doivent être proportionnels au risque

Les contrôles appliqués à un utilisateur, un cuisinier ou un restaurant doivent
être adaptés au niveau de risque de l'activité exercée.

## BR-1603 — Une activité professionnelle ne bénéficie pas d'un passe-droit

Le statut de restaurant ou d'entreprise ne dispense pas du respect des règles
de sécurité, de paiement, de traçabilité et de conformité de Marmite.

## BR-1604 — Les règles métier critiques doivent être impossibles à contourner

Une fonctionnalité ne doit pas pouvoir être utilisée par un autre endpoint,
un autre rôle, un autre mode de service ou une modification côté client pour
contourner une règle métier critique.

## BR-1605 — Les décisions métier importantes doivent rester explicites

Lorsqu'une décision modifie le comportement de la plateforme, elle doit être
représentée explicitement dans les règles métier et dans le modèle métier.

Les exceptions cachées dans le code sont à éviter.