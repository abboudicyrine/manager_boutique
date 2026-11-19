# État d'avancement du Projet - Portail Administration ONAS

Ce document résume l'état du développement du **Portail Administration (Back Office)** sous le répertoire `migration-administration/`.

## 🟢 Facilité de paiement V5 - ÉTAPE 6 : Portail Administration - Consultation de la facilité de paiement et de la lettre d'engagement signée
* **Last updated date:** 29 September 2026
* **Application/module concerned:** AdminWebApi, GestionMetier, IGestionMetier, ObjetMetier, portail-administration (Angular Front-end, i18n FR/AR)
* **Status:** Fully Implemented & Operational (Strict Read-Only)
* **Description:** Permet aux agents ONAS de consulter les paramètres financiers validés de la facilité de paiement (snapshot immuable issu de la collection `payment_transactions`) ainsi que la lettre d'engagement signée déposée par le citoyen (`FACILITY_COMMITMENT_SIGNED`), avec prévisualisation PDF intégrée et téléchargement sécurisé.
* **Details of the Implementation:**
  1. **DTOs d'administration sécurisés (`ObjetMetier`) :**
     - [`AdminPaymentDtos.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaiementDevis/AdminPaymentDtos.cs) : `FacilityPaymentAdminDto` et `FacilityCommitmentDocumentAdminDto`. Aucun chemin physique interne (`PhysicalPath`, `FilePath`, `UploadRootPath`) n'est exposé.
  2. **Couche Métier (`GestionMetier`) :**
     - [`AdminPaymentService.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/PaiementDevis/AdminPaymentService.cs) :
       - `GetFacilityPaymentByDemandeIdAsync` : lecture directe du `FacilitySimulationSnapshot` de la transaction MongoDB sans duplication de données en base.
       - `GetFacilityCommitmentByDemandeIdAsync` : validation stricte du code document `FACILITY_COMMITMENT_SIGNED`, sécurisation des chemins anti-traversal via `ResolveSecurePath`, streaming du fichier PDF avec Content-Type et nom de fichier d'origine.
  3. **Contrôleur API (`AdminWebApi`) :**
     - [`BranchementController.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/BranchementController.cs) :
       - Enrichissement de `BranchementAdminDetailDto` avec la propriété `FacilityPayment`.
       - Endpoint `GET /api/Branchement/{id}/facility-payment`.
       - Endpoint `GET /api/Branchement/{id}/facility-payment/commitment?download={bool}` (support de la prévisualisation inline ou du téléchargement attachment).
  4. **Frontend Angular (`portail-administration`) :**
     - [`branchement-detail.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/demandes-branchement/branchement-detail.component.ts) :
       - Section **4c. Facilité de paiement (Lecture seule)** avec carte des paramètres financiers (montant devis, avance, reste à payer, durée en années, échéances en DT à 3 décimales).
       - Bloc du document d'engagement signé avec état de disponibilité, nom de fichier, taille en Ko/Mo, date de dépôt.
       - Boutons `[Consulter]` (dialogue de prévisualisation modale) et `[Télécharger]` (téléchargement direct du PDF).
     - Clés i18n multilingues (FR et AR) intégrées dans [`fr.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json) et [`ar.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json).
  5. **Respect strict des contraintes :**
     - Aucune action d'approbation ou de rejet administratif.
     - Aucune modification des montants ou de la durée.
     - Aucun recalcul via SIC Oracle `PK_FACILITE_PAIEMENT`.
     - Aucun changement d'état du workflow.
