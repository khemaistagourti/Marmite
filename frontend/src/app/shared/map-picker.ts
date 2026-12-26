import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  effect,
  inject,
  input,
  output,
  untracked,
  viewChild,
} from '@angular/core';
import { Router } from '@angular/router';
import type * as Leaflet from 'leaflet';
import { GeoPoint, GeoService } from '../core/geo.service';
import { OfferSummary } from '../core/models';

/** Centre de la carte tant qu'aucun lieu n'est choisi : la France métropolitaine. */
const FRANCE_CENTER: [number, number] = [46.6, 2.4];
const BRAND_COLOR = '#c4472f';

/**
 * Carte pour choisir le lieu de recherche : on touche la carte, le cercle montre le rayon,
 * les offres trouvées apparaissent en points cliquables.
 * Leaflet et les tuiles OpenStreetMap ne sont chargés que quand la carte est affichée.
 */
@Component({
  selector: 'app-map-picker',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div #host class="map" role="application" aria-label="Carte pour choisir le lieu de recherche"></div>
    <p class="muted small" style="margin: 0.4rem 0 0">
      Touchez la carte pour choisir un lieu. Le cercle montre la zone de recherche.
    </p>
  `,
  styles: `
    :host {
      display: block;
    }
    .map {
      height: 340px;
      border-radius: 12px;
      overflow: hidden;
      border: 1px solid var(--border, #e6dccd);
      background: #efe9df;
    }
  `,
})
export class MapPicker {
  readonly center = input<GeoPoint | null>(null);
  readonly radiusKm = input(10);
  readonly offers = input<OfferSummary[]>([]);
  readonly picked = output<GeoPoint>();

  private readonly host = viewChild.required<ElementRef<HTMLDivElement>>('host');
  private readonly geo = inject(GeoService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  private L?: typeof Leaflet;
  private map?: Leaflet.Map;
  private marker?: Leaflet.CircleMarker;
  private circle?: Leaflet.Circle;
  private offersLayer?: Leaflet.LayerGroup;
  private fittedKey = '';

  constructor() {
    afterNextRender(() => void this.init());
    this.destroyRef.onDestroy(() => this.map?.remove());

    effect(() => {
      this.center();
      this.radiusKm();
      this.offers();
      untracked(() => this.sync());
    });
  }

  private async init(): Promise<void> {
    const L = await import('leaflet');
    this.L = L;

    const start = this.center();
    const map = L.map(this.host().nativeElement, { worldCopyJump: true }).setView(
      start ? [start.latitude, start.longitude] : FRANCE_CENTER,
      start ? 11 : 5,
    );
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 19,
      attribution:
        '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener">OpenStreetMap</a>',
    }).addTo(map);
    map.on('click', (event: Leaflet.LeafletMouseEvent) =>
      void this.choose(event.latlng.lat, event.latlng.lng),
    );

    this.map = map;
    this.offersLayer = L.layerGroup().addTo(map);
    setTimeout(() => map.invalidateSize());
    this.sync();
  }

  /** L'utilisateur touche la carte : on place le repère tout de suite, puis on nomme le lieu. */
  private async choose(latitude: number, longitude: number): Promise<void> {
    this.placeMarker(latitude, longitude);
    const label = await this.geo.reverse(latitude, longitude);
    this.picked.emit({ label, latitude, longitude });
  }

  private placeMarker(latitude: number, longitude: number): void {
    const L = this.L;
    if (!L || !this.map) {
      return;
    }
    if (this.marker) {
      this.marker.setLatLng([latitude, longitude]);
    } else {
      this.marker = L.circleMarker([latitude, longitude], {
        radius: 9,
        color: '#fff',
        weight: 3,
        fillColor: BRAND_COLOR,
        fillOpacity: 1,
      }).addTo(this.map);
    }
  }

  private sync(): void {
    const L = this.L;
    const map = this.map;
    if (!L || !map) {
      return;
    }

    const center = this.center();
    const radiusM = this.radiusKm() * 1000;

    if (center) {
      this.placeMarker(center.latitude, center.longitude);
      if (this.circle) {
        this.circle.setLatLng([center.latitude, center.longitude]).setRadius(radiusM);
      } else {
        this.circle = L.circle([center.latitude, center.longitude], {
          radius: radiusM,
          color: BRAND_COLOR,
          weight: 1.5,
          fillColor: BRAND_COLOR,
          fillOpacity: 0.08,
        }).addTo(map);
      }

      // On recadre seulement quand le lieu ou le rayon change, pas à chaque nouvelle offre.
      const key = `${center.latitude.toFixed(4)}|${center.longitude.toFixed(4)}|${radiusM}`;
      if (key !== this.fittedKey) {
        this.fittedKey = key;
        map.fitBounds(this.circle.getBounds(), { padding: [12, 12] });
      }
    } else {
      this.marker?.remove();
      this.marker = undefined;
      this.circle?.remove();
      this.circle = undefined;
      this.fittedKey = '';
    }

    const layer = this.offersLayer;
    layer?.clearLayers();
    for (const offer of this.offers()) {
      const { latitude, longitude } = offer.pickupPoint;
      L.circleMarker([latitude, longitude], {
        radius: 7,
        color: BRAND_COLOR,
        weight: 2,
        fillColor: '#fff',
        fillOpacity: 1,
        bubblingMouseEvents: false,
      })
        .bindTooltip(`${offer.title} — ${offer.cook.businessName}`)
        .on('click', () => void this.router.navigate(['/offers', offer.id]))
        .addTo(layer!);
    }
  }
}
