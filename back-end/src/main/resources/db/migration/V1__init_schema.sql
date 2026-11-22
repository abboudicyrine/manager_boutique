-- ==============================================================================
-- BOUTIQUE MANAGER V1 - CLEAN SAAS MULTI-TENANT DATABASE SCHEMA
-- V1__init_schema.sql
-- ==============================================================================
-- Architecture:
--   - Shared PostgreSQL database, shared public schema
--   - Strict multi-tenancy: One boutique = One tenant UUID
--   - 300+ independent boutiques
--   - One global SUPER_ADMIN (tenant_id = NULL)
--   - ADMIN_BOUTIQUE belongs to exactly one tenant (tenant_id NOT NULL)
--   - All business data belongs strictly to tenant_id (no owner_user_id)
--   - Composite foreign keys guarantee absolute cross-tenant isolation
--   - Cash payments only (CASH), TND currency (NUMERIC 18,3)
-- ==============================================================================

-- ------------------------------------------------------------------------------
-- 1. TENANTS
-- ------------------------------------------------------------------------------
CREATE TABLE tenants (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    nom VARCHAR(255) NOT NULL,
    code VARCHAR(50) UNIQUE,
    statut VARCHAR(50) NOT NULL DEFAULT 'ACTIVE',
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT chk_tenants_statut CHECK (statut IN ('ACTIVE', 'SUSPENDED', 'ARCHIVED'))
);

CREATE INDEX idx_tenants_statut ON tenants (statut);

-- ------------------------------------------------------------------------------
-- 2. USERS
-- ------------------------------------------------------------------------------
CREATE TABLE users (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id UUID,
    nom_complet VARCHAR(255) NOT NULL,
    email VARCHAR(255) NOT NULL UNIQUE,
    telephone VARCHAR(50),
    password_hash VARCHAR(255) NOT NULL,
    role VARCHAR(50) NOT NULL,
    status VARCHAR(50) NOT NULL DEFAULT 'ACTIVE',
    langue_preferee VARCHAR(10) NOT NULL DEFAULT 'FR',
    created_by_user_id UUID,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT chk_users_role CHECK (role IN ('SUPER_ADMIN', 'ADMIN_BOUTIQUE')),
    CONSTRAINT chk_users_status CHECK (status IN ('ACTIVE', 'SUSPENDED')),
    CONSTRAINT chk_users_langue CHECK (langue_preferee IN ('FR', 'AR')),
    CONSTRAINT chk_users_tenant_role CHECK (
        (role = 'SUPER_ADMIN' AND tenant_id IS NULL) OR
        (role = 'ADMIN_BOUTIQUE' AND tenant_id IS NOT NULL)
    ),
    CONSTRAINT fk_users_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE RESTRICT,
    CONSTRAINT fk_users_created_by FOREIGN KEY (created_by_user_id) REFERENCES users (id) ON DELETE SET NULL
);

CREATE INDEX idx_users_tenant ON users (tenant_id);
CREATE INDEX idx_users_role ON users (role);
CREATE INDEX idx_users_status ON users (status);
CREATE INDEX idx_users_created_by ON users (created_by_user_id);

-- Partial unique index ensuring strictly ONE Super Admin exists in the whole system
CREATE UNIQUE INDEX uq_users_single_super_admin ON users (role) WHERE role = 'SUPER_ADMIN';

-- ------------------------------------------------------------------------------
-- 3. SUBSCRIPTIONS
-- ------------------------------------------------------------------------------
CREATE TABLE subscriptions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id UUID NOT NULL,
    date_debut DATE NOT NULL,
    date_fin_exclusive DATE NOT NULL,
    duree_mois INTEGER NOT NULL,
    activated_by_user_id UUID NOT NULL,
    revoked_at TIMESTAMPTZ,
    note TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT chk_subscriptions_dates CHECK (date_fin_exclusive > date_debut),
    CONSTRAINT chk_subscriptions_duree CHECK (duree_mois > 0),
    CONSTRAINT fk_subscriptions_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE RESTRICT,
    CONSTRAINT fk_subscriptions_activated_by FOREIGN KEY (activated_by_user_id) REFERENCES users (id) ON DELETE RESTRICT
);

CREATE INDEX idx_subscriptions_tenant_dates ON subscriptions (tenant_id, date_debut, date_fin_exclusive);
CREATE INDEX idx_subscriptions_tenant_revoked ON subscriptions (tenant_id, revoked_at);
CREATE INDEX idx_subscriptions_activated_by ON subscriptions (activated_by_user_id);