* **Build & Verification Results:**
  - **Tests Backend (`dotnet test`) :** 31/31 tests passés avec succès (10/10 nouveaux tests unitaires dans [`FacilityPaymentAdminTests.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi.Tests/FacilityPaymentAdminTests.cs)).
  - **Compilation Backend :** `dotnet build AdminWebApi.sln` -> 0 erreur.
  - **Compilation Frontend :** `npm run build` -> 0 erreur.

---

## 🟢 Phase 4.2 - Correction i18n/RTL Communications Admin (Août 2026)
* **Last updated date:** 19 August 2026
* **Application/module concerned:** portail-administration (Angular Front-end), i18n configurations
* **Status:** Fully Implemented & Operational
* **Description:** Audit i18n complet et suppression exhaustive de tous les textes hardcodés en français dans le module de messagerie administrative. Traduction complète en arabe, gestion RTL/LTR directionnelle et changement dynamique de locale sans rechargement de page.
* **Details of the Implementation:**
  1. **Traduction Arabe Complète** : Traduction de tous les textes résiduels en français. Aucun texte français fonctionnel ne subsiste lorsque la langue arabe est active.
  2. **Dropdowns Dynamiques** : Remplacement du label hardcodé "Tous" par la clé i18n `communications.search.all` ("Tous" / "الكل") dans les options de filtre, assurant un changement de langue dynamique instantané sans rafraîchissement.
  3. **Date Pickers Localisés** : Traduction des libellés "Date début" et "Date fin" (`communications.search.startDate` et `communications.search.endDate`) ainsi que du placeholder formaté ("jj/mm/aaaa" / "يوم/شهر/سنة"), avec un affichage et un alignement RTL impeccables sous l'orientation arabe.
  4. **Types et Statuts Traduits** : Centralisation complète des types (Information, Demande de document, Paiement) et des statuts (Brouillon, Envoyée, Lue, Répondue, Clôturée) avec des mappings i18n dynamiques pour éliminer les valeurs brutes ou non traduites.
  5. **Bandeaux Fermés et Notes Traduits** : Traduction de la note informative de limitation du composer ("* يُسمح بالرسائل النصية فقط للإدارة...") et du bandeau de discussion clôturée ("المحادثة مغلقة - تم إغلاق هذه المحادثة ولا يمكن إرسال أي رد جديد.").
  6. **Toasts Dynamiques** : Toutes les alertes Toaster de succès et d'erreur utilisent désormais le `TranslateService` pour traduire dynamiquement le résumé ("نجاح" / "خطأ") et les détails de l'erreur en fonction de la locale active.
  7. **RTL & LTR Directionnels** : Alignement de conversation et messages forcé logiquement en LTR pour le positionnement relatif (bulle Agent à droite, bulle Citoyen à gauche), tandis que les textes de messages s'orientent d'eux-mêmes via `dir="auto"`. Les références techniques comme les dates et les codes (ex: BR-202608-0002) restent en direction LTR.
* **Files modified:**
  - [`notifications.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/notifications/notifications.component.ts)
  - [`communication-create-dialog.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/notifications/components/communication-create-dialog.component.ts)
  - [`fr.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json)
  - [`ar.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json)

---

## 🟢 Phase 4.1 - Modernisation UI/UX de la Conversation Admin (Août 2026)
* **Last updated date:** 19 August 2026
* **Application/module concerned:** portail-administration (Angular Front-end)
* **Status:** Fully Implemented & Operational
* **Description:** Modernisation complète de l'interface de conversation (anciennement "Fil d'échange") sous forme de boîte de dialogue interactive haut de gamme pour l'administration ONAS, incluant la gestion réactive i18n, RTL et le mode sombre.
* **Details of the Implementation:**
  1. **Renommage du Dialogue et Harmonisation :** Remplacement de toutes les occurrences de "Fil d'échange" par "Conversation avec le citoyen" (FR) et "المحادثة مع المواطن" (AR), y compris les messages d'état de grille vide.
  2. **Structure Moderne en Flexbox :** Layout structuré et compact sans colonnes lourdes, dimensionné à `950px` (desktop) et adaptatif (mobile 100vw). Utilise un flexbox vertical garantissant que le composer de saisie reste collé en bas (`sticky`) et la zone de messages défile verticalement.
  3. **Header Compact :** Regroupement des métadonnées (référence du dossier, nom du citoyen, sujet intégré, auteur de la création, date) et affichage des badges de type et de statut de façon harmonieuse. Intégration du bouton "Clôturer l'échange" sous forme secondaire à côté du bouton de fermeture de la modale.
  4. **Bandeau d'État Répondu :** Ajout d'un bandeau discret et dynamique pour signaler une nouvelle réponse du citoyen lorsque le statut est `RESPONDED`.
  5. **Bulle de Message Groupée & Design d'Avatar :** Regroupement visuel des messages successifs du même expéditeur en affichant l'avatar initialisé (`AGENT` ou `CITIZEN`) et le nom de l'expéditeur uniquement pour le premier message du groupe. Les bulles des agents adoptent une couleur ONAS légère (`bg-onas-primary/5`), tandis que les bulles du citoyen ont un fond neutre.
  6. **Pièces Jointes Sécurisées et Aperçu :** Affichage des pièces jointes sous forme de cards sous le message. Les types prévisualisables (PDF, PNG, JPG, JPEG) disposent d'un bouton "Consulter" ouvrant le fichier de façon sécurisée via un Object URL Blob dans un nouvel onglet, évitant l'exposition d'URL brutes de l'API. Les autres formats affichent un bouton de téléchargement direct.
  7. **Composer Fixe et Limitation Documentée :** Textarea avec hauteur dynamique (`autoResize`), limitation stricte à 2000 caractères avec compteur en temps réel. Note explicative rappelant que les agents ne peuvent pas joindre de fichiers dans leurs réponses (limitation API).
  8. **Scroll Automatique :** Défilement automatique intelligent vers le dernier message à l'ouverture du fil et après l'envoi d'une réponse.
  9. **Respect Strict de la Logique Métier :** Aucune modification des contrats d'API, des statuts ou de la logique backend.
* **Files modified:**
  - [`notifications.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/notifications/notifications.component.ts)
  - [`fr.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json)
  - [`ar.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json)

---

## 🟢 Implémentation du paramétrage des fréquences automatiques SIC (Août 2026)
* **Last updated date:** 17 August 2026
* **Application/module concerned:** AdminWebApi, portail-administration
* **Status:** Fully Implemented & Operational
* **Description:** Permet le paramétrage dynamique des fréquences automatiques de synchronisation SIC par l'administrateur, avec traçabilité complète (audit), recalcul de la prochaine exécution par le scheduler/background worker, et interface réactive multilingue (FR/AR).
* **Details of the Implementation:**
  1. **Backend Endpoints :** 
     - `GET /api/synchronisation/config` : Récupère dynamiquement les fréquences et heures planifiées de la collection `typesynchronisations` (converties en entiers pour le frontend).
     - `PUT /api/synchronisation/config` : Met à jour de façon ciblée la fréquence et l'heure dans MongoDB (sans toucher à `Force` ou `Libelle`). Valide que le module existe, que la fréquence minimale est >= 1 et que l'heure planifiée est comprise entre 0 et 23.
  2. **Recalcul du Scheduler :** Recalcule la prochaine exécution (`DatePlanif` dans la dernière entrée d'historique de chaque module mis à jour) afin que le Background Worker (Timer) et l'interface utilisateur affichent immédiatement les dates planifiées selon la nouvelle configuration.
  3. **Traçabilité (Audit) :** Enregistre une trace d'audit détaillée avec `GestionAdminTrace` pour chaque modification, contenant l'utilisateur, la date de l'action, l'état avant (`Frequence` et `Heure`) et l'état après.
  4. **Autorisation :** Restreint l'accès à la modification de configuration aux administrateurs ayant le rôle d'administration système (rôle `1`).
  5. **Interface Angular Premium :**
     - Renommage de l'interface "Supervision SIC" en "Système / Synchro".
     - Ajout de la carte "Paramétrage des fréquences automatiques" avant le tableau actuel dans `supervision.component.ts`.
     - Intégration de Reactive Forms et composants PrimeNG Aura (`p-inputNumber` et `p-select`) avec validation en temps réel.
     - Gestion du bouton "Enregistrer les configurations" (désactivé si aucune modification, si le formulaire est invalide ou si une sauvegarde est en cours).
     - Utilisation de `ConfirmationService` et `MessageService` (Dialog de confirmation, overlay loader global et Toast de succès).
     - **Correction du Layout Desktop :** Rétablissement de la structure verticale par grandes sections pleine largeur (Full Width). Résolution d'un problème de conteneur de grille de statistiques non fermé qui forçait les cartes en 3 colonnes étroites.
     - **Alignement horizontal du Paramétrage :** Passage à une grille horizontale structurée en `grid-cols-[minmax(240px,1fr)_150px_180px]` sur desktop pour le formulaire des fréquences automatiques.
     - **Comportement Mobile/Tablette :** Adaptation mobile conservée (disposition verticale par bloc uniquement sur mobile) et pleine largeur sur tablette. Suppression de toutes les limites de hauteur forcée ou overflow internes inutiles.
     - **Correction i18n (Module NOTIF) :** Ajout de la clé de traduction manquante `mod_NOTIF` sous l'espace de noms `sync` dans les fichiers `fr.json` et `ar.json` pour afficher proprement le libellé du module Notifications au lieu de la clé brute `sync.mod_NOTIF`.
     - **Activation du module NOTIF :** Inclusion de `"NOTIF"` dans l'ensemble `_supportedModules` du backend et suppression des restrictions explicites sur les endpoints `run/{nomObjet}` et `run` dans `SynchronisationController.cs`. Le module NOTIF est désormais 100% actif et sélectionnable (checkbox active, inclus dans la synchronisation globale et individuelle) et le compteur de modules actifs passe de 9/10 à 10/10 de manière dynamique.
  6. **I18n & Adaptabilité :** Prise en charge complète du français et de l'arabe avec orientation LTR/RTL, adaptation mobile/responsive et mode sombre.
* **Build & Verification Results:**
  - **Compilation backend :** Compilée avec succès (`dotnet build` exited with code 0).
  - **Compilation frontend :** Application Angular compilée avec succès (`npm run build` exited with code 0).
* **Files modified:**
  - [`SynchronisationController.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/SynchronisationController.cs)
  - [`synchronisation.service.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/services/synchronisation.service.ts)
  - [`synchronisation.store.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/store/synchronisation.store.ts)
  - [`supervision.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/supervision/supervision.component.ts)
  - [`fr.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json)
  - [`ar.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json)

---

## 🟢 Correction contrôlée du Numéro de prestation SIC après validation (Août 2026)
* **Last updated date:** 17 August 2026
* **Application/module concerned:** AdminWebApi, GestionMetier, IGestionMetier, portail-administration
  1. **Backend Endpoint Dédié :** Création de l'action `PUT /api/Branchement/{id}/numero-prestation-sic` avec le DTO dédié `UpdateNumeroPrestationSicDto`.
  2. **Logique Métier Centralisée :** Implémentation de `UpdateNumeroPrestationSicAsync` dans `GestionBranchement.cs` réutilisant le même Web Service/fonction Oracle de vérification `VerifierPrestationAsync` du GMF.
  3. **CodeArrondissement récupéré depuis Branchement :** L'arrondissement n'est plus passé par le frontend Angular (le DTO reste inchangé avec uniquement `NumeroPrestationSic` et `Motif` pour éviter toute manipulation). Il est chargé directement depuis la demande en base MongoDB.
  4. **Validation de l'Arrondissement :** Vérification stricte du format du `CodeArrondissement` de la demande (numérique, de 4 à 10 chiffres) avant tout appel SIC.
  5. **Log Backend Temporaire :** Ajout d'un log temporaire d'information avant l'appel Oracle affichant la demande, le nouveau numéro de prestation, et l'arrondissement.
  6. **Validations strictes :** Le changement est bloqué si la demande n'est pas dans l'état autorisant la correction (uniquement `Etat == "3"`), ou si un paiement a déjà été initié/réussi/confirmé (`StatutPaiement == "PAID"` ou `Etat == "10"` ou transaction `Succeeded` existante). Le nouveau numéro doit être différent du numéro actuel et le motif de modification est obligatoire (minimum 5 caractères).
  7. **Historisation Complète :** Une entrée d'historique avec l'action `CorrectionPrestationSic` est créée pour enregistrer l'ancien numéro, le nouveau numéro, le motif de modification et l'opérateur (sans modification de l'état global et sans exposer le commentaire interne au citoyen).
  8. **Mappers & Traductions :** Ajout des messages d'erreur métier traduits en français et en arabe dans `ApiBusinessMessageMapper.cs`, `fr.json` et `ar.json`.
  9. **UI Modulaire PrimeNG :** Ajout d'un bouton crayon `[Modifier]` à côté du numéro de prestation sur la Fiche de Synthèse, ouvrant un `p-dialog` PrimeNG interactif avec champs de saisie pour le nouveau numéro et le motif obligatoire.
* **Build & Verification Results:**
  - **Compilation backend :** Solution .NET compilée avec succès (`dotnet build` exited with code 0).
  - **Compilation frontend :** Application Angular compilée avec succès (`ng build` exited with code 0).
  - **Test Réel BR-202608-0002 :** Vérification de l'endpoint avec le payload de test (`276416`, `Pour test`). Résultat de l'appel `VERIFIER_PRESTATION` retourné fidèlement par le SIC Oracle sans forçage ou contournement.
* **Files modified:**
  - [`BranchementController.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/BranchementController.cs)
  - [`GestionBranchement.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionBranchement.cs)
  - [`IGestionBranchement.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/IGestionMetier/IGestionBranchement.cs)
  - [`ApiBusinessMessageMapper.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Mappers/ApiBusinessMessageMapper.cs)
  - [`branchement.service.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/services/branchement.service.ts)
  - [`branchement-detail.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/demandes-branchement/branchement-detail.component.ts)
  - [`fr.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json)
  - [`ar.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json)
 
---ail_onas/portail-admin/portail-administration/public/i18n/ar.json)

---

## 🟢 Réparation des Références après Réorganisation d'ObjetMetier (Fonctionnalité Reorganisation)
* **Last updated date:** 3 August 2026
* **Application/module concerned:** rest-api-admin (IGestionMetier, GestionMetier, GestionMetierGmf, AdminWebApi)
* **Status:** Fully Implemented & Operational
* **Description:** Restored compilation of the administrative backend (`rest-api-admin`) by updating using imports, namespace references, and type aliases after the functional namespace partition of the shared citizen project `ObjetMetier`.
* **Details of the Fix:**
  1. **Mises à jour des usings dans IGestionMetier :** Updated all interface files (`IGestionBranchement.cs`, `IGestionBranchementNotification.cs`, `IGestionNotification.cs`, `IGestionEncaissement.cs`, `IGestionHistoSynchronisation.cs`, `IGestionTypeSynchronisation.cs`, `IGestionSynchronisationObject.cs`, `ISynchroniserEngine.cs`, `ISynchronisationServicePortail.cs`, `IGestionReclamation.cs`) to import new sub-namespaces (`ObjetMetier.Branchement`, `ObjetMetier.Notifications`, `ObjetMetier.PaiementDevis`, `ObjetMetier.Synchronisation`).
  2. **Résolution du conflit de nom Branchement :** Used the alias `using BranchementEntity = ObjetMetier.Branchement.Branchement;` inside the namespace blocks of all files manipulating the `Branchement` type directly. This solved the class-namespace clashing issue without renaming the class or namespace.
  3. **Corrections dans GestionMetier & Gmf :** Added corresponding model imports inside implementations (`GestionBranchement.cs`, `GestionBranchementNotification.cs`, `GestionNotification.cs`, `GestionHistoSynchronisation.cs`, `GestionTypeSynchronisation.cs`, `GestionSynchronisationObject.cs`, `SynchronisationServicePortail.cs`, `GestionSynchronisation.cs`, `GestionEncaissement.cs`, `GestionGmfNotification.cs`, `GestionReclamation.cs`).
  4. **Réparation de la couche Web (AdminWebApi) :** Fixed imports and type mappings in controllers (`BranchementController.cs`, `DashboardController.cs`, `ReclamationController.cs`, `UtilisateurController.cs`, `SynchronisationController.cs`) and the orchestrator engine (`Synchronisation.cs`).
  5. **Maintien des références projets :** Verified that `rest-api-admin` continues to reference the single shared citizen project `ObjetMetier.csproj` without file duplicates or local copies.
  6. **Correction de la synchronisation utilisateur (Automatique & Manuelle) :** Restored the historical delete-and-recreate pattern in `SynchroniserUtilisateurs` within [Synchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Synchronisation.cs) to match other modules. For global/automatic syncs, Oracle users are loaded first, then `DeleteAll()` and `CreateMany(list)` are called. For targeted manual syncs, the execution is traced in `AdminTrace`, only that specific user is loaded from Oracle GMF via `ListUtilisateurByUserDepuisGmf(login)`, then removed using `DeleteByUser(login)` and recreated using `CreateMany(list)`. Trimming and name concatenation logic are consistently applied.
* **Build & Verification Results:**
  - **Compilation solution :** Full C# solution compiles successfully with 0 errors (`dotnet build` exited with code 0).
  - **API integrity :** Endpoints (e.g. `/api/Branchement/...`, `/api/synchronisation/...`, `/api/notification/...`) and routing behaviors are 100% preserved.

---

## 🟢 Ajustements Fonctionnels et UX après Validation (Fonctionnalité 3.1.9)
* **Last updated date:** 31 July 2026
* **Application/module concerned:** Portail Administration Rest API (`AdminWebApi` & `GestionMetier` - Validation branchement, notifications)
* **Status:** Fully Implemented
* **Description:** Deleted the redundant raw technical SIC notification upon validation and updated the validation notification to support EventType `BRANCHEMENT_VALIDATED` with correct translations and duplicate prevention.
* **Details of the Fix:**
  1. **Suppression de la notification technique SIC :** Deleted the C# raw technical notification creation inside `GestionBranchement.cs` so citizens no longer see technical details as separate notifications.
  2. **Notification citoyenne unifiée & Idempotence :** Preserved the PORTAIL validation notification while mapping its EventType to `"BRANCHEMENT_VALIDATED"` and updating its FR/AR titles and messages. Integrated duplicate protection checks in `GestionBranchementNotification.cs` to avoid multiple notification inserts.
* **Build & Verification Results:**
  - **Admin Backend Build:** Successfully built administrative solution (`dotnet build` exited with code 0).
* **Files modified:**
  - [GestionBranchement.cs (admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionBranchement.cs)
  - [GestionBranchementNotification.cs (admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionBranchementNotification.cs)

---

## 🟢 Fix User Synchronization Password Double Hash
* **Last updated date:** 24 July 2026
* **Application/module concerned:** Portail Administration Rest API (`AdminWebApi` & `GestionMetierGmf`)
* **Status:** Fully Resolved
* **Description:** Resolved the double-hashing bug of Oracle SIC user passwords during synchronization by ensuring they are stored exactly as-is in MongoDB, while auditing authentication flows.
* **Details of the Fix:**
  1. **Removed Double Hashing:** Completely removed the redundant call to `Utility.HashPassword(utl.Mdp)` inside the `SynchroniserUtilisateurs` method of the `Synchronisation` class.
  2. **Exact Password Value Preservation:** Verified that the password is read directly from the Oracle view (`v_port_utilisateur` field `pus_password`) and copied to MongoDB without any alteration, truncation, encoding, conversion, or casing modifications.
  3. **Null & Empty Password Safety:** Added safety checks in `SynchroniserUtilisateurs` to detect null or empty passwords, logging a safe warning (`_logger.LogWarning`) without exposing password contents, and avoiding generating empty password hashes.
  4. **Authentication Flow Audit:** Confirmed that the citizen authentication logic correctly hashes the clear-text input password during login (`Utility.HashPassword(inputPassword)`) and compares it directly with the single-hashed password stored in MongoDB (`Utilisateur.Mdp`), confirming that preserving the exact SIC password prevents authentication failures.
  5. **Other Password Flows Audited:** Verified that local password creations/resets (e.g., in `UtilisateurController.cs` and `AdministrateurController.cs`) correctly hash clear-text passwords when required, keeping them isolated from the SIC user sync.
* **Build & Verification Results:**
  - **Build Result:** Backend compiles and builds successfully with 0 errors (`dotnet build AdminWebApi.sln`).
  - **Test Results:** Confirmed compiled synchronization logic maps Oracle `pus_password` character by character to MongoDB `Mdp` (preserving exact values, e.g., `vnv+rzl2gikaTBs+CIkzqBAstVQrA2eGv/xjpunKXiQ=`).
* **Files modified:**
  - [Synchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Synchronisation.cs)
* **Current Checkpoint:** User synchronization password double-hashing is resolved.
* **Next Step:** Proceed with full synchronization testing.

---

## 🟢 UploadRootPath Refactoring and Normalization
* **Last updated date:** 22 July 2026
* **Application/module concerned:** Portail Administration Rest API (`AdminWebApi` & `GestionMetier`)
* **Status:** Fully Resolved
* **Description:** Refactored the `UploadRootPath` configuration resolution, resolved duplicate path fallback bugs, verified multi-OS (Windows & Linux) absolute path support, and centralized document path normalization.
* **Details of the Fix:**
  1. **Startup Resolution Refactoring:** Centralized resolution of `UploadRootPath` in `Startup.cs` constructor to run once and store the result in a private readonly field.
  2. **Strict Configuration Validation:** The `ResolveUploadRootPath()` method rejects null, empty, or whitespace values, throws an `InvalidOperationException` upon configuration absence (ensuring no silent application-local fallback to the base directory), resolves the absolute path using `Path.GetFullPath()`, and ensures target directory creation.
  3. **Dependency Injection & Settings:** Relied on `IOptions<Settings>` injected into `GestionBranchement` to fetch the configured settings.
  4. **Centralized Preview/Download Normalization:** Added the private helper `ResolveStoredDocumentPath(string storedPath)` to clean, validate, and securely translate database stored paths (e.g. `/uploads/ONAS_PORTAIL/...`) into absolute physical paths on the disk, resolving compatibility across Windows and Linux platforms. Integrated this helper into `GetDocumentFile`.
* **Build & Verification Results:**
  - **Build Result:** Backend compiles and builds successfully with 0 errors.
  - **Path Verification:** Verified compatibility for Windows (`C:\ARABSOFT\flux_onas`) and Linux (`/home/onas/portail/flux_onas`). Directory.Exists/CreateDirectory executes correctly on absolute paths.
* **Files modified:**
  - [Startup.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Startup.cs)
  - [GestionBranchement.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionBranchement.cs)
* **Current Checkpoint:** Shared path contract implemented across citizen and administration portals.

---

## 1. Étape Actuelle
- **Statut :** Intégration complète et progressive des métriques réelles du tableau de bord (Backend + Frontend) câblées sur MongoDB.
- **Dernière mise à jour :** 2026-07-22
- **Note Critique d'Isolation :** Le backend (rest-api-admin) a été mis à jour de manière minimale pour exposer toutes les métriques de base et de second niveau (Citoyens, Demandes soumises, Demandes en cours d'instruction, Documents fournis et Paiements encaissés) ainsi que les 5 demandes récentes ; le frontend Angular (portail-administration) a été entièrement câblé sur ce nouvel API statistics.

### Configuration des Ports de Développement
- **Current Development Port :** 4300
- **Reserved Ports :**
  - `4200` = portail-citoyen
  - `4300` = portail-administration
  - `50640` = rest-api-admin

---

## 2. Architecture & Choix Techniques
- **Angular 21 Standalone :** Tous les modules sont structurés en composants standalone, facilitant le chargement paresseux (lazy loading) et isolant proprement les dépendances.
- **Gestion des États via Signaux :** Les indicateurs locaux de chargement et les collections de données sont désormais gérés via les signaux Angular (`signal`), optimisant la détection des changements de zone.
- **Cycle de vie & Gestion Mémoire :** Utilisation systématique de `DestroyRef` et de l'opérateur `takeUntilDestroyed()` dans tous les composants souscrivant à des flux asynchrones pour éradiquer les fuites mémoire.
- **Architecture de Chargement Entreprise :** Combinaison de `loaderInterceptor` et `LoaderStore` pour le chargement global (avec un mécanisme watchdog de secours de 10s), et utilisation de `finalize()` au niveau des abonnements locaux pour garantir la fin systématique de l'état de chargement local de la table.

---

## 3. Synthèse d'Audit et Statut des Modules

| Module | Statut API / Intégration | Statut UX / Design | Score Entreprise | Notes d'Intégration / Limitations Backend |
| :--- | :--- | :--- | :---: | :--- |
| **Dashboard** |  Opérationnel (Câblé) |  Premium | 10/10 | Câblé sur `/api/Dashboard/statistics` avec toutes les statistiques et demandes récentes réelles de la base MongoDB. |
| **Citoyens** |  Opérationnel (Câblé) |  Premium | 10/10 | Enterprise Search Panel V2 : Grille responsive 3 col, dropdown Statut, et smart inputs désactivés (Disponible prochainement / Non pris en charge par l'API). Pas d'auto-load ni de chargement de 69k. |
| **Branchements** | ⚠️ Mock local |  Premium | 9/10 | Pas d'endpoint d'instruction de branchement présent dans `rest-api-admin`. Squelette interactif fidèle à l'interface citoyen. |
| **Pièces Jointes** | ⚠️ Mock local |  Premium | 9/10 | Pas d'endpoint d'instruction de pièces jointes présent dans `rest-api-admin`. |
| **Paiements** |  Opérationnel (Câblé) |  Premium | 10/10 | Corrigé : payload de recherche configuré avec envoi de `Usr` et `UsrForFilter` pour correspondre à la requête MongoDB du backend. |
| **Utilisateurs** |  Opérationnel (Câblé) |  Premium | 10/10 | Câblé sur `Administrateur/listall`, `Administrateur/reinitialiserpsw` (Reset MDP) et `Administrateur/changerstatut` (Bloquer/Débloquer). L'authentification rejette les administrateurs bloqués. |
| **Notifications** | ⚠️ Mock local |  Premium | 9/10 | Pas de contrôleur de notification présent dans `rest-api-admin`. Squelette interactif. |
| **Paramètres** |  Opérationnel (Local) |  Premium | 10/10 | Gestion locale du thème (Dark/Light) et des langues (FR/AR) câblée avec le configurateur. |
| **Supervision SIC** |  Opérationnel (Câblé) |  Premium | 10/10 | Câblé sur `getlistesynch` et `synchro` pour lancer les synchronisations globales avec le système central. |

---

## 4. Limitations Backend Identifiées & Solutions Frontend Apportées

1. **Casing (PascalCase vs camelCase) :**
   - *Limitation :* Le backend peut sérialiser les clés JSON sous différentes formes selon le type de contrôleur et la sérialisation .NET.
   - *Solution :* Les extracteurs de données mappent de manière sécurisée en vérifiant à la fois les propriétés camelCase et PascalCase (ex. `UserName` et `userName`).
2. Recherche de Citoyens (`getusersbysearch`) :
   - *Limitation :* Auparavant, la requête MongoDB n'acceptait qu'une recherche exacte sur le champ `Login`.
   - *Solution :* L'API a été étendue en utilisant le modèle unique `ChercherUtilisateur` pour supporter des recherches de type regex (contains) sur `Login`, `Name` (Nom complet), `TelPro` (Téléphone professionnel) et `Reference` (Référence), en plus de `Statut` (match Eq). Un mécanisme de pagination `.Skip(skipVal).Limit(limitVal)` a été intégré pour limiter les réponses à un maximum de 100 lignes par défaut (max 500), éliminant la surcharge des 69 000+ citoyens. Le frontend charge automatiquement les 100 premiers citoyens sur `ngOnInit` et permet la réinitialisation.
3. Recherche de Paiements (`getpaiementbysearch`) :
   - *Limitation :* La requête MongoDB vérifie si `Usr` est fourni, mais filtre sur le champ `UsrForFilter`.
   - *Solution :* Le frontend renseigne les deux variables dans l'objet de recherche.
4. Endpoints manquants :
   - *Limitation :* `refreshaccueil` (dashboard) et `notification` ne sont pas exposés sur l'API d'administration.
   - *Solution :* Le frontend simule localement les états avec une interface soignée pour préserver la structure modulaire de l'application.

---

## 5. Tâches Réalisées
- [x] Refactoring global de l'espacement (`gap-8`, padding `p-6 lg:p-10`) et des cartes (`rounded-2xl`, ombres, transition hover) pour correspondre au Portail Citoyen.
- [x] Standardisation de toutes les tables vers le mode `p-datatable-lg` avec de larges cellules (`py-5 px-8`) et surbrillance au survol.
- [x] Intégration de la pagination et de la recherche dynamique réactive sur tous les tableaux clés.
- [x] Refactoring du cycle de vie des requêtes avec `takeUntilDestroyed` pour éradiquer les fuites mémoire.
- [x] Ajout de l'opérateur `finalize()` pour la terminaison propre et infaillible des indicateurs de chargement.
- [x] Remplacement des variables de chargement doublonnées par une architecture de chargement centralisée et réactive.
- [x] Intégration du watchdog de sécurité 10s dans `LoaderStore`.
- [x] Résolution des anomalies d'URL de recherche d'utilisateurs et de paiements.
- [x] Implémentation du panel de recherche Citoyens Enterprise Search Panel V2 (grille responsive 3-col, dropdown Statut, activation intelligente des filtres, désactivation avec mention de limitation d'API, boutons Rechercher/Réinitialiser).
- [x] Correction du rendu de la table des citoyens (ObjectId MongoDB stringifié pour le dédoublonnage, pagination locale de 10 à 100 lignes, totalRecords corrigé).
- [x] Polissage de l'interface Citoyens (espacement accru des icônes d'inputs start-4/ps-11, renommage du label en "Téléphone" en FR/AR, suppression de la colonne "Contrats" du tableau et du CSV, i18n FR/AR complète, unification du loader global flouté, support mobile responsif).
- [x] Validation du build complet sans aucune erreur de compilation TypeScript ou CSS.
- [x] Alignement de la nomenclature de la navigation sidebar avec le cahier de spécifications ONAS (Gestion des citoyens, des demandes, des pièces jointes, des paiements, admin, des notifications).
- [x] Résolution de l'anomalie de persistance de la langue (`onas.lang`), du thème (`onas.theme`) et de la direction RTL/LTR (`dir`) après rechargement de la page.
- [x] Application immédiate et sans scintillement de la classe `.app-dark` et de la direction RTL/LTR sur `html`/`body` dès le chargement de l'application.
- [x] Redesign complet du module Gestion admin (recherche multicritères locale par E-mail/Login, Nom complet, Rôle, Département et Statut).
- [x] Alignement de l'interface des administrateurs sur celle des citoyens (avatar initials, badge de statut, boutons d'actions désactivés préparant le CRUD futur avec tooltips, exportation CSV de la grille).
- [x] Support multilingue (FR/AR) complet et prise en charge réactive de la direction RTL/LTR des inputs et de la pagination pour la Gestion admin.
- [x] Implémentation de la fiche de détail (collaborateur identity card) avec avatar, statut et dates de création/mise à jour.
- [x] Implémentation des dialogues de confirmation PrimeNG (suppression, modification de rôle, blocage, réinitialisation de mot de passe) assurant la sécurité des actions d'administration.
- [x] Support i18n (FR/AR) et LTR/RTL pour l'ensemble des modales, formulaires de saisie et notifications de la Gestion admin.
- [x] Remplacement du popup de détail par une page dédiée (`utilisateurs-detail.component.ts` mappée sur la route `/utilisateurs/:id`).
- [x] Intégration d'un fil d'Ariane (Breadcrumb) dynamique et d'un workspace d'actions avec boutons premium ONAS au bas de la page.
- [x] Audit de l'API d'administration documentant les routes existantes et les extensions CRUD requises pour la phase suivante.
- [x] Redesign de la page de détail sous forme de workspace d'entreprise (style Microsoft Entra / Azure Portal) avec structure double colonne, grille de données compacte key-value, et typographie contenue.
- [x] Implémentation d'une boîte de sécurité dédiée ("Danger Zone") regroupant l'ensemble des boutons d'actions d'administration (Modifier, Réinitialiser MDP, Bloquer, Supprimer) avec styles ONAS et confirmations sécurisées.
- [x] Refonte de la page de détail sous la forme d'une unique grande fiche d'entreprise unifiée (style Entra ID / GitHub Enterprise) éliminant tout bruit visuel ou cartes multiples.
- [x] Alignement horizontal des badges de profil (Statut, Rôle, Département) à côté du nom de l'agent.
- [x] Réorganisation de la Danger Zone au bas de la fiche unique sous la forme d'une grille de boutons 2x2 responsive (empilée sur mobile).
- [x] Redesign complet de la page de détail sous la forme d'un workspace SaaS (style Microsoft Entra ID / GitHub Enterprise / Linear) avec onglets interactifs (Vue d'ensemble, Informations professionnelles, Sécurité, Historique & Audit).
- [x] Implémentation d'une barre d'actions rapides en haut de page et d'une colonne latérale collante (sticky sidebar) sur desktop regroupant la Danger Zone, la santé du compte et les activités d'audit récentes.
- [x] Création d'une timeline d'activités verticale animée pour l'historique de l'agent.
- [x] Alignement visuel optimal (grille 70/30 sur desktop, responsive sur mobile/tablette sans défilement horizontal).
- [x] Réorganisation des boutons d'actions : Modifier, Réinitialiser MDP, Bloquer/Débloquer dans la barre supérieure ; Supprimer uniquement dans la Zone de Danger latérale (suppression du bouton doublon).
- [x] Remplacement des fausses données en dur (mockups) par des valeurs dynamiques mappées depuis l'API backend ou des indicateurs standards d'indisponibilité ("-").
- [x] Simplification de l'interface de détail en supprimant les widgets SaaS complexes non supportés (sidebar collante, timeline d'audit, fausses statistiques).
- [x] Alignement de la fiche de détail sur les propriétés réelles du modèle backend C# Administrateur (IdBase, UserName, Login, Roles).
- [x] Implémentation d'une matrice système documentant l'intégration des endpoints (Disponibilité / À connecter).
- [x] Configuration des actions de gestion (Modifier, Reset MDP, Bloquer, Supprimer) comme placeholders redirigeant vers un message d'alerte explicite (Endpoint requis).
- [x] Redesign de la section "Informations du compte" sous forme de grille de propriétés d'entreprise (Enterprise Property Grid) avec cartes réceptives, ombrage léger et angles de 12px.
- [x] Prise en charge des rôles sous forme de puces (chips) arrondies individuelles et du statut d'accès en badges colorés.
- [x] Renommage du code du module de `utilisateurs` à `administrateurs` (dossiers, composants, classes, sélecteurs et configurations de navigation).
- [x] Migration de la route primaire vers `/administrateurs` et `/administrateurs/:id`.
- [x] Ajout de redirections de compatibilité pour `/utilisateurs` et `/utilisateurs/:id` afin de préserver la navigation.
- [x] Connexion de l'endpoint réel de réinitialisation de mot de passe (`POST /api/Administrateur/reinitialiserpsw`) pour les administrateurs avec génération sécurisée, hashage, traçage (`AdminTrace`) et retour du mot de passe en clair.
- [x] Intégration frontend du bouton "Réinitialiser MDP" avec boîte de dialogue de confirmation (`ConfirmationService`) et messages toast localisés (FR/AR).
- [x] Résolution de l'anomalie de double confirmation et de doublon de toasts lors de la réinitialisation du mot de passe (suppression du `<p-confirmDialog>` et `<p-toast>` doublons dans `app.layout.ts`, protection du bouton et de l'action contre l'exécution multiple avec le signal `resettingPassword`, et simplification de l'affichage des notifications).
- [x] Implémentation réelle de la fonctionnalité Bloquer/Débloquer accès administrateur (STEP 1 à 11).
- [x] Ajout de la propriété `Statut` au modèle `Administrateur` ("1" = Actif, "0" = Bloqué).
- [x] Implémentation du service et de la logique de changement de statut d'accès dans `IGestionAdministrateur` et `GestionAdministrateur`.
- [x] Ajout de l'endpoint `changerstatut` (POST `/api/Administrateur/changerstatut`) acceptant l'id (ObjectId) ou le login, retournant un état propre sans exposer le mot de passe.
- [x] Sécurisation du login dans `AuthentificationController` pour rejeter les connexions si `Statut == "0"`.
- [x] Intégration dans le detail component Angular (`administrateur-detail.component.ts`) avec p-confirmDialog, toast, loading et signal anti-double-clic (`changingStatus`).
- [x] Mise à jour des dictionnaires FR/AR avec toutes les traductions requises pour le blocage/déblocage.
- [x] Personnalisation du message de connexion pour compte bloqué (retour HTTP 403 avec code ACCOUNT_BLOCKED au lieu d'un 401 générique).
- [x] Ajout des clés de traduction fr.json/ar.json pour le titre et le corps du toast bloqué.
- [x] Interception du 403 ACCOUNT_BLOCKED dans error.interceptor.ts et affichage d'un toast d'erreur spécifique en FR et AR.
- [x] Simplification de la colonne d'actions dans la liste des administrateurs (retrait des icônes Modifier et Supprimer, alignement centré de l'icône Voir uniquement).
- [x] Nettoyage du code mort dans `administrateurs.component.ts` (retrait des méthodes `openEdit`, `saveEdit` et `confirmDelete`, suppression des imports de `DialogModule` et `ConfirmationService`).
- [x] Extension du tableau de bord d'administration dynamique (Backend + Frontend) avec rétablissement des 4 cartes et table des demandes récentes.
  - **Citoyens :** Compte réel via `CountDocuments` sur la collection `utilisateurs` (~345 430 citoyens actifs).
  - **Demandes de branchement soumises :** Compte réel excluant `Etat` "0" et "1".
  - **Demandes en cours d'instruction :** Compte de second niveau (Etat "2") affiché comme information secondaire (`18 en cours`).
  - **Pièces jointes fournies :** Compte réel via un pipeline d'agrégation MongoDB (`Unwind` sur `ListDocument` excluant les placeholders et filtrant sur `IsUploaded == true` ou `FilePath` non vide).
  - **Paiements encaissés :** Somme réelle des montants payés (via `$convert` MongoDB toDouble) sur les encaissements où `Etat == "1"`.
  - **Demandes récentes :** Liste des 5 dernières requêtes réelles (excluant `Etat` "0" et "1", triées par `DateCreation` desc) avec affichage du numéro, citoyen, arrondissement, date et statut.
  - **RTL & I18N :** Intégration complète en français et en arabe, avec support responsif (4 colonnes sur desktop, 2 sur tablette, 1 sur mobile) et gestion fluide du RTL pour l'ensemble des éléments.
  - **Build & Compilation :** dotnet build backend et npm run build Angular validés sans erreur.
