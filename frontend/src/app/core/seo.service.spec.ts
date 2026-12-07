import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { describe, expect, it } from 'vitest';
import { SeoService } from './seo.service';
import { SITE } from './site';

@Component({ template: '' })
class Dummy {}

async function navigate(url: string) {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([
        {
          path: 'public',
          title: 'Page publique',
          component: Dummy,
          data: { seo: { description: 'Description publique' } },
        },
        { path: 'prive', title: 'Page privée', component: Dummy, data: { seo: { noindex: true } } },
      ]),
    ],
  });
  TestBed.inject(SeoService).start();
  await TestBed.inject(Router).navigateByUrl(url);
}

const metaContent = (selector: string) =>
  document.head.querySelector(selector)?.getAttribute('content');

describe('SeoService', () => {
  it('indexe une page publique avec canonical, description et Open Graph', async () => {
    await navigate('/public?utm=x');
    expect(document.title).toBe('Page publique');
    expect(metaContent('meta[name="robots"]')).toBe('index, follow');
    expect(metaContent('meta[name="description"]')).toBe('Description publique');
    expect(metaContent('meta[property="og:url"]')).toBe(`${SITE.url}/public`);
    expect(document.head.querySelector('link[rel="canonical"]')?.getAttribute('href')).toBe(
      `${SITE.url}/public`,
    );
  });

  it('interdit l’indexation d’une page privée et retire le canonical', async () => {
    await navigate('/public');
    await TestBed.inject(Router).navigateByUrl('/prive');
    expect(metaContent('meta[name="robots"]')).toBe('noindex, nofollow');
    expect(document.head.querySelector('link[rel="canonical"]')).toBeNull();
  });
});
