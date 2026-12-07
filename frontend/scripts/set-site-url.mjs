// Change l'URL publique du site partout où elle est écrite en dur (canonical, Open Graph,
// JSON-LD, robots.txt, sitemap.xml). Usage : npm run set:url -- https://www.monsite.fr
import { readFileSync, writeFileSync } from 'node:fs';

const next = (process.argv[2] ?? '').replace(/\/+$/, '');
if (!/^https:\/\/[a-z0-9.-]+\.[a-z]{2,}$/i.test(next)) {
  console.error('Usage : npm run set:url -- https://www.exemple.fr');
  process.exit(1);
}
const files = [
  'src/app/core/site.ts',
  'src/index.html',
  'public/robots.txt',
  'public/sitemap.xml',
];
for (const file of files) {
  const before = readFileSync(file, 'utf8');
  const after = before.replace(/https:\/\/marmite-kt-web\.onrender\.com/g, next);
  if (after !== before) {
    writeFileSync(file, after);
    console.log(`mis à jour : ${file}`);
  }
}
console.log(`URL publique remplacée par ${next}. Si elle avait déjà été changée, remplacez l'ancienne à la main (voir docs/LAUNCH-PLAN.md).`);
