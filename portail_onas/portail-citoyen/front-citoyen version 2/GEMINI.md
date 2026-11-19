# Migration ONAS Project Instructions & AI Context

This document provides foundational mandates for the migration of the ONAS project from Angular 14 to Angular 21 (Zoneless) using the Sakai template. All AI agent activities must strictly adhere to these guidelines.

---

## 1. Project Architecture (Current)
* **Framework:** Angular 21 (Zoneless Change Detection). Change detection is reactive, driven purely by Signal updates. `zone.js` is not loaded.
* **Template:** Sakai (PrimeNG based).
* **Theming:** PrimeNG Aura preset, with fully adaptive variables for dark mode (`.app-dark`).
* **Styling:** Tailwind CSS 4.0, PrimeFlex 4.0, and central SCSS modules.
* **State Management:** Standalone Feature Stores using Angular Signals.

## 2. Directory Structure (Feature-First Architecture)
* **`src/app/core/`:** Global singletons, configuration, guards, interceptors, and application-wide utility components.
* **`src/app/shared/`:** Purely reusable UI components (`PageHeader`, `EmptyState`, `StatusBadge`, `TopProgressBar`, `LoaderOverlay`), directives, and pipes with zero feature dependencies.
* **`src/app/features/`:** Self-contained business modules. No local feature states or services are allowed in `core` or `shared`. Structure of a feature:
  * `components/`: UI widgets and sub-forms.
  * `services/`: Specific API communication services.
  * `store/`: Standalone Signal-based state store.
  * `models/`: Domain TypeScript types and interfaces.
  * `<feature>.component.ts`: Main view container.

## 3. Store Architecture (Signals Pattern)
Every feature store (`FacturesStore`, `NotificationsStore`, `ReclamationsStore`, `PolicesStore`, `BranchementStore`) follows a consistent layout:
1. **Private Signal State:** Mutable state properties (e.g. `_loading = signal(false)`, `_formData = signal<T>(...)`).
2. **Public Selectors:** Exposes read-only signals (e.g. `loading = this._loading.asReadonly()`).
3. **Actions:** Standard methods executing async HTTP calls using feature services, updating private signals within completion callbacks (utilizing `finalize()` to reset loading flags).
4. **Parallel Requests Synchronization:** When a component or action requires loading data from multiple async endpoints concurrently, always utilize RxJS `forkJoin` to execute requests in parallel, and wrap the stream in a single `finalize()` operator to terminate the loading state. This ensures that the page change detection cycle receives all data atomically, avoiding intermediate empty state rendering or premature loader termination.

## 4. Coding Conventions & RTL/Arabic Standards
* **RTL Support:** Arabic uses `dir="rtl"`, French uses `dir="ltr"`. Document directionality is updated in `AppTopbar` and read from `document.documentElement.dir`.
* **CSS Logical Properties:** Always prefer logical layout properties to ensure automated LTR/RTL support:
  * `margin-inline-start / end` instead of `margin-left / right`.
  * `padding-inline-start / end` instead of `padding-left / right`.
  * `inset-inline-start / end` instead of `left / right`.
  * `text-align: start / end` instead of `left / right`.
* **Icon Mirroring:** Directional icons (e.g., arrows, chevrons) must include the `rtl:rotate-180` Tailwind class to flip direction when Arabic is selected.
* **Translations:** Hardcoded text is forbidden. Use `@ngx-translate/core` translation pipes (`{{ 'key' | translate }}`).
* **JSON Namespace Integrity:** Translation keys must remain strictly grouped under single namespaces inside `ar.json` and `fr.json` to prevent duplicate key regressions. Trailing duplicate namespace blocks are strictly forbidden.
* **i18n Validation & Placeholders:** All placeholder inputs, required validations, footers, and dynamically pushed alert messages must be loaded from translate files using key bindings instead of hardcoding static language strings.
* **Dynamic Session User Binding:** Always bind topbar and layout user details to computed signals consuming `AuthStore.user` rather than static placeholders to maintain consistency across profile modifications and logins.

