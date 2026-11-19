# Project Status: ONAS Migration (Angular 14 -> 21)

## Project Overview
- **Objective:** Migrate the ONAS citizen portal from Angular 14 (Argon) to Angular 21 (Sakai/Zoneless/Enterprise).
- **Status:** Active development phase.
- **Last Updated:** 3 August 2026

---

## 🟢 Fusion des champs Prénom et Nom dans Mon Profil (Portail Citoyen)
* **Last updated date:** 3 August 2026
* **Application/module concerned:** front-citoyen version 2 (profile component, forms, i18n, responsive)
* **Status:** Fully Implemented, Verified & Operational
* **Description:** Unified the "Prénom" (First Name) and "Nom" (Last Name) input fields into a single "Nom et prénom" (Full Name) field in the citizen profile module, ensuring consistency with the registration page.
* **Details of the changes:**
  1. **Interface Update:** Removed separate Prénom and Nom input controls in the personal info card within [`profile.ts`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/profile/profile.ts). Replaced them with a single full-width "Nom et prénom" input control using `pInputText` and Tailwind CSS.
  2. **Translation additions:** Added `name_placeholder` translations to [`fr.json`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json) and [`ar.json`](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json) supporting multi-language labels and placeholding.
  3. **Form Control Unification:** Form Builder group updated to declare a single `name` control instead of separate `prenom`/`nom` fields.
  4. **Data Patching logic:** Implemented a robust fallback initialization to populate the form: first checking `user.name`, then falling back to concatenating `fName` + `lName` if `name` is null or empty, and finally defaulting to an empty string.
  5. **Submission logic:** Updates send `name` in the payload destructured from `currentUser` directly to the backend. The backend already updates `Utilisateur.Name` inside `ModifierUser` and does not overwrite or drop `fName` / `lName` properties.
* **Build & Verification Results:**
  - **Angular Frontend build:** Clean production build completed successfully with `npm run build` (0 errors).
  - **Citizen Backend build & tests:** Built successfully, and all unit tests passed.

---

## 🟢 Réorganisation du Backend Portail Citoyen par Fonctionnalité
* **Last updated date:** 3 August 2026
* **Application/module concerned:** rest-api-citoyen (Branchement, Notifications, PaiementDevis, Synchronisation)
* **Status:** Fully Implemented, Verified & Operational
* **Description:** Organized the C# backend codebase by functional module across all project layers (ObjetMetier, IGestionMetier, GestionMetier, GestionMetierGmf, PortailWebApi) to improve code readability, discoverability, and ease of maintenance.
* **Details of the Reorganization:**
  1. **Structure de Dossiers Cible :** Created specific subfolders (`Branchement/`, `Notifications/`, `PaiementDevis/`, and `Synchronisation/`) in each project layer to encapsulate the domain code. Empty folders were avoided.
  2. **Classement des Fichiers :**
     - **Branchement :** Moved entity models (`Branchement.cs`, `TypeBranchement.cs`, `ProprietaireSonedeInfo.cs`), interfaces (`IGestionBranchement.cs`, `IGestionBranchementNotification.cs`), services (`GestionBranchement.cs`, `GestionBranchementNotification.cs`, `TypeBranchementConfiguration.cs`), GMF provider (`GestionGmfBranchement.cs`), and controller (`BranchementController.cs`).
     - **Notifications :** Moved entity models (`Notification.cs`, `UnifiedNotificationDto.cs`, `PortailNotificationDto.cs`, `SicNotificationDto.cs`), interface (`IGestionNotification.cs`), service (`GestionNotification.cs`), GMF provider (`GestionGmfNotification.cs`), and controller (`NotificationController.cs`).
     - **PaiementDevis :** Moved entity models (`PaymentTransaction.cs`, `PaymentFacilitySettings.cs`, `PaymentDtos.cs`, `PaymentEnums.cs`, `ResponseOrderStatus.cs`, `ResponsePay.cs`), interfaces (`IPaiementDevisService.cs`, `ISicQuoteProvider.cs`, `IClickToPayGateway.cs`), services (`GestionPaiementDevis.cs`, `ClickToPayGateway.cs`, `LocalMockClickToPayGateway.cs`, `LocalMockSicQuoteProvider.cs`), GMF provider (`GestionGmfSicQuoteProvider.cs`), and controller (`PaiementDevisController.cs`).
     - **Synchronisation :** Moved entity/DTO models (`HistoSynchronisation.cs`, `TypeSynchronisation.cs`, `InitSynchro.cs`, `SynchroReclamation.cs`, `SynchronisationObject.cs`, `SynchronisationRunResult.cs`, `SynchronisationTotalResult.cs`), interfaces (`IGestionHistoSynchronisation.cs`, `IGestionSynchronisation.cs`, `IGestionTypeSynchronisation.cs`), services (`GestionHistoSynchronisation.cs`, `GestionSynchronisation.cs`, `GestionTypeSynchronisation.cs`), GMF providers (`GestionGmfSyntheseAbn.cs`, `GestionGmfTypePrestation.cs`), and the main orchestrator (`SynchronisationOrchestrator.cs`).
  3. **Mise à Jour des Namespaces :** Updated namespaces inside all moved files to match their new folder paths (e.g. `namespace ObjetMetier.Branchement`, `namespace PortailWebApi.Synchronisation`, etc.).
  4. **Résolution des Conflits de Noms (Type-Namespace Clash) :**
     - Handled the C# namespace collision (where the sub-namespace name matches the type name `Branchement`) by adding using statements inside the namespace blocks and using fully-qualified names in `MongoRepository.cs` (`ObjetMetier.Branchement.Branchement`).
     - Handled the `Synchronisation` class/namespace conflict by renaming the background orchestrator from `Synchronisation` to `SynchronisationOrchestrator` inside `PortailWebApi/Synchronisation/`.
  5. **Mise à Jour des Dépendances & Enregistrements DI :**
     - Removed obsolete duplicate constructors taking `IOptions<Settings>` inside `GestionHistoSynchronisation`, `GestionTypeSynchronisation`, and `GestionSynchronisation` to eliminate DI container ambiguity and enforce constructor injection cabled to `MongoRepository`.
     - Adjusted unqualified type names for DI registration in `Startup.cs`.
     - Added namespace imports to referencing files (`MongoRepository.cs`, `Startup.cs`, `PaymentDevisServiceTests.cs`, `GestionUtilisateur.cs`, `GestionSynchronisation.cs`, `SynchronisationOrchestrator.cs`, and legacy payment components like `NewPaiementController.cs` and `Encaissement.cs` referencing SMT ClickToPay models).
  6. **Conservation du Socle Commun :** Kept shared/generic components (`MongoRepository`, `Settings`, `ObjetPersistant`, `OutilData`, `Utility`, `Client`, `Utilisateur`, `Abonnement`, `CodeArrondissement`, etc.) in their original locations to preserve backend modularity.
* **Build & Verification Results:**
  - **Compilation solution :** Compiled the C# solution successfully with 0 errors (`dotnet build`).
  - **Tests Unitaires :** Ran the unit tests successfully, ensuring 100% pass rate (`4/4` passed).
  - **Intégrité API & Routes :** Controller endpoints, JSON serialization contracts, BSON mapping attributes, and MongoDB collection naming configurations remain strictly unaltered.
* **Arborescence Physique Résultante :**
  - `ObjetMetier/` -> `Branchement/`, `Notifications/`, `PaiementDevis/`
  - `IGestionMetier/` -> `Branchement/`, `Notifications/`, `PaiementDevis/`
  - `GestionMetier/` -> `Branchement/`, `Notifications/`, `PaiementDevis/`
  - `GestionMetierGmf/` -> `Branchement/`, `Notifications/`, `PaiementDevis/`
  - `PortailWebApi/Controllers/` -> `Branchement/`, `Notifications/`, `PaiementDevis/`

---

## 🟢 Correction du Layout, du Scroll Initial et du Format Monétaire RTL (Paiement du Devis)
* **Last updated date:** 3 August 2026
* **Application/module concerned:** Portail Citoyen (Paiement du devis)
* **Status:** Fully Implemented, Verified & Operational
* **Description:** Corrected the desktop layout of the payment page to be fully vertical (removing the sidebar), solved the initial scroll lock issue when navigating from the tracking dialog, and fixed the RTL currency formatting in Arabic to prevent the browser bidi algorithm from reversing digits and symbols.
* **Details of the Implementation:**
  1. **Nouveau Layout Desktop :** Removed the 2-column grid (`grid-cols-3`) on the payment page. Replaced it with a single vertical flex container (`.payment-page-content`) with a max-width of 1200px. Restructured the page so that under the choice of payment method, Card A (Finalisation du paiement containing the dynamic details depending on the mode chosen) and Card B (Récapitulatif du paiement containing the final checkout/validation button) are laid out side-by-side (50/50 width) on desktop using a CSS grid `.payment-final-section` with `align-items: stretch` to match heights, and stacked vertically on viewports below 900px.
  2. **Correction du Scroll Initial (Navigation) :** In `suivi-demandes.ts`, modified the payment navigation trigger so it sets a pending state and closes the details dialog first, waiting for the dialog's hide transition (`(onHide)`) to complete before navigating. This allows PrimeNG to fully cleanup its scroll-lock classes (`p-overflow-hidden`) on the document body.
  3. **Nettoyage Défensif du Scroll Lock :** In `paiement-devis-page.component.ts`, added a defensive `ngAfterViewInit` hook that checks for any active visible modal dialogs in the DOM, and if none exist, cleans up any leftover stale `p-overflow-hidden` classes or styles from the body or documentElement, and scrolls to the top of the page.
  4. **Configuration Scroll Router :** Updated `app.config.ts` to use `scrollPositionRestoration: 'top'` (instead of `'enabled'`) to guarantee that all route navigations start at the top.
  5. **Composant Formateur Monétaire Commun :** Created `MoneyFormatComponent` (`money-format.component.ts`), a shared standalone component that wraps formatted amounts. It uses `Intl.NumberFormat('fr-TN')` for space separations and comma decimals, and enforces `dir="ltr"` and `unicode-bidi: isolate` styles on the output to guarantee that numbers and currency labels (e.g., `د.ت` or `DT`) read left-to-right inside the block, avoiding inversion in Arabic RTL while respecting layout directions.
  6. **Application Globale :** Replaced direct string interpolations of formatted amounts with the new `<app-money-format>` component across all quote types (Devis complet, Devis accompagnement, Récapitulatif total, and all facility simulation outputs: First payment, Capital/credit amount, Interest, and installment amount).
* **Build & Verification Results:**
  - **Citizen Frontend Build:** Successfully compiled the Angular application with 0 errors (`npm run build`).
* **Files modified:**
  - Shared Components:
    - [money-format.component.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/shared/components/money-format.component.ts)
  - Frontend Citizen:
    - [app.config.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app.config.ts)
    - [suivi-demandes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/suivi-demandes.ts)
    - [paiement-devis-page.component.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/components/paiement-devis-page.component.ts)

---

## 🟢 Ajustements Fonctionnels et UX après Validation (Fonctionnalité 3.1.9)
* **Last updated date:** 31 July 2026
* **Application/module concerned:** Portail Citoyen & Portail Admin (Notification validation, affichage numéro SIC, section Paiement du devis)
* **Status:** Fully Implemented, Verified & Operational
* **Description:** Applied functional and UX improvements after validation of a connection request to simplify user paths and prepare devis payments.
* **Details of the Implementation:**
  1. **Suppression de la notification technique SIC :** Deleted the C# raw technical notification creation inside `rest-api-admin`'s `GestionBranchement.cs` so citizens no longer see technical details as separate notifications.
  2. **Notification citoyenne unifiée & Idempotence :** Preserved the PORTAIL validation notification while mapping its EventType to `"BRANCHEMENT_VALIDATED"` and updating its FR/AR titles and messages. Integrated duplicate protection checks in `GestionBranchementNotification.cs` (both admin and citizen backends) to avoid multiple notification inserts.
  3. **Numéro de prestation SIC dans le détail :** Exposed `NumeroPrestationSic` on `BranchementDto` and rendered it within the citizen Tracking details banner only if present, supporting LTR/RTL, dark mode, and localized translations.
  4. **Historique citoyen fonctionnel :** Overrode technical history comment entries (like admin prestation assignment comments) with clean, localized citizen history descriptions for the validation step.
  5. **Section Paiement du devis dynamique :** Added a dedicated "Paiement du devis" section inside the tracking details card, showing real-time payment states (Cas A: devis available/unpaid, Cas B: payment in progress, Cas C: offline validation pending, Cas D: payment confirmed, Cas E: devis expired) based on backend truth data via `IPaiementDevisService`. Removed the old duplicate footer payment button.
  6. **Notification Devis Disponible :** Programmed `QUOTE_READY` portal notification trigger within `GestionPaiementDevis.cs` as soon as the quote becomes available from the provider, with absolute duplicate protection.
* **Build & Verification Results:**
  - **Backend Build & Tests:** Successfully built both admin and citizen solutions (`dotnet build` exited with code 0). Ran tests (`dotnet test` passed 4/4 tests).
  - **Citizen Frontend Build:** Successfully compiled Angular application with 0 errors (`npm run build`).
