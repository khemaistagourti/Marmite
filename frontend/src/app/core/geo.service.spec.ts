import { DEFAULT_SEARCH_RADIUS_KM, SEARCH_RADII_KM } from './config';
import { GeoService } from './geo.service';

describe('recherche autour de moi', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    localStorage.clear();
  });

  it('propose des rayons de 1 à 10 km, 10 km par défaut', () => {
    expect(Math.max(...SEARCH_RADII_KM)).toBe(10);
    expect(SEARCH_RADII_KM).toContain(DEFAULT_SEARCH_RADIUS_KM);
    expect(DEFAULT_SEARCH_RADIUS_KM).toBe(10);
  });

  it('ne choisit aucun lieu à la place du client (pas de Paris par défaut)', () => {
    localStorage.clear();
    expect(new GeoService().location()).toBeNull();
  });

  it('nomme un point touché sur la carte avec la ville trouvée', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({
        ok: true,
        json: async () => ({ features: [{ properties: { city: 'Combs-la-Ville' } }] }),
      }),
    );
    expect(await new GeoService().reverse(48.66, 2.56)).toBe('Près de Combs-la-Ville');
  });

  it('garde un nom neutre si le service d’adresses ne répond pas', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new Error('hors ligne')));
    expect(await new GeoService().reverse(48.66, 2.56)).toBe('Point choisi sur la carte');
  });

  it('retient le lieu choisi pour la prochaine visite', () => {
    const geo = new GeoService();
    geo.set({ label: 'Lille', latitude: 50.63, longitude: 3.06 });
    expect(new GeoService().location()?.label).toBe('Lille');
  });
});
