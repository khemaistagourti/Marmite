import { SITE } from './site';

/** Canaux de partage : sert à suivre d'où viennent les visites (paramètres UTM). */
export type ShareChannel = 'whatsapp' | 'facebook' | 'lien' | 'affiche';

/** Adresse publique d'une page, avec le suivi UTM du canal de partage. */
export function shareUrl(path: string, channel: ShareChannel): string {
  const clean = path.startsWith('/') ? path : `/${path}`;
  const medium = channel === 'affiche' ? 'print' : 'share';
  const params = `utm_source=${channel}&utm_medium=${medium}&utm_campaign=voisins`;
  return `${SITE.url}${clean}${clean.includes('?') ? '&' : '?'}${params}`;
}

/** Lien « Partager » de WhatsApp (ouvre l'appli sur mobile, WhatsApp Web sur ordinateur). */
export function whatsappLink(text: string, path: string): string {
  return `https://wa.me/?text=${encodeURIComponent(`${text} ${shareUrl(path, 'whatsapp')}`)}`;
}

/** Lien « Partager » de Facebook. */
export function facebookLink(path: string): string {
  return `https://www.facebook.com/sharer/sharer.php?u=${encodeURIComponent(shareUrl(path, 'facebook'))}`;
}
