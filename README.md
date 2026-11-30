# Esportify+ V2

<!-- ESPORTIFY_NAVIGATION -->

<p align="center">
  <strong>Projet de certification DWWM - RNCP 37674</strong>
</p>

<p align="center">
  <a href="https://esportify.duckdns.org/"><strong>Application</strong></a> |
  <a href="Documents/README_Documentation.md"><strong>Documentation</strong></a> |
  <a href="#frontend"><strong>Front-end</strong></a> |
  <a href="#backend"><strong>Back-end</strong></a> |
  <a href="#architecture"><strong>Architecture</strong></a> |
  <a href="#donnees"><strong>SQL / NoSQL</strong></a>
</p>

<p align="center">
  <a href="#tests"><strong>Tests</strong></a> |
  <a href="#securite"><strong>Sécurité</strong></a> |
  <a href="#ci"><strong>GitHub Actions</strong></a> |
  <a href="#production"><strong>AWS EC2</strong></a> |
  <a href="#messagerie"><strong>Brevo SMTP</strong></a> |
  <a href="#performances"><strong>Performances</strong></a> |
  <a href="#installation"><strong>Installation</strong></a>
</p>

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
| [Preuve TLS](Documents/02_Backend/14_Securite/02_Audit_SSL_Labs.png) | [Preuve HTTP](Documents/02_Backend/14_Securite/03_Audit_Mozilla_Observatory.png) | [Preuve ZAP](Documents/02_Backend/14_Securite/01_Audit_OWASP_ZAP.png) | [Preuve CI](Documents/02_Backend/13_Git_GitHub/02_GitHub_Actions_Validation.png) | [Documentation SQL](Documents/02_Backend/04_PostgreSQL_EFCore/) |

Résultats relevés lors des validations de novembre 2026.

<p align="center">
  <a href="#securite"><strong>Audits de sécurité</strong></a> |
  <a href="#tests"><strong>Résultats des tests</strong></a> |
  <a href="#donnees"><strong>Bases de données</strong></a> |
  <a href="Documents/README_Documentation.md"><strong>Toutes les preuves DWWM</strong></a>
</p>

---

<!-- FIN_ESPORTIFY_NAVIGATION -->

Application web de gestion de compétitions, de tournois,
de matchs amicaux et d'événements esport.

Projet réalisé dans le cadre du titre professionnel
**Développeur Web et Web Mobile (DWWM) — RNCP 37674**.

**Actualisation documentaire : 30 novembre 2026.**

## Accès rapide

| Ressource | Accès |
|---|---|
| Application en production | [Accéder à Esportify+](https://esportify.duckdns.org/) |
| Documentation complète | [Sommaire documentaire](Documents/README_Documentation.md) |
| Front-end | [Documents et preuves](Documents/01_Frontend/) |
| Back-end | [Documents et preuves](Documents/02_Backend/) |
| Code source | [Application ASP.NET Core](backend/) |
| Tests automatisés | [Projet de tests](Esportify.Api.Tests/) |
| Intégration continue | [GitHub Actions](https://github.com/Zero1366/EsportifyPlus/actions) |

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
| Campagne historique étendue | 350/350 tests réussis |
| Couverture historique des lignes | 75,07 % |
| Couverture historique des branches | 61,40 % |
| Campagne Release du 24 novembre 2026 | 275/275 tests réussis |
| Validation CI du 28 novembre 2026 | 275/275 tests réussis |
| Compilation Release | Validée |

Les campagnes sont distinctes.
Les mesures de couverture concernent uniquement
la campagne historique de 350 tests.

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

    dotnet test Esportify.Api.Tests -c Release

### Compilation SCSS

Depuis le répertoire backend :

    npx sass --watch wwwroot/scss:wwwroot/css --no-source-map

### Documentation technique

- [Déploiement Docker](Documents/02_Backend/09_Deploiement_Docker/)
- [Maintenance](Documents/02_Backend/10_Maintenance_Commandes/)
- [Docker et persistance](Documents/02_Backend/12_Docker/)
- [Publication GitHub](Documents/02_Backend/13_Git_GitHub/)

Les paramètres et secrets doivent être adaptés
à chaque environnement avant le démarrage.

<a name="documentation"></a>

## 15. Documentation DWWM

| Domaine | Documentation |
|---|---|
| Sommaire général | [Guide documentaire](Documents/README_Documentation.md) |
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

---

**Esportify+ V2 — Projet de certification DWWM**

Documentation actualisée au 30 novembre 2026.