-- ------------------------------------------------------------------------------
-- 4. SUPPLIERS
-- ------------------------------------------------------------------------------
CREATE TABLE suppliers (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id UUID NOT NULL,
    nom VARCHAR(255) NOT NULL,
    telephone VARCHAR(50),
    email VARCHAR(255),
    adresse TEXT,
    notes TEXT,
    actif BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_suppliers_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE RESTRICT,
    CONSTRAINT uq_suppliers_tenant_id UNIQUE (tenant_id, id),
    CONSTRAINT uq_suppliers_tenant_nom UNIQUE (tenant_id, nom)
);

CREATE INDEX idx_suppliers_tenant_actif ON suppliers (tenant_id, actif);

-- ------------------------------------------------------------------------------
-- 5. INVOICES
-- ------------------------------------------------------------------------------
CREATE TABLE invoices (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id UUID NOT NULL,
    supplier_id UUID NOT NULL,
    numero_facture VARCHAR(100),
    date_facture DATE,
    date_echeance DATE,
    montant_ttc NUMERIC(18, 3),
    statut VARCHAR(50) NOT NULL DEFAULT 'BROUILLON',
    notes TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT chk_invoices_statut CHECK (statut IN ('BROUILLON', 'VALIDEE', 'ANNULEE')),
    CONSTRAINT chk_invoices_montant CHECK (montant_ttc IS NULL OR montant_ttc >= 0),
    CONSTRAINT fk_invoices_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE RESTRICT,
    CONSTRAINT fk_invoices_supplier FOREIGN KEY (tenant_id, supplier_id) REFERENCES suppliers (tenant_id, id) ON DELETE RESTRICT,
    CONSTRAINT uq_invoices_tenant_id UNIQUE (tenant_id, id),
    CONSTRAINT uq_invoices_tenant_supplier_id UNIQUE (tenant_id, supplier_id, id)
);

CREATE INDEX idx_invoices_tenant_statut ON invoices (tenant_id, statut);
CREATE INDEX idx_invoices_tenant_supplier ON invoices (tenant_id, supplier_id);
CREATE INDEX idx_invoices_tenant_date ON invoices (tenant_id, date_facture);

-- ------------------------------------------------------------------------------
-- 6. INVOICE_PHOTOS
-- ------------------------------------------------------------------------------
CREATE TABLE invoice_photos (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id UUID NOT NULL,
    invoice_id UUID NOT NULL,
    nom_original VARCHAR(255) NOT NULL,
    chemin_relatif VARCHAR(500) NOT NULL,
    mime_type VARCHAR(100) NOT NULL,
    taille_octets BIGINT NOT NULL,
    uploaded_by_user_id UUID NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT chk_invoice_photos_taille CHECK (taille_octets > 0),
    CONSTRAINT fk_invoice_photos_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE RESTRICT,
    CONSTRAINT fk_invoice_photos_invoice FOREIGN KEY (tenant_id, invoice_id) REFERENCES invoices (tenant_id, id) ON DELETE RESTRICT,
    CONSTRAINT fk_invoice_photos_uploaded_by FOREIGN KEY (uploaded_by_user_id) REFERENCES users (id) ON DELETE RESTRICT,
    CONSTRAINT uq_invoice_photos_tenant_id UNIQUE (tenant_id, id)
);

CREATE INDEX idx_invoice_photos_tenant_invoice ON invoice_photos (tenant_id, invoice_id);
CREATE INDEX idx_invoice_photos_uploaded_by ON invoice_photos (uploaded_by_user_id);

-- ------------------------------------------------------------------------------
-- 7. OCR_EXTRACTIONS
-- ------------------------------------------------------------------------------
CREATE TABLE ocr_extractions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id UUID NOT NULL,
    invoice_photo_id UUID NOT NULL,
    statut_traitement VARCHAR(50) NOT NULL DEFAULT 'PENDING',
    statut_revue VARCHAR(50) NOT NULL DEFAULT 'PENDING_REVIEW',
    fournisseur_propose VARCHAR(255),
    numero_propose VARCHAR(100),
    date_proposee DATE,
    montant_propose NUMERIC(18, 3),
    texte_brut TEXT,
    validated_by_user_id UUID,
    reviewed_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT chk_ocr_traitement CHECK (statut_traitement IN ('PENDING', 'SUCCESS', 'FAILED')),
    CONSTRAINT chk_ocr_revue CHECK (statut_revue IN ('PENDING_REVIEW', 'ACCEPTED', 'REJECTED')),
    CONSTRAINT chk_ocr_montant CHECK (montant_propose IS NULL OR montant_propose >= 0),
    CONSTRAINT fk_ocr_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE RESTRICT,
    CONSTRAINT fk_ocr_photo FOREIGN KEY (tenant_id, invoice_photo_id) REFERENCES invoice_photos (tenant_id, id) ON DELETE RESTRICT,
    CONSTRAINT fk_ocr_validated_by FOREIGN KEY (validated_by_user_id) REFERENCES users (id) ON DELETE SET NULL
);

