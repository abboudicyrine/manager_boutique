# ONAS Portail Administration - Documentation Gemini (AI Coding Assistant Guide)

Ce fichier définit les règles de développement, l'architecture, les contraintes et les solutions d'intégration pour le projet de **Portail Administration (Back Office)** du système d'information de l'ONAS.

## 1. Identité du Projet
Le **Portail Administration** (`portail-administration`) est une application web monopage (SPA) bâtie avec **Angular 21** en mode **standalone**.
Elle permet aux agents et aux administrateurs de l'ONAS de gérer les dossiers citoyens, les demandes de branchement au réseau d'assainissement, les pièces jointes associées, les paiements, de diffuser des notifications de masse et de superviser les services externes (interfacage SIC central et APIs partenaires).

## 2. Structure des dossiers du projet
L'application respecte une structure modulaire par couche (Core / Shared / Features) et est localisée sous le répertoire :
`migration-administration/portail-administration/`

La structure clé se présente comme suit :

```text
portail-administration/
├── public/                     # Fichiers publics (favicon, images et dictionnaires i18n)
│   └── i18n/                   # Traductions FR/AR et supports LTR/RTL
│       ├── fr.json             # Dictionnaire Français
│       └── ar.json             # Dictionnaire Arabe (RTL)
├── src/
│   ├── app/
│   │   ├── core/               # Layout de l'application, services et stores globaux
│   │   │   ├── auth/           # Authentification et gestion de session agent (authStore, guards)
│   │   │   ├── layout/         # Composants structurels (Menu, Sidebar, Topbar, Footer, Configurator)
│   │   │   ├── navigation/     # Configuration dynamique du menu
│   │   │   └── services/       # Services partagés (LanguageService pour RTL, etc.)
│   │   ├── features/           # Pages métiers (Squelettes professionnels)
│   │   │   ├── dashboard/      # Tableau de bord principal de l'administration
│   │   │   ├── citoyens/       # Gestion des comptes citoyens
│   │   │   ├── utilisateurs/   # Gestion des comptes d'agents/administrateurs
│   │   │   ├── demandes-branchement/ # Instruction des branchements assainissement
│   │   │   ├── pieces-jointes/ # Revue et validation des justificatifs
│   │   │   ├── paiements/      # Suivi des paiements de factures et frais
│   │   │   ├── notifications/  # Centre de diffusion et d'alertes
│   │   │   ├── parametres/     # Options d'affichage et configurations système
│   │   │   └── supervision/    # Monitoring SIC, SONEDE, SPS
│   │   ├── shared/             # Composants, directives et pipes partagés
│   │   │   └── components/     # PageHeader, StatusBadge, EmptyState
│   │   ├── app.component.ts    # Composant racine
│   │   ├── app.config.ts       # Configuration d'amorçage
│   │   └── app.routes.ts       # Déclaration des 9 routes administratives
│   ├── assets/                 # Thème, variables Sass globales et scripts
│   │   ├── tailwind.css        # Directives et variables CSS de Tailwind v4
│   │   └── styles.scss         # Feuille de style globale chargeant le layout
│   └── main.ts                 # Point d'entrée de l'application
├── angular.json                # Configuration du projet Angular
├── package.json                # Dépendances NPM (Angular 21, PrimeNG 21, Tailwind v4)
└── tsconfig.json               # Configuration du compilateur TypeScript (avec aliasing @/*)
```

## 3. Alignement UX/UI avec `portail-citoyen`
L'application doit impérativement reproduire la même identité visuelle et la même expérience utilisateur que le portail citoyen.
- **Charte Graphique et Couleurs :** Utilisation des variables CSS de couleur ONAS (`--onas-primary`, `--onas-accent`, `--onas-bg-card`, etc.) déclarées dans `src/assets/tailwind.css` et `src/assets/layout/variables/`.
- **Framework UI :** **PrimeNG 21** avec le thème préconfiguré **Aura** et support natif du mode sombre.
- **Grille et Spacings :** 
  - Division principale : Conteneur extérieur avec classe `flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1600px] mx-auto min-h-screen`.
  - Coins arrondis uniformes : `rounded-2xl` sur toutes les cartes et conteneurs de tableau.
- **Tables (PrimeNG Table) :**
  - Utilisation systématique de la classe `p-datatable-lg p-datatable-striped border-0`.
  - Cellules généreuses avec padding interne `py-5 px-8` pour un style aéré et lisible.
