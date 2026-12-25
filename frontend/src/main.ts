import { bootstrapApplication } from '@angular/platform-browser';
import { App } from './app/app';
import { buildAppConfig } from './app/app.config';
import { AppConfig, DEFAULT_CONFIG } from './app/core/config';

/**
 * Charge public/config.json avant le démarrage : le même build peut ainsi être
 * déployé avec une autre URL d'API sans recompiler.
 */
async function loadConfig(): Promise<AppConfig> {
  try {
    const response = await fetch('config.json', { cache: 'no-store' });
    if (response.ok) {
      return { ...DEFAULT_CONFIG, ...((await response.json()) as Partial<AppConfig>) };
    }
  } catch {
    /* configuration par défaut */
  }
  return DEFAULT_CONFIG;
}

loadConfig()
  .then((config) => bootstrapApplication(App, buildAppConfig(config)))
  .catch((err) => console.error(err));
