import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ShareButtons } from '../../shared/share-buttons';

/** Pages de contenu publiques : prérendues au build, donc lisibles par les moteurs de recherche. */

@Component({
  selector: 'app-how-it-works-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article class="stack">
      <header class="hero">
        <h1>Comment fonctionne Marmite ?</h1>
        <p>
          Marmite relie les habitants d’un quartier aux restaurants, boulangeries, traiteurs et
          cuisiniers du coin : des repas à emporter, des surplus et des invendus à petit prix, qui
          évitent le gaspillage alimentaire.
        </p>
      </header>

      <section class="card stack">
        <h2>En quatre étapes</h2>
        <ol class="stack">
          <li>
            <strong>Trouvez une offre près de chez vous.</strong> Les offres affichées sont celles
            dont le point de retrait se trouve à moins de 10 km du lieu choisi : votre position, une ville, une adresse ou un point touché sur la carte. Marmite fonctionne partout en France.
          </li>
          <li>
            <strong>Réservez votre portion.</strong> La quantité est immédiatement mise de côté
            pour vous, au prix annoncé, qui ne change plus ensuite.
          </li>
          <li>
            <strong>Payez en ligne.</strong> Pendant la phase de test, le paiement est simulé :
            aucun débit réel n’est effectué.
          </li>
          <li>
            <strong>Retirez sur place.</strong> Quand le vendeur annonce la commande prête, vous
            avez 30 minutes pour vous présenter avec votre code de retrait à 6 chiffres. Passé ce
            délai, la commande reste récupérable pendant 4 heures si le vendeur l’a conservée.
          </li>
        </ol>
      </section>

      <section class="card stack">
        <h2>Pourquoi Marmite ?</h2>
        <p>
          Chaque jour, de bons repas et de bons produits sont jetés faute d’acheteur au bon moment.
          Marmite donne aux commerçants et aux cuisiniers un moyen simple de proposer ces portions
          aux voisins, avec un retrait sur place et sans livraison.
        </p>
        <ul>
          <li>Pour les habitants : des repas faits maison ou des invendus à petit prix.</li>
          <li>Pour les vendeurs : un revenu en plus et moins de pertes.</li>
          <li>Pour le quartier : moins de gaspillage et plus de commerce local.</li>
        </ul>
      </section>

      <div class="row">
        <a routerLink="/" class="btn btn-primary">Voir les offres autour de moi</a>
        <a routerLink="/devenir-vendeur" class="btn">Je veux vendre sur Marmite</a>
      </div>
    </article>
  `,
})
export class HowItWorksPage {}

@Component({
  selector: 'app-become-seller-page',
  imports: [RouterLink, ShareButtons],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article class="stack">
      <header class="hero">
        <h1>Vendre vos repas et vos invendus sur Marmite</h1>
        <p>
          Restaurateur, boulanger, traiteur ou cuisinier : publiez vos portions, fixez le prix et le
          créneau de retrait, et laissez les habitants du quartier venir les chercher.
        </p>
      </header>

      <section class="card stack">
        <h2>Comment démarrer</h2>
        <ol class="stack">
          <li><strong>Créez un compte vendeur</strong> en indiquant votre activité et votre adresse de retrait.</li>
          <li><strong>Faites valider votre profil</strong> : l’équipe Marmite vérifie chaque vendeur avant de le rendre visible.</li>
          <li><strong>Publiez une offre</strong> : intitulé, quantité, prix, créneau de retrait et allergènes.</li>
          <li><strong>Préparez et remettez</strong> : le client présente son code de retrait à 6 chiffres, vous le saisissez pour confirmer la remise.</li>
        </ol>
        <p class="small muted">
          Pendant la phase de test, l’inscription est gratuite et aucun paiement réel n’est
          effectué.
        </p>
      </section>

      <section class="card stack">
        <h2>Vos obligations de vendeur</h2>
        <p>
          Vendre de la nourriture est encadré. Marmite n’est qu’un intermédiaire : chaque vendeur
          reste responsable de ce qu’il prépare et remet. En pratique, cela implique en général :
        </p>
        <ul>
          <li>
            de déclarer votre activité auprès des services de l’État chargés de la protection des
            populations (DDPP) lorsque vous manipulez des denrées alimentaires, sauf vente
            vraiment occasionnelle ;
          </li>
          <li>de respecter les règles d’hygiène et la chaîne du froid, et d’être formé à l’hygiène alimentaire ;</li>
          <li>d’indiquer clairement les allergènes présents dans chaque plat ;</li>
          <li>de déclarer vos revenus et d’avoir un statut adapté si l’activité devient régulière.</li>
        </ul>
        <p class="small muted">
          Ces informations sont indicatives et ne remplacent pas un conseil professionnel. Pour la
          déclaration d’activité, consultez
          <a
            href="https://entreprendre.service-public.gouv.fr/vosdroits/F33822"
            target="_blank"
            rel="noopener"
            >la fiche officielle de service-public.fr</a
          >.
        </p>
      </section>

      <div class="row">
        <a routerLink="/register" class="btn btn-primary">Créer mon compte vendeur</a>
        <a routerLink="/comment-ca-marche" class="btn">Comment ça marche</a>
      </div>

      <section class="card stack">
        <h2>Faites passer le mot</h2>
        <p>
          Un voisin, un ami ou un commerçant du coin cuisine de bons plats ? Envoyez-lui le lien,
          ou imprimez une <a routerLink="/affiche">affiche avec QR code</a> pour la coller près de
          chez vous.
        </p>
        <app-share-buttons
          text="Tu cuisines de bons plats ? Vends tes portions à tes voisins, à moins de 10 km de chez toi, sur Marmite (gratuit pendant la bêta) :"
          path="/devenir-vendeur"
        />
      </section>
    </article>
  `,
})
export class BecomeSellerPage {}