- **Support Multilingue (FR/AR) :** La gestion des langues s'effectue via `LanguageService` de manière dynamique. Si la langue choisie est l'Arabe (`ar`), le document HTML s'oriente automatiquement en mode `rtl`.

## 4. Règles de Nommage et Développement Standalone (Angular 21)
- **Standalone components :** Tous les composants créés doivent avoir l'attribut `standalone: true` et déclarer explicitement leurs imports (ex. `CommonModule`, `TranslateModule`, `TableModule`).
- **Style de nommage des fichiers :** Utilisation de la convention classique (Style Guide 2016) :
  - Composant : `nom.component.ts` (ou `nom.ts` si inline)
  - Service : `nom.service.ts`
  - Routage : `nom.routes.ts`
- **Imports absolus :** Utiliser l'alias `@/app` ou `@/*` défini dans `tsconfig.json` pour éviter les imports relatifs trop profonds (ex. `import { LayoutService } from '@/app/core/layout/service/layout.service';`).

## 5. Règle critique d'isolation
> [!IMPORTANT]  
> Il est strictement interdit de modifier les répertoires `migration-portail/` (`portail-citoyen`, `rest_api`) et `migration-web/` (`site-public`).
> Les modifications et les créations doivent être circonscrites exclusivement à `migration-administration/`.

## 6. Instructions de Build et de Test
Pour lancer ou compiler l'application de Portail Administration, placez-vous dans le répertoire `migration-administration/portail-administration/` et exécutez les commandes suivantes :

```bash
# Installation des paquets
npm install

# Lancement en mode développement local
npm run start

# Compilation de production
npm run build

# Lancement des tests unitaires
npm run test
```

## 7. Configuration de la base de données locale (MongoDB)
Pour le développement local :
- Le serveur MongoDB doit tourner sur `localhost:27017` avec la base de données `ng2_portail`.
- Les identifiants par défaut configurés pour le développement dans `appsettings.Development.json` sont :
  - **Serveur :** `localhost:27017`
  - **Base de données :** `ng2_portail`
  - **Utilisateur :** `arabsoft`
  - **Mot de passe :** `arabsoft`
- Pendant le développement local (profil `Development` activé par défaut via `Properties/launchSettings.json`), le fichier `appsettings.Development.json` surcharge `appsettings.json` et redirige les requêtes de l'adresse de production (`172.16.53.24`) vers la base locale (`localhost:27017`).
- Compte d'administration de test local par défaut :
  - **Login :** `admin123`
  - **Mot de passe :** `admin123`

## 8. Intégration Technique et Résolution des Anomalies (Juillet 2026)

Toutes les modifications techniques ont été apportées **exclusivement** au frontend (`portail-administration`). Le code du backend (`rest-api-admin`) est resté intact.

### 8.1 Watchdog & Architecture de Chargement
Pour éradiquer tout risque de loader infini sans bloquer le thread utilisateur :
- Le [LoaderStore](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/ui/loader.store.ts) contient un **watchdog de sécurité** qui force l'arrêt de l'overlay au bout de 10 secondes en cas de requête bloquée ou non libérée.
- Chaque appel asynchrone dans les composants s'appuie sur l'opérateur `finalize()` pour réinitialiser proprement et systématiquement les états de chargement locaux des composants (ex. `this.loading.set(false)`).

### 8.2 Cycle de vie & Gestion des Abonnements
Afin de prévenir les fuites de mémoire et les effets de bord liés à la navigation :
- Tous les composants injectent `DestroyRef` et appliquent l'opérateur `takeUntilDestroyed(this.destroyRef)` dans la chaîne de souscription des requêtes HTTP.

### 8.3 Mappings MongoDB & Correction des Filtres
Afin de s'aligner avec le comportement du backend .NET (qui utilise des propriétés miroirs pour valider et appliquer les filtres) :
- **Recherche de Citoyens :** Le payload transmis à `getusersbysearch` doit inclure simultanément `Login` et `LoginForFilter` (ex. `{ Login: term, LoginForFilter: term }`).
- **Recherche de Paiements :** Le payload transmis à `getpaiementbysearch` et `getpaiementNotConfirm` doit inclure à la fois `Usr` et `UsrForFilter` (ex. `{ Usr: term, UsrForFilter: term }`).
- **Tolérance de Casse :** Le mapping des objets (citoyens, transactions, administrateurs) supporte de manière transparente les écritures camelCase et PascalCase (ex: `UserName` / `userName`).

