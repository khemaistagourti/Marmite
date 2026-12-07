// Après `ng build` : le build statique d'Angular produit index.csr.html (page rendue dans le
// navigateur) mais pas de index.html à la racine, car « / » n'est pas prérendue.
//  - index.html : page d'accueil servie à « / » ;
//  - 404.html   : repli SPA des hébergeurs statiques sans règle de réécriture (Render, GitHub Pages) ;
//    les routes dynamiques (/offers/…, /orders/…) y sont rendues par le navigateur.
import { copyFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';

const dir = join('dist', 'marmite-web', 'browser');
const csr = join(dir, 'index.csr.html');
if (!existsSync(csr)) {
  console.error(`post-build : ${csr} introuvable`);
  process.exit(1);
}
copyFileSync(csr, join(dir, 'index.html'));
copyFileSync(csr, join(dir, '404.html'));
console.log('post-build : index.html et 404.html créés.');
