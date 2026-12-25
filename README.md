# Marmite

Plateforme de vente de repas locaux : **clients**, **vendeurs** (cuisiniers, boulangeries, restaurants…) et **administrateurs**.

| Dossier | Contenu |
|---|---|
| `backend/` | API ASP.NET Core (.NET 10), Clean Architecture / DDD, PostgreSQL ou stockage mémoire |
| `frontend/` | Application Angular 22 (mode démo intégré ou API réelle) |
| `docs/` | Règles métier (`BUSINESS-RULES.md`), contrat d'API, état du backend, déploiement gratuit |

## Démarrage rapide (sans base de données)

```bash
# Terminal 1 — API en mémoire avec données de démonstration
cd backend/src/Marmite.Api
Persistence__Provider=InMemory dotnet run          # http://localhost:5034

# Terminal 2 — front branché sur l'API (frontend/public/config.json : "useMock": false)
cd frontend && npm install && npm start            # http://localhost:4200
```

Comptes de démonstration (mot de passe `demo1234`) : `client@marmite.test`, `vendeur@marmite.test` ; administrateur : `admin@marmite.test` / `admin1234` (développement uniquement).

## Tests

```bash
dotnet test backend/Marmite.slnx                   # unitaires + intégration (API en mémoire)
cd frontend && npm test                            # tests du front
API=http://localhost:5034 python3 backend/tests/e2e/smoke_flow.py   # parcours de bout en bout
```

## Documentation

- [Règles métier](docs/BUSINESS-RULES.md)
- [Contrat d'API](docs/API-CONTRACT.md)
- [État du backend et points à valider](docs/BACKEND-STATUS.md)
- [Déploiement gratuit (Render + Neon)](docs/DEPLOYMENT.md)
- [Plan de lancement : domaine .fr, SEO, publicité, légal](docs/LAUNCH-PLAN.md)