interface Faq {
  q: string;
  a: string;
}

@Component({
  selector: 'app-faq-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article class="stack">
      <header class="hero">
        <h1>Questions fréquentes</h1>
        <p>Les réponses aux questions les plus courantes sur Marmite.</p>
      </header>

      @for (item of faq; track item.q) {
        <section class="card stack">
          <h2>{{ item.q }}</h2>
          <p>{{ item.a }}</p>
        </section>
      }

      <p>
        Une autre question ? Consultez la page
        <a routerLink="/comment-ca-marche">Comment ça marche</a> ou
        <a routerLink="/devenir-vendeur">Devenir vendeur</a>.
      </p>
    </article>
  `,
})
export class FaqPage {
  protected readonly faq: Faq[] = [
    {
      q: 'Qu’est-ce que Marmite ?',
      a: 'Marmite est une plateforme de mise en relation entre des vendeurs locaux (restaurants, boulangeries, traiteurs, cuisiniers) et des habitants qui souhaitent acheter un repas ou un surplus à emporter près de chez eux.',
    },
    {
      q: 'Dans quel rayon les offres sont-elles proposées ?',
      a: 'Une offre est proposée aux clients situés à moins de 10 km de son point de retrait, partout en France. Le client choisit son lieu (sa position, une ville, une adresse ou un point sur la carte) et un rayon de 1 à 10 km, et peut les changer à tout moment.',
    },
    {
      q: 'Le paiement est-il réel ?',
      a: 'Pas encore. Pendant la phase de test, le paiement est simulé et aucune somme n’est débitée. Le paiement réel sera activé au lancement.',
    },
    {
      q: 'Comment récupère-t-on sa commande ?',
      a: 'Quand le vendeur annonce la commande prête, un code de retrait à 6 chiffres est disponible dans votre commande. Vous le présentez au vendeur, qui le saisit pour confirmer la remise.',
    },
    {
      q: 'Que se passe-t-il si j’arrive en retard ?',
      a: 'Vous disposez de 30 minutes après l’annonce « prête ». Passé ce délai, la commande est expirée, mais vous pouvez encore la récupérer pendant 4 heures si le vendeur l’a conservée. Après 4 heures, elle n’est plus récupérable.',
    },
    {
      q: 'Comment connaître les allergènes ?',
      a: 'Les allergènes sont indiqués par le vendeur sur chaque offre. En cas d’allergie, vérifiez-les avant de réserver et, au moindre doute, posez la question au vendeur lors du retrait.',
    },
    {
      q: 'Comment vendre sur Marmite ?',
      a: 'Créez un compte vendeur, faites valider votre profil par l’équipe, puis publiez vos offres. Tous les détails sont sur la page « Devenir vendeur ».',
    },
    {
      q: 'Mes données personnelles sont-elles protégées ?',
      a: 'Marmite ne collecte que les données nécessaires au service (compte, commandes, adresse de retrait). Le détail figure dans la politique de confidentialité.',
    },
  ];
}
