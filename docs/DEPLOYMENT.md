# Marmite — Hébergement gratuit (v1)

> Offres vérifiées le **6 décembre 2026**. Les conditions des offres gratuites changent souvent : relisez les pages officielles avant de vous engager.
> Aucun déploiement n'a été effectué par Claude (les comptes d'hébergement sont les vôtres) : ce guide décrit la marche à suivre, et tout est déjà préparé dans le dépôt (`render.yaml`, `backend/Dockerfile`, `backend/docker-compose.yml`).

## Architecture cible

```text
Navigateur ──► Frontend Angular (site statique)   Render (static) · Cloudflare Pages · GitHub Pages
                    │  HTTPS + JWT
                    ▼
               API ASP.NET Core (Docker)          Render (service web gratuit)
                    │  TLS
                    ▼
               PostgreSQL (facultatif au début)   Neon (plan gratuit)
```

## Voie la plus rapide : tout sur Render avec le Blueprint (≈ 10 min, sans base de données)

Le fichier `render.yaml` (racine du dépôt) décrit l'API et le site. Par défaut l'API tourne avec le **stockage en mémoire et les données de démonstration** : rien à configurer côté base, et vous voyez l'application complète tout de suite. Les données sont perdues à chaque redémarrage (l'API s'endort après 15 min sans trafic).

1. Poussez la branche sur GitHub, puis Render → *New* → *Blueprint* → choisissez le dépôt `Marmite`.
2. Render demande les variables sans valeur par défaut : `Admin__Email` (ex. `admin@marmite.test`) et `Admin__Password` (≥ 8 caractères). Laissez `ConnectionStrings__MarmiteDatabase` vide pour l'instant.
3. Déployez. Attendez le premier démarrage (build Docker de quelques minutes), puis ouvrez l'URL du site (`https://marmite-web.onrender.com`).
4. Comptes de démonstration (mot de passe `demo1234`) : `client@marmite.test`, `vendeur@marmite.test`, `boulangerie@marmite.test`, `nadia@marmite.test`, `nouveau@marmite.test` (vendeur à valider). Administrateur : celui défini à l'étape 2.

Si Render a ajouté un suffixe aux noms (nom déjà pris), corrigez deux variables : `API_URL` (service `marmite-web`) et `Cors__AllowedOrigins__0` (service `marmite-api`), puis redéployez le site.

Plan gratuit Render : 750 h d'instance par mois ; l'API s'endort après 15 min sans trafic et met environ une minute à se réveiller ; système de fichiers éphémère.

## Passer à une vraie base : Neon (permanent, gratuit)

Plan gratuit Neon : 1 Go de stockage, mise en veille après 5 min d'inactivité (réveil < 1 s), sans carte bancaire.

1. Créez un projet Neon (région Europe) et copiez la **chaîne de connexion** (format `postgresql://utilisateur:motdepasse@hôte/base?sslmode=require`) : l'API accepte directement ce format.
2. Sur Render, service `marmite-api`, variables :

| Variable | Valeur |
|---|---|
| `Persistence__Provider` | `Postgres` |
| `ConnectionStrings__MarmiteDatabase` | la chaîne Neon |
| `Seed__Demo` | `false` (ou laissez `true` pour garder les comptes de démo) |

3. Redéployez. Au premier démarrage, les tables sont créées (`Database__Initialization=EnsureCreated`) et l'administrateur est créé.

> Avant de conserver des données réelles, générez les migrations EF puis passez à `Database__Initialization=Migrate` (voir `BACKEND-STATUS.md`, section 2).

## Essayer en local

```bash
# Tout en Docker (API + PostgreSQL) — http://localhost:5034
docker compose -f backend/docker-compose.yml up --build

# Ou l'API seule, sans base (mémoire + démo) :
cd backend/src/Marmite.Api
Persistence__Provider=InMemory dotnet run        # http://localhost:5034

# Front (autre terminal) : éditer frontend/public/config.json → { "apiBaseUrl": "http://localhost:5034", "useMock": false }
cd frontend && npm install && npm start          # http://localhost:4200
```

En développement, l'administrateur est `admin@marmite.test` / `admin1234` (même compte que le mode démo du front) ; les comptes de démo ont le mot de passe `demo1234`.

## Variables d'environnement de l'API

| Variable | Rôle | Défaut |
|---|---|---|
| `Persistence__Provider` | `Postgres` ou `InMemory` | `Postgres` |
| `ConnectionStrings__MarmiteDatabase` | chaîne Npgsql **ou** URL `postgres://…` | — |
| `Database__Initialization` | `EnsureCreated` · `Migrate` · `None` | `EnsureCreated` |
| `Jwt__Key` | clé de signature, **≥ 32 caractères, secrète** (obligatoire) | — |
| `Jwt__ExpiresMinutes` | durée de la session | `480` |
| `Admin__Email` / `Admin__Password` | administrateur créé au démarrage | — |
| `Cors__AllowedOrigins__0` | origine du front autorisée (répéter `__1`, `__2`…) | aucune |
| `Seed__Demo` | crée les comptes et offres de démonstration | `false` |
| `Offers__DefaultRadiusKm` / `Offers__MaxRadiusKm` | rayon local par défaut / plafond (BR-231, BR-234) | `5` / `50` |
| `Orders__ExpirationIntervalSeconds` | fréquence du traitement d'expiration | `30` |
| `RateLimiting__AuthPermitPerMinute` | tentatives de connexion/inscription par IP et par minute | `20` |
| `ForwardedHeaders__Enabled` | derrière un proxy de confiance (Render…) : lit l'IP réelle | `false` |
| `PORT` | port d'écoute fourni par l'hébergeur | `8080` (image) |

## Ce qu'il faut savoir

- **Réveil lent** : API endormie (~1 min) puis base endormie (< 1 s). Acceptable pour une démo ou un lancement, pas pour une exploitation continue ; le palier payant le plus bas de Render supprime l'endormissement.
- **Pas de paiement réel** : la v1 simule le paiement. Un vrai prestataire (carte, titres-restaurant) a des frais et des obligations contractuelles ; il se branche derrière `IPaymentGateway`.
- **Recherche d'adresse** : le frontend utilise la Base Adresse Nationale (api-adresse.data.gouv.fr), gratuite et sans clé, pour les adresses françaises.
- **Alternative cohérente avec votre stack** : Azure App Service (niveau gratuit F1, quotas CPU journaliers) pour l'API — non vérifié ici.
- **Secrets** : ne mettez jamais `Jwt__Key` ni les mots de passe dans le dépôt ; `render.yaml` génère la clé automatiquement.
- **Non testé ici** : le build de l'image Docker et le mode PostgreSQL n'ont pas pu être exécutés dans l'espace de travail de Claude (voir `BACKEND-STATUS.md`, section 4).
