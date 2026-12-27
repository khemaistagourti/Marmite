import { Routes } from '@angular/router';
import { authGuard, guestGuard, homeGuard, roleGuard } from './core/guards';
import { RouteSeo } from './core/seo.service';

/** Pages privées ou sans valeur pour un moteur de recherche. */
const PRIVATE = { seo: { noindex: true } satisfies RouteSeo };

const publicPage = (description: string) => ({ seo: { description } satisfies RouteSeo });

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    canActivate: [homeGuard],
    title: 'Marmite — repas locaux à emporter, surplus et invendus près de chez vous',
    data: publicPage(
      'Trouvez des repas faits maison, des surplus et des invendus à petit prix près de chez vous : restaurants, boulangeries, traiteurs et cuisiniers locaux. Retrait sur place.',
    ),
    loadComponent: () => import('./features/customer/offers-page').then((m) => m.OffersPage),
  },
  {
    path: 'comment-ca-marche',
    title: 'Comment ça marche — Marmite',
    data: publicPage(
      'Réservez un repas près de chez vous, payez en ligne et retirez-le sur place avec un code. Marmite lutte contre le gaspillage alimentaire avec les commerçants et cuisiniers du quartier.',
    ),
    loadComponent: () =>
      import('./features/public/public-pages').then((m) => m.HowItWorksPage),
  },
  {
    path: 'devenir-vendeur',
    title: 'Devenir vendeur — Marmite',
    data: publicPage(
      'Restaurateur, boulanger, traiteur ou cuisinier : vendez vos portions et vos invendus aux habitants de votre quartier avec Marmite. Inscription gratuite pendant la phase de test.',
    ),
    loadComponent: () =>
      import('./features/public/public-pages').then((m) => m.BecomeSellerPage),
  },
  {
    path: 'affiche',
    title: 'Affiche à imprimer — Marmite',
    data: PRIVATE,
    loadComponent: () => import('./features/public/poster-page').then((m) => m.PosterPage),
  },
  {
    path: 'faq',
    title: 'Questions fréquentes — Marmite',
    data: publicPage(
      'Rayon de recherche, paiement, code de retrait, retard, allergènes, inscription vendeur : les réponses aux questions fréquentes sur Marmite.',
    ),
    loadComponent: () => import('./features/public/public-pages').then((m) => m.FaqPage),
  },
  {
    path: 'mentions-legales',
    title: 'Mentions légales — Marmite',
    data: publicPage('Mentions légales du site Marmite : éditeur, hébergeur et propriété intellectuelle.'),
    loadComponent: () => import('./features/public/legal-pages').then((m) => m.LegalNoticePage),
  },
  {
    path: 'confidentialite',
    title: 'Politique de confidentialité — Marmite',
    data: publicPage('Comment Marmite collecte, utilise et protège vos données personnelles, et comment exercer vos droits.'),
    loadComponent: () => import('./features/public/legal-pages').then((m) => m.PrivacyPage),
  },
  {
    path: 'cookies',
    title: 'Cookies — Marmite',
    data: publicPage('Marmite n’utilise aucun cookie publicitaire ; seul un stockage local nécessaire au fonctionnement est utilisé.'),
    loadComponent: () => import('./features/public/legal-pages').then((m) => m.CookiesPage),
  },
  {
    path: 'cgu',
    title: 'Conditions d’utilisation — Marmite',
    data: publicPage('Conditions générales d’utilisation de la plateforme Marmite pour les clients et les vendeurs.'),
    loadComponent: () => import('./features/public/legal-pages').then((m) => m.TermsPage),
  },
  {
    path: 'offers/:id',
    title: 'Marmite — offre',
    data: PRIVATE,
    loadComponent: () =>
      import('./features/customer/offer-detail-page').then((m) => m.OfferDetailPage),
  },
  {
    path: 'login',
    canActivate: [guestGuard],
    title: 'Marmite — connexion',
    data: PRIVATE,
    loadComponent: () => import('./features/auth/login-page').then((m) => m.LoginPage),
  },
  {
    path: 'register',
    canActivate: [guestGuard],
    title: 'Marmite — créer un compte',
    data: PRIVATE,
    loadComponent: () => import('./features/auth/register-page').then((m) => m.RegisterPage),
  },
  {
    path: 'orders',
    canActivate: [roleGuard('Customer')],
    title: 'Marmite — mes commandes',
    data: PRIVATE,
    loadComponent: () => import('./features/customer/my-orders-page').then((m) => m.MyOrdersPage),
  },
  {
    path: 'orders/:id',
    canActivate: [authGuard],
    title: 'Marmite — commande',
    data: PRIVATE,
    loadComponent: () =>
      import('./features/orders/order-detail-page').then((m) => m.OrderDetailPage),
  },
  {
    path: 'cook',
    canActivate: [roleGuard('Cook')],
    children: [
      {
        path: '',
        pathMatch: 'full',
        title: 'Marmite — espace vendeur',
        data: PRIVATE,
        loadComponent: () =>
          import('./features/cook/cook-dashboard-page').then((m) => m.CookDashboardPage),
      },
      {
        path: 'offers',
        title: 'Marmite — mes offres',
        data: PRIVATE,
        loadComponent: () =>
          import('./features/cook/cook-offers-page').then((m) => m.CookOffersPage),
      },
      {
        path: 'offers/new',
        title: 'Marmite — nouvelle offre',
        data: PRIVATE,
        loadComponent: () =>
          import('./features/cook/cook-offer-form-page').then((m) => m.CookOfferFormPage),
      },
      {
        path: 'orders',
        title: 'Marmite — commandes à traiter',
        data: PRIVATE,
        loadComponent: () =>
          import('./features/cook/cook-orders-page').then((m) => m.CookOrdersPage),
      },
    ],
  },
  {
    path: 'admin',
    canActivate: [roleGuard('Admin')],
    children: [
      {
        path: '',
        pathMatch: 'full',
        title: 'Marmite — tableau de bord',
        data: PRIVATE,
        loadComponent: () =>
          import('./features/admin/admin-dashboard-page').then((m) => m.AdminDashboardPage),
      },
      {
        path: 'cooks',
        title: 'Marmite — vendeurs',
        data: PRIVATE,
        loadComponent: () =>
          import('./features/admin/admin-cooks-page').then((m) => m.AdminCooksPage),
      },
      {
        path: 'users',
        title: 'Marmite — utilisateurs',
        data: PRIVATE,
        loadComponent: () =>
          import('./features/admin/admin-users-page').then((m) => m.AdminUsersPage),
      },
      {
        path: 'orders',
        title: 'Marmite — commandes',
        data: PRIVATE,
        loadComponent: () =>
          import('./features/admin/admin-orders-page').then((m) => m.AdminOrdersPage),
      },
    ],
  },
  {
    path: '**',
    title: 'Marmite — page introuvable',
    data: PRIVATE,
    loadComponent: () => import('./features/not-found-page').then((m) => m.NotFoundPage),
  },
];
