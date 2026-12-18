# Plan de lancement Marmite (vue CTO)

État au 7 décembre 2026. Ce document dit **ce qui est fait, ce qui reste, dans quel ordre**, et ce qui ne dépend pas du code.

## 1. Où on en est

| Sujet | État |
|---|---|
| API .NET + front Angular | En ligne en test sur Render (gratuit) : `marmite-voisin.fr` (ancienne adresse `marmite-kt-web.onrender.com`) |
| Règles métier (commandes, code de retrait, expiration, rôles) | Implémentées et testées (261 tests unitaires, 11 d'intégration, parcours E2E) |
| Paiement | **Simulé** (aucun débit) |
| Données | **En mémoire** : remises à zéro à chaque redémarrage |
| SEO technique | Fait (voir §3) |
| Domaine `.fr`, pages légales complétées, vrai paiement, vraie base, publicité | **À faire** |

## 2. Domaine `.fr`

Le `.fr` n'est pas gratuit : compter **environ 6 à 7 € HT par an** chez les registrars français (BookMyName, Ikoula, LWS, OVHcloud, Gandi…). Attention au **prix de renouvellement** : certains passent de ~7 € à plus de 25 € la 2ᵉ année.

L'hébergement, lui, reste gratuit : Render accepte un domaine personnalisé (certificat HTTPS inclus) sur le site et sur l'API. Un particulier doit fournir date et lieu de naissance à l'achat.

Une fois le domaine acheté :

1. Render → service `marmite-kt-web` → *Settings → Custom Domains* → ajouter `www.mondomaine.fr` (et le domaine nu), puis créer chez le registrar les enregistrements DNS indiqués par Render.
2. Idem pour l'API (par exemple `api.mondomaine.fr`).
3. Dans le dossier `frontend` : `npm run set:url -- https://www.mondomaine.fr` (met à jour canonical, Open Graph, JSON-LD, `robots.txt`, `sitemap.xml`).
4. Variables Render de l'API : `Cors__AllowedOrigins__0` = `https://www.mondomaine.fr`.
5. Commande de build du site : remplacer l'URL de l'API écrite dans `config.json` par `https://api.mondomaine.fr`.
6. Pousser, vérifier, puis déclarer le site dans **Google Search Console** et **Bing Webmaster Tools** et soumettre `sitemap.xml`.

## 3. Référencement (SEO)

**Fait dans le code**

- Titre, description, canonical, robots et Open Graph par page (`SeoService`), `noindex` sur les espaces privés (connexion, commandes, vendeur, admin) et sur les fiches d'offres (éphémères).
- 7 pages éditoriales **prérendues en HTML** au build : Comment ça marche, Devenir vendeur, FAQ, mentions légales, confidentialité, cookies, CGU.
- `robots.txt`, `sitemap.xml`, données structurées (WebSite, Organization), manifest, icônes, image de partage.
- Contenu de repli lisible sans JavaScript sur la page d'accueil. Bundle initial léger (~97 ko transférés).

**Ce que le code ne fait pas à ta place (l'essentiel du SEO)**

- **Du contenu utile et vrai** : articles anti-gaspi, recettes, pages par ville **seulement quand il y a de l'offre réelle** (des pages vides par ville seraient considérées comme du spam).
- **Des liens entrants** : annuaires locaux, presse locale, partenariats avec commerçants, réseaux sociaux.
- **Google Business Profile** et présence locale.
- La page d'accueil (liste d'offres selon la position) reste rendue dans le navigateur : Google sait l'exécuter, mais plus lentement. Si le trafic naturel devient stratégique, étape suivante : rendu serveur de pages « offres à <ville> ».

## 4. Publicité et modèle économique

Verdict honnête : **la publicité ne sera pas ta première source de revenus**, et la mettre trop tôt dégrade l'expérience de commande.

Prérequis AdSense (Google) :

- un site à toi (domaine propre) et une **politique de confidentialité** ;
- dans l'Espace économique européen, une **plateforme de gestion du consentement (CMP) certifiée Google et compatible TCF** obligatoire pour les annonces personnalisées depuis le 16 janvier 2024 (Google propose une CMP gratuite dans AdSense, à vérifier dans *Confidentialité et messagerie*) ;
- assez de **contenu public original** : une application dont l'essentiel est derrière un compte est souvent refusée. D'où l'intérêt des pages éditoriales et d'un blog.

Ordre recommandé :

1. **Commission** sur chaque commande (le modèle naturel d'une place de marché).
2. **Offres sponsorisées / mises en avant** par les commerçants (vente directe, sans régie).
3. **Partenariats locaux** (communes, associations anti-gaspi, enseignes).
4. **AdSense** seulement quand le trafic le justifie, avec bandeau de consentement ; jamais dans le tunnel de commande.

## 5. Obligations légales et sanitaires (à traiter avant d'ouvrir au public)

Je ne suis pas juriste : à faire valider.

- **Sanitaire côté vendeurs** : en France, vendre des plats préparés implique en général une **déclaration d'activité auprès de la DDPP** (hors vente vraiment occasionnelle), le respect du paquet hygiène et de la chaîne du froid, une formation à l'hygiène alimentaire, l'information sur les **14 allergènes**. Marmite est un intermédiaire, mais doit **recueillir et vérifier ces éléments à l'inscription** (SIRET obligatoire, attestation de déclaration, engagement sur les allergènes) avant de rendre un vendeur visible. Aujourd'hui le SIRET est facultatif (mode test).
- **Pages légales** : compléter `frontend/src/app/core/site.ts` (éditeur, adresse, SIRET, directeur de publication, hébergeur) et faire relire les modèles (mentions légales, confidentialité, cookies, CGU).
- **RGPD** : registre des traitements, durées de conservation (placeholder dans la politique), procédure d'exercice des droits.
- **Plateforme** : obligations d'information du consommateur des plateformes en ligne, déclaration annuelle des revenus des vendeurs à l'administration fiscale (DAC7) si le seuil est atteint, assurance responsabilité civile.
- **Statut juridique de l'éditeur** : micro-entreprise ou société avant de percevoir des commissions.

## 6. Paiement réel

Le paiement simulé doit être remplacé par un prestataire **place de marché** (répartition entre vendeur et plateforme, vérification d'identité des vendeurs) : Stripe Connect, Mangopay ou Lemon Way par exemple. **Ce n'est pas gratuit** : commission par transaction. L'interface `IPaymentGateway` isole déjà ce changement dans le back-end.

**État au 18 décembre 2026 :** premier jalon livré — paiement par carte via Stripe Checkout (mode test, voir `DEPLOYMENT.md` et BR-524) : toutes les sommes arriveraient sur le compte Stripe de l'exploitant. La **répartition vers les vendeurs** (Connect, vérification d'identité des vendeurs) reste à faire et à valider juridiquement avant d'encaisser pour le compte de tiers.

## 7. Ce qu'il faut durcir côté technique

1. **Base permanente** : valider la couche EF Core/Postgres (non compilée à ce jour) sur ta machine (`dotnet test`, `docker compose up`), puis brancher **Neon** (gratuit) ; sauvegardes.
2. **Réveil de l'API** : le plan gratuit s'endort après 15 min. Pour un test public, un ping toutes les 10 min (UptimeRobot, gratuit) l'évite ; pour un vrai lancement, un plan payant d'instance.
3. **E-mails transactionnels** (confirmation de compte, mot de passe oublié, commande prête) : non implémentés, à ajouter avec un fournisseur d'e-mail (offre gratuite au départ).
4. **Supervision** : alertes sur `/api/health`, journaux, suivi d'erreurs.
5. **Sécurité** : secrets uniquement dans Render, mot de passe admin fort, compte de démonstration désactivé en production (`Seed__Demo=false`).
6. **Mesure d'audience respectueuse** (Cloudflare Web Analytics, Plausible…) : à ajouter avec la politique de cookies mise à jour.

## 8. Feuille de route proposée

| Phase | Contenu | Coût |
|---|---|---|
| 0 — cette semaine | Acheter le `.fr`, compléter `site.ts`, Search Console, relire les pages légales | ~7 €/an |
| 1 — 2 à 3 semaines | Valider Postgres + Neon, e-mails, inscription vendeur avec SIRET/déclaration, `Seed__Demo=false` | 0 € |
| 2 — avant ouverture | Paiement réel (Stripe Connect ou équivalent), statut juridique, assurance | commissions |
| 3 — croissance | Contenu SEO, partenariats, offres sponsorisées, puis AdSense avec CMP | variable |
