import { DOCUMENT } from '@angular/common';
import { Injectable, inject } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';
import { SITE } from './site';

/** Données SEO déclarées sur une route : `data: { seo: { description: '…' } }`. */
export interface RouteSeo {
  description?: string;
  /** Page privée ou sans intérêt pour un moteur de recherche. */
  noindex?: boolean;
}

/**
 * Met à jour titre, description, canonical, robots et Open Graph à chaque navigation.
 * Fonctionne aussi au prérendu : les balises sont alors écrites dans le HTML statique.
 */
@Injectable({ providedIn: 'root' })
export class SeoService {
  private readonly router = inject(Router);
  private readonly meta = inject(Meta);
  private readonly titleService = inject(Title);
  private readonly doc = inject(DOCUMENT);

  start(): void {
    this.router.events
      .pipe(filter((e): e is NavigationEnd => e instanceof NavigationEnd))
      .subscribe((e) => this.apply(e.urlAfterRedirects));
  }

  private apply(url: string): void {
    let route = this.router.routerState.snapshot.root;
    while (route.firstChild) {
      route = route.firstChild;
    }
    const seo = (route.data['seo'] ?? {}) as RouteSeo;
    const title = (route.title as string | undefined) ?? SITE.name;
    const description = seo.description ?? SITE.description;
    const noindex = seo.noindex ?? false;
    const path = url.split(/[?#]/)[0].replace(/\/+$/, '');
    const canonical = `${SITE.url}${path}`;

    this.titleService.setTitle(title);
    this.setName('description', description);
    this.setName('robots', noindex ? 'noindex, nofollow' : 'index, follow');
    this.setProperty('og:type', 'website');
    this.setProperty('og:site_name', SITE.name);
    this.setProperty('og:locale', SITE.locale);
    this.setProperty('og:title', title);
    this.setProperty('og:description', description);
    this.setProperty('og:url', canonical);
    this.setProperty('og:image', `${SITE.url}${SITE.ogImage}`);
    this.setName('twitter:card', 'summary_large_image');
    this.setName('twitter:title', title);
    this.setName('twitter:description', description);
    this.setName('twitter:image', `${SITE.url}${SITE.ogImage}`);
    this.setCanonical(noindex ? null : canonical);
  }

  private setName(name: string, content: string): void {
    this.meta.updateTag({ name, content });
  }

  private setProperty(property: string, content: string): void {
    this.meta.updateTag({ property, content });
  }

  private setCanonical(href: string | null): void {
    const head = this.doc.head;
    let link = head.querySelector<HTMLLinkElement>('link[rel="canonical"]');
    if (!href) {
      link?.remove();
      return;
    }
    if (!link) {
      link = this.doc.createElement('link');
      link.setAttribute('rel', 'canonical');
      head.appendChild(link);
    }
    link.setAttribute('href', href);
  }
}
