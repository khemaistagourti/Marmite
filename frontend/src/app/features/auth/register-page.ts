import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../core/auth.service';
import { GeoPoint, PRESET_PLACES } from '../../core/geo.service';
import { ACTIVITY_LABELS, friendlyError, keysOf } from '../../core/labels';
import { ActivityType, RegisterRequest } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { AddressPicker } from '../../shared/address-picker';

@Component({
  selector: 'app-register-page',
  imports: [ReactiveFormsModule, RouterLink, AddressPicker],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="card" style="max-width: 560px; margin: 1.5rem auto">
      <h1>Créer un compte</h1>

      <div class="row" role="radiogroup" aria-label="Type de compte" style="margin-bottom: 1rem">
        <button
          type="button"
          class="chip-btn"
          [class.on]="role() === 'Customer'"
          (click)="role.set('Customer')"
        >
          Je suis client
        </button>
        <button
          type="button"
          class="chip-btn"
          [class.on]="role() === 'Cook'"
          (click)="role.set('Cook')"
        >
          Je suis vendeur
        </button>
      </div>

      @if (role() === 'Cook') {
        <div class="alert info">
          Votre profil vendeur sera <strong>vérifié par l’équipe Marmite</strong> avant que vous
          puissiez publier des offres ou accepter des commandes.
        </div>
      }

      @if (error()) {
        <div class="alert bad" role="alert">{{ error() }}</div>
      }

      <form [formGroup]="form" (ngSubmit)="submit()">
        <label class="field">
          <span>Votre nom</span>
          <input class="input" formControlName="displayName" autocomplete="name" />
        </label>
        <label class="field">
          <span>Adresse e-mail</span>
          <input class="input" type="email" formControlName="email" autocomplete="username" />
        </label>
        <label class="field">
          <span>Mot de passe (8 caractères minimum)</span>
          <input
            class="input"
            type="password"
            formControlName="password"
            autocomplete="new-password"
          />
        </label>

        @if (role() === 'Cook') {
          <h2 style="margin-top: 1.25rem">Votre commerce</h2>
          <label class="field">
            <span>Nom du commerce ou de l’activité</span>
            <input class="input" formControlName="businessName" />
          </label>
          <label class="field">
            <span>Type d’activité</span>
            <select class="input" formControlName="activityType">
              @for (type of activityTypes; track type) {
                <option [value]="type">{{ activityLabels[type] }}</option>
              }
            </select>
          </label>
          <div class="field">
            <span>Adresse de retrait</span>
            <app-address-picker
              placeholder="Tapez votre adresse…"
              (picked)="address.set($event)"
            />
            @if (address(); as a) {
              <p class="small" style="margin: 0.4rem 0 0">Adresse retenue : {{ a.label }}</p>
            } @else {
              <p class="muted small" style="margin: 0.4rem 0 0">
                Ou choisissez un lieu de démonstration :
                @for (place of presets; track place.label) {
                  <button type="button" class="chip-btn" (click)="address.set(place)">
                    {{ place.label }}
                  </button>
                }
              </p>
            }
          </div>
          <label class="field">
            <span>Numéro SIRET (facultatif en démo)</span>
            <input class="input" formControlName="registrationNumber" inputmode="numeric" />
          </label>
        }

        <button class="btn btn-primary" style="width: 100%" [disabled]="busy()">
          {{ busy() ? 'Création…' : 'Créer mon compte' }}
        </button>
      </form>

      <p class="muted" style="margin: 1.25rem 0 0">
        Déjà inscrit ? <a routerLink="/login">Se connecter</a>
      </p>
    </div>
  `,
})
export class RegisterPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toasts = inject(ToastService);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly activityTypes = keysOf(ACTIVITY_LABELS);
  protected readonly activityLabels = ACTIVITY_LABELS;
  protected readonly presets = PRESET_PLACES.slice(0, 3);

  protected readonly role = signal<'Customer' | 'Cook'>('Customer');
  protected readonly address = signal<GeoPoint | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = this.fb.group({
    displayName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    businessName: [''],
    activityType: this.fb.control<ActivityType>('Restaurant'),
    registrationNumber: [''],
  });

  protected async submit(): Promise<void> {
    this.error.set(null);
    this.form.markAllAsTouched();
    const value = this.form.getRawValue();

    if (this.form.invalid) {
      this.error.set('Renseignez votre nom, un e-mail valide et un mot de passe de 8 caractères.');
      return;
    }

    const request: RegisterRequest = {
      email: value.email,
      password: value.password,
      displayName: value.displayName,
      role: this.role(),
    };

    if (this.role() === 'Cook') {
      const address = this.address();
      if (!value.businessName.trim() || !address) {
        this.error.set('Indiquez le nom de votre commerce et choisissez une adresse de retrait.');
        return;
      }
      request.cook = {
        businessName: value.businessName.trim(),
        activityType: value.activityType,
        address: address.label,
        latitude: address.latitude,
        longitude: address.longitude,
        registrationNumber: value.registrationNumber.trim() || undefined,
      };
    }

    this.busy.set(true);
    try {
      const user = await firstValueFrom(this.auth.register(request));
      if (user.role === 'Cook') {
        this.toasts.info('Compte créé. Votre profil vendeur est en cours de validation.');
      } else {
        this.toasts.success('Bienvenue sur Marmite !');
      }
      await this.router.navigateByUrl(this.auth.homeUrl(user.role));
    } catch (e) {
      this.error.set(friendlyError(e));
    } finally {
      this.busy.set(false);
    }
  }
}
