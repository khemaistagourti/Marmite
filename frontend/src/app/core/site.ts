/**
 * Identité publique du site : UN seul endroit à compléter avant le lancement.
 * Tout ce qui est entre crochets doit être remplacé (voir docs/LAUNCH-PLAN.md).
 */
export const SITE = {
  name: 'Marmite',
  /** URL publique canonique, sans slash final. À remplacer par le .fr une fois acheté. */
  url: 'https://marmite-voisin.fr',
  tagline: 'Repas locaux à emporter, surplus et invendus près de chez vous',
  description:
    'Marmite met en relation restaurants, boulangeries, traiteurs et cuisiniers locaux avec les habitants du quartier, partout en France : repas à emporter, surplus et invendus à petit prix, retrait sur place.',
  locale: 'fr_FR',
  ogImage: '/og-image.png',

  /** Mentions légales (LCEN) — à compléter. */
  publisher: {
    name: '[NOM DE L’ÉDITEUR OU RAISON SOCIALE]',
    status: '[STATUT : micro-entreprise, SAS, association…]',
    address: '[ADRESSE POSTALE]',
    siret: '[SIRET]',
    director: '[DIRECTEUR DE LA PUBLICATION]',
    email: '[EMAIL DE CONTACT]',
  },
  host: {
    name: 'Render Services, Inc.',
    address: '[ADRESSE DE L’HÉBERGEUR — à copier depuis render.com/legal]',
  },
} as const;

/** Vrai tant qu'un champ « à compléter » subsiste dans l'identité publique. */
export function siteIdentityIncomplete(): boolean {
  const values = [...Object.values(SITE.publisher), ...Object.values(SITE.host)];
  return values.some((v) => v.startsWith('['));
}