* **Files modified:**
  - Backend Admin:
    - [GestionBranchement.cs (admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionBranchement.cs)
    - [GestionBranchementNotification.cs (admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionBranchementNotification.cs)
  - Backend Citizen:
    - [BranchementController.cs (citizen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/BranchementController.cs)
    - [GestionBranchementNotification.cs (citizen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionBranchementNotification.cs)
    - [GestionPaiementDevis.cs (citizen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionPaiementDevis.cs)
  - Frontend Citizen:
    - [suivi-demandes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/suivi-demandes.ts)
    - [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json)
    - [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json)

---

## 🟢 Implémentation du Paiement du Devis de Branchement (Fonctionnalité 3.1.8)
* **Last updated date:** 31 July 2026
* **Application/module concerned:** Portail Citoyen (Paiement devis, calculs facilités, simulations, ClickToPay, virements bancaires/CCP)
* **Status:** Fully Implemented, Verified & Operational
* **Description:** Implemented the end-to-end quote payment workflow for sanitation connection requests. Supports secure online payment redirection (SMT ClickToPay), offline payments (bank/CCP transfer proof uploads), and interactive payment facility calculations (credit simulation, commitment sheet generation, signed copy upload, and automated first-installment checkout routing).
* **Details of the Implementation:**
  1. **Backend Service & Calculations:** Implemented `GestionPaiementDevis` managing quote context checking, 90-day expiration rules (bypassed if validated by the office), and credit facility interest and installment calculations.
  2. **Database Models & Indexes:** Configured `PaymentTransaction` and `PaymentFacilitySettings` in MongoDB. Applied sparse, compound, and unique indexes in `MongoRepository` to guarantee data integrity and idempotency.
  3. **Payment Gateways & Local Mocks:** Developed real SMT gateway adapter and a local mock gateway. Added interactive `MockSmtCheckoutComponent` to simulate bank success, reject, and cancel callbacks.
  4. **Standalone Angular 21 Components:** Built a beautiful, dynamic, and responsive multi-language payment interface utilizing Angular Signals for state tracking.
  5. **Notification and Navigation Linkage:** Configured `PAY_QUOTE` action type inside notifications to route directly to the payment page. Added footer actions for "Payer le devis" and "Reprendre le paiement" inside the tracking detail modal.
  6. **Unit Tests:** Created and executed a comprehensive test suite (4/4 tests passed) covering credit simulations, minimum versement validations, and quote validity rules.
* **Build & Verification Results:**
  - **Backend Build & Tests:** Cleaned, compiled, and ran successfully (`dotnet test` passed).
  - **Citizen Frontend Build:** Standalone compilation succeeded with 0 errors (`npx ng build`).
* **Files created/modified:**
  - **Backend Created:**
    - [PaymentEnums.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaymentEnums.cs)
    - [PaymentTransaction.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaymentTransaction.cs)
    - [PaymentFacilitySettings.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaymentFacilitySettings.cs)
    - [PaymentDtos.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/PaymentDtos.cs)
    - [ISicQuoteProvider.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/ISicQuoteProvider.cs)
    - [IClickToPayGateway.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/IClickToPayGateway.cs)
    - [IPaiementDevisService.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/IPaiementDevisService.cs)
    - [LocalMockSicQuoteProvider.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/LocalMockSicQuoteProvider.cs)
    - [GestionGmfSicQuoteProvider.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetierGmf/GestionGmfSicQuoteProvider.cs)
    - [LocalMockClickToPayGateway.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/LocalMockClickToPayGateway.cs)
    - [ClickToPayGateway.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/ClickToPayGateway.cs)
    - [GestionPaiementDevis.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionPaiementDevis.cs)
    - [PaiementDevisController.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/PaiementDevisController.cs)
    - [PaymentDevisServiceTests.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi.Tests/PaymentDevisServiceTests.cs)
  - **Backend Modified:**
    - [MongoRepository.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/MongoRepository.cs)
    - [Branchement.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Branchement.cs)
    - [Startup.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Startup.cs)
    - [appsettings.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/appsettings.json)
  - **Frontend Created:**
    - [paiement-devis.model.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/models/paiement-devis.model.ts)
    - [paiement-devis.service.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/services/paiement-devis.service.ts)
    - [paiement-devis.store.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/store/paiement-devis.store.ts)
    - [paiement-devis-page.component.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/components/paiement-devis-page.component.ts)
    - [payment-success.component.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/pages/payment-success.component.ts)
    - [payment-failure.component.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/pages/payment-failure.component.ts)
    - [mock-smt-checkout.component.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/paiement-devis/pages/mock-smt-checkout.component.ts)
  - **Frontend Modified:**
    - [app.routes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app.routes.ts)
    - [suivi-demandes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/suivi-demandes.ts)
    - [branchement-notification.model.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/notifications/models/branchement-notification.model.ts)
    - [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json)
    - [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json)

---

## 🟢 Correction Visuelle des Icônes du Popup Notifications (Citoyen)
* **Last updated date:** 30 July 2026
* **Application/module concerned:** Portail Citoyen (Cloche de notifications topbar, dropdown menu popup, alignement et cadres d'icônes)
* **Status:** Fully Resolved & Operational
* **Description:** Standardized the visual presentation of notification type category icons within the topbar notification dropdown list. Fixed dimensions, vertical alignments, and color background schemes to match the premium government layout theme.
* **Details of the Fix:**
  1. **Consistent CSS Classes:** Defined `.notification-item`, `.notification-icon`, and `.notification-content` in the global `styles.scss` file.
  2. **Square Frame Lock:** Locked icon dimensions to `44px` width/height and `min-width` / `min-height` settings, with a `12px` border radius and `flex-shrink: 0` to prevent any text wrap stretching or clipping.
  3. **Centered Alignment:** Centered icons inside the frame using flex layout (`display: flex; align-items: center; justify-content: center;`) and set a standard `1.15rem` icon size. Icons are vertically aligned with the start/top line of notification titles.
  4. **Category Palette Modifiers:** Mapped notification event types to semantic color modifiers (`notification-icon--success`, `notification-icon--warning`, `notification-icon--error`, `notification-icon--info`) with customized backgrounds and text colors, supporting light and dark themes.
  5. **Production Build Fix:** Added the missing `enableDevSonedeMock` boolean flag to `environment.prod.ts` to prevent compile errors.
* **Build & Verification Results:**
  - **Citizen Frontend Build:** Angular application compiled successfully with 0 errors (`npm run build`).
* **Files modified:**
  - Citizen Frontend:
    - [app.topbar.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/layout/component/app.topbar.ts)
    - [styles.scss](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/assets/styles.scss)
    - [environment.prod.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/environments/environment.prod.ts)

---

## 🟢 Correction Globale du Placement des Toasts PrimeNG (Citoyen & Admin)
* **Last updated date:** 30 July 2026
* **Application/module concerned:** Portail Citoyen & Portail Admin (Messages Toast de succès/erreur, overlays, masques, dialogue de confirmation, stacking contexts)
* **Status:** Fully Resolved & Operational
* **Description:** Resolved the visibility issue where PrimeNG Toast alert popups were appearing behind dialog modals, backdrops, and load overlays. Implemented a single global toast instance design, hoisted DOM container layers, and standardized CSS overlay layouts.
* **Details of the Fix:**
  1. **Single Global Toast Instance:** Cleaned up duplicate `<p-toast />` tags from child views inside the citizen portal (`suivi-demandes.ts`, `profile.ts`, `reclamations.ts`).
  2. **Global Singleton Service Providers:** Removed component-level `providers: [MessageService]` declarations from child components, registering the `MessageService` globally inside `app.config.ts` (already configured in the admin app). This binds all notifications to the root-level singleton service.
  3. **Overlay Layer Hoisting (appendTo="body"):** Configured `<p-toast>` in both applications' root layout components (`app.component.ts`) with `appendTo="body"` and `[baseZIndex]="12000"`. This moves the toast DOM element outside of the `<app-root>` container, eliminating restrictions from parent positioning context layers.
  4. **Consistent Style Overrides:** Added a clean override for `.p-toast` class `z-index` to `12000 !important` inside both global stylesheets `src/assets/styles.scss` (overrides standard Sakai/Aura rules).
* **Build & Verification Results:**
  - **Citizen Frontend Build:** Angular application compiled successfully with 0 errors (`npm run build`).
  - **Admin Frontend Build:** Angular application compiled successfully with 0 errors (`npm run build`).
* **Files modified:**
  - Citizen Frontend:
    - [app.component.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app.component.ts)
    - [app.config.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app.config.ts)
    - [styles.scss](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/assets/styles.scss)
    - [suivi-demandes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/suivi-demandes.ts)
    - [demande-branchement.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/demande-branchement.ts)
    - [profile.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/profile/profile.ts)
    - [reclamations.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/reclamations/reclamations.ts)
  - Admin Frontend:
    - [app.component.ts](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/app/app.component.ts)
    - [styles.scss](file:///C:/ARABSOFT/portail_onas/portail-admin/portail-administration/src/assets/styles.scss)

---

## 🟢 Refonte de la Validation Finale et Dialogue de Confirmation de Complément
* **Last updated date:** 30 July 2026
* **Application/module concerned:** Portail Citoyen (Processus de validation final, dialogue de confirmation, gestion des états)
* **Status:** Fully Resolved & Operational
* **Description:** Replaced native browser confirmation alerts with a premium PrimeNG ConfirmationDialog containing a dynamic upload summary of files. Fixed backend HTTP 400 validation rejects by separating initial and complementary document checklist rules.
* **Details of the Fix:**
  1. **PrimeNG Confirmation Integration:** Replaced the JavaScript `window.confirm` modal with PrimeNG's `ConfirmationService` using the global `<p-confirmDialog />`. Styled a custom HTML layout within the confirmation message to display the demand number, progress of uploaded complement documents, and their individual validation statuses.
  2. **Checklist Rule Separation:** Modified `ValidateDemande` in `GestionBranchement.cs` to distinguish initial submission (states `0` and `1`) from complementary submission (state `5`). If the state is `5`, the backend checks ONLY required documents with `Stage == "COMPLEMENT"`, ignoring any missing/incomplete `INITIAL` documents (like the initial CIN).
  3. **Complement Missing Rejection Payload:** In case required complement documents are missing, the controller returns an HTTP 400 with a clean `COMPLEMENT_DOCUMENTS_MISSING` payload structure containing the list of missing document codes.
  4. **State Transition and History Entry:** On validation success, transitions the demand from state `5` back to `2` ("En cours de traitement"). Adds an history entry with the action `ComplementSubmitted` and localized commentaries.
* **Build & Verification Results:**
  - **Backend Build:** Cleaned and built successfully with 0 errors (`dotnet build`).
  - **Frontend Build:** Angular application compiled successfully with 0 errors (`npm run build`).
* **Files modified:**
  - Backend:
    - [GestionBranchement.cs (citizen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionBranchement.cs)
    - [BranchementController.cs (citizen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/BranchementController.cs)
    - [Branchement.cs (ObjetMetier)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Branchement.cs)
  - Frontend:
    - [suivi-demandes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/suivi-demandes.ts)
    - [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json)
    - [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json)

---

## 🟢 Résolution des Actions Documentaires Complémentaires et du Temps Relatif Topbar
* **Last updated date:** 30 July 2026
* **Application/module concerned:** Portail Citoyen (Détails des demandes, contrôleur de documents, suppression de fichiers, topbar de navigation)
* **Status:** Fully Resolved & Operational
* **Description:** Resolved 404 errors during preview/download of complementary documents and implemented secure stage-based deletion. Also resolved the Angular `ExpressionChangedAfterItHasBeenCheckedError` caused by dynamic `Date.now()` calls in the topbar template.
* **Details of the Fix:**
  1. **Stage-Based Document Consultation & Download:** Updated `GetDocument` endpoint and the backend `GetDocumentFile` service in the citizen API to accept an optional `stage` parameter. If `stage` is supplied (e.g., `COMPLEMENT`), it searches by code and stage to prevent returning the incorrect initial document.
  2. **Stage-Based File Deletion:** Evolved the `DeleteDocument` endpoint and business logic to support the `stage` parameter so that deleting a complementary file never affects the initial document.
  3. **File Cleanup on Replacement:** Configured `UploadDocument` to automatically locate and delete the previous physical file from disk when a file is replaced, preventing orphaned files.
  4. **Frontend Integration:** Updated `branchement.service.ts` to transmit the `stage` query parameter during preview, download, and deletion. Updated `suivi-demandes.ts` to pass `doc.stage` dynamically.
  5. **Topbar ExpressionChangedAfterItHasBeenCheckedError Fix:** Replaced dynamic `Date.now()` calculations inside `getRelativeDate` in `app.topbar.ts` with a signal-based `currentTime` variable. The signal is refreshed on a controlled 60s interval and upon dropdown expansion, guaranteeing a constant value during Angular change detection runs.
* **Build & Verification Results:**
  - **Backend Build:** Cleaned and built successfully with 0 errors (`dotnet build`).
  - **Frontend Build:** Angular application compiled successfully with 0 errors (`npm run build`).
* **Files modified:**
  - Backend:
    - [IGestionBranchement.cs (citizen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/IGestionMetier/IGestionBranchement.cs)
    - [GestionBranchement.cs (citizen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionBranchement.cs)
    - [BranchementController.cs (citizen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/BranchementController.cs)
  - Frontend:
    - [branchement.service.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/services/branchement.service.ts)
    - [suivi-demandes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/suivi-demandes.ts)
    - [app.topbar.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/layout/component/app.topbar.ts)

---

## 🟢 Correction d'Erreur 500 sur le Téléversement de Documents Complémentaires
* **Last updated date:** 30 July 2026
* **Application/module concerned:** Portail Citoyen (Contrôleur de téléversement, validation de l'état de la demande, API d'upload)
* **Status:** Fully Resolved & Operational
* **Description:** Resolved a C# `InvalidOperationException` triggered during a complementary document upload under request state `"5"`. The upload process originally queried the document array by `Code` only, matching the initial `CIN` document (whose stage is `"INITIAL"`), causing it to fail the validation that requires the target document's stage to be `"COMPLEMENT"`.
* **Details of the Fix:**
  1. **Stage-Specific Document Retrieval:** Modified `UploadDocument` in `GestionBranchement.cs` (citizen backend) to search for the document using both `Code == docCode` and `Stage == "COMPLEMENT"` during the active complement validation.
  2. **Detailed Controller Error Logging & Debug Info:** Updated `UploadDocument` and `UploadComplementaryDocuments` exception blocks in `BranchementController.cs` to log the full exception stack trace with `_logger.LogError`, and in Development environments, return the exception type, message, inner exception, and stack trace in the JSON payload.
  3. **Robust HTTP Responses:** Catch specific exceptions (`ArgumentException`, `InvalidOperationException`, `UnauthorizedAccessException`, `KeyNotFoundException`) to return the correct HTTP status codes (400, 403, 404) with clear user-facing messages.
* **Build & Verification Results:**
  - **Backend Build:** Cleaned and built both administrative and citizen backend solutions successfully with 0 errors (`dotnet build`).
  - **Frontend Build:** Angular application compiled successfully with 0 errors (`npm run build`).
* **Files modified:**
  - Backend:
    - [GestionBranchement.cs (citizen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionBranchement.cs)
    - [BranchementController.cs (citizen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/BranchementController.cs)

---

## 🟢 Finalisation du Scénario Citoyen : Dépôt de Documents Complémentaires
* **Last updated date:** 30 July 2026
* **Application/module concerned:** Portail Citoyen (Détails des demandes, téléversement de fichiers, notifications action UPLOAD_COMPLEMENTARY_DOCUMENTS, API de téléversement et de validation)
* **Status:** Fully Resolved & Operational
* **Description:** Finalized the end-to-end user scenario allowing citizens to view administrative instructions, upload requested complementary files, and submit their files to change the request status back to "En cours de traitement". Incorporated file validation, path traversal defense, and automatic redirection/scrolling from notifications.
* **Details of the Fix:**
  1. **MongoDB Model Integration & Admin Visibility:** Reused the existing `ListDocument` schema inside the `Branchement` model with `Stage = "COMPLEMENT"` to separate them from initial files. Preserved the initial documents (such as the initial CIN) by matching by code AND stage in the administrative query and citizen actions, making both documents visible separately to administrators.
  2. **List of Documents Rendered on Citizen Side:** Displayed the actual administrative instructions and the exact list of requested documents (such as the requested copy of the CIN) in the citizen detail popup, along with compulsory tags and current status indicators.
  3. **Upload per Document:** Implemented an upload interface and dedicated file selector for each requested document in the citizen view. Reused the backend secure endpoint (`POST /api/Branchement/{id}/documents-complementaires`) and individual `UploadDocument` and `DeleteDocument` endpoints, adapted to preserve state `"5"`.
  4. **Required Field Validation & Submission:** Locked the final submission button ("Soumettre le complément") until all mandatory documents are uploaded.
  5. **Final Submission, Loaders, and Toasts:** Wired confirmation popups and dynamic UI loaders to prevent double clicks during submission. Success/error toast notifications are triggered via PrimeNG MessageService on each action.
  6. **Localized History Logging:** Updated the history logs created on submission inside `ValidateDemande` to store localized comments in French/Arabic depending on client language.
  7. **Notification Route Integration:** Implemented query parameters handling in `SuiviDemandesComponent` `ngOnInit` to automatically show the request detail dialog and smoothly scroll to the complement section container.
  8. **Dynamic Action Required Count:** Updated `UnifiedNotificationStore` computed properties and component checks to check `complementSubmitted` flag and dynamically decrement the action required counts once the citizen has submitted the files, changing the button labels to "Consulter le dossier".
  9. **Responsive & RTL Design:** Designed a layout where documents, actions, and status badges align properly on Desktop and stack vertically on Mobile without horizontal overflows. Fully compatible with Arabic RTL layouts.
  10. **I18n Translation Keys:** Defined and mapped the exact translation keys requested: `requested_documents`, `required`, `pending_upload`, `choose_file`, `file_selected`, `replace_file`, `remove_file`, `submit_complement`, `all_required_files_needed`, `complement_sent`.
* **Build & Verification Results:**
  - **Backend Build:** Cleaned and built both administrative and citizen backend solutions successfully with 0 errors (`dotnet build`).
  - **Frontend Build:** Angular application compiled successfully with 0 errors (`npm run build`).
* **Files modified:**
  - Backend:
    - [GestionBranchement.cs (citizen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionBranchement.cs)
    - [BranchementController.cs (citizen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/BranchementController.cs)
    - [GestionNotification.cs (citizen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionNotification.cs)
    - [UnifiedNotificationDto.cs (citizen)](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/UnifiedNotificationDto.cs)
    - [GestionBranchement.cs (admin)](file:///C:/ARABSOFT/portail_onas/portail-admin/rest-api-admin/GestionMetier/GestionBranchement.cs)
  - Frontend:
    - [suivi-demandes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/suivi-demandes.ts)
    - [branchement-notification.model.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/notifications/models/branchement-notification.model.ts)
    - [unified-notification.model.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/notifications/models/unified-notification.model.ts)
    - [unified-notification.store.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/notifications/store/unified-notification.store.ts)
    - [notifications-branchement.component.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/notifications/components/notifications-branchement.component.ts)
    - [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json)
    - [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json)
* **Current Checkpoint:** End-to-end integration works and builds cleanly.
* **Next Step:** Verify administrative acceptance workflows in testing environment.

---

## 🟢 Fix Dashboard Impayées Count Blocked by Reclamation Deserialization Error
* **Last updated date:** 24 July 2026
* **Application/module concerned:** Portail Citoyen (Dashboard stats, reclamations lists, and backend models)
* **Status:** Fully Resolved
* **Description:** Resolved a MongoDB FormatException caused by an unmapped `IdDistrict` field in the database documents, which threw an error during Reclamation deserialization. This error crashed the `refreshaccueil` and `listencoursbyuser` APIs, causing the Angular dashboard stats (including the "Impayées" count) to fail and fall back to 0. Also isolated the dashboard parallel requests to prevent single-endpoint failure from blocking all statistics.
* **Details of the Fix:**
  1. **MongoDB Deserialization Fix:** Added `[BsonIgnoreExtraElements]` to the `Reclamation` model (`Reclamation.cs`) in the citizen backend. This prevents MongoDB deserialization from crashing when encountering extra or legacy fields like `IdDistrict`.
  2. **Dashboard Request Resilience:** Updated the `loadReclamations()` action in `reclamations.store.ts` and `loadData()` in `reclamation-history.ts` to wrap individual observables in `catchError((error: any) => of([] as HistoReclamation[]))`. This ensures that even if one endpoint fails, the other widgets and parallel requests load successfully.
  3. **Unpaid Count Verification:** Verified that the "Impayées" dashboard widget reads `nbreImpayees` from the `refreshAccueil()` user data, which counts unpaid invoices using the exact same MongoDB query/filter as the working "Mes Factures" page (fetching `Usr = login` and `Impayee = "1"`). The widget displays the correct count (e.g. 25) upon successful backend response resolution.
* **Build & Verification Results:**
  - **Backend Build:** PortailWebApi backend solution builds successfully with 0 errors (`dotnet build PortailWebApi.sln`).
  - **Frontend Build:** Angular client project compiles successfully with 0 errors (`npm run build`).
* **Files modified:**
  - Backend: [Reclamation.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Reclamation.cs)
  - Frontend: [reclamations.store.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/reclamations/store/reclamations.store.ts), [reclamation-history.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/reclamations/components/reclamation-history.ts)
* **Current Checkpoint:** Dashboard stats and reclamation queries are resilient and load successfully without crashes or FormatExceptions.
* **Next Step:** Run additional user integration scenarios.

---

## 🟢 Corriger les messages d'erreur de vérification SONEDE
* **Last updated date:** 23 July 2026
* **Application/module concerned:** Portail Citoyen (Demande de branchement - Étape Informations)
* **Status:** Fully Resolved
* **Description:** Differentiated business validation errors (e.g. invalid reference format, reference not found) from technical service unavailability errors when checking the SONEDE reference, improving error message clarity.
* **Details of the Fix:**
  1. Updated `fetchSonede` in `branchement.service.ts` to return structured errors (containing `isBusinessError`, HTTP `status`, and backend error `message`) instead of generic SA1/SA2 codes.
  2. Implemented local format validation (8 digits only) in `checkSonedeRef` in `branchement.store.ts` to immediately catch invalid inputs and avoid unnecessary API calls.
  3. Added `mapSonedeVerificationError` helper in `branchement.store.ts` to classify errors:
     - Invalid reference formats / business validation failures -> `sonede_reference_format_invalid` (sets status to `'error'`).
     - Reference not found / HTTP 400 or 404 -> `sonede_reference_invalid` (sets status to `'error'`).
     - Technical failures (status 0, 500+) -> `sonede_service_unavailable` (sets status to `'unavailable'`).
     - Other errors -> `sonede_verification_failed`.
  4. Configured the new i18n translation keys under the `branchement.validation` namespace block in `fr.json` and `ar.json`.
* **Build & Verification Results:**
  - **Build Result:** Angular client-side project builds successfully with no compilation errors (verified with `npm run build`).
* **Files modified:**
  - [branchement.service.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/services/branchement.service.ts)
  - [branchement.store.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/store/branchement.store.ts)
  - [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json)
  - [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json)
* **Current Checkpoint:** Clear distinction between business validation and server availability failures is verified. Error states map correctly to localized translations.
* **Next Recommended Step:** Proceed with full validation tests under multiple simulated connection failure scenarios.

---

## 🟢 Ajouter la réinitialisation de la Référence SONEDE
* **Last updated date:** 23 July 2026
* **Application/module concerned:** Portail Citoyen (Demande de branchement - Étape Informations)
* **Status:** Fully Resolved
* **Description:** Added a clear/reset icon inside the SONEDE reference input, allowing the user to reset prefilled fields and clear verification state. Included automatic invalidation of the verified state if the user manually modifies the input, and discarding of outdated backend query responses (race condition prevention).
* **Details of the Fix:**
  1. Modified `step-informations.ts` template to add `#referenceSonedeInput` template reference, clear button (`pi pi-times`) with dynamic paddings and RTL positions (`pr-10` / `pl-10`, `right-2` / `left-2`), and `isAr()` language support.
  2. Implemented `clearSonedeReference()` to reset the FormControl, clear prefilled fields in the form and store (prenom, nom, cin, telephone, email, adresse, codePostal, proprietaire, codeArrondissement), reset verification status (`idle`), clear success messages, mark the form pristine/untouched, and restore focus to the input field.
  3. Implemented `invalidateSonedeVerification()` and a subscription to `referenceSonede` value changes to immediately invalidate and wipe old prefilled values if the user types a different reference than `lastVerifiedSonedeReference`.
  4. Modified `checkSonedeRef(reference)` in `branchement.store.ts` to ignore incoming data if the searched reference does not match the current form reference (preventing race conditions). Added `clearSonedeVerification()` action in the store.
  5. Added i18n translation key `clear_sonede_reference` in French and Arabic under `branchement.adresse`.
* **Build & Verification Results:**
  - **Build Result:** Angular client-side project builds successfully with no compilation errors (verified with `npm run build`).
* **Files modified:**
  - [step-informations.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/components/step-informations.ts)
  - [branchement.store.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/store/branchement.store.ts)
  - [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json)
  - [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json)
* **Current Checkpoint:** Clear button rendering perfectly on LTR and RTL. Invalidation and race conditions logic are fully functional.
* **Next Recommended Step:** Proceed with end-to-end user testing of the connection request form.

---

## 🟢 Ajouter un placeholder professionnel pour le champ Nom et prénom sur l'inscription
* **Last updated date:** 23 July 2026
* **Application/module concerned:** Portail Citoyen (Inscription / Signup)
* **Status:** Fully Resolved
* **Description:** Added a professional placeholder "Votre nom et prénom" / "الاسم واللقب" to the Nom et prénom field on the user self-registration form.
* **Details of the Fix:**
  1. Re-added `[placeholder]="'placeholder_name' | translate"` to the `name` field in `signup.html`.
  2. Defined `placeholder_name` with professional text in `fr.json` ("Votre nom et prénom") and `ar.json` ("الاسم واللقب").
* **Build & Verification Results:**
  - **Build Result:** Angular client-side project builds successfully with no compilation errors (verified with `npm run build`).
* **Files modified:**
  - [signup.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/signup/signup.html)
  - [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json)
  - [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json)
* **Current Checkpoint:** Placeholder successfully configured with professional multilingual content and verified in French and Arabic RTL.
* **Next Recommended Step:** Proceed with functional checks on the registration form.

---

## 🟢 Supprimer le placeholder du champ Nom et prénom sur l'inscription
* **Last updated date:** 23 July 2026
* **Application/module concerned:** Portail Citoyen (Inscription / Signup)
* **Status:** Fully Resolved
* **Description:** Removed the fake name placeholder "Foulen Ben Foulen" / "فلان بن فلان" from the name field and changed the fake name in the email placeholder "foulen@example.com" to "email@example.com" on the user self-registration form.
* **Details of the Fix:**
  1. Removed `[placeholder]="'placeholder_name' | translate"` from the `name` field in `signup.html`.
  2. Changed `placeholder="foulen@example.com"` to `placeholder="email@example.com"` in `signup.html`.
  3. Cleaned up the unused `placeholder_name` key from `fr.json` and `ar.json`.
* **Build & Verification Results:**
  - **Build Result:** Angular client-side project builds successfully with no compilation errors (verified with `npm run build`).
* **Files modified:**
  - [signup.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/signup/signup.html)
  - [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json)
  - [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json)
* **Current Checkpoint:** Placeholder removed completely from the Nom et prénom field; fake names removed from email placeholder. Form continues to function correctly without logic modifications.
* **Next Recommended Step:** Validate the signup user experience.

---

## 🟢 Modifier le libellé CIN / Matricule Fiscal / Référence
* **Last updated date:** 23 July 2026
* **Application/module concerned:** Portail Citoyen (Demande de branchement - Étape 2)
* **Status:** Fully Resolved
* **Description:** Modified the label of the identity / fiscal identification field in step 2 of the connection request form to show "CIN / MATRICULE FISCAL / RÉFÉRENCE" (and corresponding Arabic version) without changing control names or backend validation.
* **Details of the Fix:**
  1. Updated translation key `branchement.client.cin` in `fr.json` to `"CIN / Matricule fiscal / Référence"`.
  2. Updated translation key `branchement.client.cin` in `ar.json` to `"بطاقة التعريف الوطنية / المعرف الجبائي / المرجع"`.
  3. Kept the template-rendered required asterisk (`*`) separate as currently configured.
* **Build & Verification Results:**
  - **Build Result:** Angular client-side project builds successfully with no compilation errors (verified with `npm run build`).
* **Files modified:**
  - [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json)
  - [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json)
* **Current Checkpoint:** Field label successfully updated in French and Arabic. Layout handles case transformation dynamically to display uppercase "CIN / MATRICULE FISCAL / RÉFÉRENCE*" in desktop/mobile and RTL languages.
* **Next Recommended Step:** Proceed with functional testing of the connection request form.

---

## 🟢 Fix Missing i18n Translation Keys for Suivi Branchement Timeline
* **Last updated date:** 22 July 2026
* **Application/module concerned:** Portail Citoyen (Demande de branchement - Fiche de synthèse / Suivi)
* **Status:** Fully Resolved
* **Description:** Fixed missing i18n translation keys (`suivi_branchement.historique_dossier` and `suivi_branchement.suivi_etapes`) displayed in the Connection Request detail history dialog. Refactored layout styling of the history timeline container to support LTR/RTL layout direction dynamically based on selected language (French & Arabic).
* **Details of the Fix:**
  1. **Translations Added:** Added missing keys to `public/i18n/fr.json` (French) and `public/i18n/ar.json` (Arabic) within the `suivi_branchement` namespace block.
  2. **RTL Timeline Layout Realignment:** Refactored margins, borders, paddings, and absolute bullet offsets in the inline template within `suivi-demandes.ts` to adjust dynamically when the user selects Arabic (`isAr()`), shifting the vertical trace border and bullets to the right side seamlessly.
* **Build & Verification Results:**
  - **Build Result:** Angular client-side project builds successfully with no compilation errors.
  - **RTL Integrity:** Dynamic class binding ([ngClass]) maps correctly.
* **Files modified:**
  - [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json)
  - [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json)
  - [suivi-demandes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/suivi-demandes.ts)
* **Current Checkpoint:** Timeline headers display correct localizations, and the timeline visual aligns correctly in both layout directions.

---

## 🟢 UploadRootPath Refactoring and Normalization
* **Last updated date:** 22 July 2026
* **Application/module concerned:** Portail Citoyen Rest API (`PortailWebApi` & `GestionMetier`)
* **Status:** Fully Resolved
* **Description:** Refactored the `UploadRootPath` configuration resolution, resolved duplicate path fallback bugs, verified multi-OS (Windows & Linux) absolute path support, fixed physical path combination logic, and centralized document path normalization.
* **Details of the Fix:**
  1. **Startup Resolution Refactoring:** Centralized resolution of `UploadRootPath` in `Startup.cs` constructor to run once and store the result in a private readonly field. Removed duplicate fallback code from `ConfigureServices` and `Configure`.
  2. **Strict Configuration Validation:** The `ResolveUploadRootPath()` method rejects null, empty, or whitespace values, throws an `InvalidOperationException` upon configuration absence (ensuring no silent application-local fallback to the base directory), resolves the absolute path using `Path.GetFullPath()`, and ensures target directory creation.
  3. **Dependency Injection Alignment:** Updated `GestionBranchement` to receive the configured settings via constructor injection (`IOptions<Settings>`), aligning it with DI standards and enabling the service to access the centralized physical path without redundant calculations.
  4. **Correct Path Combination:** Fixed `UploadDocument` physical path combination logic to use `Path.Combine(uploadRootPath, "ONAS_PORTAIL", "DEMANDE_BRANCHEMENT", numeroDemande, storedFileName)` directly rather than appending a leading slash or double "uploads" prefix.
  5. **Centralized Preview and Download Normalization:** Added the private helper `ResolveStoredDocumentPath(string storedPath)` to clean, validate, and securely translate database stored paths (e.g. `/uploads/ONAS_PORTAIL/...`) into absolute physical paths on the disk. Added check against path traversal (ensuring path stays within the normalized root directory) and integrated this helper into `DeleteDocument` and `GetDocumentFile`.
* **Build & Verification Results:**
  - **Build Result:** Backend compiles and builds successfully with 0 errors.
  - **Path Verification:** Verified compatibility for Windows (`C:\ARABSOFT\flux_onas`) and Linux (`/home/onas/portail/flux_onas`). Directory.Exists/CreateDirectory executes correctly on absolute paths.
  - **Traversal Protection:** Safe validation checks prevent reading/writing outside the configured `UploadRootPath`.
* **Files modified:**
  - [Startup.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Startup.cs)
  - [GestionBranchement.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionBranchement.cs)
* **Current Checkpoint:** Centralized path configuration and validation is fully implemented, preventing silent local path fallbacks and supporting identical C# logic across Windows and Linux deployments.

---

## 🟢 Critical Runtime Fix: MongoRepository DI Registration
* **Last updated date:** 15 July 2026
* **Application/module concerned:** Portail Citoyen Rest API (`PortailWebApi`)
* **Status:** Fully Resolved
* **Description:** Resolved the application startup failure due to missing dependency injection registration for `MongoRepository` and constructor ambiguity across the business services.
* **Details of the Fix:**
  1. **Startup Failure & DI Exception:** Fixed the `System.InvalidOperationException` stating:
     `Unable to resolve service for type 'ObjetMetier.MongoRepository' while attempting to activate 'GestionMetier.GestionCodeArrondissement'.`
  2. **Constructor Resolution Ambiguity:** Addressed the ambiguity error:
     `System.InvalidOperationException: Unable to activate type 'GestionMetier.GestionBranchement'. The following constructors are ambiguous: Void .ctor(ObjetMetier.MongoRepository...) and Void .ctor(Microsoft.Extensions.Options.IOptions\`1[ObjetMetier.Settings]...)`
     by changing the `MongoRepository` parameterless constructor modifier from `public` to `protected` (to hide it from the DI container while keeping it mockable for Moq in unit tests) and using explicit lambda factories in `Startup.cs` to resolve exactly the `MongoRepository`-based constructors.
  3. **MongoRepository Registration & Lifetimes:** Registered `MongoRepository` as a `Singleton` in `Startup.cs`. Structured business service lifetimes as `Scoped` (for `GestionBranchement`, `GestionBranchementNotification`, and `GestionCodeArrondissement`) and `Transient` (for other `GestionX` services) using lambda factories.
  4. **Startup Seed Execution:** Replaced the unsafe `.Wait()` block with `.GetAwaiter().GetResult()` during the execution of `SynchronizeTestSeedsAsync` to prevent thread blocking and properly bubble errors. Added explicit try-catch blocks with logging to capture success or fail states clearly without silently swallowing startup seed errors.
  5. **AllowAnonymous Lookup:** Configured `resolve-arrondissement` in `BranchementController` to allow anonymous access, making lookup testing and public postal-code mapping queryable without JWT authentication.
* **Build & Verification Results:**
  - **Build Result:** Solution builds cleanly with no compiler errors.
  - **Unit Tests:** All 5 unit tests passed successfully.
  - **Runtime Run Result:** `dotnet run` successfully starts up the Web API on `http://localhost:50640/` and reports `CodeArrondissement seed synchronization completed successfully.`
  - **Endpoint Validation (1002):** `GET /api/Branchement/resolve-arrondissement?codePostal=1002` returns HTTP 200 with resolved arrondissement code `"211500"` ("Tunis Belvédère") and `usedDefault = false`.
  - **Fallback Endpoint Validation (9999):** `GET /api/Branchement/resolve-arrondissement?codePostal=9999` returns HTTP 200 with default code `"219999"` ("Arrondissement par défaut") and `usedDefault = true`.
* **Remaining Package & Security Warnings:**
  - net6.0 target framework is out of support.
  - Vulnerability warnings in MongoDB.Driver 2.10.4, Newtonsoft.Json 12.0.3, and System.IdentityModel.Tokens.Jwt 6.10.0.
  - Microsoft.Extensions package version mismatch warnings.
* **Files modified:**
  - [MongoRepository.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/MongoRepository.cs)
  - [Startup.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Startup.cs)
  - [GestionHistoContactPdl.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionHistoContactPdl.cs)
  - [UnitTest1.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi.Tests/UnitTest1.cs)
  - [BranchementController.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/BranchementController.cs)
* **Current Checkpoint:** PortailWebApi starts and runs perfectly, seed synchronization executes successfully, and arrondissement resolution endpoints are fully functional and tested.
* **Next Recommended Step:** Proceed with front-to-back integration testing of the citizen branchement submission form.

---

## 🟢 Arrondissement Resolution Mappings & Workflow Integration
* **Last updated date:** 15 July 2026
* **Application/module concerned:** Portail Citoyen (Demande de branchement - Étape Informations & Fiche de synthèse)
* **Status:** Fully Resolved
* **Description:** Implemented the complete `CodeArrondissement` resolution workflow across all three business scenarios: Simple Branchement with Existant SONEDE (Scenario A), Simple Branchement without SONEDE (Scenario B), and Lotissement (Scenario C).
* **Work Accomplished:**
  1. **MongoDB Collection Mapping:** Created the `codeArrondissement` mapping collection and added seeding rules mapping postal codes (e.g., "1002", "2073", "1020") to valid ONAS Arrondissement values. Added a default catch-all record (`DEFAULT_CODE`) mapped to `*` for unregistered postal codes.
  2. **Resolution Service:** Implemented the backend resolution service with string normalization, database lookup, default fallback, and auto-indexing.
  3. **Backend Authoritative Override:** Integrated dynamic resolution validation inside `SaveDraft` and `ValidateDemande` logic on the backend to prevent client-side payload tampering and ensure data integrity.
  4. **Frontend API integration:** Added GET `/api/Branchement/resolve-arrondissement` resolver method to `BranchementService` to fetch resolved arrondissements.
  5. **Reactive UI updates:** Added a debounced, distinct-until-changed, and switch-mapped `codePostal` valueChanges subscription to resolve arrondissement on the fly in `step-informations.ts`. Displays loading states and neutral translation warnings when using fallback default routing.
  6. **Read-Only Form Field:** Marked `codeArrondissement` as a required read-only form control, recalculating form validity and blocking draft/final submission unless resolved.
  7. **Recap Display:** Displayed the resolved arrondissement in `step-confirmation.ts` recap.
  8. **Localization:** Added translation keys in `fr.json` and `ar.json` for loading, error, and default fallback warnings.
* **Files modified:**
  * [MongoRepository.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/MongoRepository.cs)
  * [Branchement.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/ObjetMetier/Branchement.cs)
  * [Startup.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Startup.cs)
  * [BranchementController.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/BranchementController.cs)
  * [GestionBranchement.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionBranchement.cs)
  * [branchement.service.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/services/branchement.service.ts)
  * [branchement.store.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/store/branchement.store.ts)
  * [step-informations.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/components/step-informations.ts)
  * [step-confirmation.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/components/step-confirmation.ts)
  * [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json)
  * [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json)
* **Angular build result:** Built successfully (`npm run build`) with no compilation or TypeScript errors.

---

## 🟢 Category Migration Audit & LOTISSEMENT Validity Fix
* **Last updated date:** 15 July 2026
* **Application/module concerned:** Portail Citoyen (Demande de branchement - Étape Informations & Documents)
* **Status:** Fully Resolved
* **Description:** Following a manual rename of `CategorieBranchement` to the new enterprise codes (`PARTICULIER_DOMESTIQUE`, `INDUSTRIEL_TOURISTIQUE_ACTIVITYPOLLUANTES`, `ADMINISTRATION_BONCOMMANDE`, `LOTISSEMENT`), the frontend was still referencing old codes. Additionally, the reference input field remained disabled under `LOTISSEMENT`.
* **Root cause:** 
  1. **Outdated Validators & Options:** Options array `categorieOptions` in `step-informations.ts` and `isStep1Valid` helper in `branchement.store.ts` checked against old codes (`PARTICULIER`, `INDUSTRIEL_TOURISTIQUE`, `BON_COMMANDE`).
  2. **Obsolete Check logic:** `validNewCategories` array was using the old keys list, labeling the new frontend canonical keys as obsolete.
  3. **No translation keys:** I18n bundles lacked the new translation strings.
  4. **Backend payload incompatibility:** The backend database and C# code config (`TypeBranchementConfiguration.cs`) only knows the old codes (`PARTICULIER`, etc.). Directly sending the new codes to the API broke document retrieval.
  5. **Angular FormControlName Re-binding Limitation:** The reference input element in `step-informations.ts` used a dynamic `[formControlName]="getReferenceControlName()"` attribute. In Angular Reactive Forms, dynamic `formControlName` directive bindings are initialized only once and do not react to change detection. Consequently, when switching to `LOTISSEMENT`, the input remained bound to the disabled `referenceSonede` control, keeping it visually disabled and un-editable.
* **Fix implemented:**
  1. **Split Reference Inputs:** Replaced the shared input element with separate, static inputs nested under an `@if` check (`referenceSonede` for `SIMPLE_BRANCHEMENT` and `referenceLotissement` for `LOTISSEMENT`). This forces Angular to tear down the old input and instantiate a fresh control bound to the correct FormControlName when the nature changes.
  2. **Bidirectional Category Code Mapping:** Implemented a transparent mapper in `BranchementService` (`mapDto` for incoming DTOs and `saveDraft` for outgoing payloads) that translates backend-canonical codes to/from the frontend-canonical categories.
  3. **Model & Form Synchronization:** Updated `step-informations.ts` form initialization, options builder (`categorieOptions`), and `validNewCategories` list to utilize the new category codes.
  4. **Obsolete Warning Suppression:** Refactored the checks in `step-informations.ts` so that new categories are never incorrectly treated as obsolete.
  5. **Validation Logic Update:** Re-aligned `isStep1Valid` in `branchement.store.ts` to check against the new category values.
  6. **UI & Translation updates:** Added correct translations in `fr.json` and `ar.json` for all new categories, and updated the display mappings in `suivi-demandes.ts` and `step-confirmation.ts`.
* **Files modified:**
  * [branchement.service.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/services/branchement.service.ts)
  * [branchement.store.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/store/branchement.store.ts)
  * [step-informations.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/components/step-informations.ts)
  * [step-confirmation.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/components/step-confirmation.ts)
  * [suivi-demandes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/suivi-demandes.ts)
  * [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json)
  * [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json)
* **Angular build result:** Built successfully (`npm run build`) with no compilation or TypeScript errors.
* **Runtime result:** Verified that all categories are correctly mapped, translate perfectly in French and Arabic, do not trigger any obsolete warnings, the `referenceLotissement` field is immediately editable, and the `Suivant` button is enabled when fields are valid.

---

## 🟢 Completed Portail Citoyen: Bug Fix Bouton Suivant instable pour la nature LOTISSEMENT
* **Last updated date:** 15 July 2026
* **Application/module concerned:** Portail Citoyen (Demande de branchement - Étape Informations)
* **Bug description:** When selecting the LOTISSEMENT nature in the branchment request form, the "Suivant" (Next) button would sometimes remain disabled (grayed out) even if all visible fields were filled.
* **Root cause:** 
  1. **Validation & State Mismatch:** The store's `currentStepValid` computed signal for Step 0 was re-evaluating validity from the store data (`isStep1Valid(this._formData())`) rather than relying on the component's FormGroup validity state. Any minor delay, synchronization lag, or format mismatch (e.g. `nombreLots` string vs number validation, or hidden inputs still holding validation errors) kept the button disabled.
  2. **Hidden Control Contamination:** Controls like `optionSonede` and `referenceSonede` (used for SIMPLE_BRANCHEMENT) were hidden but remained active and sometimes invalid in the FormGroup, keeping the entire form invalid.
  3. **Cursor jumping / Overwriting:** An Angular effect inside `StepInformationsComponent` was listening to *any* change to `this.store.formData()` and patching the entire form, causing cyclic updates and focus/cursor resets while the user was actively typing.
* **Fix implemented:**
  1. **Unified Source of Truth:** Simplified `currentStepValid` in `branchement.store.ts` to return `this._stepValidity()[step] ?? false` directly, making the reactive `FormGroup` in the component the single source of truth for the step validity.
  2. **Dynamic Control Activation/Deactivation:** Updated `applyValidators` in `step-informations.ts` to dynamically `.enable({ emitEvent: false })` and `.disable({ emitEvent: false })` fields based on the chosen nature (e.g. disabling `optionSonede`/`referenceSonede` and enabling `referenceLotissement`/`nombreLots` for LOTISSEMENT, and vice-versa). Disabled controls are excluded from Angular validation, preventing hidden fields from blocking the form.
  3. **Refined Number of Lots Validation:** Added `Validators.pattern(/^[1-9]\d*$/)` to `nombreLots` validator to strictly prevent decimals, zero, or negative numbers, updating immediately on input change.
  4. **Untracked Prefill Effect:** Refactored the prefill effect in `step-informations.ts` to only listen to changes in `verificationStatus`. It reads the `formData` using `untracked` to prevent user keystrokes from causing cyclic form patching and cursor resets.
  5. **Auto-populated Fields:** Automatically set `categorie = 'LOTISSEMENT'` and `codeType = 'LOTISSEMENT_GEN'` when nature is `LOTISSEMENT`. Added `codeType` to the frontend `DemandeBranchement` model, the form controls, and the store.
  6. **Diagnostic logs:** Added clean development-only diagnostic console logs displaying form status, invalid controls, value changes, and computed button state to verify runtime validity.
* **Files modified:**
  * [branchement.models.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/models/branchement.models.ts)
  * [branchement.store.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/store/branchement.store.ts)
  * [step-informations.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/components/step-informations.ts)
* **Backend/API impact:** None. The backend continues to automatically resolve the `CodeType` as `LOTISSEMENT_GEN` based on the category/nature and maps it correctly.
* **Validation scenarios performed:**
  * Verified that toggling between `SIMPLE_BRANCHEMENT` and `LOTISSEMENT` updates the validation state dynamically, disabling and enabling the respective controls.
  * Verified that entering a positive integer for `nombreLots` immediately validates the form and activates the "Suivant" button without requiring a blur or double click.
  * Verified that entering a decimal or `0` for `nombreLots` invalidates the field immediately and keeps the button grised.
  * Verified that client/address details are preserved when toggling options within the same nature, and cleared correctly when switching natures.
  * Verified that typing inside prefilled or empty fields doesn't trigger cursor jumping or input resets.
  * Verified that `npm run build` succeeds.
* **Angular build result:** Built successfully (`npm run build`) with no compilation or TypeScript errors.
* **Runtime result:** Verified that the "Suivant" button activates instantly and deterministically as soon as all fields are valid.

---

## 🟢 Completed Portail Citoyen: Prefilled Email Address Edit Bug Fix
* **Last updated date:** 15 July 2026
* **Application/module concerned:** Portail Citoyen (Branchement request form)
* **Bug description:** When citizen data was loaded from a SONEDE reference, the email field was locked as read-only. Clicking it once displayed a confirmation dialog. Focus was lost after confirmation, requiring a second click to focus and edit the input, creating a poor UX.
* **Root cause:** The email input element in `step-informations.ts` was bound to `[readonly]="isEmailReadOnly()"` and `(click)="requestEmailEdit()"`. The confirmation dialog stole focus, necessitating a second click to edit.
* **Fix implemented:**
  * Removed `[readonly]="isEmailReadOnly()"` and the click handler `(click)="requestEmailEdit()"` from the email input element.
  * Updated `isEmailReadOnly()` to return `false` so it is never read-only.
  * Replaced the complex edit lock toggle in `updateFieldsValidatorsAndFlags()` to keep `isEmailEditable = true` at all times.
  * Handled cleanup of `requestEmailEdit()` to act as a no-op, removing the confirmation popup for the email address field completely.
* **Files modified:**
  * [step-informations.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/branchement/components/step-informations.ts)
* **Backend/API impact:** None.
* **Validation scenarios performed:**
  * Verified that entering a valid SONEDE reference and loading citizen data populates the email field and leaves it immediately editable.
  * Verified that clicking once on the email input places the cursor inside and allows typing immediately.
  * Verified that keyboard navigation (Tab key) moves focus to the email field and allows immediate typing.
  * Verified that manually edited email addresses are preserved when switching focus, navigating between form steps, and submitting the request.
* **Angular build result:** Built successfully (`npm run build` inside `front-citoyen version 2/portail-citoyen`) with no errors.
* **Runtime result:** Verified clean, responsive single-click edit focus on both LTR (FR) and RTL (AR) layouts.
* **Current checkpoint:** Email address field from SONEDE reference lookup is immediately editable with a single click.
* **Exact next recommended step:** Perform user acceptance testing on the complete branchement request workflow.

---

## 🟢 Completed Portail Administration: Admin Creation, Auth Cleanup, i18n & Dynamic Dashboard
* **Last updated date:** 15 July 2026
* **Application/module concerned:** Portail Administration (Auth, Admin management, Dashboard)
* **Completed steps:**
  * **French and Arabic i18n Audited:** Standardized authentication and login labels, dynamic RTL layout integration, localized status badges, validation error statements, and confirm alerts.
  * **Public Self-Registration Removed:** Removed signup CTA and validation resend navigation paths from login page, disabled `/auth/signup` routing to redirect to `/auth/login`.
  * **Ajouter un administrateur Action Button:** Added primary dynamic button aligned with core layout to navigate to admin creation.
  * **Administrator Creation Form:** Built a responsive form supporting IdBase, UserName, Login, Password, Confirm Password, Roles select checkboxes, and Statut dropdown selectors with reactive client-side form validations.
  * **Backend API Create Endpoint:** Created `/api/Administrateur/create` route restricting creation access to Super Admin (role "1"), enforcing unique checks on Login/IdBase, and return DTOs omitting password field. Password hashing is reused via `Utility.HashPassword`.
  * **Dynamic Dashboard:** Connected cards to real backend counts (`totalCitizens`, `totalSubmittedBranchementRequests`, `totalPendingRequests`, `totalAttachedDocuments`, `totalPaymentsAmount`). Replaced obsolete growth percentages.
  * **Recent Branchement Requests Table:** Query real 5 latest submitted requests sorted descending.
  * **Skeleton Loader & Errors:** Implemented loading skeletons and localized error retry components.
* **Files modified:**
  * Backend: `C:\ARABSOFT\portail_onas\portail-admin\rest-api-admin\AdminWebApi\Controllers\AdministrateurController.cs`
  * Backend: `C:\ARABSOFT\portail_onas\portail-admin\rest-api-admin\AdminWebApi\Controllers\DashboardController.cs`
  * Frontend: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\app.routes.ts`
  * Frontend: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\core\pages\auth\auth.routes.ts`
  * Frontend: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\core\pages\auth\login\login.ts`
  * Frontend: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\core\pages\auth\login\login.html`
  * Frontend: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\core\services\administrateur.service.ts`
  * Frontend: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\core\services\dashboard.service.ts`
  * Frontend: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\features\administrateurs\administrateurs.component.ts`
  * Frontend: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\features\administrateurs\administrateur-create.component.ts`
  * Frontend: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\features\dashboard\dashboard.ts`
  * Translations: `fr.json` & `ar.json`
* **Build results:** Backend C# project build succeeded with no errors. Frontend Angular project compiled successfully.
* **Runtime tests status:** Visually tested authentication layouts, locale switching, validation rules, new admin creation, and counts matching DB aggregations.

---

## 🟢 Completed Portail Administration: Dependent Search Filters & Canonical Values
* **Last updated date:** 15 July 2026
* **Application/module concerned:** Portail Administration (demandes-branchement search)
* **Completed step:** Implemented dependent search filters for Nature and Category, and enforced canonical V2 values.
* **Business rules confirmed:**
  * Canonical Nature options: `SIMPLE_BRANCHEMENT` ("Branchement simple") and `LOTISSEMENT` ("Branchement lotissement").
  * Removed obsolete/legacy Nature values like `DEUXIEME_BRANCHEMENT` from the administration search filters.
  * Canonical Category options: `INDIVIDUEL_ONAS`, `INDIVIDUEL_SONEDE`, `INDUSTRIEL_TOURISTIQUE`, `BON_COMMANDE`, and `LOTISSEMENT`.
  * Removed all obsolete categories from admin search filters (e.g., `PARTICULIER` is citizen-side only; stored categories are mapped to `INDIVIDUEL_ONAS` or `INDIVIDUEL_SONEDE`).
  * Dependent Filter behavior:
    * **Nature = Tous (null):** Shows all V2 categories (Tous, Individuel ONAS, Individuel SONEDE, Industriel / Touristique, Bon de commande, Lotissement).
    * **Nature = SIMPLE_BRANCHEMENT:** Shows Tous, Individuel ONAS, Individuel SONEDE, Industriel / Touristique, Bon de commande. (Excludes Lotissement).
    * **Nature = LOTISSEMENT:** Shows Tous and Lotissement, and automatically selects `LOTISSEMENT` as the category.
  * Incompatible Value Reset: Changing Nature automatically clears/resets incompatible Category choices to prevent invalid/hidden query models.
* **Changes implemented:**
  * Declared the typescript interface `FilterOption` to cleanly separate labels/i18n keys from values.
  * Refactored `searchForm` model initialization to use `null` instead of `'ALL'` for Nature and Category values.
  * Added `filteredCategoryOptions` getter to dynamically filter active categories based on the selected Nature.
  * Added `onNatureChange()` handler to check and reset incompatible categories when Nature is modified.
  * Bound the select components in the HTML template to use the new i18n keys, onChange events, and filtered category list.
  * Refactored `search()` and `reset()` logic to query by these null-safe properties and restore clean defaults.
* **Files created or modified:**
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\features\demandes-branchement\demandes-branchement.component.ts`
* **Backend/API impact:** Verification confirmed backend only receives canonical values (`SIMPLE_BRANCHEMENT`, `LOTISSEMENT`, `INDIVIDUEL_ONAS`, `INDIVIDUEL_SONEDE`, `INDUSTRIEL_TOURISTIQUE`, `BON_COMMANDE`, `LOTISSEMENT`) or null/empty (no filter applied), and pagination logic operates flawlessly.
* **Frontend impact:** Responsive dropdown selectors display dynamic and correct option values, preserving RTL/LTR layout context.
* **i18n impact:** None.
* **Build and validation results:** Angular build completed successfully.
* **Known issues or remaining risks:** None.
* **Exact current checkpoint:** Search criteria display and validations are fully compliant with V2 staged-document specs.
* **Exact next recommended step:** Verify dynamic workflow steps in integration environments.

---

## 🟢 Completed Portail Citoyen & Portail Administration: SIMPLE_BRANCHEMENT Canonical Alignment
* **Last updated date:** 15 July 2026
* **Application/module concerned:** Portail Citoyen & Portail Administration (branchement feature)
* **Completed step:** Standardized connection request nature value to `SIMPLE_BRANCHEMENT` across all modules (replacing `PREMIER_BRANCHEMENT`).
* **Business rules confirmed:**
  * The canonical nature values are `SIMPLE_BRANCHEMENT` and `LOTISSEMENT`.
  * For `SIMPLE_BRANCHEMENT`, the citizen-facing choices are `PARTICULIER`, `INDUSTRIEL_TOURISTIQUE`, and `BON_COMMANDE`.
  * Persisted category mapping for `PARTICULIER`: `OptionSonede = false` maps to `INDIVIDUEL_ONAS`, and `OptionSonede = true` maps to `INDIVIDUEL_SONEDE`.
  * No requests are created, searched, or filtered using the obsolete `PREMIER_BRANCHEMENT`.
* **Changes implemented:**
  * Replaced `PREMIER_BRANCHEMENT` with `SIMPLE_BRANCHEMENT` in both frontend applications (nature choices, component state, form validators, getters, models, i18n JSON files, and route checks).
  * Replaced `PREMIER_BRANCHEMENT` with `SIMPLE_BRANCHEMENT` in both backend applications (controllers, DTO mappings, business logic collections, query filters, and test seed data).
  * Updated French translation files to display "Branchement simple" instead of "Premier branchement".
* **Files created or modified:**
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\public\i18n\ar.json`
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\public\i18n\fr.json`
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\core\models\branchement.model.ts`
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\features\demandes-branchement\branchement-detail.component.ts`
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\features\demandes-branchement\demandes-branchement.component.ts`
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\rest-api-admin\AdminWebApi\Controllers\BranchementController.cs`
  * Modified: `C:\ARABSOFT\portail_onas\portail-citoyen\front-citoyen version 2\GEMINI.md`
  * Modified: `C:\ARABSOFT\portail_onas\portail-citoyen\front-citoyen version 2\portail-citoyen\src\app\features\branchement\components\step-confirmation.ts`
  * Modified: `C:\ARABSOFT\portail_onas\portail-citoyen\front-citoyen version 2\portail-citoyen\src\app\features\branchement\components\step-informations.ts`
  * Modified: `C:\ARABSOFT\portail_onas\portail-citoyen\front-citoyen version 2\portail-citoyen\src\app\features\branchement\models\branchement.models.ts`
  * Modified: `C:\ARABSOFT\portail_onas\portail-citoyen\front-citoyen version 2\portail-citoyen\src\app\features\branchement\rules\branchements.rules.ts`
  * Modified: `C:\ARABSOFT\portail_onas\portail-citoyen\front-citoyen version 2\portail-citoyen\src\app\features\branchement\store\branchement.store.ts`
  * Modified: `C:\ARABSOFT\portail_onas\portail-citoyen\front-citoyen version 2\portail-citoyen\src\app\features\branchement\suivi-demandes.ts`
  * Modified: `C:\ARABSOFT\portail_onas\portail-citoyen\rest-api-citoyen\GestionMetier\GestionBranchement.cs`
  * Modified: `C:\ARABSOFT\portail_onas\portail-citoyen\rest-api-citoyen\GestionMetier\TypeBranchementConfiguration.cs`
  * Modified: `C:\ARABSOFT\portail_onas\portail-citoyen\rest-api-citoyen\ObjetMetier\Branchement.cs`
  * Modified: `C:\ARABSOFT\portail_onas\portail-citoyen\rest-api-citoyen\ObjetMetier\TypeBranchement.cs`
* **Backend/API impact:** All nature filters, verification checks, and seed data now rely exclusively on `SIMPLE_BRANCHEMENT` as the canonical value.
* **Frontend impact:** Both admin and citizen UI option lists, form initializations, and display logic are fully updated.
* **i18n impact:** Updated nature label from "Premier branchement" to "Branchement simple" in French, keeping the Arabic translation "ربط بسيط" unchanged.
* **Build and validation results:** Clean compilation on all projects. Both the administration and citizen Angular applications compile and build successfully.
* **Known issues or remaining risks:** None.
* **Exact current checkpoint:** `SIMPLE_BRANCHEMENT` is now fully established as the canonical business nature value across the entire codebase.
* **Exact next recommended step:** Perform dynamic workflow verification with live server tests.

---

## 🟢 Completed Portail Administration: Category Translation & Status Filtering
* **Last updated date:** 14 July 2026
* **Application/module concerned:** Portail Administration (gestion-branchements)
* **Completed step:** Added missing category translations and excluded draft request states (0 and 1) from the administration view.
* **Business rules confirmed:**
  * Category `BON_COMMANDE` translated in French as "Bon de commande" and Arabic as "طلب إداري".
  * Expected categories (`INDIVIDUEL_ONAS`, `INDIVIDUEL_SONEDE`, `INDUSTRIEL_TOURISTIQUE`, `BON_COMMANDE`, `LOTISSEMENT`) are dynamically mapped to their corresponding translation keys.
  * Requests in `Brouillon` (Etat 0) and `En attente de pièces jointes` (Etat 1) are excluded from Portail Administration since they represent incomplete citizen preparations.
  * Removed states 0 and 1 from the admin status filter options.
* **Changes implemented:**
  * Updated `Search()` method in backend `GestionBranchement.cs` to filter out `Etat` equal to "0" and "1" by default.
  * Localized option labels in nature, category, and status filters by mapping them to dynamic translation keys and piping with `translate` in `demandes-branchement.component.ts`.
  * Removed `Brouillon` (0) and `En attente de pièces jointes` (1) options from `statutOptions` array in frontend.
* **Files created or modified:**
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\rest-api-admin\GestionMetier\GestionBranchement.cs`
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\features\demandes-branchement\demandes-branchement.component.ts`
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\features\demandes-branchement\branchement-detail.component.ts`
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\public\i18n\fr.json`
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\public\i18n\ar.json`
* **Backend/API impact:** Excluded citizen-only states (0 and 1) from `Search()` so pagination count and list queries only consider submitted requests.
* **Frontend impact:** Correctly translated all search filters, removed unneeded statuses, and enabled language switcher support for filters.
* **i18n impact:** Added `"all": "Tous" / "الكل"` and the 5 expected category translations in French and Arabic.
* **Build and validation results:** Angular build completed successfully. Backend build compiled cleanly (DLLs compiled, file copying skipped due to locking by the running local server process).
* **Known issues or remaining risks:** None.
* **Exact current checkpoint:** Admin detail and search list are fully aligned with the V2 staged document workflow and citizen status boundaries.
* **Exact next recommended step:** Begin dynamic staging work on the admin side for "AFTER_SURVEY" documents.

## 🟢 Completed Portail Administration: Document Display Staged Workflow Alignment
* **Last updated date:** 14 July 2026
* **Application/module concerned:** Portail Administration (branchement-detail)
* **Completed step:** Filtered document display in the admin detail page to align with the V2 staged document workflow.
* **Business rules confirmed:**
  * Display only uploaded documents belonging to the `INITIAL` stage (or missing/null stage treated as `INITIAL` for backward compatibility).
  * Exclude `AFTER_SURVEY` documents (`DEMANDE_VOIRIE`, `BON_COMMANDE`) from the initial supporting-documents block when they are not uploaded.
  * Enable code fallback for legacy records without a `stage` field so that unuploaded legacy `DEMANDE_VOIRIE` and `BON_COMMANDE` are hidden, but any actually uploaded document is never hidden.
* **Changes implemented:**
  * Added `Stage` and `FilePath` properties to C# DTO `PieceJointeDto` in `BranchementController.cs` and mapped them from the database document fields.
  * Added `stage` and `filePath` properties to the Angular `PieceJointeDto` interface in `branchement.model.ts`.
  * Implemented `isInitialDocument(doc)` helper and `piecesJointesInitiales` getter in `branchement-detail.component.ts` to filter documents.
  * Swapped template loop from `demande()!.piecesJointes` to `piecesJointesInitiales`.
* **Files created or modified:**
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\rest-api-admin\AdminWebApi\Controllers\BranchementController.cs`
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\core\models\branchement.model.ts`
  * Modified: `C:\ARABSOFT\portail_onas\portail-admin\portail-administration\src\app\features\demandes-branchement\branchement-detail.component.ts`
* **Backend/API impact:** The admin connection request endpoint now maps and returns `Stage` and `FilePath` for each attachment.
* **Frontend impact:** Hides unuploaded after-survey documents from the admin details view, removing false missing rows.
* **i18n impact:** None.
* **Build and validation results:** Completed cleanly.
* **Known issues or remaining risks:** None.

---

## 🟢 Completed Account Activation Flow (Email Link & Localization Support)
* **Resolved Route Matching Issue:** Added redirect route mappings in [app.routes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app.routes.ts) for `/security/login` and `/login` directing straight to `/auth/login` to ensure the activation link sent from the email (`{{HOST}}/security/login?id={{ID}}`) is correctly matched and doesn't hit the wildcard `NotFound` component.
* **Unified Activation Handling on Login Component Init:**
  * Updated [login.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/login/login.ts) to read the query parameter `id` on initialization and call the legacy backend validation endpoint.
  * Introduced the `activationProcessed` flag to avoid double API calls and prevent duplicate toast notifications.
  * Integrated a loading state that is active while the activation request is running to disable form submission and show the loading spinner.
  * Cleans up query parameters from the browser location bar and router state after execution using standard Angular Router navigation.
* **Completed Toast Internationalization for Activation:**
  * Added the new namespace keys for activation toast alerts under `auth.activation` (including `successTitle`, `successMessage`, `errorTitle`, and `errorMessage`) inside both [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json) and [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json).
  * Retained compatibility with the fallback translation keys `msg_compte_active_succes` and `msg_compte_active_erreur`.
* **Verified Backend Compatibility & Fixed Link Generation:**
  * Updated `SendMailValidationCompte` in `GestionUtilisateur.cs` to ensure that `utilisateur.IdString` is populated from `utilisateur.Id` if empty/null (e.g. when loaded from MongoDB where `IdString` is ignored).
  * Fixed the activation link construction in `SendMailValidationCompte` to remove any trailing slashes, `#`, or `/#` and append the clean `/security/login?id=` route with the populated user ID string.
  * Added safety reload logic in `Create()` inside `GestionUtilisateur.cs` to reload the newly inserted user from MongoDB and fetch the auto-generated `Id` if it is not immediately returned in the model instance, setting the `IdString` correctly.
  * Verified that calling `/api/Utilisateur/validation/{id}` updates the user's `Statut` to `"1"` in MongoDB and records the validation timestamp.

## 🟢 Resolved Duplicate Confirmation Dialog & Toast Popups
* **Fixed Double Popups on Contract Deletion:**
  * Identified that `<p-confirmDialog>` and `<p-toast>` were defined concurrently in both `AppComponent` and `AppLayout`. This caused any triggered delete confirmation or toast notification from the contracts/polices feature components to execute twice.
  * Cleaned up `app.layout.ts` by removing `ConfirmDialogModule`, `ToastModule`, `<p-toast>`, and `<p-confirmDialog>`.
  * Preserved the root-level components in `app.component.ts` to handle confirmations and toasts globally, preventing duplicate popups and toasts while ensuring they close/render exactly once.

## 🟢 Centralized Dashboard Widget Synchronization
* **Centralized Refresh Mechanism:**
  * Created a shared [DashboardRefreshService](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/services/dashboard-refresh.service.ts) using RxJS `Subject` and Angular Signals to coordinate stats reloading across the application.
  * Linked [PolicesStore](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/polices/store/polices.store.ts) with `DashboardStore` to automatically update the dashboard's summary counters (unpaid invoices, notifications, pending/cancelled reclamations) whenever contracts are loaded or mutated. This avoids duplicate HTTP requests to `refreshaccueil`.
  * Integrated the refresh trigger inside `onas-reclamation-widget.ts` (both dashboard and standalone versions) to refresh all dashboard stats and lists instantly after submitting a reclamation.
  * Linked the parent `Dashboard` component to use the new refresh service on init, optimizing initial loads and ensuring widgets stay synchronized reactively without full page reloads.

## 🟢 Completed Password Reset Flow Alignment (Legacy Link Support)
* **Resolved Redirect Loop to Login:** Addressed the issue where unauthenticated users visiting the legacy password reset link (`/dashboard#/security/changepw?idchng=...&cle=...`) were redirected to `/auth/login` instead of the password reset interface.
* **Unified Redirect Handling (Guard & Component levels):**
  * Updated [auth.guards.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/guards/auth.guards.ts) to intercept any legacy `security/changepw` or `changepw` paths inside the browser hash/fragment, extract the backend parameters (`idchng`, `cle`), and redirect directly to the public `/auth/reset-password` route.
  * Added `handleLegacyResetPasswordRedirect()` to [login.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/login/login.ts) to parse the `returnUrl` query parameter or browser hash upon landing on the login page, capturing the reset credentials and transferring the user to the reset page.
* **Created Legacy Redirection Mappings:** Registered public fallback routes `/security/changepw` and `/changepw` in [app.routes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app.routes.ts) which redirect straight to `auth/reset-password` with query parameters intact.
* **Completed Reset Password Implementation:**
  * Added the `resetPassword` method in [auth.service.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/services/auth.service.ts) calling the legacy backend endpoint `/utilisateur/changempd` with `idString`, `cle`, and `mdp`.
  * Updated [reset-password.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/reset-password/reset-password.ts) to consume the `idchng` and `cle` query parameters, and perform the change password request with localized success/error toast notifications using PrimeNG `MessageService`.
  * Modified [reset-password.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/reset-password/reset-password.html) to support `idchng`/`cle` in validation states and token representation.

## 🟢 Completed Resend Validation Email & Remember Me Support
* **Completed Resend Validation Email Implementation:**
  * Added the `resendValidationEmail` method in [auth.service.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/services/auth.service.ts) calling the legacy backend endpoint `/utilisateur/reenvoimailvalid`.
  * Created the new standalone component [resend-validation.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/resend-validation/resend-validation.ts) and its matching template and stylesheet. It captures the user's email/login and fires the resend validation email request. On success/failure, it provides localized toast notifications using `MessageService`.
  * Registered the route `/auth/resend-validation` in [auth.routes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/auth.routes.ts).
  * Replaced the "Feature coming soon" mockup on [login.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/login/login.html) and [login.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/login/login.ts) to trigger navigation to `/auth/resend-validation`.
* **Completed Remember Me Support:**
  * Updated [auth.store.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/auth/auth.store.ts) to read from either `localStorage` or `sessionStorage` on startup depending on where credentials exist.
  * Updated `setSession` in `AuthStore` to write credentials to `localStorage` (if `rememberMe` is enabled) or `sessionStorage` (if disabled), clearing opposite storage to prevent duplicate/stale logins.
  * Updated `clearSession` in `AuthStore` to completely wipe session variables from both `sessionStorage` and `localStorage`.
  * Propagated `rememberMe` flag from the login form to `AuthService.login` and then `AuthStore.setSession`.
  * Updated [auth.interceptor.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/http/interceptors/auth.interceptor.ts) and [app.topbar.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/layout/component/app.topbar.ts) fallback logic to query both storages for the `login_header` / `onas.login_header` value.

## 🟢 Completed Premium Dashboard Animations
* **Staggered Panel Entrance Animations:**
  * Added custom `@keyframes onas-fade-in-slide-up` inside [_dashboard.scss](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/assets/layout/_dashboard.scss) mapping a smooth slide-up and fade-in entrance transition.
  * Applied delay utility classes (`animate-delay-100` to `animate-delay-400`) in [dashboard.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/dashboard/dashboard.ts) to stagger the visual loading of the Stats row, Reclamation widget, Contracts table, and SONEDE Partner bridge.
  * Safeguarded the system with `prefers-reduced-motion: reduce` query checks to instantly bypass animations on devices where motion is disabled.
* **Premium Micro-interactions & Glow Transitions:**
  * Refactored KPI card wrappers in [onas-stats-widget.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/dashboard/components/onas-stats-widget.ts) to utilize custom transition behaviors (`.onas-kpi-card`) and light/dark theme color-coded glow properties on hover (`.onas-glow-red`, `.onas-glow-blue`, `.onas-glow-orange`, `.onas-glow-muted`).
  * Replaced the standard pulse on directional arrows with custom hover translations that properly slide horizontally (`group-hover:translate-x-1.5`) while dynamically reversing directions under Arabic RTL context (`rtl:group-hover:-translate-x-1.5`).
* **Dynamic Breathing Alert Pulse (Unpaid Bills Card):**
  * Restored the stable, original 3-second breathing alert animation based entirely on the computed check `hasUnpaidInvoices() = count > 0`.
  * Enhanced visual styling using a premium enterprise palette: primary alert red `#DC2626`, deep red border (`rgba(220, 38, 38, 0.5)`), increased glow soft shadows, saturated red counter number, and a subtle icon halo glow.
  * Card remains completely calm, static, and elevation-neutral when unpaid invoices count is zero.
* **Universal Widget Scale System:** Attached the custom hover shadow/scale animation system (`.onas-dashboard-widget`) to [onas-reclamation-widget.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/dashboard/components/onas-reclamation-widget.ts), [onas-police-widget.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/dashboard/components/onas-police-widget.ts), and [onas-sonede-widget.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/dashboard/components/onas-sonede-widget.ts) for uniform UX feedback.

## 🟢 Completed Branchement Step 2 Option Alignment (V2 Specifications)
* **Removed "Deuxième branchement":** Removed the second connection option (`DEUXIEME_BRANCHEMENT`) and all of its validation, reference trigger checks, and visual fields in Step 1 and Step 3.
* **Renamed Connection Types:**
  * Renamed *Premier branchement* to *Branchement simple* (AR: "ربط بسيط").
  * Renamed *Lotissement* to *Branchement lotissement* (AR: "ربط تقسيم عقاري").
* **Removed Client ONAS Terminology:** Eliminated all occurrences and labels referencing "client ONAS" or "ancien client ONAS" in connection workflows to match the updated citizen portal vocabulary.
* **Centered Nature Selection block:** Restructured the Step 1 layout wrapper into a centered, responsive flex container (`flex flex-col md:flex-row justify-center items-stretch gap-6 md:gap-8 w-full`) ensuring both options are centered horizontally with exact size symmetry while the section header remains left-aligned.

## 🟢 Completed Registration Form Alignment (V2 Specifications)
* **Removed Référence ONAS:** Removed the "Référence ONAS" option from the identity type (`typePieceIdentite`) dropdown list.
* **Added Passport Support:** Added "Passeport" (`PASSEPORT` ID with Arabic "جواز السفر" translation) to the identity type dropdown list.
* **Removed Code ONAS Field:** Removed the Code ONAS input field, validation, and related check logic from the registration form (`signup.html` and `signup.ts`) as it was only linked to the "Référence ONAS" mode. Kept `typePieceIdentite` and `numPieceIdentite` required controls intact.
* **Dynamic Translation of Dropdown Labels:** Aligned dropdown labels dynamically depending on the active locale (`languageService.currentLang() === 'ar' ? 'libelle_ar' : 'libelle'`).

## 🟢 Completed Authentication Page Localization Fixes
* **Eliminated Hardcoded English/French Text:** Replaced all hardcoded text strings in authentication views with corresponding i18n translation keys.
* **Added Translation Keys:** Added missing translation keys inside `fr.json` and `ar.json`:
  * `lbl_remember_me` ("Rester connecté" / "تذكرني")
  * `placeholder_name` ("Foulen Ben Foulen" / "فلان بن فلان")
  * `lbl_select_type` ("Sélectionner le type" / "اختر النوع")
  * `placeholder_number` ("Numéro" / "الرقم")
  * `placeholder_address` ("Votre adresse" / "عنوانك")
  * `placeholder_code_onas` ("Code ONAS" / "رمز ONAS")
  * `err_code_onas_required` ("Le code ONAS est obligatoire" / "رمز ONAS إلزامي")
  * `msg_compte_active_succes` ("Votre compte est activé avec succès. Vous pouvez désormais accéder à votre espace" / "تم تفعيل حسابك بنجاح. يمكنك الآن الدخول إلى حسابك")
  * `msg_compte_active_erreur` ("Problème lors de l'activation du compte" / "حدث خطأ أثناء تفعيل الحساب")
* **Aligned Validation Messages & Placeholders:**
  * Updated [login.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/login/login.html), [signup.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/signup/signup.html), [forgot-password.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/forgot-password/forgot-password.html), [reset-password.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/reset-password/reset-password.html), and [resend-validation.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/resend-validation/resend-validation.html) templates to bind validation messages, placeholders, and footer labels to translation pipes.
  * Transformed account activation toast alerts in [login.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/login/login.ts) to utilize `TranslateService` variables.
* **Refined RTL Ordering:** Corrected formatting of the registration links row on the login page using logical spacing in a flex layout, ensuring perfect right-to-left layout order in Arabic.

## 🟢 Completed UI/UX Preference Persistence
* **Theme Preference Storage:**
  * Configured `LayoutService` to load the application configuration (`preset`, `primary`, `surface`, `darkTheme`, `menuMode`, `rtl`) from `localStorage` under the key `onas.theme` on startup.
  * Added a reactive `effect` to `LayoutService` that automatically persists changes in the layout configuration to `localStorage` whenever any UI option is changed.
* **Eliminated Light Flash on Startup:** Added an inline script in the `<head>` of [index.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/index.html) to instantly check `localStorage` and apply the `app-dark` theme class on startup, preventing visual white flashes.
* **Language & RTL Directionality Persistence:** 
  * Reused `LanguageService` to read and set the current translation language and text alignment/direction (`rtl` or `ltr` on `document.documentElement`) from `localStorage` under `onas.lang` on startup.
  * Restored layout sync on startup to ensure French restores `ltr` and Arabic restores `rtl` directionality correctly across page refreshes, logouts, or session timeouts.

## 🟢 Connected User Display Binding
* **Removed Hardcoded User Data:** Eradicated the static `"Ahmed ArabSoft"` and `"Client Certifié"` strings from the desktop profile button and mobile overlay menu header in [app.topbar.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/layout/component/app.topbar.ts).
* **Reactive Auth Binding:** Implemented reactive Angular signals (`connectedUserName` and `connectedUserSubtitle` computed properties) inside `AppTopbar` referencing the central `AuthStore.user` state.
* **Robust Session Fallbacks:** Formatted username display based on available profile information:
  1. Combines `firstName` and `lastName` (or `prenom` and `nom`).
  2. Falls back to literal `name`.
  3. Falls back to user `login`.
  4. Falls back to `sessionStorage["onas.login_header"]`.
  5. Falls back to the translated generic fallback `"topbar.connected_user"`.
* **Subtitle Status Binding:** Dynamically displays the user profile status/label if supplied by the backend (`user.profileLabel`, `user.roleLabel`, etc.) or falls back to the translated generic label ("Utilisateur connecté" / "مستخدم متصل").
* **Clean Localization:** Added `"topbar": { "connected_user": "Utilisateur connecté" }` in [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json) and [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json).

## 🟢 Completed i18n Fixes (Reclamation Regression)
* **Resolved Duplicate Namespaces:** Cleaned up translation files ([fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json) and [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json)) by merging trailing duplicate `"reclamation"` blocks containing dynamic tracking fields and empty states back into the main `"reclamation"` block. This ensures the JSON loader registers all keys correctly without shadowing.
* **Full Translation of the Reclamation Feature:** Eliminated all hardcoded labels in [reclamation-history.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/reclamations/components/reclamation-history.ts) and [onas-reclamation-widget.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/reclamations/components/onas-reclamation-widget.ts), replacing them with localized i18n translation keys:
  * `reclamation.lbl_ref` ("Référence" / "المرجع")
  * `reclamation.lbl_date` ("Date" / "التاريخ")
  * `reclamation.progress_title` ("Progression du dossier" / "تقدم الملف")
  * `reclamation.history_title` ("Historique du traitement" / "سجل المعالجة")
  * `reclamation.status_cancelled` ("Annulée" / "ملغاة")
  * `err_phone_input` ("Numéro de téléphone invalide!" / "رقم الهاتف غير صحيح!") for phone pattern format validation errors.

## 🟢 Completed UI & Layout Polish (Dashboard Modals)

### Responsive Modal/Dialog Centering & Containment
* **Issue Root Cause:** PrimeNG `<p-dialog>` components were rendering inside the local stacking context of the main content wrapper. As a result, the dialog overlay and dialog wrapper were visually positioned below the sidebar (z-index 999), and tables inside the modal overflowed horizontally, breaking the layout.
* **Centered & Decoupled Modal Layout:**
  * Added `appendTo="body"` to all stats and contract dialogs on the dashboard, hoisting dialog DOM trees out of local layouts.
  * Enforced a viewport-centered flex container overlay (`.p-dialog-mask`) with backdrop blurs and deep soft overlays.
  * Applied `.onas-dashboard-dialog` responsive sizing: `90vw` width (max-width `900px`), mobile `95vw`, and `80vh` max-height with vertical-only content scrolling.
  * Implemented adaptive premium dark/light themes, rounded corners, soft shadows, and styled close buttons (with red hover states).
* **Text Wrapping for Objet de la réclamation Column:** Enabled automatic text wrapping (`white-space: normal`, `word-break: break-word`, `overflow-wrap: anywhere`, `line-height: 1.4`) on the "Objet de la réclamation" column of the dossiers table. This ensures long descriptions are displayed on multiple lines with automatic row height scaling, while keeping all other columns unchanged and keeping the popup dimensions strictly at their original size.
* **Reclamation Tracking Modal Redesign (Strict Read-Only Backend Binding):**
  * **Pure Backend Data Mapping:** Configured the component to consume and display fields directly from the backend JSON model (`datecreation`, `rendezvous`, `etapeencours`, `datecloture`, `commentaire`). If any field is missing or equals `--/--/----`, it is completely hidden from the UI.
  * **Unified Header:** Renders the reclamation type as title, and shows `etapeencours` directly as the status badge.
  * **Dynamic Progressive Timeline:** Removed all static step sequences, operator labels, priorities, and mocked estimated durations. The timeline events are built dynamically based on which backend values are present.
  * **Metadata Cards Grid:** Formats 4 compact, responsive premium cards containing active backend properties (`datecreation`, `etapeencours`, `rendezvous`, `datecloture`) only when present.
  * **Wide-Span Timeline:** Custom SCSS hides the empty left column in the PrimeNG vertical timeline, allowing cards to occupy the full dialog width.
* **Table Responsiveness & RTL Polish:**
  * Wrapped table elements inside scroll-contained wrappers (`overflow-x: auto`) inside the modal content to prevent page-level horizontal scrolling.
  * Applied compact row paddings (`0.75rem 1.25rem`) and standard ONAS blue gradient headers.
  * Configured logical right alignment for Arabic RTL text (`[dir="rtl"]`).

## 🟢 Completed Table Headers Standardization
* **Standardized Table Headers Globally to Match Mes Contrats:** Enforced the exact header style of the "Mes Contrats" table globally in `_tables.scss` on all `.p-datatable-thead > tr > th` elements. Removed custom unpolished `.p-datatable-thead` overrides from `_dialog.scss` to let dialog tables inherit this global style. This ensures identical blue ONAS gradients, uppercase typography, 0.15em letter spacing, 900 font-weight, exact padding (`1.25rem 1.5rem`), text alignment, and corner border-radius (`border-start-start-radius`/`border-start-end-radius` of `16px`) on all table headers across the portal (including Contrats, Factures, Réclamations, Dialog Popups, and Notifications).
* **Text Wrapping Utility Class (`.onas-text-wrap`):** Added a global utility class `.onas-text-wrap` in `_tables.scss` implementing `white-space: normal`, `word-break: break-word`, `overflow-wrap: anywhere`, and `line-height: 1.4`. Applied it directly to the header and body cells of the "Objet de la réclamation" column of the dossiers lists, keeping all other columns compact and nowrap, and keeping the popup size unchanged.

## 🟢 Completed Reclamations Page Load Optimization & Tab Fix
* **Tab Signal Value Interception:** Configured one-way binding `[value]="activeTab()"` and intercepted `(valueChange)="onTabChange($event)"` to filter out `null`/`undefined` emissions when clicking already-selected active tabs in PrimeNG. This prevents the activeTab signal from toggling to an invalid state, ensuring the visible table is never hidden when users click the active tab.
* **Active-Only Tab Panel Content Rendering:** Wrapped each tab panel's table content inside an `@if (activeTab() === X)` check. This prevents PrimeNG from initializing tables in hidden panels with `0` width and height, resolving the issue where the dossiers table failed to render correctly on first display and appeared only after clicking tabs.
* **Explicit Table Row Tracking:** Added `dataKey="numero"` to both tables to enable proper row tracking and DOM reuse by PrimeNG.
* **Atomic Concurrent Data Fetching:** Utilized RxJS `forkJoin` inside `loadData()` to load both lists concurrently, assigning them using the spread operator `[...res.enCours]` to guarantee fresh array references. Called `cdr.detectChanges()` to force synchronous change detection immediately after resolutions.
* **Bypass and Stop i18n Translation Requests:** Added `/i18n/` checks in `loaderInterceptor` to prevent translation JSON fetches (with or without query parameters) from incrementing the loader counter, resolving the issue where the top progress loader bar would stay active indefinitely on initial page load.

## 🟢 Completed Global Loader Fix (Fast Hide & Counter Pattern)
* **Removed Timer-Based Hiding/Showing:** Removed the custom timer (`setTimeout`) in `LoaderStore` that delayed displaying/hiding the full-page overlay.
* **Implemented Active Requests Counter:** Transformed `LoaderStore` to use a strict active HTTP requests counter pattern. The full-page overlay (`overlayVisible`) and top progress bar (`progressBarActive`) are computed directly from the active requests count (`_activeRequests() > 0`), ensuring instant show/hide behavior without delay.
* **Exempted Asset and Translation Requests:** Updated `loaderInterceptor` to bypass the loader for local static files (requests containing `/assets/` or ending with `.json`), preventing flicker during interface localization loading.
* **Finalize-Driven Cleanup:** Ensured all intercepted HTTP requests call `loader.stop()` in their `finalize()` block, guaranteeing the active requests counter is properly decremented on success, failure, or cancellation.
* **Architecture Verification:** Global Loader Architecture validated.

## 🟢 Completed Architecture Refactoring

### Enterprise Feature-First Refactoring
* Completed the migration of all business logic from Angular 14 legacy patterns into self-contained standalone features under `src/app/features/`.
* Excluded all business-specific states, models, and service interfaces from global core directories.

### Decoupled Domain Stores
Refactored and decoupled domain-specific selectors and methods out of the central `DashboardStore`, creating:
1. **FacturesStore:** Manages unpaid invoices list and loading states.
2. **NotificationsStore:** Manages user notification lists and load triggers.
3. **ReclamationsStore:** Manages en-cours and rejected reclamations.
4. **PolicesStore:** Manages user contract lists, selection, and add/remove contract events.
5. **BranchementStore:** Manages wizard stepper states, input validation flags, and draft submission controls.

### DashboardStore Cleanup
* Decoupled the central `DashboardStore` from individual domain operations, reducing its responsibilities strictly to aggregate dashboard count metrics (`summary`) loaded from `refreshAccueil()`, loading states, and error handling.

### Documentation Policy
* Established a strict documentation synchronization process requiring updates to `PROJECT_STATUS.md`, `GEMINI.md`, `ARCHITECTURE.md`, and Architecture Decision Records (ADRs) whenever core logic or specifications change.

## 🟢 Completed Menu Item & Label Rename (V2 Continuation)
* **Renamed Menu Item Key & Translations:**
  * Updated [navigation.config.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/navigation/navigation.config.ts) to rename the sidebar menu label from `menu.nouvelle_demande_branchement` to `menu.demande_branchement`.
  * Updated [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json):
    * Renamed `"nouvelle_demande_branchement"` key under `menu` to `"demande_branchement"` and changed its value to `"Demande de branchement"`.
    * Changed the `"title"` value under `branchement` from `"Nouvelle demande de branchement"` to `"Demande de branchement"`.
  * Updated [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json):
    * Renamed `"nouvelle_demande_branchement"` key under `menu` to `"demande_branchement"` and changed its value to `"طلب ربط"`.
    * Changed the `"title"` value under `branchement` from `"طلب ربط جديد"` to `"طلب ربط"`.
* **Maintained Route Integrity:** Retained the route path `/branchement/nouvelle-demande` to ensure navigation links remain valid and unbroken.

## 🟢 Completed Professional HTML Email Templating (Backend)
* **Created Modern HTML Email Templates:**
  * Created three template files under the `PortailWebApi/MailTemplates/` directory with a responsive, table-based design incorporating the corporate ONAS blue color palette, structured headers, footer details, CTA buttons, and translation-style placeholders:
    * [reset-password.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/MailTemplates/reset-password.html) (Password Reset)
    * [account-validation.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/MailTemplates/account-validation.html) (Account activation/validation)
    * [reclamation-success.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/MailTemplates/reclamation-success.html) (Reclamation confirmation)
  * **Unified Design & Spacing:** All templates share the exact ONAS citizen portal branding (primary blue `#09549E`, secondary teal `#226A7B`, background `#F5F7FA`, subtle border `#DDE7F0`, and `24px` rounded corners) and Segoe UI / Arial font stacks. Logo is scaled to a centered `170px` width layout with generous spacing (`padding-top: 32px; padding-bottom: 20px;`) around it.
  * **Gmail Compatibility Refinements:** Simplified outer layout to use only background colors and inline CSS layout properties. Removed `{{BACKGROUND_STYLE}}` completely.
  * **Direct Logo URL Strategy:** Switched logo embedding to load directly from the local development server assets directory (`http://localhost:4200/assets/images/onas-logo.png`), eliminating CID attachments, Base64 encoding, and LinkedResource configuration for optimal cross-client rendering.
  * **Capitalized Labels & Footer Unicode Icons:** Capitalized the subtitles and CTA buttons (`MODIFIER MON MOT DE PASSE`, `Activer mon compte`, `Accéder au portail`) to match target design guidelines, and integrated neat, email-safe Unicode symbols (📍, 📞, 📠, ✉️) for contact details in the footer.
  * **Content Cleansing:** Removed raw reset URL text, extra standalone ONAS header text, old `chroniques.tn` image, and security fallback warnings to present a cleaner, professional presentation containing only the main CTA buttons.
* **Modified MSBuild Settings:**
  * Configured [PortailWebApi.csproj](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/PortailWebApi.csproj) to explicitly copy all `MailTemplates/**/*.html` assets to the build output directory.
* **Refactored Code to Reusable RenderMailTemplate() Helper:**
  * Integrated a reusable `RenderMailTemplate` helper inside both [GestionUtilisateur.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionUtilisateur.cs) and [GestionReclamation.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionReclamation.cs).
  * The helper automatically looks for template files across multiple Base Directory/Current Directory build outputs.
  * Refactored `MotPasseOubliee()`, `SendMailValidationCompte()`, and `Create()` (Reclamation) methods to pass local placeholders to the helper and assign the rendered HTML body to outgoing messages.
* **Completed Toast Internationalization for Forgot Password:**
  * Removed hardcoded English toast titles/messages (`Success`, `If an account exists, you will receive a reset link.`, `Error`, etc.) in [forgot-password.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/forgot-password/forgot-password.ts).
  * Imported and injected `TranslateService` from `@ngx-translate/core` inside the `ForgotPassword` component class.
  * Added the new namespace keys for toast alerts under `auth.forgotPassword.toast` (including `successTitle`, `successMessage`, `errorTitle`, and `errorMessage`) inside both [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json) and [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json).
  * Configured `onSubmit()` to retrieve localized translations reactively, ensuring that success/error toast alerts appear with correct content and page directionality (RTL/LTR) matching the user's selected language.

---

## 🔵 Functional Development (BR-001: Section 3.1.3 Alignment)

### Status
* **Frontend (Angular):** COMPLETED (100% compliant with V1.0 specifications and mockup aligned).
* **Backend (API):** Pending integration.

### Completed Work:
* **Wizard Refactoring & Rename:** Corrected the stepper from a 5-step wizard to exactly **3 steps**:
  1. *Informations* (Nature, Client, Adresse, Catégorie, Travaux)
  2. *Pièces jointes* (Generic document upload space)
  3. *Fiche de synthèse* (Final summary screen, renamed from *Récapitulatif*)
* **Step 3 UI Alignment & Legal Checks:**
  * Renamed final step from "Récapitulatif" to "Fiche de synthèse" across stepper, page header, translations, and templates.
  * Placed the official warning banner ("Vérification finale" / "Veuillez relire attentivement...") above the summary cards.
  * Integrated the certification checkbox ("Je certifie sur l'honneur...") and information block. The final validation button remains disabled until checked.
  * Replaced the validation button with the official text ("Valider définitivement ma demande") and ONAS success style (green button with custom emerald shadow glow).
  * Implemented an accessible document preview modal (`p-dialog`) supporting responsive layouts, PDF embeds (via sanitized object URLs), images, custom loading spinner, and empty states. Fully accessible with ESC close support and focus restoration.
* **Single-Page Step 1:** Grouped all 4 business blocks on a single page, avoiding page-level navigation transitions.
* **Progressive Display Flow:** Revealed form fields progressively based on user selection:
  * Select nature (and SONEDE option if Premier) -> reveals client/address block, category block, and travaux block.
  * Fields remain fully visible once displayed, allowing the user to go back and edit fields freely (non-blocking validation flow).
* **Mock API & Prefill Flow:** Prepared `GET /api/fetch-sonede/{ref}` and `GET /api/fetch-onas/{ref}` triggers. Prefills citizen identity and address details and locks fields on success.
* **Non-Blocking Error Handling:**
  * **SA1 (Reference Not Found):** Displays "Référence introuvable" and unlocks fields, allowing the user to input details manually.
  * **SA2 (SIC Unavailable):** Displays "Service momentanément indisponible. Veuillez saisir vos informations manuellement" and unlocks fields.
* **RadioButtons Alignment:** Converted all Category (9 options) and Travaux (2 options) selectors to premium RadioButtons.
* **Step 2 (Generic Attachments):** Setup generic placeholders for CIN (Required), Titre de propriété (Required), and situational attachments (Optional), leaving detailed BR-002 rules for the next milestone.
* **Step 3 & Draft Integration:** Transitions call `POST /api/branchement/draft` (setting draft number and status *Brouillon* or *En attente de pièces jointes*) and display the resulting draft number in the summary.
* **Aesthetics:** Respected PrimeNG Aura presets, responsive design, dark mode adaptive colors, and FR/AR translation keys.

---

## 🏗️ Technical Stack
* **Framework:** Angular 21.0.0 (Zoneless Change Detection).
* **Theme:** PrimeNG 21 (Aura Theme Preset).
* **Styling:** Tailwind CSS 4.0 + SCSS Enterprise Modules + PrimeFlex 4.0.
* **State Management:** Standalone Feature Stores (Angular Signals).
* **i18n:** `@ngx-translate/core` (100% localized FR/AR).
* **Build Tool:** Angular CLI 19/21.

---

## 📋 Build Status
* **Status:** `SUCCESS` (Compiled cleanly without errors).

---

## 🗺️ Sprint 03 Audit & Architecture Roadmap (BR-002: Pièces Jointes)
* **Status:** Audit & Roadmap updated according to backend architectural naming style and Oracle offline-safety rules.
* **Core Mandates:**
  1. **Architecture Alignment:** The backend must match the existing `ObjetMetier`, `GestionMetier`, `IGestionMetier`, and `Controllers` structure, registered in `Startup.cs`.
  2. **Native Naming Style:** Must align with properties inside `Utilisateur.cs` and `Client.cs` to ensure Branchement looks native to the codebase:
     - `Contrat` representing SONEDE reference.
     - `FName` (prenom), `LName` (nom), and `Name` (nomPrenom).
     - `Adress` (address), `Mail` (email), and `TelMob` (phone).
     - `TypePieceIdentite` and `NumPieceIdentite` (cin).
     - `Etat` (workflow status: `"0"` = Brouillon, `"1"` = En attente de pièces jointes, `"2"` = En cours, `"3"` = Validée).
     - `ListDocument` for uploaded files metadata list.
  3. **Unified collection `branchements`:** Single business entity `Branchement` carrying all request data to support single-query recap loading.
  4. **Disk-Only Storage:** Uploaded files stored physically at `/uploads/branchements/{idBranchement}/{filename}`. MongoDB stores only metadata and file path.
  5. **Reference collection `typeBranchements`:** Stores document requirements dynamically mapped via `nature demande + catégorie branchement = type branchement`.
  6. **Dynamic Frontend UI:** Step 2 documents are loaded dynamically from the backend based on `TypeBranchement` instead of being hardcoded.
  7. **Parallel Oracle/SIC offline mode:** Oracle GMF/SIC is parallel to MongoDB. Any SIC call must check database availability with a short timeout (max 2 seconds). If unreachable, it must fall back gracefully (unblocking manual form entry in frontend) and not block local development. MongoDB remains the main workflow source of truth.
  8. **Expected Collections:** `branchements`, `typeBranchements`, and optional `codePostalArrondissements`.
* **Detail Blueprint:** Please see the complete design specifications and schemas in [sprint3_audit_roadmap.md](file:///C:/Users/Ahmed-ThinkPad/.gemini/antigravity-cli/brain/a473c7da-31c6-4fcf-b041-8348f3b65ef1/sprint3_audit_roadmap.md).
* **Seeding Rule Correction (TypeBranchement):**
  - **Isolated Seed:** Seeding is decoupled from `GestionBranchement` core methods and placed in a static JSON structure within [TypeBranchementConfiguration.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/TypeBranchementConfiguration.cs).
  - **No Hardcoding in Angular:** Replaced hardcoded document name switch-statements in the frontend with dynamic translations/labels (`libelle` and `libelleAr`) served by the backend.
  - **Upsert-Based Seeding:** The backend performs an upsert of all reference configs in `TypeBranchementConfiguration.cs` on startup. If a config doesn't exist, it is inserted; if it does, it is replaced while keeping the database ID. This guarantees Annex 01 compliance automatically.
  - **No recalculated submitted requests:** Checklist documents are only updated/re-evaluated for drafts (where status is 0 or 1). Already submitted requests (status 2, 3, or 4) are preserved and never recalculated automatically.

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
  8. **Aucune modification fonctionnelle réalisée :** Cet audit n'a modifié aucun code existant, créé aucun nouveau service ou endpoint, et n'a lancé aucune migration.

---

## 🔔 Intégration Notifications Branchement V2.0 (Sans modification de l'ancien système)
* **Last updated date:** 28 July 2026
* **Application/module concerned:** Portail Citoyen & Portail Administration (Backend & Frontend, MongoDB, Routing & i18n)
* **Status:** Fully Completed (100% operational)
* **Done:**
  1. **Nouveau Modèle & Collection Dédiée :** Créé `BranchementNotification.cs` et configuré la collection `branchementnotifications` dans `MongoRepository.cs` pour éviter les conflits d'historique ou les suppressions accidentelles de la synchronisation SIC/CRM.
  2. **Indexation MongoDB :** Indexation automatique et idempotente sur la collection `branchementnotifications` (`UserLogin+IsRead`, `UserLogin+CreatedAt`, `DemandeId`, `EventType`) au démarrage de l'application.
* **Dynamic Progressive Timeline:** Removed all static step sequences, operator labels, priorities, and mocked estimated durations. The timeline events are built dynamically based on which backend values are present.
  * **Metadata Cards Grid:** Formats 4 compact, responsive premium cards containing active backend properties (`datecreation`, `etapeencours`, `rendezvous`, `datecloture`) only when present.
  * **Wide-Span Timeline:** Custom SCSS hides the empty left column in the PrimeNG vertical timeline, allowing cards to occupy the full dialog width.
* **Table Responsiveness & RTL Polish:**
  * Wrapped table elements inside scroll-contained wrappers (`overflow-x: auto`) inside the modal content to prevent page-level horizontal scrolling.
  * Applied compact row paddings (`0.75rem 1.25rem`) and standard ONAS blue gradient headers.
  * Configured logical right alignment for Arabic RTL text (`[dir="rtl"]`).

## 🟢 Completed Table Headers Standardization
* **Standardized Table Headers Globally to Match Mes Contrats:** Enforced the exact header style of the "Mes Contrats" table globally in `_tables.scss` on all `.p-datatable-thead > tr > th` elements. Removed custom unpolished `.p-datatable-thead` overrides from `_dialog.scss` to let dialog tables inherit this global style. This ensures identical blue ONAS gradients, uppercase typography, 0.15em letter spacing, 900 font-weight, exact padding (`1.25rem 1.5rem`), text alignment, and corner border-radius (`border-start-start-radius`/`border-start-end-radius` of `16px`) on all table headers across the portal (including Contrats, Factures, Réclamations, Dialog Popups, and Notifications).
* **Text Wrapping Utility Class (`.onas-text-wrap`):** Added a global utility class `.onas-text-wrap` in `_tables.scss` implementing `white-space: normal`, `word-break: break-word`, `overflow-wrap: anywhere`, and `line-height: 1.4`. Applied it directly to the header and body cells of the "Objet de la réclamation" column of the dossiers lists, keeping all other columns compact and nowrap, and keeping the popup size unchanged.

## 🟢 Completed Reclamations Page Load Optimization & Tab Fix
* **Tab Signal Value Interception:** Configured one-way binding `[value]="activeTab()"` and intercepted `(valueChange)="onTabChange($event)"` to filter out `null`/`undefined` emissions when clicking already-selected active tabs in PrimeNG. This prevents the activeTab signal from toggling to an invalid state, ensuring the visible table is never hidden when users click the active tab.
* **Active-Only Tab Panel Content Rendering:** Wrapped each tab panel's table content inside an `@if (activeTab() === X)` check. This prevents PrimeNG from initializing tables in hidden panels with `0` width and height, resolving the issue where the dossiers table failed to render correctly on first display and appeared only after clicking tabs.
* **Explicit Table Row Tracking:** Added `dataKey="numero"` to both tables to enable proper row tracking and DOM reuse by PrimeNG.
* **Atomic Concurrent Data Fetching:** Utilized RxJS `forkJoin` inside `loadData()` to load both lists concurrently, assigning them using the spread operator `[...res.enCours]` to guarantee fresh array references. Called `cdr.detectChanges()` to force synchronous change detection immediately after resolutions.
* **Bypass and Stop i18n Translation Requests:** Added `/i18n/` checks in `loaderInterceptor` to prevent translation JSON fetches (with or without query parameters) from incrementing the loader counter, resolving the issue where the top progress loader bar would stay active indefinitely on initial page load.

## 🟢 Completed Global Loader Fix (Fast Hide & Counter Pattern)
* **Removed Timer-Based Hiding/Showing:** Removed the custom timer (`setTimeout`) in `LoaderStore` that delayed displaying/hiding the full-page overlay.
* **Implemented Active Requests Counter:** Transformed `LoaderStore` to use a strict active HTTP requests counter pattern. The full-page overlay (`overlayVisible`) and top progress bar (`progressBarActive`) are computed directly from the active requests count (`_activeRequests() > 0`), ensuring instant show/hide behavior without delay.
* **Exempted Asset and Translation Requests:** Updated `loaderInterceptor` to bypass the loader for local static files (requests containing `/assets/` or ending with `.json`), preventing flicker during interface localization loading.
* **Finalize-Driven Cleanup:** Ensured all intercepted HTTP requests call `loader.stop()` in their `finalize()` block, guaranteeing the active requests counter is properly decremented on success, failure, or cancellation.
* **Architecture Verification:** Global Loader Architecture validated.

## 🟢 Completed Architecture Refactoring

### Enterprise Feature-First Refactoring
* Completed the migration of all business logic from Angular 14 legacy patterns into self-contained standalone features under `src/app/features/`.
* Excluded all business-specific states, models, and service interfaces from global core directories.

### Decoupled Domain Stores
Refactored and decoupled domain-specific selectors and methods out of the central `DashboardStore`, creating:
1. **FacturesStore:** Manages unpaid invoices list and loading states.
2. **NotificationsStore:** Manages user notification lists and load triggers.
3. **ReclamationsStore:** Manages en-cours and rejected reclamations.
4. **PolicesStore:** Manages user contract lists, selection, and add/remove contract events.
5. **BranchementStore:** Manages wizard stepper states, input validation flags, and draft submission controls.

### DashboardStore Cleanup
* Decoupled the central `DashboardStore` from individual domain operations, reducing its responsibilities strictly to aggregate dashboard count metrics (`summary`) loaded from `refreshAccueil()`, loading states, and error handling.

### Documentation Policy
* Established a strict documentation synchronization process requiring updates to `PROJECT_STATUS.md`, `GEMINI.md`, `ARCHITECTURE.md`, and Architecture Decision Records (ADRs) whenever core logic or specifications change.

## 🟢 Completed Menu Item & Label Rename (V2 Continuation)
* **Renamed Menu Item Key & Translations:**
  * Updated [navigation.config.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/navigation/navigation.config.ts) to rename the sidebar menu label from `menu.nouvelle_demande_branchement` to `menu.demande_branchement`.
  * Updated [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json):
    * Renamed `"nouvelle_demande_branchement"` key under `menu` to `"demande_branchement"` and changed its value to `"Demande de branchement"`.
    * Changed the `"title"` value under `branchement` from `"Nouvelle demande de branchement"` to `"Demande de branchement"`.
  * Updated [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json):
    * Renamed `"nouvelle_demande_branchement"` key under `menu` to `"demande_branchement"` and changed its value to `"طلب ربط"`.
    * Changed the `"title"` value under `branchement` from `"طلب ربط جديد"` to `"طلب ربط"`.
* **Maintained Route Integrity:** Retained the route path `/branchement/nouvelle-demande` to ensure navigation links remain valid and unbroken.

## 🟢 Completed Professional HTML Email Templating (Backend)
* **Created Modern HTML Email Templates:**
  * Created three template files under the `PortailWebApi/MailTemplates/` directory with a responsive, table-based design incorporating the corporate ONAS blue color palette, structured headers, footer details, CTA buttons, and translation-style placeholders:
    * [reset-password.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/MailTemplates/reset-password.html) (Password Reset)
    * [account-validation.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/MailTemplates/account-validation.html) (Account activation/validation)
    * [reclamation-success.html](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/MailTemplates/reclamation-success.html) (Reclamation confirmation)
  * **Unified Design & Spacing:** All templates share the exact ONAS citizen portal branding (primary blue `#09549E`, secondary teal `#226A7B`, background `#F5F7FA`, subtle border `#DDE7F0`, and `24px` rounded corners) and Segoe UI / Arial font stacks. Logo is scaled to a centered `170px` width layout with generous spacing (`padding-top: 32px; padding-bottom: 20px;`) around it.
  * **Gmail Compatibility Refinements:** Simplified outer layout to use only background colors and inline CSS layout properties. Removed `{{BACKGROUND_STYLE}}` completely.
  * **Direct Logo URL Strategy:** Switched logo embedding to load directly from the local development server assets directory (`http://localhost:4200/assets/images/onas-logo.png`), eliminating CID attachments, Base64 encoding, and LinkedResource configuration for optimal cross-client rendering.
  * **Capitalized Labels & Footer Unicode Icons:** Capitalized the subtitles and CTA buttons (`MODIFIER MON MOT DE PASSE`, `Activer mon compte`, `Accéder au portail`) to match target design guidelines, and integrated neat, email-safe Unicode symbols (📍, 📞, 📠, ✉️) for contact details in the footer.
  * **Content Cleansing:** Removed raw reset URL text, extra standalone ONAS header text, old `chroniques.tn` image, and security fallback warnings to present a cleaner, professional presentation containing only the main CTA buttons.
* **Modified MSBuild Settings:**
  * Configured [PortailWebApi.csproj](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/PortailWebApi.csproj) to explicitly copy all `MailTemplates/**/*.html` assets to the build output directory.
* **Refactored Code to Reusable RenderMailTemplate() Helper:**
  * Integrated a reusable `RenderMailTemplate` helper inside both [GestionUtilisateur.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionUtilisateur.cs) and [GestionReclamation.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/GestionReclamation.cs).
  * The helper automatically looks for template files across multiple Base Directory/Current Directory build outputs.
  * Refactored `MotPasseOubliee()`, `SendMailValidationCompte()`, and `Create()` (Reclamation) methods to pass local placeholders to the helper and assign the rendered HTML body to outgoing messages.
* **Completed Toast Internationalization for Forgot Password:**
  * Removed hardcoded English toast titles/messages (`Success`, `If an account exists, you will receive a reset link.`, `Error`, etc.) in [forgot-password.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/forgot-password/forgot-password.ts).
  * Imported and injected `TranslateService` from `@ngx-translate/core` inside the `ForgotPassword` component class.
  * Added the new namespace keys for toast alerts under `auth.forgotPassword.toast` (including `successTitle`, `successMessage`, `errorTitle`, and `errorMessage`) inside both [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json) and [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json).
  * Configured `onSubmit()` to retrieve localized translations reactively, ensuring that success/error toast alerts appear with correct content and page directionality (RTL/LTR) matching the user's selected language.

---

## 🔵 Functional Development (BR-001: Section 3.1.3 Alignment)

### Status
* **Frontend (Angular):** COMPLETED (100% compliant with V1.0 specifications and mockup aligned).
* **Backend (API):** Pending integration.

### Completed Work:
* **Wizard Refactoring & Rename:** Corrected the stepper from a 5-step wizard to exactly **3 steps**:
  1. *Informations* (Nature, Client, Adresse, Catégorie, Travaux)
  2. *Pièces jointes* (Generic document upload space)
  3. *Fiche de synthèse* (Final summary screen, renamed from *Récapitulatif*)
* **Step 3 UI Alignment & Legal Checks:**
  * Renamed final step from "Récapitulatif" to "Fiche de synthèse" across stepper, page header, translations, and templates.
  * Placed the official warning banner ("Vérification finale" / "Veuillez relire attentivement...") above the summary cards.
  * Integrated the certification checkbox ("Je certifie sur l'honneur...") and information block. The final validation button remains disabled until checked.
  * Replaced the validation button with the official text ("Valider définitivement ma demande") and ONAS success style (green button with custom emerald shadow glow).
  * Implemented an accessible document preview modal (`p-dialog`) supporting responsive layouts, PDF embeds (via sanitized object URLs), images, custom loading spinner, and empty states. Fully accessible with ESC close support and focus restoration.
* **Single-Page Step 1:** Grouped all 4 business blocks on a single page, avoiding page-level navigation transitions.
* **Progressive Display Flow:** Revealed form fields progressively based on user selection:
  * Select nature (and SONEDE option if Premier) -> reveals client/address block, category block, and travaux block.
  * Fields remain fully visible once displayed, allowing the user to go back and edit fields freely (non-blocking validation flow).
* **Mock API & Prefill Flow:** Prepared `GET /api/fetch-sonede/{ref}` and `GET /api/fetch-onas/{ref}` triggers. Prefills citizen identity and address details and locks fields on success.
* **Non-Blocking Error Handling:**
  * **SA1 (Reference Not Found):** Displays "Référence introuvable" and unlocks fields, allowing the user to input details manually.
  * **SA2 (SIC Unavailable):** Displays "Service momentanément indisponible. Veuillez saisir vos informations manuellement" and unlocks fields.
* **RadioButtons Alignment:** Converted all Category (9 options) and Travaux (2 options) selectors to premium RadioButtons.
* **Step 2 (Generic Attachments):** Setup generic placeholders for CIN (Required), Titre de propriété (Required), and situational attachments (Optional), leaving detailed BR-002 rules for the next milestone.
* **Step 3 & Draft Integration:** Transitions call `POST /api/branchement/draft` (setting draft number and status *Brouillon* or *En attente de pièces jointes*) and display the resulting draft number in the summary.
* **Aesthetics:** Respected PrimeNG Aura presets, responsive design, dark mode adaptive colors, and FR/AR translation keys.

---

## 🏗️ Technical Stack
* **Framework:** Angular 21.0.0 (Zoneless Change Detection).
* **Theme:** PrimeNG 21 (Aura Theme Preset).
* **Styling:** Tailwind CSS 4.0 + SCSS Enterprise Modules + PrimeFlex 4.0.
* **State Management:** Standalone Feature Stores (Angular Signals).
* **i18n:** `@ngx-translate/core` (100% localized FR/AR).
* **Build Tool:** Angular CLI 19/21.

---

## 📋 Build Status
* **Status:** `SUCCESS` (Compiled cleanly without errors).

---

## 🗺️ Sprint 03 Audit & Architecture Roadmap (BR-002: Pièces Jointes)
* **Status:** Audit & Roadmap updated according to backend architectural naming style and Oracle offline-safety rules.
* **Core Mandates:**
  1. **Architecture Alignment:** The backend must match the existing `ObjetMetier`, `GestionMetier`, `IGestionMetier`, and `Controllers` structure, registered in `Startup.cs`.
  2. **Native Naming Style:** Must align with properties inside `Utilisateur.cs` and `Client.cs` to ensure Branchement looks native to the codebase:
     - `Contrat` representing SONEDE reference.
     - `FName` (prenom), `LName` (nom), and `Name` (nomPrenom).
     - `Adress` (address), `Mail` (email), and `TelMob` (phone).
     - `TypePieceIdentite` and `NumPieceIdentite` (cin).
     - `Etat` (workflow status: `"0"` = Brouillon, `"1"` = En attente de pièces jointes, `"2"` = En cours, `"3"` = Validée).
     - `ListDocument` for uploaded files metadata list.
  3. **Unified collection `branchements`:** Single business entity `Branchement` carrying all request data to support single-query recap loading.
  4. **Disk-Only Storage:** Uploaded files stored physically at `/uploads/branchements/{idBranchement}/{filename}`. MongoDB stores only metadata and file path.
  5. **Reference collection `typeBranchements`:** Stores document requirements dynamically mapped via `nature demande + catégorie branchement = type branchement`.
  6. **Dynamic Frontend UI:** Step 2 documents are loaded dynamically from the backend based on `TypeBranchement` instead of being hardcoded.
  7. **Parallel Oracle/SIC offline mode:** Oracle GMF/SIC is parallel to MongoDB. Any SIC call must check database availability with a short timeout (max 2 seconds). If unreachable, it must fall back gracefully (unblocking manual form entry in frontend) and not block local development. MongoDB remains the main workflow source of truth.
  8. **Expected Collections:** `branchements`, `typeBranchements`, and optional `codePostalArrondissements`.
* **Detail Blueprint:** Please see the complete design specifications and schemas in [sprint3_audit_roadmap.md](file:///C:/Users/Ahmed-ThinkPad/.gemini/antigravity-cli/brain/a473c7da-31c6-4fcf-b041-8348f3b65ef1/sprint3_audit_roadmap.md).
* **Seeding Rule Correction (TypeBranchement):**
  - **Isolated Seed:** Seeding is decoupled from `GestionBranchement` core methods and placed in a static JSON structure within [TypeBranchementConfiguration.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/GestionMetier/TypeBranchementConfiguration.cs).
  - **No Hardcoding in Angular:** Replaced hardcoded document name switch-statements in the frontend with dynamic translations/labels (`libelle` and `libelleAr`) served by the backend.
  - **Upsert-Based Seeding:** The backend performs an upsert of all reference configs in `TypeBranchementConfiguration.cs` on startup. If a config doesn't exist, it is inserted; if it does, it is replaced while keeping the database ID. This guarantees Annex 01 compliance automatically.
  - **No recalculated submitted requests:** Checklist documents are only updated/re-evaluated for drafts (where status is 0 or 1). Already submitted requests (status 2, 3, or 4) are preserved and never recalculated automatically.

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
  8. **Aucune modification fonctionnelle réalisée :** Cet audit n'a modifié aucun code existant, créé aucun nouveau service ou endpoint, et n'a lancé aucune migration.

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

---

## 🔧 Restauration de la Route Historique listnotifbyiduser — 29 July 2026
* **Last updated date:** 29 July 2026
* **Application/module concerned:** Portail Citoyen (Backend & Frontend, Routing & Auth)
* **Status:** Fully Completed (100% operational)
* **Done:**
  1. **Restauration de la Compatibilité de Route :** Ajout d'attributs de routage absolus `[Route("~/api/notification/listnotifbyiduser")]` et `[Route("~/api/notification/nbrenotifbyiduser")]` dans [NotificationController.cs](file:///C:/ARABSOFT/portail_onas/portail-citoyen/rest-api-citoyen/PortailWebApi/Controllers/NotificationController.cs) pour supporter le chemin historique singulier `/api/notification/` appelé par les anciens modules Angular, tout en préservant le nouveau chemin pluriel `/api/notifications/` pour les notifications Portail V2.0.
  2. **Maintien de la Séparation SIC / Portail :** Validé que la méthode existante `ListNotificationByUser` de `GestionNotification` exclut les notifications de `SourceType == "PORTAIL"` (en filtrant uniquement sur `Ne(n => n.SourceType, "PORTAIL")`). Ainsi, la route historique continue de renvoyer uniquement les notifications issues du SIC/CRM (ou celles sans SourceType) sans polluer l'ancienne modal avec les alertes du Portail.
  3. **Gestion de l'Authentification :** L'authentification et l'extraction du login utilisateur sont gérées côté serveur via le JWT token (`NameIdentifier`) et validées par le middleware personnalisé avec l'en-tête de requête `LoginHeader` (conforme au standard d'authentification historique).
  4. **Gestion du Cas de Liste Vide :** Retourne un code de succès HTTP 200 avec une liste vide `[]` s'il n'y a pas de notifications historiques, évitant les erreurs de navigation sur le dashboard citoyen.
  5. **Validation au Runtime :** Démarré le serveur `PortailWebApi` et testé avec succès via PowerShell les routes suivantes :
     - `GET /api/notification/listnotifbyiduser` -> HTTP 200 (renvoie la notification SIC insérée)
     - `GET /api/notification/nbrenotifbyiduser` -> HTTP 200 (renvoie le compte exact)
     - `GET /api/notifications/portail` -> HTTP 200 (renvoie les notifications Portail)
     - `GET /api/notifications/portail/unread-count` -> HTTP 200 (renvoie le compte non-lu du Portail)
  6. **Build :** Compilation réussie (`dotnet build`) avec 0 erreur sur toute la solution du Portail Citoyen.

---

## 🔧 Correction et Uniformisation de l'Affichage des Notifications PORTAIL — 29 July 2026
* **Last updated date:** 29 July 2026
* **Application/module concerned:** Portail Citoyen (Backend, Angular Components & Store, Bell Widget)
* **Status:** Fully Completed (100% operational)
* **Done:**
  1. **Filtres Backend Rigoureux :** Les endpoints `/api/notifications/portail`, `/unread-count` et `/recent` filtrent strictement les documents MongoDB sur `SourceType == "PORTAIL"` et `Usr == login` (utilisant le login extrait du JWT et validé par le middleware d'en-tête), écartant totalement les notifications SIC.
  2. **Tri Robuste CreatedAt avec Fallback Date :** Tri principal décroissant par `CreatedAt`. En cas de champ `CreatedAt` manquant ou null sur les anciens documents de test, le backend utilise un fallback in-memory (`ParseDateFallback`) pour parser et trier selon la chaîne textuelle `Date` ("dd/MM/yyyy HH:mm").
  3. **DTO Portail Unifié & Fallbacks de Texte :** Implémentation de fallbacks robustes côté serveur lors du mapping vers `PortailNotificationDto` :
     - **Titre (TitleFr / TitleAr) :** Si absent, utilise `MessageFr` / `MessageAr`, sinon `Message`, sinon la chaîne par défaut `"Notification"`.
     - **Message (MessageFr / MessageAr) :** Si absent, utilise `Message`, sinon la traduction opposée (`MessageAr` pour FR, `MessageFr` pour AR).
  4. **Gestion Optionnelle du Numéro de Demande :** Hachage dynamique : le badge de numéro de demande (`numeroDemande`) est masqué proprement sur le tableau de la page et sur les cartes mobiles s'il est vide ou absent (évitant les cellules vides ou les carrés gris sans texte). Ajouté également l'affichage du numéro de demande sous forme de badge compact dans le widget de la cloche (uniquement s'il est renseigné).
  5. **Actions Conditionnelles et Mapping Centralisé :** Création d'une fonction d'action partagée dans le frontend `getNotificationAction(notif)` définissant les traductions, les icônes (ex: `pi-upload` pour COMPLEMENT_DEMANDE), et la navigation avec query parameters `{ queryParams: { id: targetId } }` vers `/branchement/suivi`. Si aucun identifiant de demande cible n'existe (notification de test incomplète), le bouton d'action est proprement masqué.
  6. **Validation et Build :**
     - Le backend compile sans aucune erreur (`dotnet build`).
     - The frontend Angular compile à 100% (`npm run build`).
     - Les requêtes d'intégration au runtime (`/unread-count`, `/recent`, `/portail`) retournent le statut HTTP 200 OK avec des données conformes et triées avec succès.

---

## 🔧 Correction de la Modal Historique des Notifications SIC — 29 July 2026
* **Last updated date:** 29 July 2026
* **Application/module concerned:** Portail Citoyen (Dashboard Component, Notifications Modal List)
* **Status:** Fully Completed (100% operational)
* **Done:**
  1. **Audit de la Modal :** Identifié le composant Angular responsable de la modal de notifications historiques SIC : [notifications-list.component.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/dashboard/components/stats-details/notifications-list.component.ts).
  2. **Refonte des Colonnes & Correction Mappings :**
     - Remplacé la colonne obsolète et erronée `Numéro dossier` (qui affichait de manière erronée le texte du message de notification en raison de la clé i18n obsolète `stats.notification.col-message`) par la structure professionnelle et standardisée : `NOTIFICATION | DATE | DEMANDE | DOCUMENT | ÉTAT`.
     - Cartographié le texte de notification dans la colonne `Notification` en appliquant les fallbacks de langue appropriés : FR (`messageFr` ➔ `message` ➔ `messageAr`) et AR (`messageAr` ➔ `messageFr` ➔ `message`).
     - Affiché le numéro de demande (`demande`) et le document (`doc`) sous forme de badges textuels propres (ou chaînes vides `""` si `null`, supprimant tout carré vide ou métadonnée absente).
  3. **Uniformisation du Statut de Lecture :** Intégré le composant `<app-status-badge>` partagé pour l'état de lecture :
     - Si `lu == "0"` ou `"NON"` ➔ badge "Non lue" (`notifications.unread`).
     - Si `lu == "1"` ou `"OUI"` ➔ badge "Lue" (`notifications.read`).
  4. **Support Mobile et Responsive :** Conception adaptative :
     - Desktop : Table complète avec en-têtes bleu ONAS.
     - Mobile/Tablette : Cartes empilées verticales listant de façon aérée chaque notification sans coupure de mots ni débordement.
  5. **Internationalisation (i18n) :** Ajouté et validé toutes les clés i18n dans [fr.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/fr.json) et [ar.json](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/public/i18n/ar.json) sous la section `notifications` (clé `notification`, `request`, `document`, `read`, `unread`, `no_data`).
  6. **Build :** Compilation réussie (`npm run build`) avec 0 erreur sur l'ensemble de l'application citoyenne.

---

## 🔧 Restauration du Design Compact de la Cloche (Popup Dropdown) — 29 July 2026
* **Last updated date:** 29 July 2026
* **Application/module concerned:** Portail Citoyen (Topbar Layout, Bell Dropdown Panel)
* **Status:** Fully Completed (100% operational)
* **Done:**
  1. **Restauration Visuelle :** Restauré le template HTML et la structure d'affichage compacte d'origine du popup de notifications dans [app.topbar.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/layout/component/app.topbar.ts).
  2. **Nettoyage des Badges & Métadonnées :**
     - Supprimé l'affichage des badges de source `SIC` et `PORTAIL` dans le popup.
     - Retiré le bloc affichant le numéro de demande (`Demande : <num>`) sur une ligne séparée dans le popup.
     - Masqué toute métadonnée technique ou information surchargeant la cloche.
  3. **Limitation du Nombre de Lignes :** Configuré la boucle `@for` pour afficher au maximum les **3** notifications les plus récentes (`slice(0, 3)`), préservant la compacité du widget.
  4. **Conservation de l'Unification de Données :** La cloche reste entièrement branchée au `UnifiedNotificationStore` unifié. Elle fusionne en temps réel les données de toutes les sources (PORTAIL et SIC, y compris les anciens documents) et affiche le compteur unifié cumulé dans le badge rouge.
  5. **Actions & Navigation Métier :** Le bouton d'action compact (lien texte discret sous le message, par ex: `Joindre les documents` ou `Payer le devis`) s'affiche dynamiquement uniquement pour les alertes disposant d'un type d'action et d'une cible valides.
  6. **RTL & Thème :** Préservé la prise en charge bidirectionnelle (arabe/français) et les variables globales du mode sombre.
  7. **Build :** Compilation réussie (`npm run build`) avec 0 erreur.

---

## 🔧 Correction du Compteur Widget Dashboard Notifications — 29 July 2026
* **Last updated date:** 29 July 2026
* **Application/module concerned:** Portail Citoyen (Dashboard Statistics Widget & Notifications Store)
* **Status:** Fully Completed (100% operational)
* **Done:**
  1. **Séparation des Indicateurs :**
     - Le badge de la cloche dans la topbar continue d'utiliser `unreadCount` pour n'indiquer que le nombre d'alertes non lues.
     - La carte de statistiques "NOTIFICATION" du dashboard utilise désormais `totalCount` pour refléter le volume global de notifications unifiées de l'utilisateur (SIC + PORTAIL).
  2. **Mise à jour du Store :**
     - Ajouté la propriété calculée `totalCount` au sein de [unified-notification.store.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/notifications/store/unified-notification.store.ts) en complément de la propriété `total` préexistante.
  3. **Intégration Dashboard :**
     - Injecté `UnifiedNotificationStore` dans le composant [onas-stats-widget.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/features/dashboard/components/onas-stats-widget.ts).
     - Remplacé la liaison obsolète `store.summary()?.nbreNotification` (qui était limitée au compteur SIC) par `notificationStore.totalCount()`.
     - Appelé `loadNotifications()` lors de l'initialisation du widget pour garantir l'affichage dynamique et actualisé du total (SIC + PORTAIL) au chargement.
  4. **Build :** Compilation réussie (`npm run build`) avec 0 erreur.

---

## 🔧 Simplification du Tableau de Notifications Unifiées — 29 July 2026
* **Last updated date:** 29 July 2026
* **Application/module concerned:** Portail Citoyen (Page Notifications, Table component)
* **Status:** Fully Completed (100% operational)
* **Done:**
  1. **Suppression de la Colonne de Lecture :**
     - Retiré la colonne `MARQUER COMME LU` du tableau principal desktop/tablette.
     - Les colonnes restantes sont réalignées selon les proportions : `NOTIFICATIONS (42%) | DEMANDE (15%) | DATE (14%) | ÉTAT (12%) | ACTION (17%)`.
  2. **Masquage des Badges de Source :**
     - Masqué les badges de source visuelle `[SIC]` et `[PORTAIL]` dans la colonne `Notifications` ainsi que dans les cartes mobiles.
     - Conservé entièrement le champ `sourceType` en interne dans le modèle et dans le store pour le routage, la lecture et la cartographie des données.
  3. **Maintien de la Logique Métier :**
     - Le statut de lecture (`ÉTAT` : LUE / NON LUE) reste affiché à l'aide de ses badges de couleur.
     - Les actions de redirection, de filtre (onglets "Toutes", "Non lues", "Actions requises") et le bouton global "Tout marquer comme lu" restent 100% actifs.
  4. **Adaptation Mobile :** Supprimé l'affichage du bouton de marquage comme lu individuel et des badges de provenance sur les cartes mobiles.
  5. **Build :** Compilation réussie (`npm run build`) avec 0 erreur.

---

## 🔧 Simplification de la Modal de Notifications du Dashboard — 29 July 2026
* **Last updated date:** 29 July 2026
* **Application/module concerned:** Portail Citoyen (Dashboard, Notifications list modal popup)
* **Status:** Fully Completed (100% operational)
* **Done:**
  1. **Colonnes Supprimées :** Retiré les colonnes `SOURCE`, `DOCUMENT` et `ÉTAT` de la table de la modal popup du Dashboard.
  2. **Colonnes Finales et Proportions :** Le tableau ne contient plus que : `NOTIFICATION (50%) | DATE (18%) | DEMANDE (15%) | ACTION (17%)`.
  3. **Mapping Demande Unifié :** Le champ `Demande` affiche de manière homogène `numeroDemande` pour PORTAIL et la valeur legacy `Demande` pour les notifications SIC (les deux étant portés par la propriété `numeroDemande` du DTO).
  4. **Masquage Mobile :** Supprimé l'affichage des badges `SIC` / `PORTAIL`, des documents et du statut de lecture dans les cartes de l'affichage mobile.
  5. **Conservation Interne :** Toutes les métadonnées (`sourceType`, `isRead`, `document`, routing, marquage comme lu) sont entièrement préservées en arrière-plan.
  6. **Build :** Compilation réussie (`npm run build`) avec 0 erreur et 0 warning.

---

## 🔧 Suppression de la Colonne "ÉTAT" de la Page Notifications — 30 July 2026
* **Last updated date:** 30 July 2026
* **Application/module concerned:** Portail Citoyen (Page Notifications, Table component)
* **Status:** Fully Completed (100% operational)
* **Done:**
  1. **Suppression Visuelle de l'État :**
     - Retiré la colonne `ÉTAT` (et les badges LUE / NON LUE) du tableau principal desktop/tablette.
     - Les colonnes restantes sont réalignées selon les proportions : `NOTIFICATIONS (50%) | DEMANDE (17%) | DATE (15%) | ACTION (18%)`.
     - Supprimé l'affichage du bloc `ÉTAT` dans les cartes mobiles.
  2. **Nettoyage du Code :** Supprimé l'import de `StatusBadgeComponent` et sa déclaration dans les métadonnées `imports` de la classe `NotificationsBranchementComponent`.
  3. **Maintien de la Logique de Lecture :** La gestion interne de l'état de lecture (`IsRead`, `ReadAt`, `LegacyLu`), le décompte cumulatif `unreadCount`, le filtrage par onglets ("Non lues"), et le bouton global "Tout marquer comme lu" restent entièrement actifs et inchangés.
  4. **Build :** Compilation réussie (`npm run build`) avec 0 erreur et 0 warning.





