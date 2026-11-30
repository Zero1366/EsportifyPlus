# Esportify+ V2

<!-- ESPORTIFY_NAVIGATION -->

<p align="center">
  <strong>Projet de certification DWWM - RNCP 37674</strong>
</p>


---

## Explorer Esportify+

### 01 — Présentation du projet

| Ressource | Accès |
|---|---|
| Application en production | [Accéder au site](https://esportify.duckdns.org/) |
| Présentation et fonctionnalités | [Découvrir le projet](#presentation) |
| Technologies | [Stack technique](#technologies) |
| Infrastructure | [AWS EC2](#production) |
| Messagerie | [Brevo SMTP](#messagerie) |
| Résultats | [Tests](#tests) · [Sécurité](#securite) · [Performances](#performances) |

### 02 — Documentation et preuves DWWM

| Ressource | Accès |
|---|---|
| Sommaire documentaire | [Explorer les documents](Documents/README_Documentation.md) |
| Front-end — CCP1 validé | [Dossier front-end](Documents/01_Frontend/) |
| Back-end — CCP2 | [Dossier back-end](Documents/02_Backend/) |
| Architecture | [Architecture technique](#architecture) |
| Bases de données | [SQL et NoSQL](#donnees) |
| Historique des tests | [Campagnes et preuves](Documents/02_Backend/Tests/) |
| Validation et livraison | [Dossier de validation](Documents/03_Validation_Livraison/) |
| Intelligence artificielle | [Méthodologie IA et Repomix](#18-méthodologie-ia-et-repomix) |

### 03 — Code source et environnement technique

| Ressource | Accès |
|---|---|
| Application ASP.NET Core | [backend/](backend/) |
| Tests automatisés | [Esportify.Api.Tests/](Esportify.Api.Tests/) |
| Migrations PostgreSQL | [Migrations EF Core](backend/Migrations/) |
| Intégration continue | [Workflows](.github/workflows/) |
| Résultats CI | [GitHub Actions](https://github.com/Zero1366/EsportifyPlus/actions) |
| Solution Visual Studio | [Esportify.Api.slnx](Esportify.Api.slnx) |
| Installation et maintenance | [Guide technique](#installation) |

---

<p align="center">
  ASP.NET Core 10 | PostgreSQL | LiteDB | Bootstrap | Docker | AWS
</p>

---

## Infrastructure et services de production

<p align="center">
  <a href="https://esportify.duckdns.org/">
    <strong>Accéder à Esportify+ en production</strong>
  </a>
</p>

<table>
  <thead>
    <tr>
      <th width="50%">AWS EC2</th>
      <th width="50%">Brevo SMTP</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td align="center">
        <a href="Documents/02_Backend/17_Services_Production/01_AWS_EC2_Production.png">
          <img src="Documents/02_Backend/17_Services_Production/01_AWS_EC2_Production.png" alt="Preuve du déploiement AWS EC2" width="100%">
        </a>
      </td>
      <td align="center">
        <a href="Documents/02_Backend/17_Services_Production/02_Brevo_Statistiques_Email.png">
          <img src="Documents/02_Backend/17_Services_Production/02_Brevo_Statistiques_Email.png" alt="Statistiques de distribution Brevo" width="100%">
        </a>
      </td>
    </tr>
    <tr>
      <td>
        <strong>Infrastructure de production</strong>
        <ul>
          <li>Région : Stockholm (eu-north-1)</li>
          <li>Instance : t3.small</li>
          <li>Application conteneurisée avec Docker</li>
          <li>Accès HTTPS via DuckDNS</li>
          <li>Persistance PostgreSQL et LiteDB</li>
        </ul>
      </td>
      <td>
        <strong>Messagerie transactionnelle</strong>
        <ul>
          <li>14 emails envoyés</li>
          <li>100 % distribués</li>
          <li>0 email rejeté</li>
          <li>0 email bloqué</li>
          <li>0 plainte</li>
        </ul>
      </td>
    </tr>
    <tr>
      <td align="center">
        <a href="#production"><strong>Consulter le déploiement AWS</strong></a>
      </td>
      <td align="center">
        <a href="#messagerie"><strong>Consulter la messagerie Brevo</strong></a>
      </td>
    </tr>
  </tbody>
</table>

Les captures sont cliquables pour permettre leur consultation en pleine résolution.

Statistiques Brevo observées du 23 au 30 novembre 2026.
Le taux de distribution ne garantit pas le classement en boîte de réception.

## Principaux résultats de validation

| SSL Labs | Mozilla Observatory | OWASP ZAP | Tests Release | PostgreSQL |
|---|---|---|---|---|
| A+ | A+ (120/100) | 0 alerte élevée, moyenne ou faible | 275/275 | 15 migrations |
| [Preuve TLS](Documents/02_Backend/14_Securite/02_Audit_SSL_Labs.png) | [Preuve HTTP](Documents/02_Backend/14_Securite/03_Audit_Mozilla_Observatory.png) | [Preuve ZAP](Documents/02_Backend/14_Securite/01_Audit_OWASP_ZAP.png) | [Preuve Release](Documents/02_Backend/Tests/Documentation_Test/08_Tests_Release.txt) | [Documentation SQL](Documents/02_Backend/04_PostgreSQL_EFCore/) |

Résultats relevés lors des validations de novembre 2026.

<p align="center">
  <a href="#securite"><strong>Audits de sécurité</strong></a> |
  <a href="#tests"><strong>Résultats des tests</strong></a> |
  <a href="#donnees"><strong>Bases de données</strong></a> |
  <a href="Documents/README.md"><strong>Toutes les preuves DWWM</strong></a>
</p>

---

<!-- FIN_ESPORTIFY_NAVIGATION -->

Application web de gestion de compétitions, de tournois,
de matchs amicaux et d'événements esport.

Projet réalisé dans le cadre du titre professionnel
**Développeur Web et Web Mobile (DWWM) — RNCP 37674**.

**Actualisation documentaire : 30 novembre 2026.**

## Accès rapide

Le CCP1 (front-end) est déjà validé. La présentation de cette version se concentre sur le CCP2 (back-end). Le README présente le projet. Les dossiers documentaires regroupent les preuves DWWM, tandis que les dossiers techniques contiennent les sources et les tests.

Pour le jury : [parcours par compétence et sommaire documentaire](Documents/README.md).

| Ressource | Accès |
|---|---|
| Application en production | [Accéder à Esportify+](https://esportify.duckdns.org/) |
| Documentation complète | [Sommaire documentaire](Documents/README.md) |
| Front-end | [Documents et preuves](Documents/01_Frontend/) |
| Back-end | [Documents et preuves](Documents/02_Backend/) |
| Code source | [Application ASP.NET Core](backend/) |
| Tests automatisés | [Projet de tests](Esportify.Api.Tests/) |
| Intégration continue | [GitHub Actions](https://github.com/Zero1366/EsportifyPlus/actions) |
| Validation et livraison | [Guide](Documents/03_Validation_Livraison/README.md) |
| Historique des tests | [Campagnes et preuves](Documents/02_Backend/Tests/Resultats_Tests.md) |
| IA et Repomix | [Méthodologie](Documents/03_Validation_Livraison/Methodologie_IA_Repomix.md) |

## Sommaire

- [Présentation](#presentation)
- [Fonctionnalités](#fonctionnalites)
- [Technologies](#technologies)
- [Architecture](#architecture)
- [Front-end](#frontend)
- [Back-end](#backend)
- [Sécurité](#securite)
- [Bases de données](#donnees)
- [Tests](#tests)
- [Intégration continue](#ci)
- [Production](#production)
- [Messagerie](#messagerie)
- [Performances](#performances)
- [Installation et maintenance](#installation)
- [Documentation DWWM](#documentation)
- [Limites et perspectives](#limites)
- [Historique du développement](#historique)
- [Méthodologie IA et Repomix](#methodologie-ia)

---

<a name="presentation"></a>

## 1. Présentation

Esportify+ centralise la gestion des compétitions esport.
L'application propose des fonctionnalités adaptées aux
visiteurs, aux joueurs et aux administrateurs.

Le projet couvre l'analyse des besoins, la conception,
la modélisation, le développement, la sécurité, les tests,
le déploiement et la maintenance.

<a name="fonctionnalites"></a>

## 2. Fonctionnalités

| Domaine | Fonctionnalités |
|---|---|
| Comptes | Inscription, connexion et déconnexion |
| Messagerie | Confirmation de compte et réinitialisation du mot de passe |
| Autorisations | Rôles Player et Admin |
| Tournois | Création, consultation et gestion |
| Inscriptions | Contrôle des places, doublons et délais |
| Matchs amicaux | Gestion des rencontres |
| Événements | Gestion des événements communautaires |
| Administration | Gestion des comptes et des notes |
| Accessibilité | Interface responsive et options de lecture |

Les règles métier sont contrôlées côté serveur.

<a name="technologies"></a>

## 3. Technologies

| Domaine | Technologie |
|---|---|
| Langage | C# |
| Framework | ASP.NET Core 10 |
| Authentification | ASP.NET Core Identity |
| Interface | Razor, HTML et JavaScript |
| Styles | Bootstrap 5.3.8 et SCSS |
| ORM | Entity Framework Core |
| Fournisseur PostgreSQL | Npgsql |
| Base SQL | PostgreSQL |
| Base NoSQL | LiteDB |
| Conteneurisation | Docker |
| Gestion des versions | Git et GitHub |
| Intégration continue | GitHub Actions |
| Hébergement | AWS EC2 |
| DNS dynamique | DuckDNS |
| Messagerie | Brevo SMTP |
| Communication publique | HTTPS |

<a name="architecture"></a>

## 4. Architecture

L'application sépare les responsabilités de présentation,
de traitement des requêtes, de logique métier et de persistance.

    Navigateur
        |
    Interface Razor / HTTP
        |
    ASP.NET Core
        |
    Services applicatifs
        |
        +-- EF Core --> PostgreSQL
        |
        +-- Services NoSQL --> LiteDB

### Décisions techniques

| Choix | Justification | Source |
|---|---|---|
| PostgreSQL / EF Core | Relations, contraintes et transactions pour les données métier. | [Modélisation SQL](Documents/02_Backend/04_PostgreSQL_EFCore/README.md) |
| LiteDB | Stockage documentaire local des notes administratives, sans serveur NoSQL distinct. | [Service C#](backend/Services/ProjectNotesServices.cs) |
| Délais de gestion | Clôture des inscriptions à 5 minutes ; gestion verrouillée à 3 minutes en mode classique et 1 minute en mode rapide. | [Politique de cycle de vie](backend/Services/TournamentLifecyclePolicy.cs) |
| Docker | Environnement cohérent et persistance par volumes nommés. | [Déploiement](Documents/02_Backend/12_Docker/README.md) |
| Brevo | Relais SMTP externalisé pour la confirmation et la récupération des comptes. | [Service SMTP](backend/Services/SmtpEmailSender.cs) |

### Modélisation

- [Architecture technique](Documents/02_Backend/01_Architecture/)
- [Règles métier](Documents/02_Backend/02_Analyse_Regles_Metier/)
- [Diagrammes UML](Documents/02_Backend/03_UML_Modelisation/)
- [MCD](Documents/02_Backend/15_Modelisation_des_Donnees/MCD.png)
- [MLD](Documents/02_Backend/15_Modelisation_des_Donnees/MLD.png)
- [MPD](Documents/02_Backend/15_Modelisation_des_Donnees/MPD_EsportifyPlus.png)
- [Cas d'utilisation et activités](Documents/02_Backend/16_Cas_Utilisation_et_Activites/)

<a name="frontend"></a>

## 5. Développement front-end

Le front-end utilise Razor, HTML, JavaScript,
Bootstrap 5.3.8 et SCSS.

Les interfaces sont adaptées aux ordinateurs,
tablettes et smartphones.

### Accessibilité

- Interface responsive.
- Contrastes et lisibilité.
- Navigation au clavier.
- Lien d'évitement.
- Options de taille et de présentation du texte.
- Conservation des préférences de lecture.

### Documentation

- [Wireframes et maquettes](Documents/01_Frontend/02_Wireframes_Maquettes/)
- [Captures des interfaces](Documents/01_Frontend/13_Capture_Esportify+/)
- [Accessibilité](Documents/01_Frontend/11_Aide_Accessibilite/)
- [Architecture front-end](Documents/01_Frontend/12_Architecture/)

<a name="backend"></a>

## 6. Développement back-end

Le back-end assure le traitement des requêtes HTTP,
l'authentification, les autorisations, la validation
des données et l'application des règles métier.

Les services applicatifs contrôlent notamment les
inscriptions multiples, les places disponibles,
les restrictions temporelles et les permissions.

| Ressource | Preuve |
|---|---|
| C# et ASP.NET Core | [Documentation](Documents/02_Backend/05_CSharp_ASPNET_API/) |
| Contrôleur d'inscription | [Capture](Documents/02_Backend/05_CSharp_ASPNET_API/04_Controleur_Inscription.png) |
| Service d'inscription | [Capture](Documents/02_Backend/05_CSharp_ASPNET_API/05_Service_Inscription.png) |
| Service LiteDB | [Capture](Documents/02_Backend/05_CSharp_ASPNET_API/16_LiteDB_ProjectNotesService.png) |
| Authentification | [Documentation](Documents/02_Backend/06_Authentification_Autorisations/) |
| CRUD | [Documentation](Documents/02_Backend/11_CRUD/) |

<a name="securite"></a>

## 7. Sécurité

### Protections applicatives

| Protection | Objectif |
|---|---|
| ASP.NET Core Identity | Gestion des comptes |
| Autorisations par rôle | Contrôle des permissions |
| Secure, HttpOnly, SameSite | Protection des cookies |
| Antiforgery | Protection contre les risques CSRF |
| Rate limiting | Limitation des requêtes sensibles |
| Verrouillage temporaire | Limitation des tentatives répétées |
| Validation serveur | Contrôle des données |
| Contraintes PostgreSQL | Intégrité des données |
| Data Protection | Protection des données concernées |
| HTTPS | Chiffrement des communications |

### Audits de novembre 2026

| Audit | Résultat | Preuve |
|---|---|---|
| SSL Labs | A+ | [Rapport](Documents/02_Backend/14_Securite/02_Audit_SSL_Labs.png) |
| Mozilla Observatory | A+ (120/100) | [Rapport](Documents/02_Backend/14_Securite/03_Audit_Mozilla_Observatory.png) |
| OWASP ZAP | 0 alerte élevée, moyenne ou faible ; 6 informatives | [Rapport](Documents/02_Backend/14_Securite/01_Audit_OWASP_ZAP.png) |
| Internet.nl | 55 % | [Rapport](Documents/02_Backend/14_Securite/04_Audit_Internet_nl.png) |
| NuGet | Aucune vulnérabilité connue détectée lors du contrôle | [Rapport](Documents/02_Backend/14_Securite/09_Dependances_Vulnerables.png) |

Internet.nl évalue notamment IPv6 et DNSSEC,
non déployés dans la configuration actuelle.

Les audits correspondent à leur périmètre et à leur
date de réalisation. Ils ne garantissent pas une
absence absolue de vulnérabilités.

[Documentation de sécurité](Documents/02_Backend/14_Securite/)

<a name="donnees"></a>

## 8. Bases de données

### PostgreSQL et Entity Framework Core

| Contrôle | Résultat |
|---|---|
| Base de production | Opérationnelle lors de la validation |
| Migrations en production | 15 |
| Sauvegarde | Validée |
| Restauration | Validée |
| Contraintes relationnelles | Contrôlées |
| Migration du compte administrateur | Validée |
| Persistance | Volumes Docker |

### LiteDB

LiteDB assure la persistance non relationnelle
des notes administratives.

### Preuves

- [PostgreSQL et EF Core](Documents/02_Backend/04_PostgreSQL_EFCore/)
- [AppDbContext](Documents/02_Backend/04_PostgreSQL_EFCore/03_AppDbContext.png)
- [Tables PostgreSQL](Documents/02_Backend/04_PostgreSQL_EFCore/11_PostgreSQL_Tables.png)
- [Contraintes](Documents/02_Backend/04_PostgreSQL_EFCore/12_PostgreSQL_Contraintes.png)
- [Historique des migrations](Documents/02_Backend/04_PostgreSQL_EFCore/13_PostgreSQL_Migrations.png)
- [Service LiteDB](Documents/02_Backend/05_CSharp_ASPNET_API/16_LiteDB_ProjectNotesService.png)

<a name="tests"></a>

## 9. Tests et qualité logicielle

| Campagne | Résultat |
|---|---|
| Audit historique | 180/180 |
| Actualisation historique | 350/356 (6 échecs) |
| Évaluation historique | 350/350 |
| Couverture du rapport Evaluation (Esportify.Api) | 30,59 % lignes ; 46,11 % branches |
| Release du 24 novembre 2026 | 275/275 |
| CI du 28 novembre 2026 | 275/275 (validation finale documentée) |
| Compilation Release | Validée |

Les campagnes sont distinctes. Les anciens taux annoncés de 75,07 % et 61,40 % ne sont pas corroborés par les rapports retrouvés. La rationalisation comprend des scénarios redondants et des corrections de fiabilité ; l’origine exacte des 75 cas d’écart n’est pas intégralement établie.

[Résultats et rationalisation](Documents/02_Backend/Tests/Resultats_Tests.md) | [Preuves historiques](Documents/02_Backend/Tests/Documentation_Test/Synthese_Preuve_Historique.md)

### Domaines de validation

- Authentification et autorisations.
- Règles métier.
- Inscriptions aux compétitions.
- Événements communautaires.
- Administration.
- Persistance.
- Tests de régression et d'intégration.

### Preuves

- [Compilation Release](Documents/02_Backend/Tests/07_Compilation_Release.png)
- [Tests Release](Documents/02_Backend/Tests/08_Tests_Release.png)
- [Test d'intégration des inscriptions](Documents/02_Backend/Tests/16_Test_Integration_Inscription.png)
- [Documentation des tests](Documents/02_Backend/Tests/)
- [Projet de tests](Esportify.Api.Tests/)

<a name="ci"></a>

## 10. Intégration continue

GitHub Actions automatise les contrôles de compilation
et de tests définis dans les workflows du projet.

- [Workflows GitHub](.github/workflows/)
- [Historique des validations](Documents/02_Backend/13_Git_GitHub/01_GitHub_Actions_Historique.png)
- [Validation CI](Documents/02_Backend/13_Git_GitHub/02_GitHub_Actions_Validation.png)
- [Gestion des versions](Documents/02_Backend/13_Git_GitHub/)

<a name="production"></a>

## 11. Infrastructure de production

| Composant | Configuration |
|---|---|
| Hébergement | Amazon Web Services EC2 |
| Région | Europe - Stockholm |
| Identifiant de région | eu-north-1 |
| Instance | t3.small |
| DNS dynamique | DuckDNS |
| Accès public | HTTPS |
| Conteneurisation | Docker |
| Base SQL | PostgreSQL |
| Base NoSQL | LiteDB |
| Messagerie | Brevo SMTP |

### Preuves

- [Infrastructure AWS EC2](Documents/02_Backend/17_Services_Production/01_AWS_EC2_Production.png)
- [Conteneurs Docker](Documents/02_Backend/12_Docker/14_Docker_Conteneurs.png)
- [Volumes Docker](Documents/02_Backend/12_Docker/15_Docker_Volumes.png)
- [Documentation du déploiement](Documents/02_Backend/09_Deploiement_Docker/)

<a name="messagerie"></a>

## 12. Messagerie transactionnelle

Brevo SMTP assure l'envoi des emails de confirmation
de compte et de réinitialisation des mots de passe.

Résultats observés du 23 au 30 novembre 2026 :

| Indicateur | Résultat |
|---|---|
| Emails envoyés | 14 |
| Taux de distribution | 100 % |
| Emails rejetés | 0 |
| Emails bloqués | 0 |
| Plaintes | 0 |

Le taux de distribution ne garantit pas le classement
des messages dans la boîte de réception.

Les identifiants et secrets SMTP ne doivent pas
être publiés dans le dépôt.

[Statistiques Brevo](Documents/02_Backend/17_Services_Production/02_Brevo_Statistiques_Email.png)

<a name="performances"></a>

## 13. Performances

Mesures réalisées en novembre 2026 sur les pages
publiques depuis le serveur.

| Indicateur | Résultat |
|---|---|
| Temps de réponse minimal observé | 37 ms |
| Temps de réponse maximal observé | 149 ms |

Ces mesures ne constituent pas un test de charge
ni une garantie de performance pour tous les utilisateurs.

<a name="installation"></a>

## 14. Installation et maintenance

### Prérequis

- Git.
- SDK .NET 10.
- Docker et Docker Compose.
- Configuration PostgreSQL.
- Configuration SMTP pour la messagerie.
- Node.js et npm pour la compilation SCSS.

### Récupération

    git clone https://github.com/Zero1366/EsportifyPlus.git
    cd EsportifyPlus

### Tests automatisés

Depuis la racine :

    dotnet test Esportify.Api.Tests/Esportify.Api.Tests.csproj -c Release

Utiliser exclusivement une base de test isolée et configurer les paramètres requis selon la [documentation des tests](Documents/02_Backend/Tests/Tests_automatises.md).

### Compilation SCSS

Depuis le répertoire backend :

    npm ci
    npx sass --watch Styles:wwwroot/css --no-source-map

### Documentation technique

- [Déploiement Docker](Documents/02_Backend/09_Deploiement_Docker/)
- [Maintenance](Documents/02_Backend/10_Maintenance_Commandes/)
- [Docker et persistance](Documents/02_Backend/12_Docker/)
- [Publication GitHub](Documents/02_Backend/13_Git_GitHub/)

Les paramètres et secrets doivent être adaptés à chaque environnement avant le démarrage. La compilation et la restauration des dépendances ont été vérifiées dans un clone indépendant ; l’installation complète sur une machine vierge avec une nouvelle base PostgreSQL reste à valider.

[Procédure et limites de reproductibilité](Documents/03_Validation_Livraison/01_Reproductibilite_Installation.md).

<a name="documentation"></a>
<a name="explorer-le-projet"></a>

## 15. Documentation DWWM

| Domaine | Documentation |
|---|---|
| Sommaire général | [Guide documentaire](Documents/README.md) |
| Front-end | [Documents et preuves](Documents/01_Frontend/) |
| Back-end | [Documents et preuves](Documents/02_Backend/) |
| Architecture | [Documentation](Documents/02_Backend/01_Architecture/) |
| Modélisation | [Documentation](Documents/02_Backend/15_Modelisation_des_Donnees/) |
| SQL | [PostgreSQL](Documents/02_Backend/04_PostgreSQL_EFCore/) |
| C# et NoSQL | [Documentation](Documents/02_Backend/05_CSharp_ASPNET_API/) |
| Sécurité | [Audits et protections](Documents/02_Backend/14_Securite/) |
| Tests | [Résultats et preuves](Documents/02_Backend/Tests/) |
| Production | [AWS et Brevo](Documents/02_Backend/17_Services_Production/) |

<a name="limites"></a>

## 16. Limites et perspectives

- Déploiement futur d'IPv6 et de DNSSEC.
- Surveillance de la distribution des emails.
- Tests de charge complémentaires.
- Maintenance régulière des dépendances.
- Surveillance de l'infrastructure et des sauvegardes.
- Installation complète sur une machine vierge restant à valider intégralement.
- Couverture finale perfectible ; ne pas assimiler les mesures historiques à la campagne finale.

---

<a name="historique"></a>

## 17. Historique du développement

- [Chronologie de développement](Documents/03_Validation_Livraison/Chronologie_Developpement.md)
- [Historique et rationalisation des tests](Documents/02_Backend/Tests/Resultats_Tests.md)
- [Synthèse des preuves historiques](Documents/02_Backend/Tests/Documentation_Test/Synthese_Preuve_Historique.md)

<a name="methodologie-ia"></a>

## 18. Méthodologie IA et Repomix

Repomix regroupe les sources sélectionnées pour une analyse contextualisée. Le développeur arbitre les propositions, puis vérifie les modifications avec la compilation, les tests et les audits.

- [Méthodologie et limites](Documents/03_Validation_Livraison/Methodologie_IA_Repomix.md)
- [Guide des outils Git et Repomix](Documents/02_Backend/13_Git_GitHub/Git_GitHub_Integration_Continue.md)

---

**Esportify+ V2 — Projet de certification DWWM**

Documentation actualisée au 30 novembre 2026.

L’inventaire utilisé dans le dossier professionnel (44 fichiers Markdown, Word et PDF, 5 fichiers texte et 147 images documentaires) correspond à l’état antérieur à la finalisation des index. Les nouveaux README sont des aides de navigation, pas de nouvelles preuves autonomes.
