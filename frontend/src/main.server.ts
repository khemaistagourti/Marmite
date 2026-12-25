import { BootstrapContext, bootstrapApplication } from '@angular/platform-browser';
import { App } from './app/app';
import { serverAppConfig } from './app/app.config.server';

/** Point d'entrée du prérendu (génération des pages statiques au build). */
const bootstrap = (context: BootstrapContext) =>
  bootstrapApplication(App, serverAppConfig(), context);

export default bootstrap;