### 8.4 Gestion du statut d'authentification 401
- Dans `errorInterceptor`, les erreurs 401 survenues lors d'une tentative de connexion (url contenant `Authentification`) affichent explicitement le message **"Identifiant ou mot de passe incorrect."** avec une gravité d'erreur (`error`), préservant une expérience utilisateur optimale.

### 8.5 Optimisation Recherche Citoyens & Pagination API (Grand volume de données)
Afin de gérer efficacement la base de données de citoyens qui contient plus de 69 000 entrées sans saturer le serveur ni le navigateur :
- **Modèle de recherche et filtres actifs :** Utilisation du modèle [ChercherUtilisateur.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/ChercherUtilisateur.cs) supportant la recherche par `Login` (regex), `Name` (regex), `TelPro` (regex), `Reference` (regex) et `Statut` (égalité strict Eq).
- **Pagination et limites de sécurité au niveau MongoDB :** Le backend calcule et applique les pipelines `.Skip(skipVal).Limit(limitVal)` directement sur la base de données, avec une limite maximale de sécurité de 100 enregistrements par requête.
- **Chargement initial automatique :** Lors du `ngOnInit()`, la page charge automatiquement les 100 premiers citoyens via le backend.
- **Règles de de-duplication frontend :** Les résultats sont dédoublonnés côté client en convertissant l'ObjectId MongoDB en chaîne de caractères. À défaut, la combinaison `IdBase + Reference` est utilisée, sinon la ligne est préservée.
- **Support RTL / LTR Natif :** Utilisation des classes logiques Tailwind (`ps-11`, `pe-4`, `start-4`, `margin-inline`) et d'un paginator PrimeNG surchargé pour s'adapter dynamiquement aux sens de lecture français (LTR) et arabe (RTL) sans superposition d'icônes.
- **Internationalisation (i18n) complète :** Déclaration de toutes les clés de traduction sous l'espace `citoyens.*` dans `fr.json` et `ar.json` pour la structure, les libellés de recherche (dont "Téléphone" à la place de "Téléphone professionnel"), les statuts, les placeholders et les messages de table.
- **Rendu Responsive & Mobile :** Grille de recherche adaptative 1 colonne sur mobile, empilement propre des boutons d'actions en mode vertical, et table enveloppée dans un conteneur `overflow-x-auto w-full` pour un défilement horizontal fluide sans casser le design de la carte.
- **Architecture de Chargement (Loader Unique) :** Utilisation exclusive de l'overlay de chargement flouté global (`LoaderStore`) géré de façon réactive. Suppression du loader local de table doublon pour offrir une expérience utilisateur haut de gamme et sans loader infini (grâce au watchdog 10s et à l'opérateur `finalize()`).
- **Cartographie des données (Mappings) :**
  - **Nom complet :** mappé depuis le champ `Name` du document.
  - **Login / Email :** mappé depuis le champ `Login` du document.
  - **Téléphone :** récupère `TelPro` en priorité, puis `TelMob`, puis `TelPers` (colonne de table "Téléphone").
  - **Référence :** récupère `Reference` en priorité, puis `IdBase`.
  - **Statut :** `"1"` = Actif, `"0"` = En attente / Inactif, autres = À vérifier.
- **Bouton d'exportation CSV :** Permet d'exporter localement et proprement les enregistrements actuellement chargés dans la table (colonnes Nom complet, Email, Référence, Téléphone, Statut).
- **Gestion des états et réinitialisation :** Le bouton "Réinitialiser" vide tous les champs de saisie de la grille responsive et recharge les 100 premiers citoyens dans leur état d'origine.

### 8.6 Navigation globale & Persistance des Préférences (Juillet 2026)
Afin d'aligner le portail avec le document de spécifications ONAS et d'assurer une expérience utilisateur fluide et persistante similaire à celle de `portail-citoyen` :
- **Standardisation du Menu Sidebar :** 
  - Les titres de section ont été renommés en majuscules : `PRINCIPAL`, `GESTION CLIENTÈLE` et `ADMINISTRATION`.
  - Les libellés d'éléments de menu ont été renommés selon la nomenclature de gestion : *Gestion des citoyens*, *Gestion des demandes*, *Gestion des pièces jointes*, *Gestion des paiements*, *Gestion admin*, *Gestion des notifications*, *Paramètres*, *Supervision SIC*.
  - Les clés de traduction FR et AR correspondantes ont été adaptées (pas de valeurs codées en dur).
