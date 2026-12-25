import { facebookLink, shareUrl, whatsappLink } from './share';

describe('partage', () => {
  it('ajoute le suivi UTM du canal sur une adresse publique', () => {
    expect(shareUrl('/devenir-vendeur', 'whatsapp')).toBe(
      'https://marmite-voisin.fr/devenir-vendeur?utm_source=whatsapp&utm_medium=share&utm_campaign=voisins',
    );
  });

  it('marque les affiches imprimées avec le medium « print »', () => {
    expect(shareUrl('devenir-vendeur', 'affiche')).toContain('utm_medium=print');
  });

  it('prépare un lien WhatsApp avec le texte et le lien encodés', () => {
    const link = whatsappLink('Salut !', '/devenir-vendeur');
    expect(link.startsWith('https://wa.me/?text=')).toBe(true);
    expect(decodeURIComponent(link)).toContain('Salut ! https://marmite-voisin.fr/devenir-vendeur');
  });

  it('prépare un lien de partage Facebook vers la page demandée', () => {
    const link = facebookLink('/devenir-vendeur');
    expect(link.startsWith('https://www.facebook.com/sharer/sharer.php?u=')).toBe(true);
    expect(decodeURIComponent(link)).toContain('utm_source=facebook');
  });
});
