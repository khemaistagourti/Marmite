import { registerLocaleData } from '@angular/common';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import localeFr from '@angular/common/locales/fr';
import {
  ApplicationConfig,
  LOCALE_ID,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter, withComponentInputBinding, withInMemoryScrolling } from '@angular/router';
import { routes } from './app.routes';
import { MarmiteApi } from './core/api';
import { AuthService } from './core/auth.service';
import { authInterceptor } from './core/auth.interceptor';
import { APP_CONFIG, AppConfig } from './core/config';
import { HttpMarmiteApi } from './core/http-api';
import { MockMarmiteApi } from './core/mock-api';
import { SeoService } from './core/seo.service';

registerLocaleData(localeFr);

/** La configuration d'exécution (public/config.json) est chargée avant le démarrage. */
export function buildAppConfig(config: AppConfig): ApplicationConfig {
  return {
    providers: [
      provideBrowserGlobalErrorListeners(),
      provideRouter(
        routes,
        withComponentInputBinding(),
        withInMemoryScrolling({ scrollPositionRestoration: 'top' }),
      ),
      provideHttpClient(withInterceptors([authInterceptor])),
      { provide: APP_CONFIG, useValue: config },
      { provide: LOCALE_ID, useValue: 'fr-FR' },
      {
        provide: MarmiteApi,
        useFactory: () => (config.useMock ? inject(MockMarmiteApi) : inject(HttpMarmiteApi)),
      },
      provideAppInitializer(() => inject(AuthService).restore()),
      provideAppInitializer(() => inject(SeoService).start()),
    ],
  };
}