- **Persistance des Préférences Utilisateur :**
  - **Langue :** La langue sélectionnée (FR/AR) est sauvegardée dans `localStorage` sous la clé `onas.lang`. Elle est chargée au démarrage de l'application via `LanguageService.init()`.
  - **Sens de lecture (RTL/LTR) :** Lors du changement de langue, la direction (`rtl`/`ltr`) est appliquée de manière réactive sur les éléments `document.documentElement` et `document.body`.
  - **Thème Sombre / Clair :** L'état du mode sombre est stocké dans la clé `onas.theme` sous forme d'un objet de configuration JSON. Il est immédiatement chargé à l'initialisation de `LayoutService` et la classe CSS `.app-dark` est appliquée au document pour éviter tout scintillement ou réinitialisation lors du rafraîchissement.
- **Boutons de Contrôle de la Topbar :** Les bascules de langue et de mode sombre mettent à jour l'état réactivement et l'enregistrent instantanément dans le stockage local sans affecter la session en cours.
- **Isolation du Backend :** Toutes ces améliorations d'interface et de persistance ont été réalisées exclusivement côté frontend (`portail-administration`). Le backend n'a pas été modifié.

### 8.7 Redesign de la Gestion admin (Utilisateurs) (Juillet 2026)
L'interface de gestion des administrateurs a été entièrement repensée pour s'aligner sur la charte et le niveau de finition de la gestion des citoyens :
- **Formulaire de Recherche Premium :** Remplacement du champ texte global par un panneau multi-critères responsive (grille 3 colonnes sur desktop, 1 colonne sur mobile) incluant la recherche par *E-mail / Login*, *Nom complet*, *Rôle* (dropdown), *Département* (dropdown) et *Statut* (dropdown).
- **Persistance et Alignement RTL/LTR :** Les styles des conteneurs d'inputs absolus et le paginator PrimeNG respectent les sens de lecture FR/AR grâce à l'utilisation de styles logiques et d'une détection réactive de la direction globale.
- **Rendu du Tableau et Actions Préparatoires :** 
  - La table est stylisée en `p-datatable-lg p-datatable-striped border-0`.
  - Intégration de pastilles (badges) colorées pour les rôles et tags de statut (`Actif`/`Inactif`).
  - Implémentation des boutons d'action (*Voir détail*, *Modifier*, *Désactiver*) avec une opacité désactivée et une infobulle (tooltip) traduisant l'étape CRUD moche précédente.
