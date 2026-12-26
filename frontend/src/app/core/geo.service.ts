import { Injectable, signal } from '@angular/core';

export interface GeoPoint {
  latitude: number;
  longitude: number;
  label: string;
}

const STORAGE_KEY = 'marmite.location';

/** Distance à vol d'oiseau (haversine), en kilomètres (BR-232). */
export function distanceKm(
  a: { latitude: number; longitude: number },
  b: { latitude: number; longitude: number },
): number {
  const R = 6371;
  const rad = (d: number) => (d * Math.PI) / 180;
  const dLat = rad(b.latitude - a.latitude);
  const dLon = rad(b.longitude - a.longitude);
  const h =
    Math.sin(dLat / 2) ** 2 +
    Math.cos(rad(a.latitude)) * Math.cos(rad(b.latitude)) * Math.sin(dLon / 2) ** 2;
  return 2 * R * Math.asin(Math.sqrt(h));
}

function loadStored(): GeoPoint | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as GeoPoint) : null;
  } catch {
    return null;
  }
}

@Injectable({ providedIn: 'root' })
export class GeoService {
  /** Lieu de recherche du client ; null tant qu'il n'en a pas choisi (partout en France). */
  readonly location = signal<GeoPoint | null>(loadStored());

  set(point: GeoPoint): void {
    this.location.set(point);
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(point));
    } catch {
      /* stockage indisponible : on garde la valeur en mémoire */
    }
  }

  /** Position de l'appareil (demande l'autorisation du navigateur). */
  locate(): Promise<GeoPoint> {
    return new Promise((resolve, reject) => {
      if (typeof navigator === 'undefined' || !navigator.geolocation) {
        reject(new Error('La géolocalisation n’est pas disponible sur cet appareil.'));
        return;
      }
      navigator.geolocation.getCurrentPosition(
        (pos) => {
          const point = {
            label: 'Ma position',
            latitude: pos.coords.latitude,
            longitude: pos.coords.longitude,
          };
          this.set(point);
          resolve(point);
        },
        () => reject(new Error('Position refusée ou indisponible.')),
        { enableHighAccuracy: false, timeout: 8000 },
      );
    });
  }

  /** Recherche d'adresse via la Base Adresse Nationale (gratuite, sans clé). */
  async searchAddress(query: string): Promise<GeoPoint[]> {
    const q = query.trim();
    if (q.length < 3) {
      return [];
    }
    const response = await fetch(
      `https://api-adresse.data.gouv.fr/search/?q=${encodeURIComponent(q)}&limit=5`,
    );
    if (!response.ok) {
      throw new Error('Recherche d’adresse indisponible.');
    }
    const data = (await response.json()) as {
      features: { properties: { label: string }; geometry: { coordinates: [number, number] } }[];
    };
    return data.features.map((f) => ({
      label: f.properties.label,
      longitude: f.geometry.coordinates[0],
      latitude: f.geometry.coordinates[1],
    }));
  }

  /** Nom d'un lieu touché sur la carte (Base Adresse Nationale), sans bloquer si le service est lent. */
  async reverse(latitude: number, longitude: number): Promise<string> {
    const fallback = 'Point choisi sur la carte';
    try {
      const controller = new AbortController();
      const timeout = setTimeout(() => controller.abort(), 3000);
      const response = await fetch(
        `https://api-adresse.data.gouv.fr/reverse/?lon=${longitude}&lat=${latitude}`,
        { signal: controller.signal },
      );
      clearTimeout(timeout);
      if (!response.ok) {
        return fallback;
      }
      const data = (await response.json()) as {
        features: { properties: { city?: string; label?: string } }[];
      };
      const props = data.features[0]?.properties;
      return props?.city ? `Près de ${props.city}` : fallback;
    } catch {
      return fallback;
    }
  }
}