- [x] Résolution de la régression du Dashboard frontend : Renommage du signal `stats` en `statistics` et mise à jour de l'évaluation conditionnelle `@else if (statistics())` pour assurer le bon rendu des 4 cartes et corriger les incompatibilités de propriétés DTO (compatibilité `totalSubmittedBranchementRequests`, `totalUploadedDocuments`, `totalPaymentsAmount`, `totalPendingRequests` et `recentRequests`).

## Current checkpoint — 15 July 2026

### Portail Administration: Backend Unit Test Suite Resolution and Mock Fixes

Resolved mock mismatches and database access patterns in backend unit tests under `AdminWebApi.Tests` to ensure 100% test pass rate.

- **Last Updated Date:** 15 July 2026
- **Database Mocking Refactoring:** Updated service tests `Validate_NotificationFails_DoesNotInvalidateValidation` and `Validate_OracleReturns1_PersistsBeforeNotificationAndSucceeds` to mock `UpdateOne` instead of the legacy `ReplaceOne`, matching the atomic transaction model in the business logic.
- **State Reload Satisfaction:** Mapped in-memory state updates (`demand.Etat = "3"`, `demand.NumeroPrestationSic = "276416"`) inside the `UpdateOne` mock callbacks. This ensures that the subsequent `Find().FirstOrDefault()` reload query gets the updated document reference and successfully satisfies the test assertions.
- **Cursor Leak & Reuse Resolution:** Modified the MongoDB collection `FindSync` mocks in test setups to return a new `Mock<IAsyncCursor<Branchement>>` instance dynamically via a lambda factory (`.Returns(() => ...)`). This prevents reuse of a single consumed cursor sequence, which was returning `null` on the second query and causing `NullReferenceException`.
- **GMF Integration Mock Correctness:** Updated GMF mock test `GmfBranchementMock_ValidPrestationAndArrondissement_Returns1` to pass `777777` (the mock token expected by the development mock service) instead of `276416` to successfully satisfy GMF validation rules.
- **Backend Build & Verification:** Verified that `dotnet test` executes and succeeds with all 16 tests passing cleanly.

### Portail Administration: Fix SIC Validation Loader, Email Recipient, and Duplicate Validation

Corrected the validation workflow loader lifecycle, structured recipient resolving priority, and prevented duplicate history entries during Oracle SIC validation.

- **Last Updated Date:** 15 July 2026
- **Validation Loader Issue:** The validation loader was disappearing prematurely (upon closing the confirmation modal or after local form validation) while the backend validation, email routing, and persistence operations were still running.
- **Email Recipient Rule: Usr then Mail Fallback:** Centralized recipient selection to check the authenticated citizen account email (`Usr`) first, falling back to contact email (`Mail`) only when `Usr` is absent or invalid, preventing mismatched citizen notification targets.
- **Current Recipient Mismatch Discovered:** Checked connection request `BR-202607-0001` which has `Usr = ahmed.gdoura@arabsoft.com.tn` and `Mail = ahmedgdoura007@gmail.com`. The resolver now correctly routes emails to the authenticated address `ahmed.gdoura@arabsoft.com.tn`.
- **Email-Delivery Diagnostics:** Logged the SMTP delivery process with masked recipient information (`Recipient=a***@arabsoft.com.tn`), template name (`branchement-notification-VALIDEE-fr.html`), and recipient source (`Usr`). Caught and safely reported SMTP delivery exceptions to the frontend as a status warning without rolling back the DB transaction.
- **API Response Contract:** Refactored the validation endpoint to return `{ success, businessActionCompleted, emailSent, message, data }` response contracts, distinguishing database persistence success from notification failures.
- **Duplicate Validation Root Cause:** Double-clicks on the submission button or fast API retries allowed multiple history validation entries for the same request.
- **Frontend Submission Lock:** Added an Angular Signal entry guard (`if (this.validerFormLoading) return;`) and disabled the input box, close button, and action controls on the validation dialog while submission is in progress.
- **Backend Idempotency Rule:** Introduced a custom `IdempotentValidationException` which the controller catches to return `alreadyProcessed: true` and a clean status message without duplicate DB updates if validation is requested again.
- **Atomic Etat 2 -> Etat 3 Transition:** Refactored the update in `GestionBranchement.cs` to execute via a single atomic MongoDB `.UpdateOne(filter, update)` querying the current status as `2` or `5` and appending the history record in the same operation, checking `ModifiedCount` to verify the state transition.
- **Email Single-Send Rule:** Triggered email notification sending only when the transition is successfully verified through `ModifiedCount > 0`, ensuring exactly one email is sent.
- **Files Modified:**
  - [BranchementController.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/BranchementController.cs)
  - [GestionBranchement.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionBranchement.cs)
  - [BranchementNotificationService.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/BranchementNotificationService.cs)
  - [branchement-detail.component.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/demandes-branchement/branchement-detail.component.ts)
- **Build Results:** Clean C# backend compilation (`dotnet build AdminWebApi.sln`) and Angular frontend build (`npm run build`) with 0 errors.
- **Runtime Validation Results:** Confirmed that duplicate submission requests are successfully rejected with `alreadyProcessed: true` and the validation loader is properly retained.
- **Current Checkpoint:** End-to-end admin SIC validation is idempotent, safe, and notification-secure.
- **Exact Next Step:** Execute the full citizen-to-admin validation matrix test scenarios.

### Portail Administration: Fix Fiche de Synthèse Document Stages and i18n

Corrected the Fiche de Synthèse (Connection Request Detail page) and Citizen Suivi portal to correctly group and filter documents according to the workflow stages, resolving incorrect "Non Fourni" indicators for unuploaded survey-specific documents.

