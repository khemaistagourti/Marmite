import { RenderMode, ServerRoute } from '@angular/ssr';

/**
 * Pages éditoriales : HTML généré au build (lisible par les moteurs de recherche, rapide).
 * Tout le reste (offres, comptes, espaces vendeur/admin) reste rendu dans le navigateur.
 */
export const serverRoutes: ServerRoute[] = [
  { path: 'comment-ca-marche', renderMode: RenderMode.Prerender },
  { path: 'devenir-vendeur', renderMode: RenderMode.Prerender },
  { path: 'faq', renderMode: RenderMode.Prerender },
  { path: 'mentions-legales', renderMode: RenderMode.Prerender },
  { path: 'confidentialite', renderMode: RenderMode.Prerender },
  { path: 'cookies', renderMode: RenderMode.Prerender },
  { path: 'cgu', renderMode: RenderMode.Prerender },
  { path: '**', renderMode: RenderMode.Client },
];