- **Exportation de Données :** Intégration d'un bouton d'exportation au format CSV de la grille d'agents filtrée courante.
- **Optimisation du Chargement (Loader) :** Alignement avec la stratégie globale ONAS (pas de double spinner local, interception HTTP par l'overlay flouté, terminaison sécurisée via `finalize()`).

### 8.8 Page de Détail Dédiée & Workspace d'Actions CRUD (Juillet 2026)
L'interface de gestion des agents s'appuie désormais sur une page de détail dédiée `/utilisateurs/:id` qui remplace le pop-up précédent :
- **Fil d'Ariane (Breadcrumbs) :** Intégration d'un fil d'Ariane dynamique (Accueil > Gestion admin > Détail collaborateur) supportant le multilingue (FR/AR) et s'adaptant à la direction active (LTR/RTL).
- **Layout Multi-section Premium :**
  - *Fiche d'identité :* Avatar avec initiales, e-mail et tag de statut.
  - *Informations professionnelles :* Rôle et département de l'agent.
## 7. Local Database Configuration (MongoDB)
For local development:
- The MongoDB server must run on `localhost:27017` with the `ng2_portail` database.
- Default credentials configured for development in `appsettings.Development.json` are:
  - **Server:** `localhost:27017`
  - **Database:** `ng2_portail`
  - **User:** `arabsoft`
  - **Password:** `arabsoft`
- During local development (profile `Development` enabled by default via `Properties/launchSettings.json`), the `appsettings.Development.json` file overrides `appsettings.json` and redirects requests from the production address (`172.16.53.24`) to the local database (`localhost:27017`).
- Default local test admin account:
  - **Login:** `admin123`
  - **Password:** `admin123`

## 8. Technical Integration and Bug Resolution (July 2026)

All technical modifications were made **exclusively** to the frontend (`portail-administration`). The backend code (`rest-api-admin`) remained intact.

### 8.1 Watchdog & Loading Architecture
To eradicate any risk of infinite loaders without blocking the user thread:
- The [LoaderStore](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/ui/loader.store.ts) contains a **security watchdog** that forces the overlay to stop after 10 seconds in case of a blocked or non-released request.
- Each asynchronous call in the components relies on the `finalize()` operator to cleanly and systematically reset the local loading states of the components (e.g., `this.loading.set(false)`).

### 8.2 Lifecycle & Subscription Management
To prevent memory leaks and side effects related to navigation:
- All components inject `DestroyRef` and apply the `takeUntilDestroyed(this.destroyRef)` operator to the HTTP request subscription chain.

### 8.3 MongoDB Mappings & Filter Correction
To align with the .NET backend behavior (which uses mirror properties to validate and apply filters):
- **Citoyen Search:** The payload transmitted to `getusersbysearch` must include both `Login` and `LoginForFilter` (e.g., `{ Login: term, LoginForFilter: term }`).
- **Paiement Search:** The payload transmitted to `getpaiementbysearch` and `getpaiementNotConfirm` must include both `Usr` and `UsrForFilter` (e.g., `{ Usr: term, UsrForFilter: term }`).
- **Case Sensitivity:** Object mapping (citizens, transactions, administrators) transparently supports camelCase and PascalCase writing (e.g., `UserName` / `userName`).

### 8.4 401 Authentication Status Management
- In `errorInterceptor`, 401 errors occurring during a login attempt (url containing `Authentification`) explicitly display the message **"Identifiant ou mot de passe incorrect."** with an error severity (`error`), preserving an optimal user experience.

### 8.5 Citoyen Search Optimization & API Pagination (High Volume)
To effectively manage the citizen database containing over 69,000 entries without saturating the server or browser:
- **Search Model and Active Filters:** Use of the [ChercherUtilisateur.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/ChercherUtilisateur.cs) model supporting search by `Login` (regex), `Name` (regex), `TelPro` (regex), `Reference` (regex), and `Statut` (strict equality Eq).
- **Pagination and MongoDB security limits:** The backend calculates and applies `.Skip(skipVal).Limit(limitVal)` pipelines directly to the database, with a maximum security limit of 100 records per request.
- **Automatic initial loading:** During `ngOnInit()`, the page automatically loads the first 100 citizens via the backend.
- **Frontend de-duplication rules:** Results are de-duplicated client-side by converting the MongoDB ObjectId to a string. Failing that, the `IdBase + Reference` combination is used; otherwise, the row is preserved.
- **Native RTL / LTR Support:** Use of logical Tailwind classes (`ps-11`, `pe-4`, `start-4`, `margin-inline`) and an overloaded PrimeNG paginator to adapt dynamically to French (LTR) and Arabic (RTL) reading directions without icon overlap.
- **Full Internationalization (i18n):** Declaration of all translation keys under the `citoyens.*` namespace in `fr.json` and `ar.json` for structure, search labels (including "Téléphone" instead of "Téléphone professionnel"), statuses, placeholders, and table messages.
- **Responsive & Mobile Rendering:** Responsive search grid 1 column on mobile, clean stacking of action buttons in vertical mode, and table wrapped in an `overflow-x-auto w-full` container for fluid horizontal scrolling without breaking the card design.
- **Loading Architecture (Unique Loader):** Exclusive use of the global blurred loading overlay (`LoaderStore`) managed reactively. Removal of the duplicate table local loader to offer a high-end user experience without an infinite loader (thanks to the 10s watchdog and the `finalize()` operator).
- **Data Mapping:**
  - **Full Name:** mapped from the document `Name` field.
  - **Login / Email:** mapped from the document `Login` field.
  - **Phone:** retrieves `TelPro` as a priority, then `TelMob`, then `TelPers` ("Téléphone" table column).
  - **Reference:** retrieves `Reference` as a priority, then `IdBase`.
  - **Status:** `"1"` = Active, `"0"` = Pending / Inactive, others = To be verified.
- **CSV Export Button:** Allows local and clean export of records currently loaded in the table (Full Name, Email, Reference, Phone, Status columns).
- **State Management & Reset:** The "Reset" button clears all responsive grid input fields and reloads the first 100 citizens to their original state.

### 8.6 Global Navigation & Preference Persistence (July 2026)
To align the portal with the ONAS specifications document and ensure a fluid and persistent user experience similar to `portail-citoyen`:
- **Sidebar Menu Standardization:** 
  - Section titles have been renamed to uppercase: `PRINCIPAL`, `GESTION CLIENTÈLE`, and `ADMINISTRATION`.
  - Menu item labels have been renamed according to management nomenclature: *Gestion des citoyens*, *Gestion des demandes*, *Gestion des pièces jointes*, *Gestion des paiements*, *Gestion admin*, *Gestion des notifications*, *Paramètres*, *Supervision SIC*.
  - Corresponding FR and AR translation keys have been adapted (no hardcoded values).
- **User Preference Persistence:**
  - **Language:** The selected language (FR/AR) is saved in `localStorage` under the key `onas.lang`. It is loaded at application startup via `LanguageService.init()`.
  - **Reading Direction (RTL/LTR):** Upon language change, the direction (`rtl`/`ltr`) is reactively applied to the `document.documentElement` and `document.body` elements.
  - **Dark / Light Theme:** Dark mode state is stored in the `onas.theme` key as a JSON configuration object. It is immediately loaded upon `LayoutService` initialization, and the `.app-dark` CSS class is applied to the document to avoid flickering or reset during refresh.
- **Topbar Control Buttons:** Language and dark mode toggles update state reactively and save it instantly to local storage without affecting the current session.
- **Backend Isolation:** All these interface and persistence improvements were made exclusively on the frontend (`portail-administration`). The backend was not modified.

### 8.7 Redesign of Admin Management (Users) (July 2026)
The administrator management interface has been completely redesigned to align with the charter and finish level of citizen management:
- **Premium Search Form:** Replacement of the global text field with a responsive multi-criteria panel (3-column grid on desktop, 1-column on mobile) including search by *E-mail / Login*, *Full Name*, *Role* (dropdown), *Department* (dropdown), and *Status* (dropdown).
- **Persistence and RTL/LTR Alignment:** The styles of absolute input containers and the PrimeNG paginator respect the FR/AR reading directions thanks to the use of logical styles and reactive detection of the global direction.
- **Table Rendering and Preparatory Actions:** 
  - The table is styled as `p-datatable-lg p-datatable-striped border-0`.
  - Integration of colored badges for roles and status tags (`Actif`/`Inactif`).
  - Implementation of action buttons (*See detail*, *Edit*, *Deactivate*) with disabled opacity and a tooltip translating the previous ugly CRUD step.
- **Data Export:** Integration of a CSV export button for the current filtered agents grid.
- **Loading Optimization (Loader):** Alignment with the global ONAS strategy (no double local spinner, HTTP interception by the blurred overlay, secure termination via `finalize()`).

### 8.8 Dedicated Detail Page & CRUD Action Workspace (July 2026)
The agent management interface now relies on a dedicated `/utilisateurs/:id` detail page replacing the previous pop-up:
- **Breadcrumbs:** Integration of dynamic breadcrumbs (Home > Admin Management > Collaborator Detail) supporting multilingual (FR/AR) and adapting to the active direction (LTR/RTL).
- **Premium Multi-section Layout:**
  - *Identity Card:* Avatar with initials, email, and status tag.
  - *Professional Information:* Agent's role and department.
  - *Security Settings:* Login username and access status.
  - *Activity Tracking:* Registration and update dates.
- **CRUD Actions & Danger Zone:** Organized in a dedicated security box ("Danger Zone") in the left column (or stacked on mobile). Required confirmations (deletion, blocking, temporary password generation) rely on `ConfirmationService` with a high-end modal style.
- **Audit of the Administration API:**
  - **View detail** : *Already supported* via local filtering on the `listall` call (ready to be wired to a dedicated `getbyid` endpoint).
  - **Change/Reset Password** : *Requires a dedicated admin endpoint* (the existing `changemdp` route is reserved for self-modification by password authentication).
  - **Profile / Role Modification** : *Requires an admin endpoint* (e.g., `modifierAdmin`).
  - **Block / Unblock Access** : *Requires an admin endpoint* (e.g., `bloquerAdmin`).
  - **Account Deletion** : *Requires an admin endpoint* (e.g., `supprimerAdmin`).
- **Reactive Information Toasts:** Use of `MessageService` to instantly display i18n success or information toasts in the active language (FR/AR).
- **Backend Isolation:** Modification, blocking, and deletion operations are performed at the local state level in a reactive architecture using signals, preserving backend integrity (`rest-api-admin`) according to required isolation.
- **Layout de Fiche Collaborateur Épurée & Professionnelle (Back Office) :**
  - *Fiche unique épurée :* Suppression des onglets complexes, des barres d'audit factices, et des sidebars collantes. La page est recentrée sur une unique carte de données.
  - *Alignement direct avec le modèle C# Backend :* Mapping direct des propriétés réelles de la classe `Administrateur.cs` (IdBase, UserName, Login, Roles). Aucun champ factice n'est inventé.
  - *Matrice d'intégration système :* Rendu visuel clair de l'état de branchement de chaque action CRUD (Voir détail = Disponible, Modifier/Reset MDP/Bloquer/Supprimer = À connecter / Endpoint requis).
  - *Comportement des actions non connectées :* Les clics sur les boutons Modifier, Réinitialiser MDP, Bloquer et Supprimer affichent un message d'avertissement toast signalant clairement que le raccordement au serveur (Endpoint backend) est nécessaire.
  - *Grille de propriétés d'entreprise (Enterprise Property Grid) :* Section "Informations du compte" réorganisée sous forme de cartes d'informations grises (#F8FAFC sur thème clair) avec un ombrage subtil au survol. Les rôles de l'agent sont affichés sous forme de puces individuelles et le statut sous forme de badge coloré (Vert pour Actif, Rouge pour Inactif).
  - *Renommage du Code du Module (Utilisateurs -> Administrateurs) :* Alignement de la nomenclature du frontend avec celle du backend C# (Administrateur). Renommage du dossier `features/utilisateurs` en `features/administrateurs`, des classes en `AdministrateursComponent` et `AdministrateurDetailComponent`, des sélecteurs, et des configurations de navigation.
  - *Migration et Compatibilité des Routes :* Migration de la route primaire vers `/administrateurs` et `/administrateurs/:id`, avec mise en place de redirections transparentes pour `/utilisateurs` et `/utilisateurs/:id` afin de ne pas casser la navigation historique.
  - *Raccordement Réel de l'endpoint Reset MDP (Juillet 2026) :*
    - *Backend :* Ajout de la méthode `InitialisePassword` dans la classe `GestionAdministrateur` et son interface `IGestionAdministrateur` pour réaliser la réinitialisation dynamique dans la collection MongoDB `administrateur`. Création de la route `POST /api/Administrateur/reinitialiserpsw` dans `AdministrateurController` mimant la logique de validation et de traçage (`AdminTrace`) de `UtilisateurController.reinitialiserpsw` sans modifier l'architecture ni exposer de hashs de mots de passe.
    - *Frontend :* Câblage de l'action "Réinitialiser MDP" sur l'endpoint réel via `AdministrateurService.reinitialiserPsw()`. L'action demande une confirmation utilisateur préalable (`ConfirmationService`) et affiche le nouveau mot de passe temporaire en clair.
  - *Correction de l'anomalie de double confirmation et doublon de toasts (Juillet 2026) :*
    - *Diagnostic :* Présence simultanée de `<p-confirmDialog>` et `<p-toast>` dans `app.component.ts` (racine) et `app.layout.ts` (conteneur global de layout), provoquant le déclenchement en double des popups et toasts dans la zone de layout.
    - *Résolution :* Suppression complète de `<p-toast>` et `<p-confirmDialog>` de `app.layout.ts` pour ne conserver qu'une seule instance globale gérée par `AppComponent`.
    - *Protection contre la double exécution :* Introduction du signal `resettingPassword` dans `AdministrateurDetailComponent`. Désactivation dynamique du bouton de réinitialisation pendant le traitement de la requête. Protection de la fonction `resetMdp()` et du callback `accept` contre le double-clic accidentel en retournant immédiatement si `resettingPassword` est actif.
    - *Simplification des notifications (toasts) :* Affichage d'un seul toast d'information persistant (sticky) contenant le nouveau mot de passe en cas de succès avec mot de passe retourné, ou un toast standard de succès sinon, pour éviter l'encombrement de l'interface.
    - *Comportement du bouton :* Paramétrage explicite du bouton en `type="button"`, écoute de l'événement standard `(click)` à la place de `(onClick)` avec arrêt de propagation de l'événement (`$event.stopPropagation()`) pour empêcher toute soumission accidentelle de formulaire.
    - *Raccordement Réel de l'endpoint Bloquer/Débloquer accès administrateur (Juillet 2026) :*
      - **Backend :**
        - Ajout de la propriété `Statut` au modèle `Administrateur.cs` ("1" = Actif, "0" = Bloqué/Inactif, par défaut traité comme "1" si null/empty).
        - Déclaration et implémentation de la méthode `ChangerStatut` dans `IGestionAdministrateur` et `GestionAdministrateur` pour rechercher et mettre à jour le champ `Statut` dans la base MongoDB (en utilisant `Id` ou `Login`).
        - Création de la route `POST /api/Administrateur/changerstatut` acceptant un objet DTO avec `id` (ObjectId), `login` et `statut`.
        - Intégration de la règle de sécurité dans `AuthentificationController` rejetant les connexions si l'administrateur a le statut `"0"` (bloqué). L'endpoint retourne un code d'erreur HTTP 403 Forbidden contenant un payload JSON (`{ code = "ACCOUNT_BLOCKED", message = "..." }`).
      - **Frontend :**
        - Ajout de la méthode `changerStatut(id, login, statut)` dans `AdministrateurService`.
        - Raccordement des boutons dynamiques "Bloquer l'accès" et "Débloquer l'accès" dans `AdministrateurDetailComponent`.
        - Ajout d'une modale de confirmation localisée PrimeNG (`confirm_block_msg_custom` et `confirm_unblock_msg_custom`) et d'un état de blocage (`changingStatus` signal) pour éviter les clics multiples.
        - Mise à jour de la Danger Zone et de la matrice d'intégration pour indiquer le statut "Disponible" pour l'action de blocage d'accès.
        - Raccordement du statut réel dans le composant de liste `administrateurs.component.ts` pour rafraîchir l'affichage du badge de statut après retour de la page de détail.
        - Ajout des traductions requises en français (`fr.json`) et arabe (`ar.json`).

    - *Personnalisation du message de compte bloqué lors de l'authentification (Juillet 2026) :*
      - **Backend :**
        - Retourne un code d'état HTTP 403 Forbidden avec le payload `{ code = "ACCOUNT_BLOCKED", message = "Votre compte est bloqué. Veuillez contacter ladministration ONAS." }` lors de la connexion si les identifiants de l'administrateur sont valides mais que le statut est égal à `"0"` (Bloqué).
      - **Frontend :**
        - Enregistrement des clés localisées sous le bloc `"auth"` dans `fr.json` et `ar.json` :
          - FR : `"auth.login.accountBlockedTitle"` = `"Compte bloqué"`, `"auth.login.accountBlockedMessage"` = `"Votre compte est bloqué. Veuillez contacter l'administration ONAS."`
          - AR : `"auth.login.accountBlockedTitle"` = `"الحساب محظور"`, `"auth.login.accountBlockedMessage"` = `"تم حظر حسابك. يرجى الاتصال بإدارة الديوان الوطني للتطهير."`
        - Injection de `TranslateService` dans `error.interceptor.ts`.
        - Interception du code 403 Forbidden avec validation de `req.url` contenant `'Authentification'` et du corps de la réponse contenant `err.error.code === 'ACCOUNT_BLOCKED'`.
        - Affichage d'un toast d'erreur customisé et localisé en FR ou AR selon les préférences de l'utilisateur.

    - *Simplification de la liste des administrateurs (Juillet 2026) :*
      - **Frontend :**
        - Nettoyage du tableau dans `administrateurs.component.ts` pour ne garder que l'icône de visualisation (l'œil) et redirection vers la page de détail. Retrait des boutons d'édition (crayon) et de désactivation/suppression (corbeille).
        - Réduction de la largeur de la colonne d'actions à `100px` et centrage parfait de l'icône unique.
        - Retrait du code mort de la classe de composant, y compris les méthodes `openEdit`, `saveEdit`, `confirmDelete`, les variables de formulaire et d'état associées, et suppression des injections de dépendance inutiles (`ConfirmationService`) et des modules importés (`DialogModule`).