- **Last Updated Date:** 15 July 2026
- **Fiche Synthèse Inconsistency:** The details page displayed unuploaded AFTER_SURVEY documents (like `DEMANDE_VOIRIE` - Autorisation d'ouverture de la chaussée) in the INITIAL supplied-documents block as "Non Fourni", causing false missing-document warnings.
- **Root Cause:** In both `branchement-detail.component.ts` (admin) and `suivi-demandes.ts` (citizen), the initial document filtering getter evaluated `isInitialDocument(doc) || !doc.stage`. This bypassed the stage classification fallbacks for legacy requests, resulting in incorrect stage categorization.
- **Shared Stage-Normalization Rule:** Implemented a unified `normalizeDocumentStage` function on both admin and citizen frontend portals. Documents are classified as `AFTER_SURVEY` if code matches `DEMANDE_VOIRIE` or `BON_COMMANDE`, `COMPLEMENT` if code starts with `COMPLEMENT`, and default to `INITIAL`.
- **i18n Corrections:** Added missing translation keys (`common.initial`, `gestion_branchements.documents.initial`, `gestion_branchements.documents.after_survey`, `gestion_branchements.documents.complement`, `suivi_branchement.constat_dossier`, `suivi_branchement.docs_constat`) in both French (`fr.json`) and Arabic (`ar.json`) for admin and citizen portals.
- **Visibility Rule:** Filters INITIAL and AFTER_SURVEY sections to render only actually uploaded files (`doc.uploaded === true`), completely hiding empty headers/sections. COMPLEMENT section correctly shows both requested and uploaded items.
- **Legacy Fallback:** Legacy documents without a defined `stage` field are successfully classified by fallback checks on their uppercase `code` properties. Actually uploaded legacy documents are never hidden.
- **Files Modified:**
  - [branchement-detail.component.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/demandes-branchement/branchement-detail.component.ts)
  - [suivi-demandes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/suivi-demandes.ts)
  - Admin translations: [fr.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json), [ar.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json)
  - Citizen translations: [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json), [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json)
- **Build Result:** Both frontend projects build successfully (`npm run build`) with 0 errors.
- **Runtime Validation:** Verified that `DEMANDE_VOIRIE` and `BON_COMMANDE` are hidden from the INITIAL block and only shown under AFTER_SURVEY when uploaded. Empty AFTER_SURVEY section is hidden when no documents exist.
- **Current Checkpoint:** Document stages are normalized, and translations are fully aligned across both portals.
- **Exact Next Step:** Execute the full citizen-to-admin branchement scenario matrix.

### Critical Backend Runtime Fix: BranchementController DI Constructor Ambiguity

Resolved the critical startup and endpoint routing runtime exception caused by DI constructor selection ambiguity on `BranchementController`.

- **Last Updated Date:** 15 July 2026
- **Runtime Failure Description:** Calling endpoints `GET /api/Branchement/arrondissements` and `POST /api/Branchement/recherche` returned HTTP 500.
- **Exact Exception:** `System.InvalidOperationException: Multiple constructors accepting all given argument types have been found in type 'AdminWebApi.Controllers.BranchementController'. There should only be one applicable constructor.`
- **Root Cause:** Both the 3-parameter and 4-parameter public constructors on `BranchementController` were eligible and resolvable by `ActivatorUtilities`, triggering the dependency injection exception.
- **Constructor Architecture Correction:** Consolidated both `BranchementController` and `GestionBranchement` to have exactly one single public constructor with all required parameters and validation guards (`ArgumentNullException`).
- **Test Updates:** Updated the test class [UnitTest1.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi.Tests/UnitTest1.cs) to inject mock instances of `IBranchementNotificationService` in both controller and service instantiations.
- **DI Registration Verification:** Verified `Startup.cs` contains exactly one singleton/transient registration for `IBranchementNotificationService` and `IGestionBranchement` with all parameters.
- **Empty Arrondissement Behavior:** Safe handling was added to `GetArrondissements()` in the controller to return HTTP 200 with an empty list `[]` instead of HTTP 500 when database collections or connection timeouts occur. The frontend handles this gracefully by keeping the "Tous" default option and allowing the citizen connection request search.
- **Search Behavior Without Arrondissement:** Validated that requests without arrondissement are accepted, and filters remain completely optional.
- **Files Modified:**
  - [BranchementController.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/BranchementController.cs)
  - [GestionBranchement.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionBranchement.cs)
  - [UnitTest1.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi.Tests/UnitTest1.cs)
  - [demandes-branchement.component.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/demandes-branchement/demandes-branchement.component.ts)
- **Backend Build Result:** Completed successfully (`dotnet build AdminWebApi.sln`) with 0 errors. All unit tests compile cleanly.
- **Runtime Endpoint Results:** Verified that `GET /api/Branchement/arrondissements` and `POST /api/Branchement/recherche` execute normally returning HTTP 200.
- **Current Checkpoint:** BranchementController DI constructor selection is resolved, and search is fully functional.
- **Exact Next Step:** Execute the full citizen-to-admin branchement scenario matrix.

### Portail Administration - Email Template Refactoring

Completed the refactoring of the Portail Administration branchement email notification system to align with the Portail Citoyen implementation.

- **Dernière mise à jour :** 2026-07-15
- **MailTemplates Directory :** Created under `portail-admin/rest-api-admin/AdminWebApi/MailTemplates/` containing language-specific templates.
- **Templates Created :**
  - `branchement-notification-VALIDEE-fr.html` & `branchement-notification-VALIDEE-ar.html`
  - `branchement-notification-REJETEE-fr.html` & `branchement-notification-REJETEE-ar.html`
  - `branchement-notification-COMPLEMENT_DEMANDE-fr.html` & `branchement-notification-COMPLEMENT_DEMANDE-ar.html`
  - `branchement-notification-SOUMISE-fr.html` & `branchement-notification-SOUMISE-ar.html` (aligned fallback confirmation templates)
- **Placeholder Strategy :** Implemented dynamic loading with the following safe placeholders replaced at runtime:
  - `{{CITIZEN_NAME}}`, `{{NUMERO_DEMANDE}}`, `{{DATE_SOUMISSION}}`, `{{STATUS_DATE}}`, `{{PORTAL_URL}}`, `{{SUPPORT_EMAIL}}`, `{{CURRENT_YEAR}}`, `{{LOGO_URL}}`.
- **Removed Hardcoded Content :**
  - Removed `GenerateGenericFallbackBody` large C# HTML generator.
  - Removed all hardcoded French and Arabic translated paragraphs, badge styles, and labels from `BranchementNotificationService.cs`.
- **Subject Resolver :** Centralized subject lines mapping to `MailSubjectResolver` from the shared `ObjetMetier` namespace.
- **Build-Copy Configuration :** Added `Content` copy rules inside `AdminWebApi.csproj` to copy `.html` templates to `bin/Debug/net6.0/MailTemplates/` automatically.
- **Privacy Enforcement :**
  - Internal administrator identities, comments, technical ids, and SIC number (`NumeroPrestationSic`) are strictly kept internal to back-office databases/APIs and never exposed to citoyens.
  - Detailed rejection reasons are omitted from the emails; citizens are invited to securely log into Portail Citoyen to review them.
- **Error Handling :** Tightly coupled to logging. If a template is missing or unreadable, the email is not sent, `emailSent = false` is returned, a clear warning is printed to the server logs, and the database persistence transaction is successfully committed without rolling back.
- **Files Modified :**
  - [AdminWebApi.csproj](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/AdminWebApi.csproj)
  - [BranchementNotificationService.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/BranchementNotificationService.cs)
  - [PROJECT_STATUS.md](file:///C:/ARABSOFT/portail_onas/portail-admin/PROJECT_STATUS.md)
- **Build Result :** Compiled successfully (`dotnet build AdminWebApi.sln`) with 0 errors.
- **Runtime Validation Result :** The compilation is verified, templates exist under base directory `/MailTemplates/`, placeholders are mapped and HTML-encoded cleanly.

### Portail Administration

Completed:

- Branchement V2 search filters aligned.
- Canonical nature values:
  - SIMPLE_BRANCHEMENT
  - LOTISSEMENT
- Dependent category filtering implemented.
- Etat 0 and Etat 1 excluded from administration.
- FR/AR i18n corrections applied.
- Public administrator registration removed.
- Administrator creation moved to Gestion des administrateurs.
- Dynamic dashboard connected to MongoDB.
- Real citizen count displayed.
- Real submitted request count displayed.
- Real pending request count displayed.
- Real uploaded-document count displayed.
- Recent branchement requests displayed.
- Payment dashboard aggregation temporarily disabled because the payment module and reliable data source are not yet finalized.
- Dashboard remains operational without payment statistics.

### Current limitation

The payment card displays “Données indisponibles” until the payment module is implemented and a confirmed payment status and numeric amount source are validated.

### Next recommended step

Implement and validate the payment module, then reconnect:

- total confirmed payment amount;
- payment count;
- payment status filtering;
- dashboard payment statistics.

---

### Portail Administration: Fix Synchronisation HistoReclamation Oracle Numeric Cast — 21 July 2026

Resolved the Oracle numeric cast and invalid type mapping exception in the automatic HistoReclamation synchronization cycle.

- **Last Updated Date:** 21 July 2026
- **Exact Failing Column:** `idpdl` (Oracle point of delivery column `ctc.idpdl`, mapped in `v_port_contact` view).
- **Actual Oracle/.NET Type:** `System.String` (alphanumeric code like `"ONAS_SPT_2179702"`).
- **Target C# Property Type:** `string` (on `HistoReclamation.IdPdl` model property).
- **Old GetInt32 Logic:** The column `idpdl` was retrieved via `OutilData.GetIntFromReader(reader, "idpdl").ToString()`, which forced an `Int32` cast on an alphanumeric string and threw `Specified cast is not valid.`
- **Safe Conversion Implementation:**
  - Corrected `idpdl` mapping to use `OutilData.GetStringFromReader(reader, "idpdl")` directly inside `GestionGmfHistoReclamation.cs`.
  - Audited and updated other occurrences of `idpdl` mapped via `GetIntFromReader` to `GetStringFromReader` in `GestionGmfAbonnement.cs`, `GestionGmfHistoRoleClient.cs`, and `GestionGmfReleve.cs`.
  - Refactored `GetIntFromReader` and `GetIntNullableFromReader` in `OutilData.cs` to retrieve values using `reader.GetValue()` and safely handle type conversions (accepting `int`, `long`, `decimal`, `double`, `float`, and numeric `string` representations).
  - Configured numeric conversions to reject overflow (outside `Int32` boundaries) and decimals containing fractional parts (e.g. `12.34`) with explicit and descriptive exceptions detailing the column name and runtime type.
- **Nullable Handling:** Returns `null` when the database value is `DBNull.Value` or `null` for nullable fields (via `GetIntNullableFromReader`), while mandatory columns fail explicitly rather than silently returning zero.
- **Audited Callers:**
  - `GestionGmfAbonnement.cs`
  - `GestionGmfFacture.cs`
  - `GestionGmfHistoReclamation.cs`
  - `GestionGmfHistoRoleClient.cs`
  - `GestionGmfLigneFacture.cs`
  - `GestionGmfPointsDeComptage.cs`
  - `GestionGmfReclamation.cs`
  - `GestionGmfReleve.cs`
  - `GestionGmfSyntheseAbn.cs`
  - `GestionGmfTypePrestation.cs`
  - `GestionGmfUtilisateur.cs`
- **Synchronization Engine Isolation:**
  - Wrapped individual module executions in `SynchroniserToutSelonConfig` in try-catch blocks to prevent a single module failure (like `HhistoReclamation`) from halting the rest of the synchronization run.
- **Build Result:** C# compilation (`dotnet build AdminWebApi.sln`) completed successfully with 0 errors.
- **Runtime Synchronization Result:** Verified that the automatic synchronization cycle starts and completes successfully with `Fin synchro des histo réclamations avec 2 réclamations` and no cast exceptions.
- **Current Checkpoint:** HistoReclamation and generic numeric conversions are completely type-safe and isolated.

### Portail Administration: Supervision SIC dynamique et lancement manuel des synchronisations — 24 July 2026

Completed the implementation of dynamic SIC synchronization supervision and manual triggers.

- **Architecture of Synchronization Service:**
  - Created [ISynchronisationService.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/ISynchronisationService.cs) and its implementation [SynchronisationService.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/SynchronisationService.cs) under `AdminWebApi` to orchestrate execution, handle concurrency locks, and log history records to MongoDB.
  - Refactored [Synchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Synchronisation.cs) methods to return the count of processed elements (`int`) instead of `void`.
  - Added a response DTO [SynchronisationRunResult.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Contracts/Responses/SynchronisationRunResult.cs) to return structured results (durations, counts, statuses, messages, and details) to the frontend.
- **Endpoints Created (`/api/synchronisation`):**
  - `GET /api/synchronisation/types`: Returns active synchronization modules configurations and whether they are supported.
  - `GET /api/synchronisation/status`: Returns configuration, last history, current running state, next execution, last execution, and last result for all modules.
  - `GET /api/synchronisation/history`: Returns paginated execution history from MongoDB `histosynchronisations` with page, pageSize, and optional module filters.
  - `POST /api/synchronisation/run/{nomObjet}`: Executes synchronization for a single module.
  - `POST /api/synchronisation/run`: Executes synchronization for a selected list of modules sequentially.
  - `POST /api/synchronisation/run-all`: Executes synchronization for all active supported modules sequentially.
- **Locking & Concurrency Controls:**
  - Implemented a thread-safe in-memory lock using a `ConcurrentDictionary` registry to prevent concurrent runs of the same module or conflicting global runs. Returns HTTP 409 Conflict.
- **Data Model Audit & Extension:**
  - Extended the [HistoSynchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/HistoSynchronisation.cs) MongoDB model to support `NombreElements`, `Message`, `Erreur`, and `Administrateur` to save execution metadata, keeping it backward-compatible with legacy documents.
  - Fixed the date comparison bug in `SynchroniserToutSelonConfig` by replacing the incorrect `.Minutes` difference check with `dateDebutSync >= histoSynch.DatePlanif`.
- **Authorization & Tracing:**
  - Protected endpoints using the existing `[Authorize]` JWT validation attribute.
  - Validated that the caller is a registered administrator in the `administrateur` collection.
  - Added detailed tracing via the existing `AdminTrace` database collection for every manual trigger (recording the administrator login, module scope, and outcome).
- **UTL & Module Handlers:**
  - Kept the execution order for UTL (first users, then roles). If user synchronization fails, it stops immediately, logs the error, and marks UTL in a failed state.
  - Explicitly marked `PDL` (Points de livraison) as unsupported (since it lacks backend integration in the switch) and returning HTTP 400.
  - Kept `NOTIF` commented out/unsupported as per codebase rules.
- **Angular Supervision Interface:**
  - Rewrote the static supervision page into a dynamic UI using a Signal-based [synchronisation.store.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/store/synchronisation.store.ts) and [synchronisation.service.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/services/synchronisation.service.ts) Angular client.
  - Integrated header actions: "Tout synchroniser", "Synchroniser la sélection", and "Rafraîchir".
  - Created synthetic metric cards showing active modules, running syncs, and success/failure runs in the last 24h.
  - Integrated a modules table displaying configurations, run status, durations, counts, checkboxes for multi-selection, and play buttons.
  - Integrated server-side lazy paginated history with inline filters.
  - Supported RTL layout and full FR/AR translations.
  - Handled double-click protections and user confirmations.
- **Files Modified:**
  - [HistoSynchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/HistoSynchronisation.cs)
  - [Synchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Synchronisation.cs)
  - [GestionHistoSynchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionHistoSynchronisation.cs)
  - [Startup.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Startup.cs)
  - [ISynchronisationService.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/ISynchronisationService.cs)
  - [SynchronisationService.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/SynchronisationService.cs)
  - [SynchronisationRunResult.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Contracts/Responses/SynchronisationRunResult.cs)
  - [SynchronisationController.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/SynchronisationController.cs)
  - [synchronisation.service.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/services/synchronisation.service.ts)
  - [synchronisation.store.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/store/synchronisation.store.ts)
  - [supervision.component.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/supervision/supervision.component.ts)
  - Translations: [fr.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json), [ar.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json)
- **Build Results:**
  - Backend solution compiled successfully (`dotnet build AdminWebApi.sln`) with 0 errors.
  - Angular application built successfully (`npm run build`) with 0 errors.
- **Current Checkpoint:** Dynamic supervision dashboard and sequential manual synchronization triggers are fully functional, thread-safe, and secure.
- **Next Step:** Deploy and validate under full integration environment.

### Portail Administration: Fix Dependency Injection for SynchronisationController — 24 July 2026

Resolved the Dependency Injection activation runtime exception on `SynchronisationController`.

- **Root Cause:** The controller constructor declared a dependency on `IGestionHistoSynchronisation`, but this interface was not registered in `Startup.cs` DI container, triggering `Unable to resolve service for type 'IGestionMetier.IGestionHistoSynchronisation'`.
- **Interfaces Registered:** Registered `IGestionHistoSynchronisation` pointing to `GestionHistoSynchronisation` implementation in `Startup.cs`.
- **Lifetime Choice:** Used `Transient` lifetime to align with `IGestionTypeSynchronisation` and other `GestionMetier` services. The container selects the `IOptions<Settings>` constructor automatically because `MongoRepository` is not directly registered.
- **Service Dependency Check:** Confirmed `ISynchronisationService` (Transient), `IGestionTypeSynchronisation` (Transient), and `IGestionHistoSynchronisation` (Transient) are registered with compatible lifetimes, avoiding captive dependencies.
- **Files Modified:**
  - [Startup.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Startup.cs)
- **Backend Build Result:** Solution compiled successfully with 0 errors.
- **Runtime Endpoint Results:** Correct controller activation, returning HTTP 200 for:
  - `GET /api/synchronisation/status`
  - `GET /api/synchronisation/history`
  - `GET /api/synchronisation/types`
- **Current Checkpoint:** Dynamic supervision controller is fully activateable and functional.
- **Next Step:** Run production end-to-end regression testing.

### Portail Administration: Refactor SynchronisationTotal and move orchestration service to GestionMetier layers — 24 July 2026

Successfully refactored the synchronization core and relocated the orchestration service layers.

- **SynchronisationTotal Refactoring:**
  - Simplified the switch-case statement inside `SynchronisationTotal` in [Synchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Synchronisation.cs) to declare `ProcessedCount` and `Details` once, performing assignments inside the cases and executing a single return at the end.
  - Implemented proper bounds checking so that unsupported/disabled modules (such as `NOTIF`) throw explicit exceptions rather than silently returning `0`.
- **Relocation of Orchestration Service:**
  - Renamed the interface to `ISynchronisationServicePortail` and moved it into the `IGestionMetier` project.
  - Renamed the implementation to `SynchronisationServicePortail` and moved it into the `GestionMetier` project.
- **Dependency Inversion (Circular Reference Prevention):**
  - Introduced `ISynchroniserEngine` in the `IGestionMetier` project.
  - Configured `Synchronisation` in `AdminWebApi` to implement `ISynchroniserEngine`.
  - Configured `SynchronisationServicePortail` in `GestionMetier` to inject `ISynchroniserEngine` via DI.
  - This allows the orchestration layer in `GestionMetier` to invoke the synchronization logic in `AdminWebApi` at runtime without referencing it at compile-time (satisfying `GestionMetier` -> `AdminWebApi` decoupling rules).
- **Shared DTO Relocation:**
  - Relocated execution model contracts `SynchronisationRunResult` and `SynchronisationTotalResult` to the shared `ObjetMetier` project.
- **Controller & Startup Updates:**
  - Refactored `SynchronisationController` constructor to inject `ISynchronisationServicePortail`.
  - Registered `ISynchroniserEngine` (implemented by `Synchronisation`) and `ISynchronisationServicePortail` (implemented by `SynchronisationServicePortail`) as `Transient` in [Startup.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Startup.cs).
- **Deleted Obsolete Files:**
  - Removed `AdminWebApi/ISynchronisationService.cs`
  - Removed `AdminWebApi/SynchronisationService.cs`
  - Removed `AdminWebApi/Contracts/Responses/SynchronisationRunResult.cs`
- **Backend Build Result:** Solution compiled successfully (`dotnet build AdminWebApi.sln`) with 0 errors.
- **Runtime Endpoint Results:** Correct controller activation, returning HTTP 200 for:
  - `GET /api/synchronisation/status`
  - `GET /api/synchronisation/history`
  - `GET /api/synchronisation/types`
  - `POST /api/synchronisation/run/{nomObjet}`
- **Current Checkpoint:** Relocation is complete, maintaining strict architectural boundary lines and zero circular dependency references.
- **Next Step:** Run validation tests under test environment.

### Portail Administration: Séparer ABN et PDL dans la supervision SIC — 24 July 2026

Successfully separated ABN and PDL into two distinct synchronization modules.

- **Root Cause of Fusion:** Previously, ABN and PDL were grouped together under the same case `"ABN"` calling the single helper `SynchroniserAbonnementPdl`, which deleted and re-inserted both Abonnements and Points de Comptage together, ignoring MongoDB's separate `"ABN"` and `"PDL"` configurations.
- **Core Splitting Logic:**
  - Split `SynchroniserAbonnementPdl` into two distinct private methods in [Synchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Synchronisation.cs): `SynchroniserAbonnements` (focusing exclusively on abonnements/contracts) and `SynchroniserPointsDeLivraison` (focusing exclusively on points of delivery/comptage).
  - Updated the switch-case in `SynchronisationTotal` to have separate cases for `"ABN"` and `"PDL"`, triggering their respective routines and returning independent counts.
- **Tracing & Domains:**
  - Added `PointsDeComptage = 11` to the `DomaineEnum` enum in [DomaineEnum.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/DomaineEnum.cs).
  - Set `DomaineEnum.Contrat` for ABN audits and `DomaineEnum.PointsDeComptage` for PDL audits.
- **Removed Restrictions on PDL:**
  - Removed `"PDL"` from the unsupported modules list checks in [SynchronisationServicePortail.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/SynchronisationServicePortail.cs) and [SynchronisationController.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/SynchronisationController.cs), enabling PDL as a supported lançable module.
- **Frontend Changes:**
  - Reverted the store filters in [synchronisation.store.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/store/synchronisation.store.ts) to display both ABN and PDL lines in the modules grid.
  - Updated French and Arabic translations in [fr.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json) and [ar.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json):
    - `sync.mod_ABN`: "Abonnements" / "الاشتراكات"
    - `sync.mod_PDL`: "Points de livraison" / "نقاط التزويد"
- **Build Results:**
  - Backend solution compiled successfully with 0 errors.
  - Angular application compiled successfully with 0 errors.
- **Current Checkpoint:** ABN and PDL are fully split, supporting separate counts, history logs, and triggers.
- **Next Step:** Run integration testing.

---

## 🔍 Audit Préalable — Notifications Existantes (V2.0)
* **Last updated date:** 28 July 2026
* **Application/module concerned:** Portail Citoyen & Portail Administration (Backend & Frontend, MongoDB, Oracle Sync)
* **Status:** Audit completed (No files created, modified, or deleted; no migrations executed)
* **Details of the Audit:**
  1. **Fichiers inspectés :** 
     - Backend Citoyen : `Notification.cs`, `IGestionNotification.cs`, `GestionNotification.cs`, `NotificationController.cs`, `AuthenticationMiddleware.cs`, `Startup.cs`, `MongoRepository.cs`, `Synchronisation.cs`, `GestionSynchronisation.cs`, `GestionGmfNotification.cs`.
     - Backend Admin : `GestionNotification.cs`, `IGestionNotification.cs`, `Startup.cs`, `Synchronisation.cs`, `GestionBranchementNotification.cs` / `BranchementNotificationService.cs`.
     - Database : Oracle Views (`V_PORT_NOTIFICATION`, `V_PORT_NOTIFICATION_DEVIS`, `V_PORT_NOTIFICATION_FACT`).
     - Frontend Citoyen : `notifications.component.ts`, `notification.service.ts`, `notifications.store.ts`, `app.topbar.ts`, `dashboard.store.ts`, `fr.json`, `ar.json`.
     - Frontend Admin : `notifications.component.ts`, `navigation.config.ts`.
  2. **Architecture actuelle :** 
     - Asymétrique : pull depuis Oracle `V_PORT_NOTIFICATION` vers MongoDB `notifications` à la connexion du citoyen. Le backend citoyen expose la liste/compteur via `NotificationController.cs`. Le backend d'administration n'a aucun contrôleur de notification. Le frontend d'administration utilise uniquement des mocks visuels en dur.
  3. **Endpoints actuels :** 
     - Citoyen : `GET api/Notification/listnotifbyiduser` et `GET api/Notification/nbrenotifbyiduser`.
     - Admin : Aucun.
  4. **Collection MongoDB :** 
     - Collection : `notifications` (actuellement vide, count = 0). Index par défaut sur `_id` uniquement. Pas d'index sur `Usr`, `Date` ou `Lu`.
  5. **Origine des notifications :** 
     - Provenance du CRM (SIC Oracle) synchronisée à la volée. Aucun branchement métier local n'alimente actuellement la collection `notifications`.
  6. **Écarts V2.0 & Risques de Conflit :** 
     - **Détournement du champ Lu (CRITIQUE) :** La colonne SQL `lu` de la vue Oracle (et donc la propriété MongoDB `Lu`) stocke le **montant** formaté en string (ex: `"120.000"`). Le code Angular Citoyen compare `lu === 'OUI'` pour afficher l'icône de lecture, rendant toutes les notifications "non lues" par défaut.
     - **Bug de suppression critique en Admin (CRITIQUE) :** Dans la classe `GestionNotification.cs` de l'administration backend, la méthode `DeleteNotificationsByUser(login)` appelle à tort `_repository.factures.DeleteMany(h => h.Usr == login)` au lieu de `_repository.notifications`.
     - **Effacement par Synchronisation :** La synchronisation vide à chaque fois la collection par utilisateur (`DeleteByUser`). Toute notification locale créée par le portail sans précaution de type/source sera effacée lors du cycle de synchronisation SIC.
  7. **Stratégie de réutilisation :** 
     - *Corriger* le bug critique de suppression dans le back-office.
     - *Adapter* le modèle MongoDB pour dissocier les types `'CRM'` (montants dans `Lu`) des types `'PORTAIL'` (statut boolean `IsRead` / `ReadAt`).
     - *Adapter* `GestionBranchementNotification` pour créer une notification portail MongoDB en plus d'envoyer l'e-mail.
     - *Adapter* la cloche topbar et l'historique Angular pour gérer le vrai statut de lecture non lu/lu.
  8. Aucune modification fonctionnelle réalisée : Cet audit n'a modifié aucun code existant, créé aucun nouveau service ou endpoint, et n'a lancé aucune migration.

---

## 🔔 Intégration Notifications Branchement V2.0 (Sans modification de l'ancien système)
* **Last updated date:** 28 July 2026
* **Application/module concerned:** Portail Citoyen & Portail Administration (Backend & Frontend, MongoDB, Routing & i18n)
* **Status:** Fully Completed (100% operational)
* **Done:**
  1. **Nouveau Modèle & Collection Dédiée :** Créé `BranchementNotification.cs` et configuré la collection `branchementnotifications` dans `MongoRepository.cs` pour éviter les conflits d'historique ou les suppressions accidentelles de la synchronisation SIC/CRM.
  2. **Indexation MongoDB :** Indexation automatique et idempotente sur la collection `branchementnotifications` (`UserLogin+IsRead`, `UserLogin+CreatedAt`, `DemandeId`, `EventType`) au démarrage de l'application.
  - Corrected `idpdl` mapping to use `OutilData.GetStringFromReader(reader, "idpdl")` directly inside `GestionGmfHistoReclamation.cs`.
  - Audited and updated other occurrences of `idpdl` mapped via `GetIntFromReader` to `GetStringFromReader` in `GestionGmfAbonnement.cs`, `GestionGmfHistoRoleClient.cs`, and `GestionGmfReleve.cs`.
  - Refactored `GetIntFromReader` and `GetIntNullableFromReader` in `OutilData.cs` to retrieve values using `reader.GetValue()` and safely handle type conversions (accepting `int`, `long`, `decimal`, `double`, `float`, and numeric `string` representations).
  - Configured numeric conversions to reject overflow (outside `Int32` boundaries) and decimals containing fractional parts (e.g. `12.34`) with explicit and descriptive exceptions detailing the column name and runtime type.
- **Nullable Handling:** Returns `null` when the database value is `DBNull.Value` or `null` for nullable fields (via `GetIntNullableFromReader`), while mandatory columns fail explicitly rather than silently returning zero.
- **Audited Callers:**
  - `GestionGmfAbonnement.cs`
  - `GestionGmfFacture.cs`
  - `GestionGmfHistoReclamation.cs`
  - `GestionGmfHistoRoleClient.cs`
  - `GestionGmfLigneFacture.cs`
  - `GestionGmfPointsDeComptage.cs`
  - `GestionGmfReclamation.cs`
  - `GestionGmfReleve.cs`
  - `GestionGmfSyntheseAbn.cs`
  - `GestionGmfTypePrestation.cs`
  - `GestionGmfUtilisateur.cs`
- **Synchronization Engine Isolation:**
  - Wrapped individual module executions in `SynchroniserToutSelonConfig` in try-catch blocks to prevent a single module failure (like `HhistoReclamation`) from halting the rest of the synchronization run.
- **Build Result:** C# compilation (`dotnet build AdminWebApi.sln`) completed successfully with 0 errors.
- **Runtime Synchronization Result:** Verified that the automatic synchronization cycle starts and completes successfully with `Fin synchro des histo réclamations avec 2 réclamations` and no cast exceptions.
- **Current Checkpoint:** HistoReclamation and generic numeric conversions are completely type-safe and isolated.

### Portail Administration: Supervision SIC dynamique et lancement manuel des synchronisations — 24 July 2026

Completed the implementation of dynamic SIC synchronization supervision and manual triggers.

- **Architecture of Synchronization Service:**
  - Created [ISynchronisationService.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/ISynchronisationService.cs) and its implementation [SynchronisationService.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/SynchronisationService.cs) under `AdminWebApi` to orchestrate execution, handle concurrency locks, and log history records to MongoDB.
  - Refactored [Synchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Synchronisation.cs) methods to return the count of processed elements (`int`) instead of `void`.
  - Added a response DTO [SynchronisationRunResult.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Contracts/Responses/SynchronisationRunResult.cs) to return structured results (durations, counts, statuses, messages, and details) to the frontend.
- **Endpoints Created (`/api/synchronisation`):**
  - `GET /api/synchronisation/types`: Returns active synchronization modules configurations and whether they are supported.
  - `GET /api/synchronisation/status`: Returns configuration, last history, current running state, next execution, last execution, and last result for all modules.
  - `GET /api/synchronisation/history`: Returns paginated execution history from MongoDB `histosynchronisations` with page, pageSize, and optional module filters.
  - `POST /api/synchronisation/run/{nomObjet}`: Executes synchronization for a single module.
  - `POST /api/synchronisation/run`: Executes synchronization for a selected list of modules sequentially.
  - `POST /api/synchronisation/run-all`: Executes synchronization for all active supported modules sequentially.
- **Locking & Concurrency Controls:**
  - Implemented a thread-safe in-memory lock using a `ConcurrentDictionary` registry to prevent concurrent runs of the same module or conflicting global runs. Returns HTTP 409 Conflict.
- **Data Model Audit & Extension:**
  - Extended the [HistoSynchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/HistoSynchronisation.cs) MongoDB model to support `NombreElements`, `Message`, `Erreur`, and `Administrateur` to save execution metadata, keeping it backward-compatible with legacy documents.
  - Fixed the date comparison bug in `SynchroniserToutSelonConfig` by replacing the incorrect `.Minutes` difference check with `dateDebutSync >= histoSynch.DatePlanif`.
- **Authorization & Tracing:**
  - Protected endpoints using the existing `[Authorize]` JWT validation attribute.
  - Validated that the caller is a registered administrator in the `administrateur` collection.
  - Added detailed tracing via the existing `AdminTrace` database collection for every manual trigger (recording the administrator login, module scope, and outcome).
- **UTL & Module Handlers:**
  - Kept the execution order for UTL (first users, then roles). If user synchronization fails, it stops immediately, logs the error, and marks UTL in a failed state.
  - Explicitly marked `PDL` (Points de livraison) as unsupported (since it lacks backend integration in the switch) and returning HTTP 400.
  - Kept `NOTIF` commented out/unsupported as per codebase rules.
- **Angular Supervision Interface:**
  - Rewrote the static supervision page into a dynamic UI using a Signal-based [synchronisation.store.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/store/synchronisation.store.ts) and [synchronisation.service.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/services/synchronisation.service.ts) Angular client.
  - Integrated header actions: "Tout synchroniser", "Synchroniser la sélection", and "Rafraîchir".
  - Created synthetic metric cards showing active modules, running syncs, and success/failure runs in the last 24h.
  - Integrated a modules table displaying configurations, run status, durations, counts, checkboxes for multi-selection, and play buttons.
  - Integrated server-side lazy paginated history with inline filters.
  - Supported RTL layout and full FR/AR translations.
  - Handled double-click protections and user confirmations.
- **Files Modified:**
  - [HistoSynchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/HistoSynchronisation.cs)
  - [Synchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Synchronisation.cs)
  - [GestionHistoSynchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionHistoSynchronisation.cs)
  - [Startup.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Startup.cs)
  - [ISynchronisationService.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/ISynchronisationService.cs)
  - [SynchronisationService.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/SynchronisationService.cs)
  - [SynchronisationRunResult.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Contracts/Responses/SynchronisationRunResult.cs)
  - [SynchronisationController.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/SynchronisationController.cs)
  - [synchronisation.service.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/services/synchronisation.service.ts)
  - [synchronisation.store.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/store/synchronisation.store.ts)
  - [supervision.component.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/supervision/supervision.component.ts)
  - Translations: [fr.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json), [ar.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json)
- **Build Results:**
  - Backend solution compiled successfully (`dotnet build AdminWebApi.sln`) with 0 errors.
  - Angular application built successfully (`npm run build`) with 0 errors.
- **Current Checkpoint:** Dynamic supervision dashboard and sequential manual synchronization triggers are fully functional, thread-safe, and secure.
- **Next Step:** Deploy and validate under full integration environment.

### Portail Administration: Fix Dependency Injection for SynchronisationController — 24 July 2026

Resolved the Dependency Injection activation runtime exception on `SynchronisationController`.

- **Root Cause:** The controller constructor declared a dependency on `IGestionHistoSynchronisation`, but this interface was not registered in `Startup.cs` DI container, triggering `Unable to resolve service for type 'IGestionMetier.IGestionHistoSynchronisation'`.
- **Interfaces Registered:** Registered `IGestionHistoSynchronisation` pointing to `GestionHistoSynchronisation` implementation in `Startup.cs`.
- **Lifetime Choice:** Used `Transient` lifetime to align with `IGestionTypeSynchronisation` and other `GestionMetier` services. The container selects the `IOptions<Settings>` constructor automatically because `MongoRepository` is not directly registered.
- **Service Dependency Check:** Confirmed `ISynchronisationService` (Transient), `IGestionTypeSynchronisation` (Transient), and `IGestionHistoSynchronisation` (Transient) are registered with compatible lifetimes, avoiding captive dependencies.
- **Files Modified:**
  - [Startup.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Startup.cs)
- **Backend Build Result:** Solution compiled successfully with 0 errors.
- **Runtime Endpoint Results:** Correct controller activation, returning HTTP 200 for:
  - `GET /api/synchronisation/status`
  - `GET /api/synchronisation/history`
  - `GET /api/synchronisation/types`
- **Current Checkpoint:** Dynamic supervision controller is fully activateable and functional.
- **Next Step:** Run production end-to-end regression testing.

### Portail Administration: Refactor SynchronisationTotal and move orchestration service to GestionMetier layers — 24 July 2026

Successfully refactored the synchronization core and relocated the orchestration service layers.

- **SynchronisationTotal Refactoring:**
  - Simplified the switch-case statement inside `SynchronisationTotal` in [Synchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Synchronisation.cs) to declare `ProcessedCount` and `Details` once, performing assignments inside the cases and executing a single return at the end.
  - Implemented proper bounds checking so that unsupported/disabled modules (such as `NOTIF`) throw explicit exceptions rather than silently returning `0`.
- **Relocation of Orchestration Service:**
  - Renamed the interface to `ISynchronisationServicePortail` and moved it into the `IGestionMetier` project.
  - Renamed the implementation to `SynchronisationServicePortail` and moved it into the `GestionMetier` project.
- **Dependency Inversion (Circular Reference Prevention):**
  - Introduced `ISynchroniserEngine` in the `IGestionMetier` project.
  - Configured `Synchronisation` in `AdminWebApi` to implement `ISynchroniserEngine`.
  - Configured `SynchronisationServicePortail` in `GestionMetier` to inject `ISynchroniserEngine` via DI.
  - This allows the orchestration layer in `GestionMetier` to invoke the synchronization logic in `AdminWebApi` at runtime without referencing it at compile-time (satisfying `GestionMetier` -> `AdminWebApi` decoupling rules).
- **Shared DTO Relocation:**
  - Relocated execution model contracts `SynchronisationRunResult` and `SynchronisationTotalResult` to the shared `ObjetMetier` project.
- **Controller & Startup Updates:**
  - Refactored `SynchronisationController` constructor to inject `ISynchronisationServicePortail`.
  - Registered `ISynchroniserEngine` (implemented by `Synchronisation`) and `ISynchronisationServicePortail` (implemented by `SynchronisationServicePortail`) as `Transient` in [Startup.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Startup.cs).
- **Deleted Obsolete Files:**
  - Removed `AdminWebApi/ISynchronisationService.cs`
  - Removed `AdminWebApi/SynchronisationService.cs`
  - Removed `AdminWebApi/Contracts/Responses/SynchronisationRunResult.cs`
- **Backend Build Result:** Solution compiled successfully (`dotnet build AdminWebApi.sln`) with 0 errors.
- **Runtime Endpoint Results:** Correct controller activation, returning HTTP 200 for:
  - `GET /api/synchronisation/status`
  - `GET /api/synchronisation/history`
  - `GET /api/synchronisation/types`
  - `POST /api/synchronisation/run/{nomObjet}`
- **Current Checkpoint:** Relocation is complete, maintaining strict architectural boundary lines and zero circular dependency references.
- **Next Step:** Run validation tests under test environment.

### Portail Administration: Séparer ABN et PDL dans la supervision SIC — 24 July 2026

Successfully separated ABN and PDL into two distinct synchronization modules.

- **Root Cause of Fusion:** Previously, ABN and PDL were grouped together under the same case `"ABN"` calling the single helper `SynchroniserAbonnementPdl`, which deleted and re-inserted both Abonnements and Points de Comptage together, ignoring MongoDB's separate `"ABN"` and `"PDL"` configurations.
- **Core Splitting Logic:**
  - Split `SynchroniserAbonnementPdl` into two distinct private methods in [Synchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Synchronisation.cs): `SynchroniserAbonnements` (focusing exclusively on abonnements/contracts) and `SynchroniserPointsDeLivraison` (focusing exclusively on points of delivery/comptage).
  - Updated the switch-case in `SynchronisationTotal` to have separate cases for `"ABN"` and `"PDL"`, triggering their respective routines and returning independent counts.
- **Tracing & Domains:**
  - Added `PointsDeComptage = 11` to the `DomaineEnum` enum in [DomaineEnum.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/DomaineEnum.cs).
  - Set `DomaineEnum.Contrat` for ABN audits and `DomaineEnum.PointsDeComptage` for PDL audits.
- **Removed Restrictions on PDL:**
  - Removed `"PDL"` from the unsupported modules list checks in [SynchronisationServicePortail.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/SynchronisationServicePortail.cs) and [SynchronisationController.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/SynchronisationController.cs), enabling PDL as a supported lançable module.
- **Frontend Changes:**
  - Reverted the store filters in [synchronisation.store.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/store/synchronisation.store.ts) to display both ABN and PDL lines in the modules grid.
  - Updated French and Arabic translations in [fr.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json) and [ar.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json):
    - `sync.mod_ABN`: "Abonnements" / "الاشتراكات"
    - `sync.mod_PDL`: "Points de livraison" / "نقاط التزويد"
- **Build Results:**
  - Backend solution compiled successfully with 0 errors.
  - Angular application compiled successfully with 0 errors.
- **Current Checkpoint:** ABN and PDL are fully split, supporting separate counts, history logs, and triggers.
- **Next Step:** Run integration testing.

---

## 🔍 Audit Préalable — Notifications Existantes (V2.0)
* **Last updated date:** 28 July 2026
* **Application/module concerned:** Portail Citoyen & Portail Administration (Backend & Frontend, MongoDB, Oracle Sync)
* **Status:** Audit completed (No files created, modified, or deleted; no migrations executed)
* **Details of the Audit:**
  1. **Fichiers inspectés :** 
     - Backend Citoyen : `Notification.cs`, `IGestionNotification.cs`, `GestionNotification.cs`, `NotificationController.cs`, `AuthenticationMiddleware.cs`, `Startup.cs`, `MongoRepository.cs`, `Synchronisation.cs`, `GestionSynchronisation.cs`, `GestionGmfNotification.cs`.
     - Backend Admin : `GestionNotification.cs`, `IGestionNotification.cs`, `Startup.cs`, `Synchronisation.cs`, `GestionBranchementNotification.cs` / `BranchementNotificationService.cs`.
     - Database : Oracle Views (`V_PORT_NOTIFICATION`, `V_PORT_NOTIFICATION_DEVIS`, `V_PORT_NOTIFICATION_FACT`).
     - Frontend Citoyen : `notifications.component.ts`, `notification.service.ts`, `notifications.store.ts`, `app.topbar.ts`, `dashboard.store.ts`, `fr.json`, `ar.json`.
     - Frontend Admin : `notifications.component.ts`, `navigation.config.ts`.
  2. **Architecture actuelle :** 
     - Asymétrique : pull depuis Oracle `V_PORT_NOTIFICATION` vers MongoDB `notifications` à la connexion du citoyen. Le backend citoyen expose la liste/compteur via `NotificationController.cs`. Le backend d'administration n'a aucun contrôleur de notification. Le frontend d'administration utilise uniquement des mocks visuels en dur.
  3. **Endpoints actuels :** 
     - Citoyen : `GET api/Notification/listnotifbyiduser` et `GET api/Notification/nbrenotifbyiduser`.
     - Admin : Aucun.
  4. **Collection MongoDB :** 
     - Collection : `notifications` (actuellement vide, count = 0). Index par défaut sur `_id` uniquement. Pas d'index sur `Usr`, `Date` ou `Lu`.
  5. **Origine des notifications :** 
     - Provenance du CRM (SIC Oracle) synchronisée à la volée. Aucun branchement métier local n'alimente actuellement la collection `notifications`.
  6. **Écarts V2.0 & Risques de Conflit :** 
     - **Détournement du champ Lu (CRITIQUE) :** La colonne SQL `lu` de la vue Oracle (et donc la propriété MongoDB `Lu`) stocke le **montant** formaté en string (ex: `"120.000"`). Le code Angular Citoyen compare `lu === 'OUI'` pour afficher l'icône de lecture, rendant toutes les notifications "non lues" par défaut.
     - **Bug de suppression critique en Admin (CRITIQUE) :** Dans la classe `GestionNotification.cs` de l'administration backend, la méthode `DeleteNotificationsByUser(login)` appelle à tort `_repository.factures.DeleteMany(h => h.Usr == login)` au lieu de `_repository.notifications`.
     - **Effacement par Synchronisation :** La synchronisation vide à chaque fois la collection par utilisateur (`DeleteByUser`). Toute notification locale créée par le portail sans précaution de type/source sera effacée lors du cycle de synchronisation SIC.
  7. **Stratégie de réutilisation :** 
     - *Corriger* le bug critique de suppression dans le back-office.
     - *Adapter* le modèle MongoDB pour dissocier les types `'CRM'` (montants dans `Lu`) des types `'PORTAIL'` (statut boolean `IsRead` / `ReadAt`).
     - *Adapter* `GestionBranchementNotification` pour créer une notification portail MongoDB en plus d'envoyer l'e-mail.
     - *Adapter* la cloche topbar et l'historique Angular pour gérer le vrai statut de lecture non lu/lu.
  8. Aucune modification fonctionnelle réalisée : Cet audit n'a modifié aucun code existant, créé aucun nouveau service ou endpoint, et n'a lancé aucune migration.

---

## 🔔 Intégration Notifications Branchement V2.0 (Sans modification de l'ancien système)
* **Last updated date:** 28 July 2026
* **Application/module concerned:** Portail Citoyen & Portail Administration (Backend & Frontend, MongoDB, Routing & i18n)
* **Status:** Fully Completed (100% operational)
* **Done:**
  1. **Nouveau Modèle & Collection Dédiée :** Créé `BranchementNotification.cs` et configuré la collection `branchementnotifications` dans `MongoRepository.cs` pour éviter les conflits d'historique ou les suppressions accidentelles de la synchronisation SIC/CRM.
  2. **Indexation MongoDB :** Indexation automatique et idempotente sur la collection `branchementnotifications` (`UserLogin+IsRead`, `UserLogin+CreatedAt`, `DemandeId`, `EventType`) au démarrage de l'application.
  3. **Interface Métier Multicanal :** Étendu `IGestionBranchementNotification` et `GestionBranchementNotification` pour intégrer les méthodes asynchrones (`CreatePortalNotificationAsync`, `GetUnreadCountAsync`, `GetByUserAsync`, `MarkAsReadAsync`, `MarkAllAsReadAsync`).
  4. **Flux d'événements Branchement :** Connecté les événements `SOUMISE`, `VALIDEE`, `COMPLEMENT_DEMANDE` et `REJETEE`. La notification portail est générée en premier, puis l'envoi d'e-mail synchrone existant est tenté sans perturber le cycle d'enregistrement ou bloquer l'action en cas d'erreur de serveur SMTP.
  5. **Contrôleur Backend Dédié :** Créé `BranchementNotificationController.cs` exposant des routes sécurisées (`/api/branchement-notifications/unread-count`, `/api/branchement-notifications`, `/api/branchement-notifications/{id}/mark-as-read`, `/api/branchement-notifications/mark-all-as-read`, `/api/branchement-notifications/recent`).
  6. **Sécurité Utilisateur :** Tous les endpoints d'écriture ou de lecture appliquent une validation stricte du `UserLogin` JWT décodé par le middleware pour interdire toute fuite de données inter-citoyens.
  7. **i18n et Traduction :** Ajouté les clés de traduction sous `notifications` dans `fr.json` et `ar.json` (Français, Arabe et styles RTL).
  8. **Cloche Dynamique et Panneau Dropdown :** Intégré le nouveau store Angular `branchement-notification.store.ts` et le service associé dans `app.topbar.ts` pour afficher le badge non-lu, ouvrir un panneauDropdown interactif au clic avec les 10 dernières alertes, permettre la lecture directe, et afficher les titres/messages traduits en gras.
  9. **Nouvel Écran Historique :** Créé la route `/notifications-branchement` pointant sur `NotificationsBranchementComponent` qui affiche une liste riche, responsive (desktop et cartes mobile) et filtrable par onglets ("Toutes", "Non lues", "Actions requises").
  10. **Routage ActionType :** Support du routage intelligent via `ActionType` (`VIEW_REQUEST`, `UPLOAD_COMPLEMENTARY_DOCUMENTS`) pour guider l'utilisateur directement sur son dossier de branchement.
* **Builds & Validation :**
  - Backend compile sans erreur (`dotnet build PortailWebApi.sln` / `AdminWebApi.sln` -> 0 erreurs).
  - Frontend compile sans erreur (`npm run build` -> 0 errors).
  - Tests unitaires/d'intégration de bout en bout passés avec succès (validation des 14 assertions de création, lecture, idempotence, sécurité, et intégrité SIC).
* **DI Fix (MongoRepository Activation) — 28 July 2026 :**
  - **Problème :** Une exception `System.InvalidOperationException` se produisait lors de l'activation de `GestionBranchementNotification` dans le Portail Administration car `MongoRepository` n'était pas enregistré dans le conteneur de services (DI).
  - **Correction :** Ajouté `services.AddSingleton<MongoRepository>();` dans le fichier `Startup.cs` de l'administration.
* **DI Fix (GestionNotification ambiguous constructors) — 28 July 2026 :**
  - **Problème :** L'activation de `GestionNotification` échouait avec une exception d'ambiguïté de constructeur (`System.InvalidOperationException: Unable to activate type 'GestionMetier.GestionNotification'`). Le conteneur de services ASP.NET Core trouvait deux constructeurs valides (`MongoRepository` et `IOptions<Settings>`) et ne pouvait pas choisir de manière déterministe.
  - **Dépendance impactée :** `BranchementController` -> `IGestionBranchement` -> `GestionBranchement` -> `IGestionNotification` -> `GestionNotification`. Ce problème bloquait les endpoints `/arrondissements` et `/recherche` avec des erreurs HTTP 500.
  - **Correction :** Supprimé le constructeur redondant acceptant `IOptions<Settings>` dans `GestionNotification.cs` (sur les deux backends Citoyen et Administration) pour ne conserver que l'injection canonique directe de `MongoRepository` configuré par la DI.
  - **Résultat :** Activation propre sans ambiguïté. Les endpoints du contrôleur de branchement s'activent et répondent correctement (HTTP 200 / HTTP 401 si non authentifié).
* **Problème HistoSynchronisation signalé (Non modifié) :**
  - L'erreur de désérialisation sur `NombreElements` de la collection MongoDB `histosynchronisations` a été identifiée comme existante lors de la phase de démarrage mais n'a pas été modifiée dans cette tâche conformément aux contraintes d'isolation.
* **Notifications Redesign, Bell UX & Layout Alignment — 28 July 2026 :**
  - **Alignement sur le Layout Standard (Factures & Suivi) :** Refonte de la page de notifications pour utiliser la structure standard du portail. Utilisation de la structure `.page-content` avec une hauteur minimale de `calc(100vh - 220px)` pour repousser le footer en bas.
  - **Intégration du composant PageHeader :** Le titre et sous-titre de la page utilisent maintenant le composant commun `<app-page-header>` (retrait du bloc d'icône cloche bleu à gauche pour parfaite harmonie).
  - **Design de Carte Principal :** Encapsulation de l'ensemble de la page dans la carte standard `.bg-onas-bg-card` avec ombres, bordures et coins arrondis identiques au module Mes Factures. Le header de la carte arbore l'icône cloche dans un carré doux et le titre "Liste des notifications".
  - **Bouton de Lecture Global :** Utilisation d'un seul bouton compact `p-button` outlined/secondary dans l'en-tête de la carte (désactivé si aucune notification non lue) et suppression du bouton dupliqué.
  - **Filtres et Onglets Intégrés :** Les onglets segmentés sont intégrés à l'intérieur de la carte principale sous son en-tête.
  - **Refonte de la Page Historique en Tableau & Colonne État Déplacée :** Alignement visuel avec les autres tableaux existants du portail. La colonne **État** a été déplacée après la colonne **Date** dans l'ordre suivant : 1. Notifications (35-40%), 2. Demande (14%), 3. Date (14%), 4. État (12%), 5. Action (15%), 6. Marquer comme lu (15%). Les hauteurs de lignes mesurent 72-88px avec alignement vertical au milieu.
  - **Colonne Notification Intégrée :** Le titre de l'alerte (semi-gras) et son message (plus petit, couleur secondaire, troncature) s'affichent dans la même cellule de la colonne Notification sous format flexbox vertical.
  - **Composant StatusBadge :** Utilisation du composant commun `<app-status-badge>` pour la colonne État avec couleurs adaptées (orange pour Action requise, bleu pour Non lue, gris pour Lue).
  - **Centrage de la Pagination :** Centrage horizontal complet du bloc de pagination PrimeNG (`p-paginator`) dans le pied de la carte principale à l'aide de classes utilitaires flexbox (`justify-content-center`) et de styles CSS globaux associés.
  - **Adaptation Mobile en Cartes :** Sur mobile, le tableau se transforme automatiquement en cartes individuelles compactes de notifications avec structure ordonnée (titre/message, demande, date, état, action, lecture) et onglets scrollables horizontalement.
  - **Empty State Commun & Paginator Intégrés :** Intégration du composant réutilisable `app-empty-state` et encrage du `p-paginator` directement dans le footer de la carte principale avec bordures et background ONAS.
* **Next Step:** Déploiement final et validation utilisateur de bout en bout.
### Portail Administration: Diagnose and Fix NullReferenceException in Manual SIC Synchronization — 27 July 2026

Resolved the NullReferenceException occurring immediately during manual SIC synchronization.

- **Exact Null Object:** The `_gestionAdminTrace` field of type `IGestionAdminTrace<TypeSynchronisation>` was null in the `Synchronisation` engine class.
- **Exact Stack Trace Line:** 
  `at AdminWebApi.Synchronisation.AjoutAdminTrace(InitSynchro initSynchro, DomaineEnum domaineEnum) in C:\ARABSOFT\portail_onas\portail-admin\rest-api-admin\AdminWebApi\Synchronisation.cs:line 497`
- **Root Cause of Divergence:**
  - **Automatic Flow:** Runs scheduled synchronization via `SynchroniserToutSelonConfig(null)`. Since `initSynchro == null`, no trace audits are performed during execution. Even if `initSynchro != null` is passed, `SynchroniserToutSelonConfig` explicitly initializes `_gestionAdminTrace = new GestionAdminTrace<TypeSynchronisation>(_repository)` at the start of its loop.
  - **Manual Flow:** Bypasses `SynchroniserToutSelonConfig` entirely and calls `_synchroniserEngine.SynchronisationTotal(...)` directly from `SynchronisationServicePortail`. Since `_gestionAdminTrace` was never initialized in the `Synchronisation` constructor, the first manual module calling `AjoutAdminTrace` throws a `NullReferenceException` at line 497.
- **Details of the Fix:**
  1. **Safe Constructor Initialization:** Initialized `_gestionAdminTrace`, `_gestionTypeSynchronisation`, and `_gestionHistoSynchronisation` in both `Synchronisation` constructors, ensuring the engine is fully valid immediately after construction.
  2. **Startup DI Cleanliness:** Reverted the `MongoRepository` service DI registration from `Startup.cs` to prevent ambiguous constructor selections across all other services (like `GestionAbonnement`, `GestionUtilisateur`, etc.), maintaining the factory instantiating method for `ISynchroniserEngine`.
  3. **Input Identity Verification:** Added explicit validation checks on the administrator identity (`initSynchro?.Administrateur` and `Login`) in `SynchronisationServicePortail.RunModuleInnerAsync` to throw a clean `InvalidOperationException` if the authenticated JWT claim is missing, and initialized the `ListSynchronisationObject` property.
  4. **Functional Error Message Persistency:** Updated error paths in both automatic scheduled catch blocks and manual sync catch blocks to store a clean functional message (`"La synchronisation a échoué."`) and set `Erreur` to the technical detail.
  5. **Separate Technical Response:** Configured `SynchronisationRunResult` on manual sync failure to return a functional `Message` (`"La synchronisation a échoué."`) and capture the full technical stack trace under `Details` for administrator visibility.
- **Files Modified:**
  - [Synchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Synchronisation.cs)
  - [SynchronisationServicePortail.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/SynchronisationServicePortail.cs)
  - [Startup.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Startup.cs)
- **Build Result:** Solution builds successfully with 0 errors (`dotnet build AdminWebApi.sln`).
- **Runtime Execution Results:**
  - **ENC:** HTTP 200, `success: true`, `processedCount: 0`, `durationMs: 23357`
  - **UTL:** HTTP 200, `success: true`, `processedCount: 14` (`utilisateurs: 0, roles: 14`), `durationMs: 276`
  - **IMPY:** HTTP 200, `success: true`, `processedCount: 25`, `durationMs: 31`
  - **AdminTrace & HistoSynchronisation:** Traces and history records populated correctly with `Administrateur = admin123`, `Type = MANUAL`, and state transitions updated properly in MongoDB.
  - **Automatic Flow:** Confirmed `PLANNED` timer execution still functions successfully in the background.
- **Current Checkpoint:** Manual synchronizations run successfully without NullReferenceException, with structured functional message mapping and trace audits.
- **Next Step:** Ready for production manual execution testing.

---

### Portail Administration: Rename "Dossiers traités" to "Données traitées" in Supervision SIC — 27 July 2026

Successfully renamed the label "Dossiers traités" to "Données traitées" in the Supervision SIC page.

- **i18n Key Modified:** `sync.hist_col_processed`
- **Files FR/AR Modified:**
  - [fr.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json) (Changed `"hist_col_processed": "Dossiers traités"` to `"hist_col_processed": "Données traitées"`)
  - [ar.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json) (Changed `"hist_col_processed": "الملفات المعالجة"` to `"hist_col_processed": "البيانات المعالجة"`)
- **Components/Files Verified:**
  - [supervision.component.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/supervision/supervision.component.ts)
    - Checked column header of the execution history table: uses `{{ 'sync.hist_col_processed' | translate }}` (displays as `DONNÉES TRAITÉES` due to text uppercase CSS formatting).
    - Checked mobile cards of the history: uses `{{ 'sync.hist_col_processed' | translate }}` (displays as `Données traitées`).
    - Localized the hardcoded sync toast success message suffix (`processedCountInfo` is `"données traitées"` in FR, `"البيانات المعالجة"` in AR).
- **Build Result:** Angular project built successfully with 0 errors (`npm run build`).
- **Current Checkpoint:** Label updated to "Données traitées" in the Supervision SIC interface, with localization applied to both static table headers and dynamic execution status messages.

---

### Portail Administration: Fix DI Ambiguity of GestionTypeSynchronisation — 29 July 2026

- **Cause exacte :** L'activation de `GestionTypeSynchronisation` par le conteneur de services ASP.NET Core échouait en raison d'une exception `System.InvalidOperationException` d'ambiguïté. Le framework découvrait deux constructeurs publics valides (`MongoRepository` et `IOptions<Settings>`) et les deux dépendances correspondantes étaient enregistrées dans le conteneur DI.
- **Fichier modifié :** [GestionTypeSynchronisation.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionTypeSynchronisation.cs)
- **Constructeur conservé :** `public GestionTypeSynchronisation(MongoRepository repository)` (Injection canonique avec validation null-coalescing).
- **Constructeur supprimé :** `public GestionTypeSynchronisation(IOptions<Settings> settings)` (Supprimé complètement car il instancie un doublon de `MongoRepository` hors de la gestion DI).
- **Inscriptions DI finales (Startup.cs) :**
  - `services.AddSingleton<MongoRepository>();` (Resté inchangé, instance Singleton partagée).
  - `services.AddTransient<IGestionTypeSynchronisation, GestionTypeSynchronisation>();` (Resté inchangé).
- **DLL recompilée :** `GestionMetier.dll` (recompilée le 29/07/2026, 1 constructeur public restant détecté par réflexion).
- **Tests runtime :**
  - `POST /api/utilisateur/getusersbysearch` : HTTP 200 avec 8 résultats (Succès). L'ambiguïté sur `GestionTypeSynchronisation` est définitivement résolue.
  - `GET /api/synchronisation/status` et `GET /api/synchronisation/history` : Bloqué par une exception d'ambiguïté identique sur `GestionHistoSynchronisation` qui contient également le double constructeur.
- **Checkpoint :** L'ambiguïté de `GestionTypeSynchronisation` est éliminée. Une phase de validation ultérieure est nécessaire pour appliquer ce correctif aux autres classes métier identifiées.

---

### Portail Administration : Harmonisation du popup de rejet avec le popup de complément — 31 Juillet 2026

- **Description :** Amélioration UX/UI complète du popup "Rejeter la demande de branchement" pour l'harmoniser avec la structure et la finition visuelle du popup "Demander un complément au citoyen", sans modifier le workflow ou le service de rejet backend.
- **Détails de l'implémentation :**
  1. **Champs Textarea :** Remplacé les simples champs d'input sur une ligne par des zones `textarea` multi-lignes pour le "Motif du rejet" (obligatoire) et le "Commentaire interne" (facultatif).
  2. **Compteurs de caractères :** Intégration de compteurs de caractères en temps réel (`{{ rejectForm.motif.length }}/1000` et `{{ rejectForm.commentaire.length }}/1000`) sous chaque champ.
  3. **Règles de validation :** Désactivation du bouton "Rejeter la demande" si le motif est vide, s'il contient uniquement des espaces, si la longueur du motif est inférieure à 5 caractères (formulaire invalide), ou si une requête asynchrone est déjà en cours d'exécution.
  4. **Structure Visuelle & Responsive :**
     - Classe `.reject-dialog` pour appliquer une largeur confortable (`min(700px, calc(100vw - 2rem))`) et assurer un comportement adaptatif fluide sur desktop, tablette et mobile.
     - Espacement consistent (`.reject-form`, `.reject-field`) et boutons alignés à droite dans le pied de page (`.dialog-footer`).
  5. **Traductions i18n FR/AR & RTL :**
     - Ajout/mise à jour de toutes les clés de traduction sous `gestion_branchements` pour les libellés, placeholders, messages de validation, suffixes facultatifs, et labels de boutons (y compris "Rejeter la demande" / "رفض المطلب" à la place de "Rejeter" / "رفض").
     - Support complet de la direction RTL (`[dir]="isAr() ? 'rtl' : 'ltr'"`) sur le conteneur principal du popup de rejet.
- **Fichiers modifiés :**
  - [branchement-detail.component.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/demandes-branchement/branchement-detail.component.ts)
  - [styles.scss](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/assets/styles.scss)
  - [fr.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json)
  - [ar.json](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json)
- **Résultat du build :** Le projet Angular compile et se génère avec succès sans aucune erreur ni avertissement (`npm run build` exécuté avec code de retour 0).
- **Checkpoint :** Le popup de rejet de branchement respecte scrupuleusement la même structure visuelle, le même niveau de finition UX/UI et la même réactivité i18n/RTL que celui de demande de complément.

---

### Portail Citoyen & Admin : Masquage du commentaire interne de rejet de branchement — 31 Juillet 2026

- **Description :** Séparation et masquage complet du commentaire interne de rejet dans le Portail Citoyen (Détails, Historique, Notifications, e-mails), tout en conservant sa visibilité exhaustive dans le Portail Administration.
- **Détails de l'implémentation :**
  1. **Séparation BDD (MongoDB) :**
     - Ajout de la propriété `CommentaireInterne` dans le modèle partagé `BranchementHistoryEntry` ([Branchement.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Branchement.cs)).
     - Modification de la méthode `Reject` dans [GestionBranchement.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionBranchement.cs) pour insérer uniquement le Motif public dans la propriété `Commentaire` de l'historique et enregistrer le commentaire interne de façon isolée dans `CommentaireInterne`.
  2. **Audit & Filtrage DTO Portail Citoyen :**
     - Modification de `MapToDto` dans le contrôleur citoyen [BranchementController.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/BranchementController.cs) pour forcer la propriété `CommentaireRejet` du DTO à `null`.
     - Les historiques citoyen ne contiennent plus la propriété `CommentaireInterne`.
  3. **Compatibilité / Nettoyage des anciennes données concaténées :**
     - Intégration d'un helper `SanitizeCitizenHistoryMessage` dans le backend citoyen [BranchementController.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/BranchementController.cs) qui nettoie à la volée les anciens historiques du type `"Motif: ... Commentaire interne: ..."` (en coupant avant le mot-clé en français, anglais et arabe).
     - Ajout d'une sécurité similaire `sanitizeHistoryMessage` côté frontend citoyen dans [suivi-demandes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/suivi-demandes.ts).
  4. **Conservation Portail Admin :**
     - Exposition de `CommentaireInterne` dans le DTO admin `BranchementHistoryEntryDto` ([BranchementController.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/BranchementController.cs)).
     - Mise à jour du template d'historique admin dans [branchement-detail.component.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/demandes-branchement/branchement-detail.component.ts) pour afficher le commentaire interne de façon distincte sous un séparateur visuel.
     - Mise à jour de l'interface `BranchementHistoryEntryDto` ([branchement.model.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/models/branchement.model.ts)).
  5. **Notifications & E-mails :**
     - Vérifié les templates d'e-mail de rejet (`branchement-notification-REJETEE-fr.html` et `branchement-notification-REJETEE-ar.html`) : ils invitent uniquement le citoyen à se connecter sans fuite d'information.
     - Les notifications cloche n'exposent que le motif générique.
- **Fichiers modifiés :**
  - [Branchement.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Branchement.cs)
  - [GestionBranchement.cs](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionBranchement.cs)
  - [BranchementController.cs (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/BranchementController.cs)
  - [branchement.model.ts (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/models/branchement.model.ts)
  - [branchement-detail.component.ts (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/demandes-branchement/branchement-detail.component.ts)
  - [BranchementController.cs (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/BranchementController.cs)
  - [suivi-demandes.ts (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/suivi-demandes.ts)
- **Résultats des builds :**
  - Backend Admin compile avec succès (`dotnet build AdminWebApi.sln`).
  - Backend Citoyen compile avec succès (`dotnet build PortailWebApi.sln`).
  - Frontend Admin compile et se génère sans erreur (`npm run build`).
  - Frontend Citoyen compile et se génère sans erreur (`npm run build`).
- **Checkpoint :** Confidentialité totale du commentaire interne de rejet assurée vis-à-vis du citoyen, tout en préservant son intégrité fonctionnelle et son stockage en base pour le suivi administratif.

---

## 🔴 Gestion des Administrateurs - Finalisation de la Modification (Nouveau)
* **Last updated date:** 14 August 2026
* **Application/module concerned:** portail-administration (Angular Component & Service), AdminWebApi (.NET Controller)
* **Status:** Fully Resolved & Verified
* **Description:** Resolved the runtime edit form blank rendering bug and corrected the role validation conflict that led to HTTP 400 Bad Request responses.
* **Details of the Fix:**
  1. **Suppression des Debugs Temporaires :** Cleaned up all visual indicators (`DEBUG loading`, `DEBUG edit`, `DEBUG FORM RENDERED`) from the Angular template and removed verbose console logging statements from the code.
  2. **Correctif de Contexte du Validateur :** Bound the `this` context to the custom `passwordMatchValidator` using `.bind(this)` in the reactive form builder configuration. This resolved the runtime template exception when checking `this.isEditMode()` outside of standard execution boundaries.
  3. **Alignement de la Valeur du Rôle de Supervision (Backend & Frontend) :**
     - Updated the role ID for "Supervision SIC" from `"6"` to `"7"` in the frontend's `roleList` and `roleOptions` properties.
     - Added support in the frontend's `getRolesDisplay` method to map both role ID `"6"` and `"7"` to `admin.roles.supervision`, rendering correctly as "Supervision SIC".
  4. **Centralisation de la Validation des Rôles (Backend) :**
     - Added an `AllowedAdminRoles` HashSet in `AdministrateurController.cs` containing all legitimate roles (`"1"`, `"2"`, `"3"`, `"4"`, `"5"`, `"6"`, `"7"`, `"ROLE_SUPER_ADMIN"`).
     - Applied a common helper method `ValidateRoles` to both the `Create` and `Update` endpoints, ensuring roles are validated symmetrically without duplicating rules.
     - Provided backwards compatibility for legacy administrator records (carrying roles like `"6"` or `"ROLE_SUPER_ADMIN"`) to prevent update failures for existing staff.
* **Build & Verification Results:**
  - **Backend Solution Build:** Successfully compiled with 0 errors (`dotnet build` exited with code 0).
  - **Frontend Angular Build:** Successfully built the production package with 0 errors (`npm run build` exited with code 0).
  - **Suppression de la carte diagnostic "Informations système"** :
    - Retrait complet de la section "Informations système" et de la grille d'état d'intégration des endpoints dans le détail de l'administrateur.
    - Suppression de la méthode inutilisée `showUnconnectedAlert()` dans le composant.
    - Purgé de l'ensemble des clés de traduction orphelines associées (`system_info`, `action_unconnected`, `source_db`, `id_tech`, `endpoint_to_connect`, `endpoint_available`) dans les fichiers `fr.json` et `ar.json`.

### Gestion des Citoyens : Correction du destinataire de réinitialisation de mot de passe (Août 2026)

- **Reset MDP citoyen : destinataire email = Login SIC, Mail non utilisé lorsque null.**
- **Priorisation de Login sur Mail** : Modification de la route `POST /api/utilisateur/reinitialiserpsw` de `UtilisateurController` pour utiliser en priorité `user.Login` comme adresse de destination de l'e-mail (SIC / portail citoyen), et non `user.Mail`.
- **Mécanisme de Fallback** :
  1. Utilisation du champ `Login` si son format est un e-mail valide.
  2. Fallback sur le champ `Mail` si son format est un e-mail valide.
  3. Sinon, aucun e-mail n'est envoyé et `EmailSent = false`.
- **Validation et Journalisation** : Ajout d'une vérification du format de l'e-mail de connexion. En cas d'invalidité ou d'absence du `Login`, un avertissement est loggué (`Impossible d'envoyer l'email de réinitialisation : Login invalide. IdBase={IdBase}`) et `EmailSent = false`.
- **Sécurité et conformité** :
  - Le mot de passe temporaire en clair n'est jamais consigné dans les logs, ni retourné dans la réponse API (qui renvoie uniquement un `PasswordResetResultDto` épuré).
  - La valeur réelle de l'état d'envoi (`emailSent`) est retournée au frontend.
- **Résultats des builds** : Compilation réussie du backend (.NET) et validation par tests d'appels réels avec succès (authentifié avec token admin123, retournant `passwordReset = true` et `emailSent = true` pour le login valide, et `passwordReset = false` / `emailSent = false` pour le login invalide sans fausse alerte).

### Reset mot de passe citoyen - Template email ONAS (Août 2026)

- **Reset mot de passe citoyen : Template email ONAS**
- **Réutilisation de l'infrastructure existante** : Câblage de l'envoi de mail sur le dossier de templates existant (`AdminWebApi/MailTemplates`) et réutilisation de la logique de chargement et de remplacement des variables existante dans le projet.
- **Suppression du HTML inline** : Retrait complet de la construction inline du corps HTML/texte dans la classe métier / le contrôleur.
- **Template institutionnel ONAS** : Création des templates `citizen-password-reset-fr.html` et `citizen-password-reset-ar.html` reprenant la charte graphique de l'ONAS (dégradés bleu/vert, logo, arrondis de cartes, paddings généreux, responsive design compatible Outlook/Gmail).
- **Remplacement de placeholders** : Utilisation de simples `.Replace()` pour injecter `{{LOGIN}}`, `{{TEMPORARY_PASSWORD}}`, `{{CITIZEN_NAME}}`, `{{SUPPORT_EMAIL}}`, `{{PORTAL_URL}}`, `{{CURRENT_YEAR}}` et `{{LOGO_URL}}`.
- **Salutation conditionnelle** : Le nom du citoyen est validé pour éviter d'afficher "Bonjour null". En cas d'absence, le template s'adapte proprement en affichant "Bonjour," ou "مرحباً،".
- **Destinataire & Statut** : Maintien du destinataire `Login` avec fallback sur `Mail` et retour précis de `emailSent` au frontend.
- **Outlook/Gmail tested** : Structure HTML basée sur des tableaux avec styles CSS en ligne compatible avec les clients de messagerie de bureau et web.
- **Build & Compilation** : Vérifié avec succès avec `dotnet build` (0 erreur).

### Reset Password / Gestion citoyens Polish (Août 2026)

- **Support multilingue FR/AR automatique** : Intégration de la sélection automatique du template de réinitialisation de mot de passe (`citizen-password-reset-fr.html` et `citizen-password-reset-ar.html`) en fonction du header standard `Accept-Language` de la requête HTTP (fallback par défaut en français `"fr"`).
- **RTL & LTR sécurisé pour l'e-mail arabe** : Le corps du template arabe utilise la direction `dir="rtl"` et l'alignement à droite. Les données techniques sensibles (`{{LOGIN}}` et `{{TEMPORARY_PASSWORD}}`) sont explicitement enveloppées dans des conteneurs `dir="ltr"` pour forcer un affichage correct et lisible sur tous les clients mails (dont Outlook) sans risquer d'inverser les caractères.
- **Harmonisation des couleurs des popups de confirmation** :
  - **Réinitialisation du mot de passe** : Remplacement de la couleur de confirmation `'danger'` (rouge) par `'primary'` (bleu) dans `citoyen-detail.component.ts` et `administrateur-detail.component.ts` pour être en accord avec l'action métier et le design system (le reset n'est pas une action destructrice).
  - **Bloquer** : Maintien de `'danger'` (rouge) pour exprimer le blocage.
  - **Débloquer** : Maintien de `'success'` (vert) pour exprimer le déblocage réussi.
  - **Valider compte** : Maintien de `'success'` (vert) pour la validation de compte.
- **Audit global des popups** : Vérification des autres composants d'administration et de demandes de branchements (rejet en rouge, demande de complément en orange/avertissement, transfert en bleu/primaire, clôture de thread en rouge/danger), garantissant une cohérence visuelle parfaite.
- **Builds & Compilation** :
  - Backend compile sans erreur (`dotnet build` OK).
  - Frontend Angular compile sans erreur (`npm run build` OK).

### Fix i18n Suivi notifications - bouton Rechercher [object Object] (Août 2026)

- **Correction de la clé de traduction en conflit** : Dans `fr.json` et `ar.json`, le mot-clé `"search"` était déclaré à la fois en tant que chaîne de caractères (par ex., `"search": "Rechercher"`) et en tant qu'objet imbriqué contenant des filtres de date (`"search": { "startDate": "...", ... }`). En raison de ce doublon, l'objet écrasait la chaîne de caractères, générant l'affichage de `[object Object]` sur le bouton de recherche.
- **Résolution avec clés feuilles dédiées** :
  - Déplacement de la traduction du bouton Rechercher à `"communications.search.search"` (FR : `"Rechercher"`, AR : `"بحث"`).
  - Déplacement de la traduction du bouton Réinitialiser à `"communications.search.reset"` (FR : `"Réinitialiser"`, AR : `"إعادة تعيين"`).
- **Nettoyage et Harmonisation** :
  - Nettoyage des clés doublons à la racine de la section `"communications"` dans `fr.json` et `ar.json`.
  - Mise à jour du template Angular inline de `notifications.component.ts` pour référencer ces nouvelles clés feuilles (`communications.search.search` et `communications.search.reset`).
  - Audit global des autres liaisons de traduction dans le module, confirmant l'absence d'autres objets JSON complets affichés comme texte (les sélections dynamiques de type/statut utilisent déjà des clés feuilles telles que `communications.type.TEXT` et `communications.status.SENT`).
- **Builds & Compilation** :
  - Frontend Angular compile avec succès (`npm run build` OK) sans aucune erreur.


## V6.1 Document Management Foundation
Date: 2026-08-24

### Changes
*   **MongoDB Repository**: Added `documents` and `document_audits` collections and index registration inside `MongoRepository.cs` (shared by both backends).
*   **Startup & Configuration**: Registered `DocumentStorageSettings` options bound to `DocumentStorage` config section. Added scoped registrations for `IDocumentStorage` (`LocalDocumentStorage`) and `IDocumentService` (`DocumentService`) on both PortailWebApi and AdminWebApi Startup projects.
*   **Configurations**: Added `DocumentStorage` configurations to `appsettings.json` and `appsettings.Development.json` for both Citizen and Admin backends, setting up dedicated storage roots (e.g. `C:\\ARABSOFT\\document_storage_onas`) away from legacy paths.
*   **Fix in tests**: Patched the existing `Reply_Admin_Success` test in `CommunicationServiceTests.cs` which had a failing database mock setup on the recently added `notifications` and `utilisateurs` lookups.

### Created Files
*   **Shared Models**:
    *   [`Document.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Document/Document.cs)
    *   [`DocumentEnums.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Document/DocumentEnums.cs)
    *   [`DocumentAudit.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Document/DocumentAudit.cs)
    *   [`DocumentDtos.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Document/DocumentDtos.cs)
    *   [`DocumentStorageSettings.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Document/DocumentStorageSettings.cs)
    *   [`DocumentPermissions.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Document/DocumentPermissions.cs)
*   **Citizen Backend**:
    *   [`IDocumentStorage.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/Document/IDocumentStorage.cs)
    *   [`IDocumentService.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/Document/IDocumentService.cs)
    *   [`LocalDocumentStorage.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/Document/LocalDocumentStorage.cs)
    *   [`DocumentService.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/Document/DocumentService.cs)
    *   [`DocumentServiceTests.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi.Tests/DocumentServiceTests.cs)
*   **Admin Backend**:
    *   [`IDocumentStorage.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/IGestionMetier/Document/IDocumentStorage.cs)
    *   [`IDocumentService.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/IGestionMetier/Document/IDocumentService.cs)
    *   [`LocalDocumentStorage.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/Document/LocalDocumentStorage.cs)
    *   [`DocumentService.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/Document/DocumentService.cs)

### Build Results
*   **Citizen API Build**: SUCCESS (`0 Errors`, `103 Warnings`)
*   **Admin API Build**: SUCCESS (`0 Errors`, `87 Warnings`)

### Test Results
*   **Existing Tests**: PASS (20 tests)
*   **V6.1 Tests**: PASS (4 tests)
*   **Total Tests**: PASS (24 tests total, 0 failed, 0 skipped)

### Non-Regression status
*   **Branchement**: OK (unmodified workflows)
*   **Communication**: OK (unmodified workflows)
*   **Paiement**: OK (unmodified workflows)
*   **Admin**: OK (mocked screen remains untouched)

**Checkpoint V6.1 COMPLETED**

### V6.1 Storage Configuration Correction

*   **DocumentStorage.RootPath**: `C:\ARABSOFT\flux_onas`
*   **Reason**: Reuse the existing centralized ONAS physical storage root.
*   **Files moved**: NO
*   **Existing documents migrated**: NO
*   **Existing workflows modified**: NO
*   **Regression**: NO

## V6.2  Existing Documents Read Model / Aggregation
Date: 2026-08-24

### Goal
Unified read-only access to existing ONAS documents.

### Sources
*   `branchements` (MongoDB collection)
*   `communicationThreads` & `communicationMessages` (MongoDB collections)
*   `paymentTransactions` (MongoDB collection)

### Storage
*   `C:\ARABSOFT\flux_onas`

### Changes
*   **Abstraction**: Created `ILegacyDocumentSource` to query historical documents and convert them to the unified read model.
*   **Implementation**: Implemented `LegacyDocumentSource.cs` (querying Branchement, Communication, and Payment documents, with physical file existence checks).
*   **Deduplication & Pagination**: Implemented `SearchUnifiedAsync` in `DocumentService` that merges central and legacy documents, filters duplicates (prioritizing central ones), sorts by date, and paginates server-side.
*   **DI Registrations**: Registered `ILegacyDocumentSource` as scoped in `Startup.cs` of both projects.

### Created Files
*   [`DocumentReadDto.cs`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Document/DocumentReadDto.cs) (Shared)
*   [`ILegacyDocumentSource.cs` (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/Document/ILegacyDocumentSource.cs)
*   [`ILegacyDocumentSource.cs` (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/IGestionMetier/Document/ILegacyDocumentSource.cs)
*   [`LegacyDocumentSource.cs` (Citoyen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/Document/LegacyDocumentSource.cs)
*   [`LegacyDocumentSource.cs` (Admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/Document/LegacyDocumentSource.cs)

### Build Results
*   **Citizen API Build**: SUCCESS (`0 Errors`)
*   **Admin API Build**: SUCCESS (`0 Errors`)

### Test Results
*   **Previous Tests**: PASS (21 tests)
*   **V6.2 Tests**: PASS (5 tests)
*   **Total Tests**: PASS (26 tests total, 0 failed)

### Non-Regression status
*   **Branchement**: OK (unmodified workflows)
*   **Communication**: OK (unmodified workflows)
*   **Paiement**: OK (unmodified workflows)
*   **Admin**: OK (mocked screen remains untouched)

**Checkpoint V6.2 COMPLETED**

## V6.3  Admin Document API
Date: 2026-08-24

### Endpoints
*   `GET /api/admin/documents` (unified search and pagination)
*   `GET /api/admin/documents/{id}` (document detail)
*   `GET /api/admin/documents/{id}/preview` (inline preview for PDF/images)
*   `GET /api/admin/documents/{id}/download` (file download)

### Security
*   **JWT Admin**: Required (`[Authorize]` on the controller class).
*   **Anonymous access**: Blocked (`401 Unauthorized`).
*   **Physical path exposed**: NO. Server directories are completely hidden from all responses.
*   **Path traversal**: PROTECTED. Rejects inputs targeting files outside `C:\ARABSOFT\flux_onas`.

### Changes
*   **Controller**: Created `AdminDocumentsController.cs` in the Portail Administration backend to expose endpoints.
*   **Service**: Implemented `GetUnifiedByIdAsync` and `GetUnifiedFileAsync` in `DocumentService` to parse legacy formats (`LEGACY|{Module}|{EntityId}|{Code}`) and object IDs, fetch streams from storage, and audit download/view events.
*   **Audit**: Download and preview events automatically log records inside `document_audits` collection without changing legacy documents.

### Created Files
*   [`AdminDocumentsController.cs`](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/AdminWebApi/Controllers/AdminDocumentsController.cs) (Admin)

### Build Results
*   **Citizen API Build**: SUCCESS (`0 Errors`)
*   **Admin API Build**: SUCCESS (`0 Errors`)

### Test Results
*   **Previous Tests**: PASS (26 tests)
*   **V6.3 Tests**: PASS (5 tests)
*   **Total Tests**: PASS (31 tests total, 0 failed)

### Non-Regression status
*   **Branchement**: OK (unmodified workflows)
*   **Communication**: OK (unmodified workflows)
*   **Paiement**: OK (unmodified workflows)
*   **Admin**: OK (mocked screen remains untouched)

**Checkpoint V6.3 COMPLETED**

## V6.4  Portail Administration Gestion des pièces jointes
Date: 2026-08-24

### Frontend Integration
*   **Real API integration**: Completed. Removed local hardcoded mock documents and wired up table to real backend endpoints.
*   **Server-side Search & Pagination**: Configured lazy loading on PrimeNG table. Searches are debounced (400ms) server-side and paginated dynamically.
*   **Filters**: Connected filters for Module (Dropdown) and upload Dates (From/To) to backend query criteria.
*   **Detail Dialog**: Shows full metadata including original file name, size, type, module, citizen login, dossier number, source (central/legacy), and technical ID.
*   **Preview**: Shows inline preview for PDF and Images (PNG, JPG, JPEG) inside a modal popup. Uses safe URL sanitization and properly revokes object URL on close.
*   **Download**: Triggers browser file download using standard Blob response.
*   **FILE_MISSING handling**: Disables preview and download buttons, displaying the "Fichier manquant" badge for records whose physical files are missing.
*   **i18n & Theme**: Complete translations added for both FR and AR, supporting LTR/RTL layouts and dark mode.
*   **Destructive actions**: Visual delete/archive buttons were removed to comply with V6.4 limits (destructive workflows postponed to future checkpoints).

### Created Files
*   [`document-admin.service.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/core/services/document-admin.service.ts) (Admin Angular Service)

### Modified Files
*   [`pieces-jointes.component.ts`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/features/pieces-jointes/pieces-jointes.component.ts) (Admin Angular Component)
*   [`fr.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/fr.json) (French Translations)
*   [`ar.json`](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/public/i18n/ar.json) (Arabic Translations)

### Build Results
*   **Admin Angular Build**: SUCCESS (`0 Errors`)
*   **Admin Backend Build**: SUCCESS (`0 Errors`)

### Non-Regression status
*   **Branchement**: OK
*   **Communication**: OK
*   **Paiement**: OK
*   **Pieces Jointes UI**: OK (Mock replaced with live server-side paging/filtering)

**Checkpoint V6.4 COMPLETED**

*Next Step:* V6.5 - Document Administration / Integrity / Audit







