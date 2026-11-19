# ONAS Customer Portal - Architecture Reference

This document serves as the permanent reference for the architecture of the migrated ONAS citizen portal, built on Angular 21 (Zoneless) and modern enterprise patterns. The Enterprise Feature-First migration is now 100% complete.

---

## 1. Architecture Overview
The project is built around a **Zoneless change-detection model** powered entirely by **Angular Signals**. There is no reliance on zone.js. Rendering and change detection are triggered reactively by Signal updates.

## 2. Feature First Organization
The project follows a modular, feature-first structure under `src/app/features/`. Each feature module is completely self-contained, encapsulating its components, services, local state stores, models, and routing configs:
```
src/app/features/<feature>/
  ├── components/          # Sub-components and local widgets
  ├── services/            # APIs and features HTTP services
  ├── store/               # Domain-specific Signal-based State Store
  ├── models/              # TypeScript types and models
  └── <feature>.component.ts # Main container view
```

## 3. Core Layer Responsibilities
The `src/app/core/` directory contains global singletons, shared infrastructure, and configuration that exist once in the application lifetime:
- **Authentication:** Login/registration components, tokens, authentication service, and global session states.
- **Interceptors:** Centralized logic for security, global loaders, and error routing.
- **Guards:** Security checkpoints (AuthGuard, GuestGuard).
- **Core Stores:** Stores serving global purposes (e.g. `LoaderStore` for spinner/progress-bar overlays, and `DashboardStore` for aggregate counts).

## 4. Shared Layer Responsibilities
The `src/app/shared/` directory contains purely reusable UI components, pipes, and directives with no direct coupling to features or business logic:
- **Global UI components:** `PageHeaderComponent`, `EmptyStateComponent`, `StatusBadgeComponent`.
- **Loading Overlay components:** `TopProgressBar` and `LoaderOverlay`.

## 5. Feature Store Pattern
Each business feature encapsulates its local state in a dedicated store under `features/<feature>/store/`:
- **FacturesStore:** Manages invoice lists and load triggers.
- **NotificationsStore:** Manages citizen notifications and load triggers.
- **ReclamationsStore:** Manages active/canceled reclamations list.
- **PolicesStore:** Manages user contracts, selection, and add/remove contract events.
- **BranchementStore:** Manages step wizard state, validation, SONEDE/ONAS reference pre-fill check flows, and draft submission payloads.

## 6. Signals Pattern
State stores and components follow a clean, unified reactive paradigm:
- **Private state:** Declared as writeable signals using `signal<T>()` with a leading underscore (e.g., `_loading = signal(false)`).
- **Public selectors:** Exposed as read-only signals using `asReadonly()` (e.g., `loading = this._loading.asReadonly()`).
- **Computed selectors:** Derived signals using `computed()` for values dependent on state.

## 7. Services Organization
Services are divided into:
- **Global Services:** Reside in `core/services/` (e.g. Http, Auth).
- **Feature Services:** Reside in `features/<feature>/services/` and are only injected by the respective feature store or feature components.

## 8. Models Organization
Interfaces and models are strictly typed and located close to where they are used:
- **Shared Models:** Under `core/models/` (e.g. `utilisateur.model.ts`, `histo-role-client.model.ts`).
- **Feature Models:** Under `features/<feature>/models/` (e.g. `notification.model.ts`).

## 9. Routing Strategy
Routes are configured statically using standalone component routing and lazy loading:
- Lazy loading is applied at the feature level via `loadChildren` or `loadComponent` to reduce initial bundle chunk size.

## 10. Guards
- **AuthGuard:** Ensures only authenticated users can access the dashboard and business features.
- **GuestGuard:** Prevents logged-in users from accessing authentication pages (login, signup).

## 11. Interceptors
- **AuthInterceptor:** Automatically appends JWT bearer tokens to all outgoing backend calls.
- **LoaderInterceptor:** Reports start and end of HTTP requests to `LoaderStore` to trigger global loading bars/spinners.
- **ErrorInterceptor:** Intercepts HTTP errors to trigger alerts or redirect to error/not-found pages.

