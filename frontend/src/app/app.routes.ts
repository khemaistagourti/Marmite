import { Routes } from '@angular/router';
import { authGuard, guestGuard, homeGuard, roleGuard } from './core/guards';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    canActivate: [homeGuard],
    title: 'Marmite — offres autour de moi',
    loadComponent: () => import('./features/customer/offers-page').then((m) => m.OffersPage),
  },
  {
    path: 'offers/:id',
    title: 'Marmite — offre',
    loadComponent: () =>
      import('./features/customer/offer-detail-page').then((m) => m.OfferDetailPage),
  },
  {
    path: 'login',
    canActivate: [guestGuard],
    title: 'Marmite — connexion',
    loadComponent: () => import('./features/auth/login-page').then((m) => m.LoginPage),
  },
  {
    path: 'register',
    canActivate: [guestGuard],
    title: 'Marmite — créer un compte',
    loadComponent: () => import('./features/auth/register-page').then((m) => m.RegisterPage),
  },
  {
    path: 'orders',
    canActivate: [roleGuard('Customer')],
    title: 'Marmite — mes commandes',
    loadComponent: () => import('./features/customer/my-orders-page').then((m) => m.MyOrdersPage),
  },
  {
    path: 'orders/:id',
    canActivate: [authGuard],
    title: 'Marmite — commande',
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
        loadComponent: () =>
          import('./features/cook/cook-dashboard-page').then((m) => m.CookDashboardPage),
      },
      {
        path: 'offers',
        title: 'Marmite — mes offres',
        loadComponent: () =>
          import('./features/cook/cook-offers-page').then((m) => m.CookOffersPage),
      },
      {
        path: 'offers/new',
        title: 'Marmite — nouvelle offre',
        loadComponent: () =>
          import('./features/cook/cook-offer-form-page').then((m) => m.CookOfferFormPage),
      },
      {
        path: 'orders',
        title: 'Marmite — commandes à traiter',
        loadComponent: () =>
          import('./features/cook/cook-orders-page').then((m) => m.CookOrdersPage),
      },
    ],
  },
  {
    path: 'admin',
    canActivate: [roleGuard('Admin')],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'cooks' },
      {
        path: 'cooks',
        title: 'Marmite — vendeurs',
        loadComponent: () =>
          import('./features/admin/admin-cooks-page').then((m) => m.AdminCooksPage),
      },
      {
        path: 'users',
        title: 'Marmite — utilisateurs',
        loadComponent: () =>
          import('./features/admin/admin-users-page').then((m) => m.AdminUsersPage),
      },
      {
        path: 'orders',
        title: 'Marmite — commandes',
        loadComponent: () =>
          import('./features/admin/admin-orders-page').then((m) => m.AdminOrdersPage),
      },
    ],
  },
  {
    path: '**',
    title: 'Marmite — page introuvable',
    loadComponent: () => import('./features/not-found-page').then((m) => m.NotFoundPage),
  },
];
