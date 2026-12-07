import { ApplicationConfig, mergeApplicationConfig } from '@angular/core';
import { provideServerRendering, withRoutes } from '@angular/ssr';
import { buildAppConfig } from './app.config';
import { serverRoutes } from './app.routes.server';

/**
 * Configuration utilisée uniquement pour prérendre les pages publiques au build.
 * Aucune API n'est appelée : ces pages sont purement éditoriales.
 */
export function serverAppConfig(): ApplicationConfig {
  return mergeApplicationConfig(
    buildAppConfig({ apiBaseUrl: 'http://localhost', useMock: false }),
    { providers: [provideServerRendering(withRoutes(serverRoutes))] },
  );
}
