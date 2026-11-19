# Architectural Decision Records (ADR)

This document chronicles key architectural decisions made during the migration and refactoring of the ONAS Citizen Portal.

---

## ADR-001: Complete Enterprise Feature-First Migration

* **Context:** The legacy Angular 14 codebase followed a scattered structural model where views, services, and models were split across directories (e.g. `services/`, `models/`, `views/`). This made code maintenance difficult and caused dependency cycle risks.
* **Decision:** Migrated all core business domains into fully self-contained directories under `src/app/features/<feature>/`. Each feature directory strictly encapsulates its components, services, Signal-based state store, and models.
* **Consequences:** 
  * Eliminates cross-feature coupling.
  * Developers can work on specific feature boundaries without impacting other domains.
* **Benefits:** 
  * High modularity.
  * Cleaner code organization, satisfying DRY (Don't Repeat Yourself) and Single Responsibility principles.

---

## ADR-002: DashboardStore Decoupled into Feature Stores

* **Context:** Initially, the `DashboardStore` acted as a monolithic state container holding invoices, notifications, reclamations, and contracts. This caused performance overhead and created single-point-of-failure issues.
* **Decision:** Decoupled `DashboardStore` by delegating business logic to specific standalone domain feature stores: `FacturesStore`, `NotificationsStore`, `ReclamationsStore`, and `PolicesStore`.
* **Consequences:** 
  * Feature components now inject their specific stores directly.
  * `DashboardStore` responsibilities are reduced strictly to aggregate metrics totals (`summary`), global load counters, and global errors.
* **Benefits:** 
  * Improved change detection efficiency under Zoneless execution.
  * Simplified unit testing and debugging for individual modules.

---

## ADR-003: Branchement Wizard Redesigned According to Specification 3.1.3 (BR-001)

* **Context:** The legacy connection request flow was split into 5 wizard pages, making progress slow and going against Section 3.1.3 specifications.
* **Decision:** Redesigned the Branchement wizard to comprise exactly **3 steps**:
  1. *Informations* (Single-page grouping of Nature, Client, Address, Category, and Travaux).
  2. *Pièces jointes* (Generic document uploads).
  3. *Récapitulatif* (Final recap of the request with draft number).
  Replaced dropdowns with custom RadioButtons for Category and Travaux. Removed verification buttons and bound checks (SONEDE/ONAS) to `blur`, `Enter`, or automatic valid reference length checks.
* **Consequences:** 
  * Implemented progressive display blocks on Step 1 to keep the user inside a single page.
  * Prefills and locks fields on SIC check success, and unlocks them (non-blocking) on check failure.
  * Saves a draft via HTTP POST during Step 1 transitions.
* **Benefits:** 
  * Strict compliance with functional specification V1.0.
  * Fluid citizen UX with non-blocking errors and free section editing.

---

## ADR-004: Documentation Synchronization Policy

* **Context:** Documentation files like `PROJECT_STATUS.md` and `GEMINI.md` were falling out of sync during aggressive development phases.
* **Decision:** Enforced a policy requiring developers and AI agents to update and synchronize documentation files (`PROJECT_STATUS.md`, `GEMINI.md`, `ARCHITECTURE.md`, and `docs/DECISIONS.md`) at the end of each session.
* **Consequences:** 
  * All active changes, architecture patterns, and next steps are captured instantly.
* **Benefits:** 
  * Maintains a single source of truth for the codebase.
  * Reduces onboarding time and contextual alignment gaps for agents.

---

## ADR-005: Decoupled Metadata-Driven Seeding for TypeBranchement

* **Context:** Seeding the `TypeBranchement` and required documents reference collection (Annexe 01) directly inside backend business methods mixes database initialization with core domain logic. Hardcoding document names/labels in the Angular frontend makes it rigid and limits metadata flexibility.
* **Decision:** Decoupled seeding data from core C# methods into an isolated static JSON data structure in `TypeBranchementConfiguration`. Added localized properties (`libelle`, `libelleAr`) to backend DTOs and client interfaces. Modified Angular components (`StepPiecesJointesComponent` and `StepConfirmationComponent`) to consume these labels dynamically from the backend model instead of using hardcoded switch statements. Ensure seeding only executes if the collection is empty.
* **Consequences:** 
  - The frontend is now fully metadata-driven; any changes to the database collection's labels immediately reflect in the client UI without code deployments.
  - Seeding logic is isolated from business rules.
  - MongoDB values are protected from automatic overwrites.
* **Benefits:**
  - High system extensibility.
  - Stronger adherence to clean code principles and metadata-driven frontend design.

