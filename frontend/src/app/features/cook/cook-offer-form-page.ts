import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { MarmiteApi } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { toLocalInput } from '../../core/format';
import { GeoPoint } from '../../core/geo.service';
import {
  ALLERGEN_LABELS,
  CONTAINER_LABELS,
  MEAL_TYPE_LABELS,
  UTENSIL_LABELS,
  friendlyError,
  keysOf,
} from '../../core/labels';
import { Allergen, ContainerType, CreateOfferRequest, MealType, UtensilType } from '../../core/models';
import { RECOMMENDED_UTENSIL, REQUIRED_CONTAINER } from '../../core/requirements';
import { ToastService } from '../../core/toast.service';
import { AddressPicker } from '../../shared/address-picker';

@Component({
  selector: 'app-cook-offer-form-page',
  imports: [ReactiveFormsModule, RouterLink, AddressPicker],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <p><a routerLink="/cook/offers">← Mes offres</a></p>
    <h1>Nouvelle offre</h1>

    @if (!canSell()) {
      <div class="alert warn">
        Votre commerce n’est pas (ou plus) autorisé à vendre : la publication sera refusée.
      </div>
    }
    @if (error()) {
      <div class="alert bad" role="alert">{{ error() }}</div>
    }

    <form class="card" [formGroup]="form" (ngSubmit)="submit()">
      <div class="grid-2">
        <div>
          <label class="field">
            <span>Titre de l’offre</span>
            <input class="input" formControlName="title" placeholder="Ex. Gratin dauphinois" />
          </label>
          <label class="field">
            <span>Description</span>
            <textarea class="input" formControlName="description"></textarea>
          </label>
          <label class="field">
            <span>Type de repas</span>
            <select class="input" formControlName="type" (change)="onTypeChange()">
              @for (t of mealTypes; track t) {
                <option [value]="t">{{ typeLabels[t] }}</option>
              }
            </select>
          </label>
          <div class="grid-2" style="gap: 0.75rem">
            <label class="field">
              <span>Quantité disponible</span>
              <input class="input" type="number" min="1" step="1" formControlName="availableQuantity" />
            </label>
            <label class="field">
              <span>Prix par portion (€)</span>
              <input class="input" type="number" min="0.01" step="0.1" formControlName="price" />
            </label>
          </div>
          <p class="muted small">
            Le prix est le vôtre : Marmite n’impose aucune réduction. Vous pouvez proposer un tarif
            à emporter, un surplus ou une fin de service.
          </p>
          <label class="field">
            <span>Conservation (facultatif)</span>
            <input class="input" formControlName="storageInfo" placeholder="Ex. À consommer sous 24 h au frais" />
          </label>
        </div>

        <div>
          <fieldset class="field">
            <legend>Allergènes présents</legend>
            <div class="check-grid">
              @for (a of allergens; track a) {
                <label class="check">
                  <input type="checkbox" [checked]="selectedAllergens().includes(a)" (change)="toggleAllergen(a)" />
                  {{ allergenLabels[a] }}
                </label>
              }
            </div>
          </fieldset>

          <fieldset class="field">
            <legend>Contenants fournis</legend>
            <div class="check-grid">
              @for (c of containers; track c) {
                <label class="check">
                  <input type="checkbox" [checked]="selectedContainers().includes(c)" (change)="toggleContainer(c)" />
                  {{ containerLabels[c] }}
                </label>
              }
            </div>
            @if (!hasRequiredContainer()) {
              <p class="error-text">
                Contenant obligatoire pour ce type de repas : {{ containerLabels[requiredContainer()] }}
                (sécurité alimentaire).
              </p>
            }
          </fieldset>

          <fieldset class="field">
            <legend>Ustensiles fournis</legend>
            <div class="check-grid">
              @for (u of utensils; track u) {
                <label class="check">
                  <input type="checkbox" [checked]="selectedUtensils().includes(u)" (change)="toggleUtensil(u)" />
                  {{ utensilLabels[u] }}
                </label>
              }
            </div>
            @if (recommendedUtensil(); as u) {
              <p class="muted small">Conseillé pour ce repas : {{ utensilLabels[u] }}.</p>
            }
          </fieldset>
        </div>
      </div>

      <h2>Retrait</h2>
      <div class="grid-2">
        <div class="grid-2" style="gap: 0.75rem">
          <label class="field">
            <span>À partir de</span>
            <input class="input" type="datetime-local" formControlName="from" />
          </label>
          <label class="field">
            <span>Jusqu’à</span>
            <input class="input" type="datetime-local" formControlName="to" />
          </label>
        </div>
        <div class="field">
          <span>Point de retrait</span>
          <label class="check" style="display: flex; margin-bottom: 0.4rem">
            <input type="checkbox" [checked]="useCustomPoint()" (change)="useCustomPoint.set(!useCustomPoint())" />
            Utiliser une autre adresse que celle de mon commerce
          </label>
          @if (useCustomPoint()) {
            <app-address-picker placeholder="Adresse de retrait" (picked)="customPoint.set($event)" />
            @if (customPoint(); as p) {
              <p class="small" style="margin: 0.3rem 0 0">Adresse retenue : {{ p.label }}</p>
            }
          } @else {
            <p class="muted small" style="margin: 0">L’adresse de votre commerce sera utilisée.</p>
          }
        </div>
      </div>

      <div class="row" style="margin-top: 1rem">
        <button class="btn btn-primary" [disabled]="busy()">
          {{ busy() ? 'Publication…' : 'Publier l’offre' }}
        </button>
        <a routerLink="/cook/offers" class="btn btn-ghost">Annuler</a>
      </div>
    </form>
  `,
})
export class CookOfferFormPage {
  private readonly api = inject(MarmiteApi);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toasts = inject(ToastService);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly mealTypes = keysOf(MEAL_TYPE_LABELS);
  protected readonly allergens = keysOf(ALLERGEN_LABELS);
  protected readonly containers = keysOf(CONTAINER_LABELS);
  protected readonly utensils = keysOf(UTENSIL_LABELS);
  protected readonly typeLabels = MEAL_TYPE_LABELS;
  protected readonly allergenLabels = ALLERGEN_LABELS;
  protected readonly containerLabels = CONTAINER_LABELS;
  protected readonly utensilLabels = UTENSIL_LABELS;

  protected readonly canSell = computed(() => this.auth.user()?.cookStatus === 'Active');
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly selectedAllergens = signal<Allergen[]>([]);
  protected readonly selectedContainers = signal<ContainerType[]>(['FoodBox']);
  protected readonly selectedUtensils = signal<UtensilType[]>([]);
  protected readonly type = signal<MealType>('MainDish');
  protected readonly useCustomPoint = signal(false);
  protected readonly customPoint = signal<GeoPoint | null>(null);

  protected readonly requiredContainer = computed(() => REQUIRED_CONTAINER[this.type()]);
  protected readonly recommendedUtensil = computed(() => RECOMMENDED_UTENSIL[this.type()] ?? null);
  protected readonly hasRequiredContainer = computed(() =>
    this.selectedContainers().includes(this.requiredContainer()),
  );

  protected readonly form = this.fb.group({
    title: ['', Validators.required],
    description: [''],
    type: this.fb.control<MealType>('MainDish'),
    availableQuantity: [5, [Validators.required, Validators.min(1)]],
    price: [8, [Validators.required, Validators.min(0.01)]],
    storageInfo: [''],
    from: [toLocalInput(new Date(Date.now() + 30 * 60_000))],
    to: [toLocalInput(new Date(Date.now() + 3 * 3_600_000))],
  });

  protected onTypeChange(): void {
    const type = this.form.controls.type.value;
    this.type.set(type);
    // On coche d'office le contenant requis ; le vendeur reste libre d'en ajouter.
    const required = REQUIRED_CONTAINER[type];
    this.selectedContainers.update((list) => (list.includes(required) ? list : [...list, required]));
  }

  protected toggleAllergen(a: Allergen): void {
    this.selectedAllergens.update((list) => this.toggle(list, a));
  }
  protected toggleContainer(c: ContainerType): void {
    this.selectedContainers.update((list) => this.toggle(list, c));
  }
  protected toggleUtensil(u: UtensilType): void {
    this.selectedUtensils.update((list) => this.toggle(list, u));
  }

  protected async submit(): Promise<void> {
    this.error.set(null);
    this.form.markAllAsTouched();
    const v = this.form.getRawValue();

    if (this.form.invalid || !v.title.trim()) {
      this.error.set('Renseignez un titre, une quantité et un prix valides.');
      return;
    }
    if (!this.hasRequiredContainer()) {
      this.error.set('Ajoutez le contenant obligatoire pour ce type de repas.');
      return;
    }
    const from = new Date(v.from);
    const to = new Date(v.to);
    if (!(from < to)) {
      this.error.set('Le créneau de retrait doit se terminer après son début.');
      return;
    }

    const custom = this.customPoint();
    const request: CreateOfferRequest = {
      title: v.title.trim(),
      description: v.description.trim(),
      type: v.type,
      availableQuantity: Number(v.availableQuantity),
      price: Number(v.price),
      allergens: this.selectedAllergens(),
      storageInfo: v.storageInfo.trim() || undefined,
      pickupPoint:
        this.useCustomPoint() && custom
          ? { label: custom.label, address: custom.label, latitude: custom.latitude, longitude: custom.longitude }
          : undefined,
      pickupWindow: { from: from.toISOString(), to: to.toISOString() },
      containers: this.selectedContainers(),
      utensils: this.selectedUtensils(),
    };

    this.busy.set(true);
    try {
      await firstValueFrom(this.api.createOffer(request));
      this.toasts.success('Offre publiée.');
      await this.router.navigateByUrl('/cook/offers');
    } catch (e) {
      // Le serveur est l'autorité : statut du vendeur, sécurité alimentaire, etc. (BR-103, BR-112).
      this.error.set(friendlyError(e));
    } finally {
      this.busy.set(false);
    }
  }

  private toggle<T>(list: T[], item: T): T[] {
    return list.includes(item) ? list.filter((x) => x !== item) : [...list, item];
  }
}