## 12. Error Handling
- Local operations catch and format errors inside stores, updating the local `_error = signal<string | null>(null)` state.
- Global/unhandled API exceptions are caught by `ErrorInterceptor` and presented to the user via toast notifications.

## 13. Internationalization
- Fully managed via `@ngx-translate/core`.
- Supporting two languages: French (`fr`) as default and Arabic (`ar`).
- All text strings must go through translation keys (`{{ 'key' | translate }}`).

## 14. Theme Architecture
- Integrated with PrimeNG 21 Aura theme.
- Responsive styles built with Tailwind CSS 4.0.
- Institutional color variables are declared globally in `_common.scss` and overridden in `_dark.scss` for dark mode support.

## 15. Dashboard Architecture
- Acts as a unified portal view aggregating widgets from multiple domains.
- Main dashboard contains specific widgets (`onas-police-widget`, `onas-reclamation-widget`, `onas-stats-widget`).
- Dashboard widgets and modal lists consume their respective standalone feature stores directly (e.g., `onas-police-widget` consumes `PolicesStore`, `impayees-list` consumes `FacturesStore`, `reclamations-list` consumes `ReclamationsStore`).
- Detailed tables are opened inside clean PrimeNG dialog boxes (`p-dialog`) which consume local feature stores.
- `DashboardStore` is fully lean, responsible solely for general dashboard metrics summary (`summary`) and status indicators (`loading`, `error`), and has zero dependencies on domain feature implementations.

## 16. Branchement Feature Architecture (BR-001)
The connection request module (`src/app/features/branchement/`) is organized around the 3-step wizard pattern:
* **`nouvelle-demande-branchement.ts` (Main Controller Component):** Handles step index coordination, progress calculations, and transitions. Integrates `saveDraft()` API callbacks.
* **`store/branchement.store.ts` (Signal State Hub):** Exposes signals for current step indicators, form model updates, validation arrays, and asynchronous fetch flags (`apiLoading`, `apiError`, `verificationStatus`).
* **`services/branchement.service.ts` (API Client):** Dispatches asynchronous REST requests (`GET /api/fetch-sonede/{ref}`, `GET /api/fetch-onas/{ref}`, and `POST /api/branchement/draft`). Provides fallback handlers supporting mock operations for frontend development validation.
* **Step Components (`components/`):**
  * `step-informations.ts`: A progressive, single-page client form binding Nature, Client Details, Connection Address, Usage Category, and Exécution des travaux. Implements automatic and blur-triggered SIC pre-filling and locks controls.
  * `step-pieces-jointes.ts`: Hosts file attachment widgets. Marked as valid once all mandatory documents are uploaded.
  * `step-confirmation.ts`: Visualizes the comprehensive request recap prior to submission, displaying the returned `draftNumber`.

## 17. Future BR-002 Integration Point
Step 2 (`step-pieces-jointes.ts`) is designed with a generic attachment list placeholder. During the **BR-002** phase, the validation and required documents array inside this component will be hooked to a rule engine mapping specific file uploads to:
* The selected Nature de la demande.
* The selected Category.
* The customer's SONEDE existence parameters.

## 18. Enterprise Best Practices
- **Strict Typing:** No `any` type allowed. All backend payloads must map to TypeScript models.
- **No Direct Subscriptions:** Avoid subscribing directly to observables in templates. Always route data through store signals.
- **Logical CSS Properties:** Use logical padding, margin, borders, and alignments (`margin-inline-start`, `text-align: start`) to automatically support LTR and RTL directions.

## 19. Rules for New Features
- Feature stores must only inject the feature's specific API service.
- Standalone component configurations are mandatory.
- Prioritize logical CSS layout properties.
- Do not duplicate data properties across stores.