CREATE INDEX idx_ocr_tenant_photo ON ocr_extractions (tenant_id, invoice_photo_id);
CREATE INDEX idx_ocr_tenant_traitement ON ocr_extractions (tenant_id, statut_traitement);
CREATE INDEX idx_ocr_tenant_revue ON ocr_extractions (tenant_id, statut_revue);

-- ------------------------------------------------------------------------------
-- 8. PAYMENTS
-- ------------------------------------------------------------------------------
CREATE TABLE payments (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id UUID NOT NULL,
    supplier_id UUID NOT NULL,
    date_versement DATE NOT NULL,
    montant NUMERIC(18, 3) NOT NULL,
    methode VARCHAR(50) NOT NULL DEFAULT 'CASH',
    statut VARCHAR(50) NOT NULL DEFAULT 'CONFIRME',
    notes TEXT,
    created_by_user_id UUID NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT chk_payments_methode CHECK (methode = 'CASH'),
    CONSTRAINT chk_payments_statut CHECK (statut IN ('CONFIRME', 'ANNULE')),
    CONSTRAINT chk_payments_montant CHECK (montant > 0),
    CONSTRAINT fk_payments_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE RESTRICT,
    CONSTRAINT fk_payments_supplier FOREIGN KEY (tenant_id, supplier_id) REFERENCES suppliers (tenant_id, id) ON DELETE RESTRICT,
    CONSTRAINT fk_payments_created_by FOREIGN KEY (created_by_user_id) REFERENCES users (id) ON DELETE RESTRICT,
    CONSTRAINT uq_payments_tenant_id UNIQUE (tenant_id, id),
    CONSTRAINT uq_payments_tenant_supplier_id UNIQUE (tenant_id, supplier_id, id)
);

CREATE INDEX idx_payments_tenant_supplier ON payments (tenant_id, supplier_id);
CREATE INDEX idx_payments_tenant_date ON payments (tenant_id, date_versement);
CREATE INDEX idx_payments_tenant_statut ON payments (tenant_id, statut);
CREATE INDEX idx_payments_created_by ON payments (created_by_user_id);

-- ------------------------------------------------------------------------------
-- 9. PAYMENT_ALLOCATIONS
-- ------------------------------------------------------------------------------
CREATE TABLE payment_allocations (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id UUID NOT NULL,
    supplier_id UUID NOT NULL,
    payment_id UUID NOT NULL,
    invoice_id UUID NOT NULL,
    montant_affecte NUMERIC(18, 3) NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT chk_allocations_montant CHECK (montant_affecte > 0),
    CONSTRAINT fk_allocations_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE RESTRICT,
    -- Enforces that the payment belongs to the exact same tenant AND same supplier
    CONSTRAINT fk_allocations_payment FOREIGN KEY (tenant_id, supplier_id, payment_id) REFERENCES payments (tenant_id, supplier_id, id) ON DELETE RESTRICT,
    -- Enforces that the invoice belongs to the exact same tenant AND same supplier
    CONSTRAINT fk_allocations_invoice FOREIGN KEY (tenant_id, supplier_id, invoice_id) REFERENCES invoices (tenant_id, supplier_id, id) ON DELETE RESTRICT,
    CONSTRAINT uq_allocations_payment_invoice UNIQUE (payment_id, invoice_id)
);

CREATE INDEX idx_allocations_tenant_payment ON payment_allocations (tenant_id, payment_id);
CREATE INDEX idx_allocations_tenant_invoice ON payment_allocations (tenant_id, invoice_id);
CREATE INDEX idx_allocations_tenant_supplier ON payment_allocations (tenant_id, supplier_id);

-- ------------------------------------------------------------------------------
-- 10. AUDIT_LOGS
-- ------------------------------------------------------------------------------
CREATE TABLE audit_logs (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id UUID,
    actor_user_id UUID NOT NULL,
    entity_type VARCHAR(100) NOT NULL,
    entity_id UUID NOT NULL,
    action VARCHAR(50) NOT NULL,
    before_json JSONB,
    after_json JSONB,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_audit_logs_tenant FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE SET NULL,
    CONSTRAINT fk_audit_logs_actor FOREIGN KEY (actor_user_id) REFERENCES users (id) ON DELETE RESTRICT
);

CREATE INDEX idx_audit_logs_tenant_created ON audit_logs (tenant_id, created_at);
CREATE INDEX idx_audit_logs_actor_created ON audit_logs (actor_user_id, created_at);
CREATE INDEX idx_audit_logs_entity ON audit_logs (entity_type, entity_id);