## 5. Dashboard Architecture
* **Decoupled Widgets:** Widgets and detail components on the dashboard consume their respective standalone domain stores directly (e.g., `onas-police-widget` injects `PolicesStore`).
* **Lean DashboardStore:** The central `DashboardStore` is fully decoupled from domain features and processes only general aggregates (`summary` metrics from `refreshAccueil()`), dashboard loading, and error states.
* **Responsive Dialog & Table Polish:** Dashboard popups (`p-dialog`) must be decoupled using `appendTo="body"` and styled using `styleClass="onas-dashboard-dialog"` to keep them viewport-centered, above the sidebar layout (overlay z-index 2000), responsive (desktop 90vw max-width 900px, mobile 95vw), and contain internal table horizontal scrolling without page-level overflow. All application tables (Contrats, Factures, Réclamations, Dialogs, etc.) must share the global table styles defined in `_tables.scss` (gradient blue ONAS background, rounded start/end header cells, custom padding, and font-weight 900) instead of duplicating style rules locally.
* **Reclamation Tracking Modal:** The tracking timeline modal utilizes `.custom-timeline` to suppress the opposite left column in vertical `p-timeline` components, allowing event cards to stretch across the full modal width. Modal dialog parameters must specify `styleClass="onas-dashboard-dialog"` and `appendTo="body"`. The frontend must only display real backend fields (`datecreation`, `rendezvous`, `etapeencours`, `datecloture`, `commentaire`) as dynamic events, without inventing simulated steps or mock properties like priority, operator, or duration.

## 6. Branchement Implementation (BR-001)
* **3-Step Layout:** Core workflow is implemented in 3 steps: Informations (Step 1), Pièces jointes (Step 2), and Fiche de synthèse (Step 3).
* **Step 1 Progressive Sections:** Implemented on a single page with four sections: Nature, Client & Adresse, Catégorie, and Travaux. Sections are revealed progressively based on user choices and remain open for back-and-forth editing.
* **SIC Verification (blur/Enter/length):** Removing verify buttons, checks on SONEDE/ONAS references are triggered automatically on `blur`, `Enter` keypress, or when the reference matches standard valid formats (e.g. 8 characters).
* **Manual Fallback (SA1 / SA2):** Prefills and locks fields on verification success. If the reference is not found (SA1) or the service is offline (SA2), fields are unlocked to allow manual typing without blocking.
* **RadioButtons:** Form choices for Category and Travaux are rendered as RadioButtons.
* **POST Draft:** Moving from Step 1 to Step 2 triggers `POST /api/branchement/draft`. The draft number (e.g., `BR-123456`) and status are stored and displayed in Step 3.
* **Menu and Title Rename:** The user-facing label and menu configuration were renamed from "Nouvelle demande de branchement" to "Demande de branchement" (FR) / "طلب ربط" (AR) while keeping the underlying route path `/branchement/nouvelle-demande` intact.

## 7. Documentation Strategy
* Keep `PROJECT_STATUS.md`, `GEMINI.md`, `ARCHITECTURE.md`, and `docs/DECISIONS.md` synchronized after every session to maintain single sources of truth.

## 8. Global Loader & HTTP Interceptor Architecture
* **Active Requests Tracking:** The global loader is managed via `LoaderStore` using a clean signal-based request counter. It has no timers or setTimeout delays.
* **Reactive Bindings:** Components consume `LoaderStore.overlayVisible` or `LoaderStore.progressBarActive` (which are computed signals based on the request count > 0).
* **Interceptor Integration:** `loaderInterceptor` intercepts outgoing HTTP requests, increments the counter immediately on start, and decrements it in the `finalize()` block (which handles success, error, and cancellation).
* **Bypass Rules:** Requests containing `/assets/`, `/i18n/`, or ending with `.json` (like local translations) are skipped to avoid flickering the global loader overlay or keeping it stuck on static/local resources.
* **Architecture Verification:** Global Loader Architecture validated.

## 9. Password Reset, Account Activation & Legacy Route Handling
* **Legacy Link Interception & Routing:** 
  * Unauthenticated routes targeting legacy password reset URLs (e.g. `/dashboard#/security/changepw?idchng=...&cle=...`) are intercepted at both the guard ([auth.guards.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/guards/auth.guards.ts)) and login component ([login.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/login/login.ts)) levels, routing the user directly to the public `/auth/reset-password` interface.
  * Old account activation links targeting `/security/login?id=...` or `/login?id=...` are redirected to `/auth/login?id=...` using explicit redirect route configurations in [app.routes.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app.routes.ts) while preserving query parameters.
