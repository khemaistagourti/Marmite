import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { GeoPoint, GeoService } from '../core/geo.service';

/** Recherche d'adresse avec suggestions (Base Adresse Nationale, gratuite). */
@Component({
  selector: 'app-address-picker',
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="address-picker">
      <input
        class="input"
        type="search"
        autocomplete="off"
        [placeholder]="placeholder()"
        [ngModel]="query()"
        (ngModelChange)="onInput($event)"
      />
      @if (suggestions().length) {
        <ul class="suggestions">
          @for (suggestion of suggestions(); track suggestion.label) {
            <li>
              <button type="button" (click)="choose(suggestion)">{{ suggestion.label }}</button>
            </li>
          }
        </ul>
      }
      @if (message()) {
        <p class="muted small">{{ message() }}</p>
      }
    </div>
  `,
})
export class AddressPicker {
  readonly placeholder = input('Rechercher une adresse…');
  readonly initial = input('');
  readonly picked = output<GeoPoint>();

  private readonly geo = inject(GeoService);
  protected readonly query = signal('');
  protected readonly suggestions = signal<GeoPoint[]>([]);
  protected readonly message = signal<string | null>(null);

  private timer: ReturnType<typeof setTimeout> | undefined;
  private requestId = 0;

  protected onInput(value: string): void {
    this.query.set(value);
    clearTimeout(this.timer);
    if (value.trim().length < 3) {
      this.suggestions.set([]);
      this.message.set(null);
      return;
    }
    this.timer = setTimeout(() => void this.search(value), 350);
  }

  protected choose(point: GeoPoint): void {
    this.query.set(point.label);
    this.suggestions.set([]);
    this.message.set(null);
    this.picked.emit(point);
  }

  private async search(value: string): Promise<void> {
    const id = ++this.requestId;
    try {
      const results = await this.geo.searchAddress(value);
      if (id === this.requestId) {
        this.suggestions.set(results);
        this.message.set(results.length ? null : 'Aucune adresse trouvée.');
      }
    } catch {
      if (id === this.requestId) {
        this.suggestions.set([]);
        this.message.set('Recherche d’adresse indisponible pour le moment.');
      }
    }
  }
}
