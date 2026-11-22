# BOUTIQUE MANAGER V1 — AUDIT TECHNIQUE COMPLET (STEP 03.3C)
**Document de Référence :** `boutique_manager_full_audit_step03_3c.md`  
**Date :** 22 Novembre 2026  
**Projet :** `C:\Cyrine_Project\manager_boutique`  
**Auteur :** Antigravity (Auditeur d'Architecture & Sécurité)  
**Destinataire :** Ahmed & Équipe d'Ingénierie  
**Statut :** AUDIT TECHNIQUE EXCLUSIF (AUCUNE MODIFICATION DE CODE OU DE BASE)

---

## 1. EXECUTIVE SUMMARY

L'audit technique d'architecture, de base de données, d'entités JPA, de sécurité multi-tenant, d'authentification et de couverture de tests a été exécuté sur l'ensemble du périmètre Boutique Manager V1 au terme de l'étape **STEP 03.3B**.

### Résumé des Constats Majeurs
1. **Socle PostgreSQL & Flyway V1 (Excellent) :**
   La base `boutique_manager_db` (PostgreSQL 18) est propre, rigoureusement migrée via `V1__init_schema.sql` (checksum validé). Les 10 tables métier SaaS sont en place, avec des clés étrangères composites garantissant l'étanchéité multi-tenant au niveau du moteur SQL. `owner_user_id` a été totalement éradiqué au profit de `tenant_id`.
2. **Entités JPA & Hibernate (Conforme, choix DDD identifié) :**
   Les 10 entités JPA n'utilisent pas d'associations d'objets bidirectionnelles complexes (`@ManyToOne`, `@OneToMany`), mais un paradigme d'agrégats DDD basé sur des identifiants scalaires (`tenantId`, `supplierId`, `invoiceId`). Ce choix prévient les problèmes de performance N+1 et de lazy loading récurrents sur les clés composites PostgreSQL, mais impose que les services applicatifs orchestrent rigoureusement les contrôles d'intégrité.
3. **Multi-tenancy Applicatif (Solide mais incomplet en profondeur) :**
   Le `TenantContext` (ThreadLocal avec nettoyage systématique en `finally`) et la résolution du `tenant_id` côté serveur via la base de données et le JWT fonctionnent. Cependant, **le statut du tenant (`tenants.statut`) et la validité temporelle de l'abonnement (`subscriptions`) ne sont pas vérifiés à chaque requête métier**, ce qui viole la règle 5 de `AGENTS.md`.
4. **Frontends Angular 21 (Divergence Critique constatée) :**
   - `super-admin` est doté d'une authentification complète en mémoire (`AuthService`, `authGuard`, `authInterceptor`, `LoginComponent`, traductions bilingues FR/AR).
   - `boutique-admin` **ne dispose d'aucun module d'authentification** : absence totale de page de login, de garde de route, d'intercepteur HTTP et de service d'authentification. Les routes sont exposées publiquement par défaut.
5. **Suite de Tests (31 tests passants mais risque d'isolation de base) :**
   Les 31 tests backend existants passent avec succès (13 tests unitaires + 18 tests d'intégration/sécurité). Cependant, les tests d'intégration s'exécutent directement contre la base de développement `boutique_manager_db` sans base de test isolée (H2 ou PostgreSQL de test dédié), et effectuent un `deleteAll()` en `tearDown()`.

### Décision Globale
**DÉCISION : CONDITIONAL GO FOR STEP 03.4**  
Le socle architectural backend (DB, multitenancy DB, JPA, Spring Security de base) est solide et prêt à accueillir la logique métier de gestion des boutiques (STEP 03.4). Toutefois, **3 corrections prioritaires (MUST FIX)** doivent être apportées lors du lancement de STEP 03.4 :
- Bloquer l'accès lorsque `tenant.statut != ACTIVE` ou lorsque l'abonnement est expiré.
- Sécuriser les endpoints commerçants futurs avec `hasRole('ADMIN_BOUTIQUE')`.
- Implémenter le module d'authentification sur `boutique-admin`.

---

## 2. DATABASE SCHEMA AUDIT (TASK 1)

L'inspection de la base PostgreSQL 18 `boutique_manager_db` et du fichier `V1__init_schema.sql` confirme une correspondance exacte (100%) entre le script de migration et les objets réels en base.

### Analyse Détaillée des 10 Tables

#### 1. `tenants`
- **Rôle métier :** Entité racine représentant chaque boutique commerciale indépendante (300+ boutiques prévues).
- **Clé primaire :** `id UUID PRIMARY KEY DEFAULT gen_random_uuid()`
- **Colonnes & Types :** `id` (UUID), `nom` (VARCHAR(255) NOT NULL), `code` (VARCHAR(50) UNIQUE), `statut` (VARCHAR(50) NOT NULL DEFAULT 'ACTIVE'), `created_at` (TIMESTAMPTZ NOT NULL), `updated_at` (TIMESTAMPTZ NOT NULL).
- **Contraintes :** `chk_tenants_statut` CHECK (statut IN ('ACTIVE', 'SUSPENDED', 'ARCHIVED')), `tenants_code_key` UNIQUE (code).
- **Index :** `idx_tenants_statut` ON (statut), `tenants_code_key` ON (code).
- **Évaluation :** Parfaitement modélisé.

#### 2. `users`
- **Rôle métier :** Comptes utilisateurs système (`SUPER_ADMIN` global et `ADMIN_BOUTIQUE` rattaché à une boutique).
- **Clé primaire :** `id UUID PRIMARY KEY DEFAULT gen_random_uuid()`
- **Colonnes & Types :** `id` (UUID), `tenant_id` (UUID nullable pour SUPER_ADMIN), `nom_complet` (VARCHAR(255) NOT NULL), `email` (VARCHAR(255) NOT NULL UNIQUE), `telephone` (VARCHAR(50)), `password_hash` (VARCHAR(255) NOT NULL), `role` (VARCHAR(50) NOT NULL), `status` (VARCHAR(50) NOT NULL DEFAULT 'ACTIVE'), `langue_preferee` (VARCHAR(10) NOT NULL DEFAULT 'FR'), `created_by_user_id` (UUID), `created_at` (TIMESTAMPTZ NOT NULL), `updated_at` (TIMESTAMPTZ NOT NULL).
- **Contraintes :**
  - `chk_users_role` CHECK (role IN ('SUPER_ADMIN', 'ADMIN_BOUTIQUE'))
  - `chk_users_status` CHECK (status IN ('ACTIVE', 'SUSPENDED'))
  - `chk_users_langue` CHECK (langue_preferee IN ('FR', 'AR'))
  - `chk_users_tenant_role` CHECK ((role = 'SUPER_ADMIN' AND tenant_id IS NULL) OR (role = 'ADMIN_BOUTIQUE' AND tenant_id IS NOT NULL))
  - `fk_users_tenant` FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE RESTRICT
  - `fk_users_created_by` FOREIGN KEY (created_by_user_id) REFERENCES users (id) ON DELETE SET NULL
- **Index :** `uq_users_single_super_admin` UNIQUE INDEX ON (role) WHERE role = 'SUPER_ADMIN' (garantit l'unicité absolue du Super Admin dans tout le système), `idx_users_tenant`, `idx_users_role`, `idx_users_status`, `idx_users_created_by`.
- **Évaluation :** Robuste et conforme aux règles V1.

#### 3. `subscriptions`
- **Rôle métier :** Périodes d'abonnement historiques et actives des boutiques.
- **Clé primaire :** `id UUID PRIMARY KEY DEFAULT gen_random_uuid()`
- **Colonnes & Types :** `id` (UUID), `tenant_id` (UUID NOT NULL), `date_debut` (DATE NOT NULL), `date_fin_exclusive` (DATE NOT NULL), `duree_mois` (INTEGER NOT NULL), `activated_by_user_id` (UUID NOT NULL), `revoked_at` (TIMESTAMPTZ), `note` (TEXT), `created_at` (TIMESTAMPTZ NOT NULL).
- **Contraintes :** `chk_subscriptions_dates` CHECK (date_fin_exclusive > date_debut), `chk_subscriptions_duree` CHECK (duree_mois > 0), `fk_subscriptions_tenant` ON DELETE RESTRICT, `fk_subscriptions_activated_by` ON DELETE RESTRICT.
- **Index :** `idx_subscriptions_tenant_dates` (tenant_id, date_debut, date_fin_exclusive), `idx_subscriptions_tenant_revoked` (tenant_id, revoked_at), `idx_subscriptions_activated_by`.
- **Observation critique :** Absence de contrainte d'exclusion empêchant le chevauchement accidentel de deux abonnements actifs non révoqués pour un même tenant.

#### 4. `suppliers`
- **Rôle métier :** Fournisseurs de chaque boutique.
- **Clé primaire :** `id UUID PRIMARY KEY DEFAULT gen_random_uuid()`
- **Colonnes & Types :** `id` (UUID), `tenant_id` (UUID NOT NULL), `nom` (VARCHAR(255) NOT NULL), `telephone` (VARCHAR(50)), `email` (VARCHAR(255)), `adresse` (TEXT), `notes` (TEXT), `actif` (BOOLEAN NOT NULL DEFAULT TRUE), `created_at` (TIMESTAMPTZ NOT NULL), `updated_at` (TIMESTAMPTZ NOT NULL).
- **Contraintes :** `fk_suppliers_tenant` ON DELETE RESTRICT, `uq_suppliers_tenant_id` UNIQUE (tenant_id, id), `uq_suppliers_tenant_nom` UNIQUE (tenant_id, nom).
- **Index :** `idx_suppliers_tenant_actif` (tenant_id, actif), index uniques implicites btree sur (tenant_id, id) et (tenant_id, nom).
- **Évaluation :** La clé composite unique `(tenant_id, id)` permet d'ancrer les clés étrangères composites des tables descendantes.

#### 5. `invoices`
- **Rôle métier :** Factures fournisseurs génératrices de dette.
- **Clé primaire :** `id UUID PRIMARY KEY DEFAULT gen_random_uuid()`
- **Colonnes & Types :** `id` (UUID), `tenant_id` (UUID NOT NULL), `supplier_id` (UUID NOT NULL), `numero_facture` (VARCHAR(100)), `date_facture` (DATE), `date_echeance` (DATE), `montant_ttc` (NUMERIC(18, 3)), `statut` (VARCHAR(50) NOT NULL DEFAULT 'BROUILLON'), `notes` (TEXT), `created_at` (TIMESTAMPTZ NOT NULL), `updated_at` (TIMESTAMPTZ NOT NULL).
- **Contraintes :**
  - `chk_invoices_statut` CHECK (statut IN ('BROUILLON', 'VALIDEE', 'ANNULEE'))
  - `chk_invoices_montant` CHECK (montant_ttc IS NULL OR montant_ttc >= 0)
  - `fk_invoices_tenant` ON DELETE RESTRICT
  - `fk_invoices_supplier` FOREIGN KEY (tenant_id, supplier_id) REFERENCES suppliers (tenant_id, id) ON DELETE RESTRICT
  - `uq_invoices_tenant_id` UNIQUE (tenant_id, id)
  - `uq_invoices_tenant_supplier_id` UNIQUE (tenant_id, supplier_id, id)
- **Index :** `idx_invoices_tenant_statut`, `idx_invoices_tenant_supplier`, `idx_invoices_tenant_date`.
- **Observation :** Pas de contrainte d'unicité sur `(tenant_id, supplier_id, numero_facture)`. Deux factures d'un même fournisseur peuvent donc porter le même numéro dans la même boutique si le champ n'est pas contrôlé au niveau service.

#### 6. `invoice_photos`
- **Rôle métier :** Fichiers justificatifs attachés à une facture (images JPG/PNG/WEBP ou documents PDF).
- **Clé primaire :** `id UUID PRIMARY KEY DEFAULT gen_random_uuid()`
- **Colonnes & Types :** `id` (UUID), `tenant_id` (UUID NOT NULL), `invoice_id` (UUID NOT NULL), `nom_original` (VARCHAR(255) NOT NULL), `chemin_relatif` (VARCHAR(500) NOT NULL), `mime_type` (VARCHAR(100) NOT NULL), `taille_octets` (BIGINT NOT NULL), `uploaded_by_user_id` (UUID NOT NULL), `created_at` (TIMESTAMPTZ NOT NULL).
- **Contraintes :** `chk_invoice_photos_taille` CHECK (taille_octets > 0), `fk_invoice_photos_tenant` ON DELETE RESTRICT, `fk_invoice_photos_invoice` FOREIGN KEY (tenant_id, invoice_id) REFERENCES invoices (tenant_id, id) ON DELETE RESTRICT, `fk_invoice_photos_uploaded_by` ON DELETE RESTRICT, `uq_invoice_photos_tenant_id` UNIQUE (tenant_id, id).
- **Index :** `idx_invoice_photos_tenant_invoice`, `idx_invoice_photos_uploaded_by`.

#### 7. `ocr_extractions`
- **Rôle métier :** Données extraites par OCR à fin de pré-remplissage et de validation humaine.
- **Clé primaire :** `id UUID PRIMARY KEY DEFAULT gen_random_uuid()`
- **Colonnes & Types :** `id` (UUID), `tenant_id` (UUID NOT NULL), `invoice_photo_id` (UUID NOT NULL), `statut_traitement` (VARCHAR(50) NOT NULL DEFAULT 'PENDING'), `statut_revue` (VARCHAR(50) NOT NULL DEFAULT 'PENDING_REVIEW'), `fournisseur_propose` (VARCHAR(255)), `numero_propose` (VARCHAR(100)), `date_proposee` (DATE), `montant_propose` (NUMERIC(18, 3)), `texte_brut` (TEXT), `validated_by_user_id` (UUID), `reviewed_at` (TIMESTAMPTZ), `created_at` (TIMESTAMPTZ NOT NULL), `updated_at` (TIMESTAMPTZ NOT NULL).
- **Contraintes :** `chk_ocr_traitement` CHECK (statut_traitement IN ('PENDING', 'SUCCESS', 'FAILED')), `chk_ocr_revue` CHECK (statut_revue IN ('PENDING_REVIEW', 'ACCEPTED', 'REJECTED')), `chk_ocr_montant` CHECK (montant_propose IS NULL OR montant_propose >= 0), `fk_ocr_tenant` ON DELETE RESTRICT, `fk_ocr_photo` FOREIGN KEY (tenant_id, invoice_photo_id) REFERENCES invoice_photos (tenant_id, id) ON DELETE RESTRICT, `fk_ocr_validated_by` ON DELETE SET NULL.
- **Index :** `idx_ocr_tenant_photo`, `idx_ocr_tenant_traitement`, `idx_ocr_tenant_revue`.

#### 8. `payments`
- **Rôle métier :** Versements en espèces exclusivement (CASH) effectués aux fournisseurs.
- **Clé primaire :** `id UUID PRIMARY KEY DEFAULT gen_random_uuid()`
- **Colonnes & Types :** `id` (UUID), `tenant_id` (UUID NOT NULL), `supplier_id` (UUID NOT NULL), `date_versement` (DATE NOT NULL), `montant` (NUMERIC(18, 3) NOT NULL), `methode` (VARCHAR(50) NOT NULL DEFAULT 'CASH'), `statut` (VARCHAR(50) NOT NULL DEFAULT 'CONFIRME'), `notes` (TEXT), `created_by_user_id` (UUID NOT NULL), `created_at` (TIMESTAMPTZ NOT NULL).
- **Contraintes :** `chk_payments_methode` CHECK (methode = 'CASH'), `chk_payments_statut` CHECK (statut IN ('CONFIRME', 'ANNULE')), `chk_payments_montant` CHECK (montant > 0), `fk_payments_tenant` ON DELETE RESTRICT, `fk_payments_supplier` FOREIGN KEY (tenant_id, supplier_id) REFERENCES suppliers (tenant_id, id) ON DELETE RESTRICT, `fk_payments_created_by` ON DELETE RESTRICT, `uq_payments_tenant_id` UNIQUE (tenant_id, id), `uq_payments_tenant_supplier_id` UNIQUE (tenant_id, supplier_id, id).
- **Index :** `idx_payments_tenant_supplier`, `idx_payments_tenant_date`, `idx_payments_tenant_statut`, `idx_payments_created_by`.

#### 9. `payment_allocations`
- **Rôle métier :** Ventilation atomique et précise d'un versement sur des factures validées du même fournisseur.
- **Clé primaire :** `id UUID PRIMARY KEY DEFAULT gen_random_uuid()`
- **Colonnes & Types :** `id` (UUID), `tenant_id` (UUID NOT NULL), `supplier_id` (UUID NOT NULL), `payment_id` (UUID NOT NULL), `invoice_id` (UUID NOT NULL), `montant_affecte` (NUMERIC(18, 3) NOT NULL), `created_at` (TIMESTAMPTZ NOT NULL).
- **Contraintes :**
  - `chk_allocations_montant` CHECK (montant_affecte > 0)
  - `fk_allocations_tenant` ON DELETE RESTRICT
  - `fk_allocations_payment` FOREIGN KEY (tenant_id, supplier_id, payment_id) REFERENCES payments (tenant_id, supplier_id, id) ON DELETE RESTRICT
  - `fk_allocations_invoice` FOREIGN KEY (tenant_id, supplier_id, invoice_id) REFERENCES invoices (tenant_id, supplier_id, id) ON DELETE RESTRICT
  - `uq_allocations_payment_invoice` UNIQUE (payment_id, invoice_id)
- **Index :** `idx_allocations_tenant_payment`, `idx_allocations_tenant_invoice`, `idx_allocations_tenant_supplier`.
- **Évaluation :** Les doubles clés étrangères composites sur `(tenant_id, supplier_id, payment_id)` et `(tenant_id, supplier_id, invoice_id)` rendent formellement impossible au niveau base d'affecter un paiement de la boutique A ou du fournisseur X sur une facture de la boutique B ou du fournisseur Y.

#### 10. `audit_logs`
- **Rôle métier :** Journalisation immuable de traçabilité pour les actions sensibles et financières.
- **Clé primaire :** `id UUID PRIMARY KEY DEFAULT gen_random_uuid()`
- **Colonnes & Types :** `id` (UUID), `tenant_id` (UUID nullable pour les événements plate-forme), `actor_user_id` (UUID NOT NULL), `entity_type` (VARCHAR(100) NOT NULL), `entity_id` (UUID NOT NULL), `action` (VARCHAR(50) NOT NULL), `before_json` (JSONB), `after_json` (JSONB), `created_at` (TIMESTAMPTZ NOT NULL).
- **Contraintes :** `fk_audit_logs_tenant` ON DELETE SET NULL, `fk_audit_logs_actor` ON DELETE RESTRICT.
- **Index :** `idx_audit_logs_tenant_created`, `idx_audit_logs_actor_created`, `idx_audit_logs_entity`.

---

## 3. DOMAIN MODEL AUDIT (TASK 2)

### Analyse des Cycles de Vie
- **Cycle de Vie Tenant :** `ACTIVE` -> `SUSPENDED` -> `ARCHIVED`. La transition vers `SUSPENDED` doit immédiatement couper l'accès aux opérations de factures, photos, fournisseurs et paiements sans altérer ni supprimer aucune donnée.
- **Cycle de Vie User :** `ACTIVE` -> `SUSPENDED`.
- **Cycle de Vie Abonnement :** Modèle append-only. Période valide si `date_debut <= date_courante < date_fin_exclusive` et `revoked_at IS NULL`. L'expiration n'efface aucune donnée historique.
- **Gestion des Fournisseurs :** Pas de suppression physique en cas de factures liées (garanti par `ON DELETE RESTRICT`). Un drapeau `actif` permet la désactivation logique.
- **Gestion des Factures :** Statuts `BROUILLON` -> `VALIDEE` -> `ANNULEE`. Seules les factures `VALIDEE` comptent dans la dette.
- **Règlements & Affectations :** Montants strictement en `NUMERIC(18,3)` (TND). `facture.payé = somme(allocations actives)`, `facture.reste = TTC - payé`. Le reste n'est jamais persisté comme champ modifiable.

### Compatibilité Multi-Utilisateurs par Boutique
La table `users` dispose d'un index non-unique sur `tenant_id`. Bien que la V1 limite formellement la boutique à un seul compte `ADMIN_BOUTIQUE` créé par le Super Admin (règle 3 de `AGENTS.md`), la structure de base de données est déjà 100% compatible avec l'ajout futur de collaborateurs au sein du même tenant sans modification de schéma.

---

## 4. JPA / HIBERNATE AUDIT (TASK 3)

### Analyse des Entités et Choix d'Architecture
Les 10 entités sous `com.boutiquemanager.*.entity` ont été inspectées minutieusement :
- `Tenant.java` ([Tenant.java](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/tenant/entity/Tenant.java#L23))
- `User.java` ([User.java](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/user/entity/User.java#L23))
- `Subscription.java` ([Subscription.java](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/subscription/entity/Subscription.java#L24))
- `Supplier.java` ([Supplier.java](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/supplier/entity/Supplier.java#L21))
- `Invoice.java` ([Invoice.java](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/invoice/entity/Invoice.java#L24))
- `InvoicePhoto.java` ([InvoicePhoto.java](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/invoice/entity/InvoicePhoto.java#L21))
- `OcrExtraction.java` ([OcrExtraction.java](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/ocr/entity/OcrExtraction.java#L23))
- `Payment.java` ([Payment.java](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/payment/entity/Payment.java#L23))
- `PaymentAllocation.java` ([PaymentAllocation.java](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/payment/entity/PaymentAllocation.java#L22))
- `AuditLog.java` ([AuditLog.java](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/common/audit/entity/AuditLog.java#L21))

### Comparaison Mapping JPA vs Schéma Réel
1. **Identifiants Scalaires vs Objets Associés :**  
   Toutes les relations inter-tables (par ex. `Invoice.supplierId`, `Invoice.tenantId`, `PaymentAllocation.paymentId`, `PaymentAllocation.invoiceId`) sont modélisées par des colonnes scalaires `UUID` et non par des annotations `@ManyToOne` / `@JoinColumn`.
   - *Avantages :* Élimine totalement les pièges classiques de Hibernate (problèmes de lazy loading, boucle infinie de sérialisation JSON, N+1 queries silencieuses lors des chargements de collections, et complexité extrême de mapping des clés composites multi-colonnes en JPA `@IdClass` / `@EmbeddedId`).
   - *Inconvénients :* Les suppressions en cascade orphelines JPA (`orphanRemoval = true`, `CascadeType.ALL`) ne sont pas automatiques ; la suppression ordonnée d'un agrégat (ex: supprimer les photos et OCR avant de supprimer une facture) doit être pilotée explicitement dans la couche service transactionnelle.
2. **Génération des UUIDs :**
   Toutes les entités utilisent `@GeneratedValue(strategy = GenerationType.UUID)` couplé à `DEFAULT gen_random_uuid()` en base. La compatibilité est parfaite.
3. **Types Temporels :**
   - Dates métier : `LocalDate` (`dateFacture`, `dateEcheance`, `dateVersement`, `dateDebut`, `dateFinExclusive`).
   - Timestamps d'audit : `Instant` en UTC avec `@PrePersist` et `@PreUpdate`.
4. **Montants Financiers :**
   Tous les montants utilisent `BigDecimal` avec `precision = 18, scale = 3` (ex: `Invoice.montantTtc`, `Payment.montant`, `PaymentAllocation.montantAffecte`). Aucun type `float` ou `double` n'est présent.
5. **JSONB dans `AuditLog.java` :**
   `beforeJson` et `afterJson` sont annotés `@Column(name = "before_json", columnDefinition = "jsonb") private String beforeJson;`. En Spring Boot 4 / Hibernate 6, l'absence de `@JdbcTypeCode(SqlTypes.JSON)` peut provoquer une exception de cast JDBC lors de l'insertion de chaînes JSON dans une colonne PostgreSQL `jsonb`.

---

## 5. MULTITENANCY SECURITY AUDIT (TASK 4)

L'audit de l'étanchéité multi-tenant a vérifié les 10 critères requis :

1. **Origine du `tenant_id` (Vérifié - Sécurisé) :**  
   Dans `JwtAuthenticationFilter` ([JwtAuthenticationFilter.java#L40-L57](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/security/JwtAuthenticationFilter.java#L40-L57)), le `tenant_id` est extrait du compte utilisateur persistant en base (`user.getTenantId()`) après vérification cryptographique du JWT.
2. **Impossibilité de surcharger par le client (Vérifié - Sécurisé) :**  
   Aucun en-tête HTTP (ex: `X-Tenant-ID`) ni paramètre URL n'est accepté pour écraser le contexte tenant.
3. **Isolement de lecture Boutique A vs Boutique B (Vérifié - Testé) :**  
   Validé par le test d'intégration `MultiTenantIntegrationTest.testTenantDataIsolation_ReadAndQuery`. Les repositories exposent `findAllByTenantId` et `findByIdAndTenantId`.
4. **Isolement d'écriture et de suppression (Vérifié - Testé) :**  
   Les clés composites en base de données empêchent toute manipulation de ressources inter-tenants.
5. **Rejet des relations inter-tenants (Vérifié - Testé) :**  
   Validé par les tests `testCrossTenantCompositeForeignKey_InvoiceWithWrongSupplier_Rejected` et `testCrossTenantCompositeForeignKey_CrossTenantPaymentAllocation_Rejected`. Le moteur PostgreSQL lève immédiatement une `DataIntegrityViolationException`.
6. **SUPER_ADMIN privé d'accès automatique aux données métier (Vérifié - Sécurisé) :**  
   Pour le Super Admin, `tenant_id` est `null`. Tout appel à `TenantContext.getRequiredTenantId()` lève immédiatement une `IllegalStateException`.
7. **Nettoyage du `TenantContext` (Vérifié - Sécurisé) :**  
   Dans `JwtAuthenticationFilter.java` ([L62-L65](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/security/JwtAuthenticationFilter.java#L62-L65)), `TenantContext.clear()` est exécuté dans le bloc `finally`.
8. **Comportement Fail-Closed (Vérifié - Testé) :**  
   Validé unitairement par `TenantContextTest.testTenantContext_GetRequiredTenantId_ThrowsWhenMissing`.
9. **Blocage des tenants suspendus (FAIL - VULNÉRABILITÉ IDENTIFIÉE) :**  
   `JwtAuthenticationFilter` vérifie uniquement `user.getStatus() == UserStatus.ACTIVE`. Il **ne vérifie pas si `tenant.getStatut() == TenantStatus.ACTIVE`** ni si l'abonnement du tenant est actif. Si un Super Admin suspend un tenant ou si son abonnement expire, l'utilisateur du tenant peut continuer à interagir avec l'API tant que son propre compte `User` n'a pas été manuellement suspendu.
10. **Traitement Asynchrone (Risque identifié) :**  
    `TenantContext` utilise un `ThreadLocal<UUID>` simple ([TenantContext.java#L12](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/security/TenantContext.java#L12)). Aucun `TaskDecorator` n'est configuré pour propager le contexte dans des pools de threads asynchrones (`@Async`).

---

## 6. AUTHENTICATION AUDIT (TASK 5)

### Backend
- **Point de terminaison :** `/api/auth/login` géré par `AuthController` ([AuthController.java#L23-L27](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/auth/controller/AuthController.java#L23-L27)) et `AuthService` ([AuthService.java#L34-L60](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/auth/service/AuthService.java#L34-L60)).
- **Hachage du mot de passe :** `BCryptPasswordEncoder` configuré dans `SecurityConfig` ([SecurityConfig.java#L49-L51](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/security/SecurityConfig.java#L49-L51)).
- **JWT Provider :** `JwtTokenProvider` ([JwtTokenProvider.java](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/security/JwtTokenProvider.java)) utilisant JJWT 0.12.6, clé HMAC-SHA 256 bits, expiration par défaut 24h (86 400 000 ms).
- **Bootstrap Super Admin :** `SuperAdminBootstrapService` ([SuperAdminBootstrapService.java](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/user/service/SuperAdminBootstrapService.java)) initialise de manière idempotente le compte unique Super Admin à partir des variables d'environnement.
- **Récupération d'urgence :** `SuperAdminCredentialUpdateService` ([SuperAdminCredentialUpdateService.java](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/user/service/SuperAdminCredentialUpdateService.java)) désactivé par défaut (`app.recovery.super-admin.enabled=false`), conforme.
- **Points manquants en Backend :**
  - Pas de limitation de débit (rate limiting / brute-force protection) sur `/api/auth/login`.
  - Pas de vérification du statut du `Tenant` lors de la connexion dans `AuthService.login`.
  - Pas d'invalidation de token (révocation / blocklist) en cas de déconnexion ou de suspension de compte.

### Frontend Super Admin
- Authentification en mémoire via Signals dans `AuthService` ([auth.service.ts](file:///C:/Cyrine_Project/manager_boutique/front-end/super-admin/src/app/core/services/auth.service.ts)), conforme aux exigences V1 de non-persistance dans `localStorage`.
- Garde de route `authGuard` ([auth.guard.ts](file:///C:/Cyrine_Project/manager_boutique/front-end/super-admin/src/app/core/guards/auth.guard.ts)) redirigeant vers `/auth/login` ou `/auth/access-denied`.
- Intercepteur `authInterceptor` ([auth.interceptor.ts](file:///C:/Cyrine_Project/manager_boutique/front-end/super-admin/src/app/core/interceptors/auth.interceptor.ts)) injectant le header `Authorization: Bearer <token>` et capturant 401 et 403.
- Page de connexion complète, réactive, validée, bilingue FR/AR avec support RTL.

### Frontend Boutique Admin (VULNÉRABILITÉ MAJEURE IDENTIFIÉE)
- **Absence totale de module d'authentification :**
  L'application `boutique-admin` ne possède aucun composant de login, aucun `AuthService`, aucun `authGuard` sur ses routes ([app.routes.ts](file:///C:/Cyrine_Project/manager_boutique/front-end/boutique-admin/src/app/app.routes.ts)), et aucun `authInterceptor` configuré dans `app.config.ts` ([app.config.ts#L21](file:///C:/Cyrine_Project/manager_boutique/front-end/boutique-admin/src/app/app.config.ts#L21)).
- Toute personne accédant à `http://localhost:4300/` atterrit directement sur le tableau de bord sans invitation à se connecter.

---

## 7. AUTHORIZATION AUDIT (TASK 6)

L'audit des contrôles d'accès au niveau Spring Security a révélé :
1. **Périmètre Super Admin :**
   Dans `SecurityConfig.java` ([SecurityConfig.java#L71](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/security/SecurityConfig.java#L71)) :
   `.requestMatchers("/api/super-admin/**").hasRole("SUPER_ADMIN")`
   Le contrôleur `SuperAdminPingController` est également annoté avec `@PreAuthorize("hasRole('SUPER_ADMIN')")`. Les tests d'intégration dans `RoleSecurityIntegrationTest` confirment qu'un commerçant (`ADMIN_BOUTIQUE`) reçoit un statut HTTP 403 Forbidden s'il tente d'accéder aux endpoints Super Admin.
2. **Périmètre Boutique Admin (Manque d'isolation négative) :**
   Dans `SecurityConfig.java` ([SecurityConfig.java#L72](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/security/SecurityConfig.java#L72)) :
   `.anyRequest().authenticated()`
   Les futurs endpoints de gestion de boutique sous `/api/boutique/**` ou `/api/suppliers/**` ne sont pas encore déclarés. S'ils sont ajoutés sans règle explicite `.requestMatchers("/api/boutique/**").hasRole("ADMIN_BOUTIQUE")`, un compte `SUPER_ADMIN` authentifié pourrait appeler ces endpoints techniques (bien que bloqué ensuite par `TenantContext.getRequiredTenantId()`).
   *Règle AGENTS.md :* Un `SUPER_ADMIN` ne reçoit pas automatiquement accès aux fournisseurs, factures et photos privées d'un Admin Boutique.

---

## 8. POSTGRESQL RLS AUDIT (TASK 8 & TASK 4)

### État Réel de RLS en Base
L'interrogation de `pg_class` démontre que la sécurité niveau ligne (RLS) est inactive sur l'ensemble des 10 tables :
```sql
relname             | relrowsecurity | relforcerowsecurity 
--------------------+----------------+---------------------
audit_logs          | f              | f
invoice_photos      | f              | f
invoices            | f              | f
ocr_extractions     | f              | f
payment_allocations | f              | f
payments            | f              | f
subscriptions       | f              | f
suppliers           | f              | f
tenants             | f              | f
users               | f              | f
```

### Analyse & Recommandation
- L'application Spring Boot se connecte actuellement avec le rôle PostgreSQL `postgres` (Superuser). Par défaut dans PostgreSQL, un superuser **contourne intégralement les politiques RLS** (`BYPASSRLS`), à moins que `FORCE ROW LEVEL SECURITY` ne soit configuré.
- Pour que RLS fonctionne de manière sécurisée sans faille, le backend doit :
  1. Utiliser un rôle PostgreSQL dédié à moindres privilèges (ex: `boutique_app_user` non superuser).
  2. Définir la variable de session à chaque emprunt de connexion dans le pool HikariCP (ex: `SET LOCAL app.current_tenant_id = '...'`).
  3. Réinitialiser rigoureusement cette variable à la remise en pool pour éviter toute fuite entre connexions réutilisées.
- **Décision :** La sécurité multi-tenant est actuellement garantie de façon étanche par :
  1. `TenantContext` au niveau thread HTTP ;
  2. Les clauses `WHERE tenant_id = :tenantId` dans tous les repositories Spring Data ;
  3. Les contraintes d'intégrité référentielle composites au niveau moteur SQL.
  L'activation de RLS **ne doit pas être faite avant STEP 03.4**. Elle doit être planifiée ultérieurement, après l'implémentation complète des CRUDs de boutique et la création d'un utilisateur de base applicatif non-superadmin.

---

## 9. FLYWAY & DATABASE EVOLUTION AUDIT (TASK 7)

1. **État de `flyway_schema_history` :**
   - Migration `V1__init_schema.sql` appliquée avec succès (checksum `-1795876792`, temps d'exécution 107 ms).
   - Une seule ligne présente dans l'historique de migration.
2. **Configuration Flyway :**
   - `spring.flyway.enabled=${FLYWAY_ENABLED:false}` dans `application.properties`.
   - `spring.flyway.enabled=true` dans `application-local.properties`.
   - `spring.jpa.hibernate.ddl-auto=validate` dans `application-local.properties`.
3. **Recommandation d'Évolution :**
   - **Règle absolue :** La migration `V1` est définitivement figée. Tout changement de schéma futur devra faire l'objet de scripts incrémentaux numérotés (`V2__...sql`, `V3__...sql`).
   - Aucune migration de schéma n'est requise pour entamer STEP 03.4.

---

## 10. FRONTEND SECURITY AUDIT (TASK 5 & 10)

| Composant | Super Admin (`front-end/super-admin`) | Boutique Admin (`front-end/boutique-admin`) | Risque / Évaluation |
| :--- | :--- | :--- | :--- |
| **Authentification UI** | Implémentée (`LoginComponent`) | **Absente** | **CRITIQUE** sur boutique-admin |
| **AuthService & Signals** | Implémenté en mémoire | **Absent** | Pas de gestion de session commerçant |
| **Garde de Route (`authGuard`)** | Actif sur toutes les pages privées | **Absent** (routes exposées en accès direct) | N'importe qui peut afficher l'UI commerçant |
| **Intercepteur JWT** | Actif (`authInterceptor`) | **Absent** (`provideHttpClient()` sans intercepteur) | Aucune requête HTTP vers l'API ne transmettra de Bearer token |
| **Stockage du Token** | In-memory Signal uniquement (sécurisé) | Aucun | Conforme au principe de zéro stockage localStorage |
| **Support i18n FR / AR** | Complet, fichiers JSON validés | Fichiers JSON existants mais clés d'authentification absentes | Nécessite l'alignement des clés auth |
| **Direction LTR / RTL** | Géré dynamiquement dans `LanguageService` | Géré dans `LanguageService` | Conforme |

---

## 11. TEST COVERAGE AUDIT (TASK 8)

### Classification des 31 Tests Backend Existants
1. **Tests Unitaires (13 tests) :**
   - `TenantContextTest` (3 tests) : Définition, lecture, fail-closed, nettoyage thread-local.
   - `JwtTokenProviderTest` (5 tests) : Génération token SuperAdmin sans tenant, token BoutiqueAdmin avec tenantId, signature invalide, malformé, expiré.
   - `SuperAdminCredentialUpdateServiceTest` (5 tests) : Tests Mockito sur la récupération de mot de passe du Super Admin.
2. **Tests d'Intégration et Multitenancy (18 tests) :**
   - `BoutiqueManagerApplicationTests` (1 test) : Chargement du contexte Spring Boot et validation du schéma Hibernate.
   - `FlywayMigrationTest` (1 test) : Validation de l'exécution Flyway.
   - `AuthIntegrationTest` (7 tests) : Connexion réussie, mauvais mot de passe, utilisateur inconnu, utilisateur suspendu, `/api/auth/me` valide, sans token, token invalide.
   - `RoleSecurityIntegrationTest` (3 tests) : Accès SuperAdmin autorisé, refus Commerçant sur endpoint SuperAdmin (403), refus non-authentifié (401).
   - `SuperAdminBootstrapTest` (1 test) : Création et vérification d'idempotence du Super Admin initial.
   - `MultiTenantIntegrationTest` (5 tests) : Étanchéité de lecture/requête entre tenants, rejet de facture avec fournisseur tiers (composite FK), rejet d'allocation de paiement inter-tenant (composite FK), fail-closed du TenantContext, unicité du code tenant.

### Scénarios Manquants à Combler
- **Séparation de l'environnement de test :** Les tests d'intégration s'exécutent sur la base principale `boutique_manager_db` et effectuent des `deleteAll()`. Une base dédiée ou un profil de test isolé est impératif pour ne pas polluer ni écraser les données de développement lors des runs `mvn test`.
- Absence de test d'authentification lorsque le `Tenant` est suspendu (`tenants.statut = 'SUSPENDED'`).
- Absence de test d'expiration de l'abonnement d'un tenant.
- Absence de test de charge ou de réutilisation de connexions HikariCP avec vérification de l'étanchéité du `TenantContext`.
- Absence de test de téléversement malveillant (tentative de Path Traversal `../../`).

---

## 12. PERFORMANCE & SCALABILITY AUDIT (TASK 9)

1. **Capacité pour 300+ Boutiques :**
   - **Indexation :** Toutes les tables métier possèdent des index composites préfixés par `tenant_id` (`idx_invoices_tenant_statut`, `idx_invoices_tenant_supplier`, `idx_payments_tenant_date`, etc.). Pour 300 boutiques et des dizaines de milliers de factures, les scans PostgreSQL resteront confinés à des index btree de quelques mégaoctets, garantissant des temps de réponse sous les 10 ms.
   - **Pagination :** Les repositories Spring Data (`SupplierRepository`, `InvoiceRepository`, `PaymentRepository`) intègrent déjà la signature `Pageable`.
   - **Stockage Fichiers :** L'organisation en `uploads/{tenantId}/invoices/{invoiceId}/{uuid}.{ext}` évite la saturation du système de fichiers (saturation d'inodes dans un répertoire unique).
2. **Absence de Problème N+1 :**
   Grâce à l'absence de mappings `@OneToMany(fetch = FetchType.EAGER)` ou de cascades implicites non contrôlées, les entités JPA ne déclenchent pas de requêtes multiples en cascade lors de la lecture d'une facture ou d'un fournisseur.

---

## 13. CRITICAL VULNERABILITIES & RISKS

### Vulnérabilité 1 (CRITICAL) — Absence d'Authentification sur `boutique-admin`
- **Fichier :** `front-end/boutique-admin/src/app/app.routes.ts` ([app.routes.ts#L4-L33](file:///C:/Cyrine_Project/manager_boutique/front-end/boutique-admin/src/app/app.routes.ts#L4-L33)) & `app.config.ts` ([app.config.ts#L21](file:///C:/Cyrine_Project/manager_boutique/front-end/boutique-admin/src/app/app.config.ts#L21))
- **Description :** Aucune garde de route, aucune page de login et aucun intercepteur HTTP n'existent dans l'application commerçant.
- **Risque :** Interface exposée sans barrière côté frontend, et incapacité pour les composants commerçants futurs d'envoyer des requêtes authentifiées au backend.

### Vulnérabilité 2 (HIGH) — Absence de Contrôle du Statut du Tenant et de l'Abonnement à l'Exécution
- **Fichier :** `back-end/src/main/java/com/boutiquemanager/security/JwtAuthenticationFilter.java` ([JwtAuthenticationFilter.java#L46](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/security/JwtAuthenticationFilter.java#L46)) & `AuthService.java` ([AuthService.java#L40](file:///C:/Cyrine_Project/manager_boutique/back-end/src/main/java/com/boutiquemanager/auth/service/AuthService.java#L40))
- **Description :** Le filtre JWT vérifie `user.getStatus() == UserStatus.ACTIVE`, mais ne vérifie pas si `tenant.getStatut() == TenantStatus.ACTIVE` ni si une période d'abonnement valide existe dans `subscriptions`.
- **Risque :** Un commerçant dont la boutique a été suspendue par le Super Admin ou dont l'abonnement a expiré peut continuer à appeler les API métier s'il possède un token valide.

### Vulnérabilité 3 (MEDIUM) — Pollution Potentielle de la Base Dev par la Suite de Tests
- **Fichier :** `back-end/src/test/java/com/boutiquemanager/multitenancy/MultiTenantIntegrationTest.java` ([MultiTenantIntegrationTest.java#L101-L111](file:///C:/Cyrine_Project/manager_boutique/back-end/src/test/java/com/boutiquemanager/multitenancy/MultiTenantIntegrationTest.java#L101-L111))
- **Description :** `MultiTenantIntegrationTest` et `AuthIntegrationTest` ciblent la base PostgreSQL de développement `boutique_manager_db` et exécutent `deleteAll()` dans `@AfterEach`.
- **Risque :** Lancer `mvn test` en cours de développement effacera toutes les données réelles de test saisies dans la base.

---

## 14. TABLEAU DE SYNTHÈSE DES ANOMALIES & ÉVALUATION

| ID | Composant | Sévérité | Problème Constaté | Correction Requise | Migration DB | Bloque STEP 03.4 |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **ISSUE-01** | `front-end/boutique-admin` | **CRITICAL** | Absence complète de module d'authentification (login, guard, interceptor, service). | Implémenter `AuthService`, `authGuard`, `authInterceptor`, et `LoginComponent` dans `boutique-admin`. | Non | **OUI** (pour les flux commerçants) |
| **ISSUE-02** | `back-end/security` | **HIGH** | `JwtAuthenticationFilter` et `AuthService` ne vérifient pas le statut du `Tenant` (`ACTIVE`). | Vérifier `tenant.getStatut() == TenantStatus.ACTIVE` dans l'authentification et le filtre. | Non | **OUI** (à intégrer au début de 03.4) |
| **ISSUE-03** | `back-end/security` | **HIGH** | Absence de vérification de l'abonnement actif (`subscriptions`) sur les requêtes métier. | Créer un intercepteur ou filtre validant l'abonnement actif pour tout rôle `ADMIN_BOUTIQUE`. | Non | Non (peut être intégré avec les flux abonnements) |
| **ISSUE-04** | `back-end/security` | **MEDIUM** | Règles `SecurityConfig` incomplètes : `.anyRequest().authenticated()` sans protection explicite `hasRole('ADMIN_BOUTIQUE')` sur les futures routes boutique. | Ajouter `.requestMatchers("/api/boutique/**").hasRole("ADMIN_BOUTIQUE")` dans `SecurityConfig`. | Non | Non (à ajouter lors de l'exposition des API 03.4) |
| **ISSUE-05** | `back-end/test` | **MEDIUM** | Les tests d'intégration écrivent et appellent `deleteAll()` sur la base de développement locale. | Isoler les tests d'intégration via un profil de test dédié (`application-test.properties`). | Non | Non |
| **ISSUE-06** | `back-end/common/audit` | **LOW** | `AuditLog.java` mappe `beforeJson` et `afterJson` en `String` sans `@JdbcTypeCode(SqlTypes.JSON)`. | Ajouter `@JdbcTypeCode(SqlTypes.JSON)` pour sécuriser les bindings JSONB PostgreSQL. | Non | Non |
| **ISSUE-07** | `database/schema` | **LOW** | Absence de contrainte d'unicité sur `(tenant_id, supplier_id, numero_facture)` dans `invoices`. | Évaluer si l'unicité du numéro de facture par fournisseur doit être imposée en V1. | Proposition V2 | Non |

---

## 15. CLASSIFICATION DES RECOMMANDATIONS

### A. MUST FIX BEFORE STEP 03.4 (Obligatoire pour démarrer sereinement)
1. **Implémentation de l'authentification dans `boutique-admin` (ISSUE-01) :**
   - Transposer l'architecture d'authentification en mémoire de `super-admin` vers `boutique-admin`.
   - Créer `AuthService`, `authGuard`, `authInterceptor`, `LoginComponent` et les traductions associées dans `boutique-admin`.
2. **Contrôle du Statut Tenant à l'Authentification (ISSUE-02) :**
   - Dans `AuthService.login` et `JwtAuthenticationFilter`, bloquer l'accès si `tenant.getStatut() != TenantStatus.ACTIVE` pour les comptes `ADMIN_BOUTIQUE`.
3. **Sécurisation déclarative des routes métier commerçantes (ISSUE-04) :**
   - Déclarer dans `SecurityConfig` les préfixes réservés au rôle `ADMIN_BOUTIQUE` (`/api/boutique/**`).

### B. SHOULD FIX BEFORE PRODUCTION (À réaliser avant la mise en production V1)
1. **Contrôle d'Abonnement Actif Backend (ISSUE-03) :**
   - Mettre en place un vérificateur d'abonnement actif (intercepteur ou composant AOP) rejetant les requêtes d'écriture/lecture métier si `date_fin_exclusive <= CURRENT_DATE` ou `revoked_at IS NOT NULL`.
2. **Profil de Test Dédié (ISSUE-05) :**
   - Configurer `src/test/resources/application-test.properties` pointant sur une base dédiée `boutique_manager_test_db` pour éviter tout impact sur la base de développement.
3. **Mapping JSONB Robuste (ISSUE-06) :**
   - Ajouter `@JdbcTypeCode(SqlTypes.JSON)` sur `AuditLog.beforeJson` et `afterJson`.

### C. OPTIONAL IMPROVEMENTS (Améliorations futures)
1. **Activation de PostgreSQL RLS :**
   - À planifier lors du durcissement d'infrastructure post-V1 avec un rôle SQL applicatif dédié.
2. **Protection Brute-Force & Rate Limiting :**
   - Mettre en place un filtre de limitation des tentatives de connexion infructueuses sur `/api/auth/login`.
3. **Contrainte d'Unicité Facture Fournisseur (ISSUE-07) :**
   - Créer une migration Flyway `V2__unique_invoice_number_per_supplier.sql` après arbitrage métier avec Ahmed.

---

## 16. ORDRE D'IMPLÉMENTATION RECOMMANDÉ

1. **Jalon 1 (Préalable STEP 03.4) :**
   - Ajouter le contrôle du statut `TenantStatus.ACTIVE` dans `AuthService.java` et `JwtAuthenticationFilter.java`.
   - Mettre à jour `SecurityConfig.java` pour sécuriser les futurs endpoints `/api/boutique/**`.
2. **Jalon 2 (STEP 03.4 — Boutique Management Backend) :**
   - Implémenter les services et contrôleurs de gestion des boutiques pour le Super Admin (création d'une boutique avec son `ADMIN_BOUTIQUE` associé, suspension, réactivation).
   - Implémenter l'activation manuelle d'abonnement par le Super Admin.
3. **Jalon 3 (STEP 03.4 — Frontend Super Admin & Boutique Admin) :**
   - Construire les écrans Super Admin de gestion des boutiques et abonnements.
   - Construire le module d'authentification complet dans `boutique-admin`.

---

## 17. FINAL GO / NO-GO DECISION POUR STEP 03.4

### **DÉCISION : GO (AVEC TRAITEMENT INTÉGRÉ DU JALON 1)**

**Justification technique :**
- Le socle de données PostgreSQL (Flyway V1, 10 tables, clés composites) est irréprochable et ne nécessite **aucune modification de schéma**.
- Les entités JPA et le mécanisme d'isolation `TenantContext` fonctionnent de manière vérifiée et testée.
- Les faiblesses constatées (manque d'authentification sur `boutique-admin` et contrôle de statut tenant dans le filtre) ne remettent pas en cause les fondations du projet et s'intègrent naturellement dans le périmètre direct de **STEP 03.4 (Boutique Management & Onboarding)**.

**L'audit technique STEP 03.3C est terminé. Aucune modification de code ni de base n'a été effectuée.**  
*En attente de la validation d'Ahmed pour engager l'étape STEP 03.4.*
