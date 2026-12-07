# Marmite — Frontend Angular

Application Angular 22 (composants autonomes, signaux, routes chargées à la demande) pour les trois rôles de Marmite : **client**, **vendeur** et **administrateur**.

Le serveur reste la source de vérité (BR-012, BR-620) : l'interface affiche les règles et les refus, elle ne les remplace pas. Le contrat d'API attendu est décrit dans [`../docs/API-CONTRACT.md`](../docs/API-CONTRACT.md).

## Démarrer

```bash
npm install
npm start          # http://localhost:4200
npm test           # 71 tests (Vitest)
npm run build      # production → dist/marmite-web/browser
```

## Mode démo ou API réelle

La configuration est lue **au démarrage** dans `public/config.json` (pas de recompilation pour changer d'environnement) :

```json
{ "apiBaseUrl": "http://localhost:5034", "useMock": true }
```

- `useMock: true` — données fictives en mémoire (`MockMarmiteApi`). Comptes : `client@marmite.test` / `demo1234`, `vendeur@marmite.test` / `demo1234`, `nouveau@marmite.test` (vendeur en attente de validation), `admin@marmite.test` / `admin1234`. Un panneau en pied de page permet d'avancer l'horloge simulée pour voir l'expiration à 30 min puis la fenêtre de 4 h.
- `useMock: false` — appelle l'API ASP.NET Core à `apiBaseUrl` (`HttpMarmiteApi`).

## Organisation

```text
src/app/
  core/        modèles, contrat (api.ts), API HTTP et API démo, authentification, gardes, libellés
  shared/      badge de statut, carte d'offre, recherche d'adresse, notifications
  features/
    customer/  offres autour de moi, détail d'offre, mes commandes
    orders/    suivi de commande (code de retrait, compte à rebours, historique)
    cook/      tableau de bord, offres, commandes à traiter, remise
    admin/     validation/suspension des vendeurs et utilisateurs, supervision
    auth/      connexion, inscription
```

## Règles métier visibles dans l'interface

| Règle | Où |
|---|---|
| Rayon local de 5 km (BR-231) | liste des offres (`LOCAL_RADIUS_KM`) |
| Allergènes et conservation visibles (BR-651) | détail d'une offre |
| Point de retrait connu avant de commander (BR-692) | détail d'une offre, commande |
| Code de retrait réservé au client, jamais au vendeur (BR-403) | suivi de commande |
| Délais 30 min / 4 h pilotés par l'horloge du serveur (BR-439) | suivi de commande |
| Vendeur non validé : aucune publication (BR-103) | espace vendeur |
| Transitions de statut contrôlées (BR-104) | espace admin |

## Tests

`mock-api.spec.ts` encode les règles de `BUSINESS-RULES.md` (nommées `BR-xxx`) : il sert de spécification exécutable pour le backend (voir `../docs/BACKEND-STATUS.md`).

## Référencement (SEO)

- `SeoService` pose titre, description, canonical, robots et Open Graph à chaque navigation (données `data.seo` des routes ; `noindex` pour les pages privées).
- Les pages éditoriales sont **prérendues** au build (`src/app/app.routes.server.ts`, sortie statique) ; le reste est rendu dans le navigateur.
- `npm run build` exécute `scripts/post-build.mjs` : crée `index.html` (accueil) et `404.html` (repli SPA) à partir de `index.csr.html`.
- `npm run set:url -- https://www.mondomaine.fr` remplace l'URL publique (canonical, JSON-LD, robots, sitemap).
- Identité légale du site : `src/app/core/site.ts`.
