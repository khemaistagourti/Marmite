# Marmite — État du backend (v1)

> Mis à jour le 6 décembre 2026. Remplace l'ancien `BACKEND-PLAN.md` : tout le plan a été réalisé, ce document dit **ce qui est fait, ce qui a été vérifié et ce qu'il reste à valider chez vous**.
> Règles : `BUSINESS-RULES.md` · Contrat d'API : `API-CONTRACT.md` · Déploiement : `DEPLOYMENT.md`.

## 1. Ce qui est réalisé

| Domaine | Réalisation | Règles |
|---|---|---|
| Comptes et rôles | Inscription client / vendeur, connexion, `Customer` · `Cook` · `Admin`, administrateur créé depuis la configuration, mot de passe haché (PBKDF2-SHA512, 210 000 itérations), jeton HS256 signé | BR-030..034 |
| Autorisation | Rôle et statut **relus en base à chaque requête** (une suspension agit tout de suite), cloisonnement : un client ne voit que ses commandes, un vendeur que les siennes, l'admin tout | BR-023, BR-033, BR-034 |
| Offres | Titre, description, allergènes (14), conservation, point de retrait, créneau, retrait d'offre, recherche par proximité (haversine, 5 km par défaut, plafond configurable), vendeurs actifs uniquement | BR-231..235, BR-675..677 |
| Commandes | Identifiant technique (Guid) distinct du code de retrait ; code à 6 chiffres tiré avec un générateur cryptographique, visible du seul client propriétaire ; stock réservé à la création ; prix figé | BR-410..415 |
| Cycle de vie | allocation → confirmation → prête → remise ; expiration à 30 min, remise tardive jusqu'à 4 h ; verrouillage du code après 5 essais ; journal d'événements | BR-300..441, BR-406 |
| Paiement | Simulé par défaut derrière `IPaymentGateway` ; **Stripe Checkout** activable (`Payments__Provider=Stripe`) : page de paiement hébergée, confirmation par webhook signé idempotent, remboursement automatique d'un paiement inutilisable ; annulation avec remboursement et restitution du stock | BR-505, BR-524, BR-543/544 |
| Exploitation | CORS, limitation des tentatives de connexion (par IP), format d'erreur `{ code, message }`, conflit de concurrence → 409, expiration automatique en tâche de fond, `Dockerfile`, `docker-compose`, `render.yaml`, journaux sans secret | BR-012, BR-013, BR-711 |

Écart du plan initial corrigé : le mot de passe de la base n'est plus écrit dans les journaux.

## 2. Stockage : deux modes

| Mode | Réglage | Usage |
|---|---|---|
| PostgreSQL (EF Core / Npgsql) | `Persistence__Provider=Postgres` (défaut) + `ConnectionStrings__MarmiteDatabase` | production, `docker compose` |
| Mémoire | `Persistence__Provider=InMemory` | démonstration gratuite, tests, premier regard sur l'application |

Le schéma PostgreSQL est créé au démarrage (`Database__Initialization=EnsureCreated`, base vide). Les anciennes migrations EF décrivaient un modèle périmé : elles ont été supprimées. Avant de conserver des données réelles, générez une migration initiale puis passez à `Database__Initialization=Migrate` :

```bash
cd backend
dotnet ef migrations add Initial -p src/Marmite.Persistence -s src/Marmite.Api -o Migrations
```

## 3. Vérifications effectuées (6 décembre 2026)

Dans l'espace de travail de Claude, **sans accès à NuGet** (donc sans EF Core ni Npgsql) :

| Vérification | Résultat |
|---|---|
| Compilation Domain, Application, Contracts, Infrastructure.Common, Api (stockage mémoire) | 0 erreur |
| 261 tests unitaires (les sources de `Marmite.UnitTests`, exécutées avec un substitut local de xUnit) | 261 réussis |
| 11 tests d'intégration HTTP (sources de `Marmite.IntegrationTests`, API démarrée en mémoire) | 11 réussis |
| Parcours de recette `backend/tests/e2e/smoke_flow.py` contre l'API démarrée (client, vendeur, admin, ~40 contrôles) | 0 échec |
| Front Angular réel branché sur l'API réelle (navigateur) : offres, commande, paiement, code, écrans vendeur et admin | aucune erreur HTTP |
| CORS, limitation de débit, JSON invalide, jeton invalide | conformes |

## 4. Ce qui n'a PAS pu être vérifié — à faire chez vous (15 minutes)

**Paiement Stripe (ajouté le 18 décembre 2026)** — vérifié : 287 tests unitaires au total (dont la signature des webhooks et tout le cycle de confirmation / remboursement), et `backend/tests/e2e/payments_flow.py` contre l'API réelle en mode Stripe (webhook non signé ou périmé refusé, paiement direct interdit, rejeu sans double paiement). **Non vérifié** : les appels HTTP réels vers l'API de Stripe (création de la session, remboursement) — pas de clé ni d'accès réseau dans l'espace de travail. Avec une clé **de test** : `STRIPE_LIVE_TEST=1 API=… WEBHOOK_SECRET=… python3 backend/tests/e2e/payments_flow.py`, puis un paiement avec la carte de test Stripe `4242 4242 4242 4242`.

La couche PostgreSQL et l'image Docker n'ont jamais été compilées ni exécutées : l'espace de travail n'a ni NuGet ni base. Elles sont écrites avec soin mais **à valider** :

1. `dotnet build backend/Marmite.slnx` — compile `Marmite.Persistence` et `Marmite.Infrastructure` (EF Core).
2. `dotnet test backend/Marmite.slnx` — les tests utilisent les vraies bibliothèques xUnit et `WebApplicationFactory`.
3. `docker compose -f backend/docker-compose.yml up --build` puis :
   `API=http://localhost:5034 python3 backend/tests/e2e/smoke_flow.py` — rejoue tout le parcours **contre PostgreSQL**.

Points précis à surveiller si quelque chose échoue (liste des zones à risque, par ordre de probabilité) :

- mapping EF de `Order` (propriétaire `Line`, collection `Events` par champ `_events`, clé étrangère `OrderId` de type fort) dans `Marmite.Persistence/Orders/OrderConfiguration.cs` ;
- requêtes `list.Contains(x.Id)` sur identifiants fortement typés (`GetManyAsync` des dépôts) ;
- création des colonnes `xmin` (jeton de concurrence) par `EnsureCreated` ;
- build de l'image (`backend/Dockerfile`).

Le test d'intégration `smoke_flow.py` est le plus rapide pour les repérer : il échoue tout de suite si le mapping est faux.

## 5. Choix de conception à connaître

- Écritures sérialisées côté serveur en mode mémoire (pas de transaction) ; avec PostgreSQL, l'intégrité repose sur le jeton `xmin` des offres et des commandes (409 en cas de conflit).
- Les anciens contrôleurs (`/api/meals`, `/api/cooks`, `/api/users`) subsistent, réservés à l'administrateur ; ils ne servent pas au front.
- La limitation de débit (20 tentatives/minute/IP sur connexion et inscription) est en mémoire : suffisante pour une instance unique.
- Les horaires sont toujours stockés en UTC.