* **Account Activation Flow:**
  * When `id` is present on login initialization, [login.ts](file:///C:/ARABSOFT/portail_onas/portail-citoyen/front-citoyen%20version%202/portail-citoyen/src/app/core/pages/auth/login/login.ts) triggers the validation API `Validation(id)` from `AuthService` while setting the `loading` signal to disable manual input.
  * Uses the `activationProcessed` flag to safeguard against duplicate triggers and repeat toast notifications on route changes or component updates.
  * Displays localized PrimeNG toast alerts using the keys `auth.activation.successTitle`, `auth.activation.successMessage`, `auth.activation.errorTitle`, and `auth.activation.errorMessage` from translation resources.
  * Cleans up query parameters using standard Router navigation `this.router.navigate([], { queryParams: { id: null }, queryParamsHandling: 'merge', replaceUrl: true })`.
* **Backend Payload Binding:** The Reset Password form reads `idchng` and `cle` parameters and maps them to the backend endpoint `/utilisateur/changempd` via `AuthService.resetPassword()` using `idString` and `cle` keys.
* **Email Template Loading & Link Formatting:** Outgoing email notifications (including password reset, account validation, and reclamation confirmations) load their respective responsive HTML templates from the `MailTemplates/` directory (copied to build outputs via MSBuild rules in `PortailWebApi.csproj`), replacing dynamic placeholders (like `{{RESET_LINK}}`, `{{ACTIVATION_LINK}}`, `{{USER_LOGIN}}`, `{{SUPPORT_EMAIL}}`, and `{{CURRENT_YEAR}}`) using a reusable `RenderMailTemplate` helper method, with robust inline HTML fallbacks if template files are missing. Logos are loaded directly via a static URL (`http://localhost:4200/assets/images/onas-logo.png`), and SMTP messages are sent without a sender display prefix.
  * In `SendMailValidationCompte`, the `activationLink` is generated cleanly by removing any `#` or trailing slashes from the host value and appending `/security/login?id=` followed by `IdString`.
  * `IdString` is guaranteed to be populated by falling back to `Id.ToString()` inside `SendMailValidationCompte`, and a fallback is added during database insertion inside `Create()` to reload the user profile by login from MongoDB if the driver does not auto-populate the `Id` object.

## 10. Resend Validation Email & Remember Me Behavior
* **Resend Validation Email:** Toggling the resend validation email link routes the user to the public `/auth/resend-validation` view. It triggers a POST call to `/utilisateur/reenvoimailvalid` with `{ login }` in the payload, showing a success message (`alrt_mail_conf`) or error message (`error.msg-err-sys`).
* **Remember Me Persistence:**
  * Enabled via checking "Remember me" on the Login form.
  * When checked, `AuthStore` persists the token and user details in `localStorage`. When unchecked, it uses `sessionStorage`.
  * The `AuthStore` checks both `localStorage` and `sessionStorage` on app initialization to restore authentication state automatically.
  * System logouts clear authentication details from both storages concurrently to ensure full cleanup.

## 11. UI/UX Preference Persistence
* **Language & Alignment:** `LanguageService` initializes the language and page layout direction (RTL for Arabic, LTR for French) based on the `onas.lang` value stored in `localStorage`.
* **Theme & Layout Config:** `LayoutService` loads the config from `localStorage` under `onas.theme` on startup, and automatically persists changes reactively inside its core layout update effect.
* **White Flash Avoidance:** An inline script is placed in the head of `index.html` to load and apply `app-dark` immediately if dark mode is active in the saved config, running before Angular boots to avoid visual white-screen flickering.

## 12. Premium Dashboard Animations
* **Staggered Entrance Transitions:** Panels animate onto the screen using a smooth slide-up and fade-in sequence (`.animate-onas-fade-in-slide-up` with timing delays `.animate-delay-100` to `.animate-delay-400`).
* **KPI Glow Hover Effects:** Each statistics card is equipped with custom hover transitions (`.onas-kpi-card`) and light/dark theme color-coded glow properties on hover (`.onas-glow-red`, `.onas-glow-blue`, `.onas-glow-orange`, `.onas-glow-muted`).
* **RTL Spacing Direction Support:** Horizontal hover indicators (like chevron/arrow indicators) mirror dynamically under RTL/LTR configurations (`group-hover:translate-x-1.5` and `rtl:group-hover:-translate-x-1.5`) without hardcoding directions.
* **Dynamic Breathing Alert Pulse:** The "Impayées" KPI card triggers a soft warning breathing animation (`.onas-kpi-alert-pulse` and `.onas-text-alert-scale`) only when count > 0. Visually enhanced with deep red borders, primary alert red (#DC2626) counter text, soft red background gradients, and icon container halo glows.

## 13. Registration Form Alignment (V2 Specifications)
* **Identity Type Dropdown:** Contains exactly three options: Carte d'identité nationale (`CIN`), Matricule fiscal (`MATFISC`), and Passeport (`PASSEPORT`). The legacy "Référence ONAS" mode and option are completely removed.
* **Form & Payload Cleanup:** The Code ONAS input field, validation rules, and error handling are removed from the registration component and template. During registration form submission, `codeOnas` is hardcoded to `'-'` in the payload to satisfy any backend property defaults while keeping the signup interface clean.
* **Dropdown Localization:** Uses `languageService.currentLang()` to dynamically switch option labels between French (`libelle`) and Arabic (`libelle_ar`).

## 14. Branchement Step 2 Option Alignment (V2 Specifications)
* **Allowed Connection Types:** Only two options are allowed: *Branchement simple* (internally mapped to `SIMPLE_BRANCHEMENT`) and *Branchement lotissement* (internally mapped to `LOTISSEMENT`). The *Deuxième branchement* option is fully removed.
* **Terminology Cleanup:** All occurrences and keys referencing "client ONAS" or "ancien client ONAS" in connection modules are removed.
* **Component Code & Validator Updates:** Updated `step-informations.ts` and `step-confirmation.ts` to strip references to `DEUXIEME_BRANCHEMENT` and `referenceOnas`, keeping form validators clean and robust.
* **Localization Alignment:** Modified translation files `fr.json` and `ar.json` under `branchement.nature` to assign correct names and descriptions, while deleting `deuxieme` option entries.
* **Layout Centering:** Refactored nature selection container from a grid to a centered responsive flexbox `flex flex-col md:flex-row justify-center items-stretch gap-6 md:gap-8 w-full` to center options on desktop/tablet, stack them on mobile, and preserve standard ONAS component size, borders, styling, and parent/sibling widths.

## 15. Global Toast & Confirm Dialog Configuration
* **Single Instance Configuration:** `<p-confirmDialog>` and `<p-toast>` are declared only once at the root `AppComponent` level.
* **Clean Layout Wrapper:** The authenticated layout `AppLayout` must not declare local `<p-confirmDialog>` or `<p-toast>` elements or import `ConfirmDialogModule` and `ToastModule`. This prevents duplicates, visual overlap, and double confirmation popups when calling `ConfirmationService.confirm()` or `MessageService.add()` inside feature modules like the delete contract/police flow.

## 16. Centralized Dashboard Widget Synchronization
* **Shared State & Trigger:** Created `DashboardRefreshService` to handle coordinated reloads.
* **Optimization:** Since `PolicesStore.loadPolices()` retrieves the full user profile including both contracts list and dashboard count metrics, `PolicesStore` has been integrated with `DashboardStore` to push statistics directly into the dashboard state on every load/mutation. This reduces network overhead and eliminates duplicate API calls to `refreshaccueil`.
* **Instant Reactivity:** When a user creates a new reclamation, `onas-reclamation-widget` triggers the refresh service, instantly updating the widgets ("Dossiers en cours", etc.) and nested details lists without triggering full page reloads.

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
  - **Safe Non-Overwriting Seeding:** MongoDB only seeds `typeBranchements` if the collection is empty. Existing data is not automatically overwritten.


