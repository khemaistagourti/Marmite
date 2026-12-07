import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SITE, siteIdentityIncomplete } from '../../core/site';

/**
 * Pages légales MODÈLES. Elles décrivent le fonctionnement réel du site à ce jour,
 * mais doivent être complétées (src/app/core/site.ts) et relues par un professionnel du droit
 * avant l'ouverture au public.
 */

const NOTICE = `
  @if (incomplete) {
    <p class="alert" role="note">
      Page modèle : certaines informations (entre crochets) restent à compléter avant le lancement.
    </p>
  }
`;

@Component({
  selector: 'app-legal-notice-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article class="stack">
      <h1>Mentions légales</h1>
      ${NOTICE}
      <section class="card stack">
        <h2>Éditeur du site</h2>
        <p>
          {{ site.name }} est édité par {{ site.publisher.name }} ({{ site.publisher.status }}),
          {{ site.publisher.address }} — SIRET : {{ site.publisher.siret }}.<br />
          Directeur de la publication : {{ site.publisher.director }}.<br />
          Contact : {{ site.publisher.email }}.
        </p>
      </section>
      <section class="card stack">
        <h2>Hébergement</h2>
        <p>{{ site.host.name }}, {{ site.host.address }}.</p>
      </section>
      <section class="card stack">
        <h2>Propriété intellectuelle</h2>
        <p>
          Les textes, logos et éléments graphiques de {{ site.name }} sont protégés. Toute
          reproduction sans autorisation est interdite.
        </p>
      </section>
      <p class="small"><a routerLink="/confidentialite">Politique de confidentialité</a> · <a routerLink="/cgu">Conditions d’utilisation</a></p>
    </article>
  `,
})
export class LegalNoticePage {
  protected readonly site = SITE;
  protected readonly incomplete = siteIdentityIncomplete();
}

@Component({
  selector: 'app-privacy-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article class="stack">
      <h1>Politique de confidentialité</h1>
      ${NOTICE}
      <section class="card stack">
        <h2>Responsable du traitement</h2>
        <p>{{ site.publisher.name }}, {{ site.publisher.address }} — {{ site.publisher.email }}.</p>
      </section>
      <section class="card stack">
        <h2>Données collectées et finalités</h2>
        <ul>
          <li><strong>Compte</strong> : nom affiché, e-mail, mot de passe (stocké sous forme chiffrée), rôle. Finalité : créer et sécuriser votre compte.</li>
          <li><strong>Commandes</strong> : offre réservée, quantité, prix, statut, code de retrait. Finalité : exécuter la commande.</li>
          <li><strong>Vendeurs</strong> : nom de l’activité, adresse de retrait, SIRET si renseigné. Finalité : valider et afficher le vendeur.</li>
          <li><strong>Position</strong> : l’adresse ou la position que vous choisissez pour chercher des offres reste enregistrée sur votre appareil ; elle n’est pas conservée par Marmite.</li>
        </ul>
        <p>Base légale : exécution du contrat (compte, commandes) et intérêt légitime (sécurité, lutte contre la fraude).</p>
      </section>
      <section class="card stack">
        <h2>Durées de conservation</h2>
        <p>Les données de compte sont conservées tant que le compte est actif. Les données de commande sont conservées le temps nécessaire aux obligations légales et comptables. [DURÉES À CONFIRMER]</p>
      </section>
      <section class="card stack">
        <h2>Vos droits</h2>
        <p>
          Vous pouvez demander l’accès, la rectification, l’effacement, la limitation ou la
          portabilité de vos données, et vous opposer à leur traitement, en écrivant à
          {{ site.publisher.email }}. Vous pouvez aussi saisir la CNIL (cnil.fr).
        </p>
      </section>
      <section class="card stack">
        <h2>Cookies et stockage local</h2>
        <p>Voir la <a routerLink="/cookies">politique de cookies</a>.</p>
      </section>
    </article>
  `,
})
export class PrivacyPage {
  protected readonly site = SITE;
  protected readonly incomplete = siteIdentityIncomplete();
}

@Component({
  selector: 'app-cookies-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article class="stack">
      <h1>Cookies et stockage local</h1>
      ${NOTICE}
      <section class="card stack">
        <h2>Ce que Marmite utilise aujourd’hui</h2>
        <p>
          Marmite n’utilise <strong>aucun cookie publicitaire ni de mesure d’audience</strong> à ce
          jour. Seul un stockage local, strictement nécessaire au fonctionnement, est utilisé dans
          votre navigateur : votre session de connexion et l’adresse choisie pour chercher des
          offres. Il ne nécessite pas de consentement.
        </p>
      </section>
      <section class="card stack">
        <h2>Si de la publicité ou de la mesure d’audience est ajoutée</h2>
        <p>
          Un bandeau de consentement vous sera alors présenté : aucun traceur non nécessaire ne
          sera déposé avant votre accord, et vous pourrez le retirer à tout moment.
        </p>
      </section>
      <p class="small"><a routerLink="/confidentialite">Politique de confidentialité</a></p>
    </article>
  `,
})
export class CookiesPage {
  protected readonly incomplete = siteIdentityIncomplete();
}

@Component({
  selector: 'app-terms-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article class="stack">
      <h1>Conditions générales d’utilisation</h1>
      ${NOTICE}
      <section class="card stack">
        <h2>Objet</h2>
        <p>
          {{ site.name }} est une plateforme de mise en relation entre des vendeurs (professionnels
          ou particuliers déclarés) et des clients, pour la vente de repas et de produits
          alimentaires à retirer sur place. {{ site.name }} n’est pas le vendeur : le contrat de vente
          est conclu entre le client et le vendeur.
        </p>
      </section>
      <section class="card stack">
        <h2>Phase de test</h2>
        <p>
          Pendant la phase de test, le paiement est simulé : aucun montant n’est débité ni versé.
          Les offres et les commandes peuvent être réinitialisées sans préavis.
        </p>
      </section>
      <section class="card stack">
        <h2>Responsabilité des vendeurs</h2>
        <p>
          Chaque vendeur est responsable de la conformité de ce qu’il propose : hygiène, conservation,
          étiquetage et information sur les allergènes, déclarations administratives et fiscales.
        </p>
      </section>
      <section class="card stack">
        <h2>Retrait des commandes</h2>
        <p>
          Le retrait se fait sur place avec le code communiqué. Le client dispose de 30 minutes après
          l’annonce « prête » ; une récupération tardive reste possible pendant 4 heures si le vendeur
          a conservé la commande. Au-delà, la commande n’est plus récupérable.
        </p>
      </section>
      <section class="card stack">
        <h2>Comptes</h2>
        <p>
          Les informations fournies doivent être exactes. {{ site.name }} peut suspendre un compte en
          cas d’abus ou de non-respect des présentes conditions.
        </p>
      </section>
      <p class="small"><a routerLink="/mentions-legales">Mentions légales</a> · <a routerLink="/confidentialite">Confidentialité</a></p>
    </article>
  `,
})
export class TermsPage {
  protected readonly site = SITE;
  protected readonly incomplete = siteIdentityIncomplete();
}
