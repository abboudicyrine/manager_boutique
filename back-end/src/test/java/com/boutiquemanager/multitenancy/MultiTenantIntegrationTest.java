package com.boutiquemanager.multitenancy;

import com.boutiquemanager.invoice.entity.Invoice;
import com.boutiquemanager.invoice.entity.InvoiceStatus;
import com.boutiquemanager.invoice.repository.InvoiceRepository;
import com.boutiquemanager.payment.entity.Payment;
import com.boutiquemanager.payment.entity.PaymentAllocation;
import com.boutiquemanager.payment.entity.PaymentMethod;
import com.boutiquemanager.payment.entity.PaymentStatus;
import com.boutiquemanager.payment.repository.PaymentAllocationRepository;
import com.boutiquemanager.payment.repository.PaymentRepository;
import com.boutiquemanager.security.TenantContext;
import com.boutiquemanager.supplier.entity.Supplier;
import com.boutiquemanager.supplier.repository.SupplierRepository;
import com.boutiquemanager.tenant.entity.Tenant;
import com.boutiquemanager.tenant.entity.TenantStatus;
import com.boutiquemanager.tenant.repository.TenantRepository;
import com.boutiquemanager.user.entity.PreferredLanguage;
import com.boutiquemanager.user.entity.User;
import com.boutiquemanager.user.entity.UserRole;
import com.boutiquemanager.user.entity.UserStatus;
import com.boutiquemanager.user.repository.UserRepository;
import org.junit.jupiter.api.AfterEach;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.test.context.ActiveProfiles;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.data.domain.Page;
import org.springframework.data.domain.PageRequest;

import java.math.BigDecimal;
import java.time.LocalDate;
import java.util.Optional;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.*;

@SpringBootTest
@ActiveProfiles("test")
public class MultiTenantIntegrationTest {

    @Autowired
    private TenantRepository tenantRepository;

    @Autowired
    private UserRepository userRepository;

    @Autowired
    private SupplierRepository supplierRepository;

    @Autowired
    private InvoiceRepository invoiceRepository;

    @Autowired
    private PaymentRepository paymentRepository;

    @Autowired
    private PaymentAllocationRepository paymentAllocationRepository;

    private Tenant tenantA;
    private Tenant tenantB;
    private User userA;
    private User userB;

    @BeforeEach
    void setUp() {
        tenantA = tenantRepository.save(Tenant.builder()
                .nom("Boutique Alpha")
                .code("BTQ-ALPHA-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.ACTIVE)
                .build());

        tenantB = tenantRepository.save(Tenant.builder()
                .nom("Boutique Beta")
                .code("BTQ-BETA-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.ACTIVE)
                .build());

        userA = userRepository.save(User.builder()
                .tenantId(tenantA.getId())
                .nomComplet("Commercant Alpha")
                .email("alpha-" + UUID.randomUUID().toString().substring(0, 8) + "@shop.com")
                .passwordHash("dummyHash")
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.FR)
                .build());

        userB = userRepository.save(User.builder()
                .tenantId(tenantB.getId())
                .nomComplet("Commercant Beta")
                .email("beta-" + UUID.randomUUID().toString().substring(0, 8) + "@shop.com")
                .passwordHash("dummyHash")
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.FR)
                .build());
    }

    @AfterEach
    void tearDown() {
        TenantContext.clear();
        paymentAllocationRepository.deleteAll();
        paymentRepository.deleteAll();
        invoiceRepository.deleteAll();
        supplierRepository.deleteAll();
        if (userA != null && userA.getId() != null) userRepository.deleteById(userA.getId());
        if (userB != null && userB.getId() != null) userRepository.deleteById(userB.getId());
        if (tenantA != null && tenantA.getId() != null) tenantRepository.deleteById(tenantA.getId());
        if (tenantB != null && tenantB.getId() != null) tenantRepository.deleteById(tenantB.getId());
    }

    @Test
    void testTenantDataIsolation_ReadAndQuery() {
        Supplier supplierA = supplierRepository.save(Supplier.builder()
                .tenantId(tenantA.getId())
                .nom("Fournisseur Alpha 1")
                .actif(true)
                .build());

        Supplier supplierB = supplierRepository.save(Supplier.builder()
                .tenantId(tenantB.getId())
                .nom("Fournisseur Beta 1")
                .actif(true)
                .build());

        Invoice invoiceA = invoiceRepository.save(Invoice.builder()
                .tenantId(tenantA.getId())
                .supplierId(supplierA.getId())
                .numeroFacture("FAC-ALPHA-001")
                .dateFacture(LocalDate.now())
                .montantTtc(new BigDecimal("150.000"))
                .statut(InvoiceStatus.VALIDEE)
                .build());

        Invoice invoiceB = invoiceRepository.save(Invoice.builder()
                .tenantId(tenantB.getId())
                .supplierId(supplierB.getId())
                .numeroFacture("FAC-BETA-001")
                .dateFacture(LocalDate.now())
                .montantTtc(new BigDecimal("250.000"))
                .statut(InvoiceStatus.VALIDEE)
                .build());

        // Tenant A queries must NEVER see Tenant B data
        Page<Supplier> suppliersForA = supplierRepository.findAllByTenantId(tenantA.getId(), PageRequest.of(0, 10));
        assertEquals(1, suppliersForA.getTotalElements());
        assertEquals("Fournisseur Alpha 1", suppliersForA.getContent().get(0).getNom());

        Optional<Supplier> crossLookupSupplier = supplierRepository.findByIdAndTenantId(supplierB.getId(), tenantA.getId());
        assertTrue(crossLookupSupplier.isEmpty(), "Tenant A should NEVER find Tenant B supplier via findByIdAndTenantId");

        Page<Invoice> invoicesForA = invoiceRepository.findAllByTenantId(tenantA.getId(), PageRequest.of(0, 10));
        assertEquals(1, invoicesForA.getTotalElements());
        assertEquals("FAC-ALPHA-001", invoicesForA.getContent().get(0).getNumeroFacture());

        Optional<Invoice> crossLookupInvoice = invoiceRepository.findByIdAndTenantId(invoiceB.getId(), tenantA.getId());
        assertTrue(crossLookupInvoice.isEmpty(), "Tenant A should NEVER find Tenant B invoice via findByIdAndTenantId");
    }

    @Test
    void testCrossTenantCompositeForeignKey_InvoiceWithWrongSupplier_Rejected() {
        Supplier supplierA = supplierRepository.save(Supplier.builder()
                .tenantId(tenantA.getId())
                .nom("Fournisseur Alpha FK")
                .actif(true)
                .build());

        // Attempt to create invoice for Tenant B pointing to Tenant A's supplier
        Invoice crossTenantInvoice = Invoice.builder()
                .tenantId(tenantB.getId())
                .supplierId(supplierA.getId()) // Wrong tenant supplier
                .numeroFacture("FAC-CROSS-001")
                .dateFacture(LocalDate.now())
                .montantTtc(new BigDecimal("100.000"))
                .statut(InvoiceStatus.BROUILLON)
                .build();

        assertThrows(DataIntegrityViolationException.class, () -> {
            invoiceRepository.saveAndFlush(crossTenantInvoice);
        }, "Database composite foreign key must reject cross-tenant invoice creation with another tenant's supplier");
    }

    @Test
    void testCrossTenantCompositeForeignKey_CrossTenantPaymentAllocation_Rejected() {
        Supplier supplierA = supplierRepository.save(Supplier.builder()
                .tenantId(tenantA.getId())
                .nom("Fournisseur Alpha Alloc")
                .actif(true)
                .build());

        Invoice invoiceA = invoiceRepository.save(Invoice.builder()
                .tenantId(tenantA.getId())
                .supplierId(supplierA.getId())
                .numeroFacture("FAC-ALPHA-PAY")
                .dateFacture(LocalDate.now())
                .montantTtc(new BigDecimal("200.000"))
                .statut(InvoiceStatus.VALIDEE)
                .build());

        Payment paymentA = paymentRepository.save(Payment.builder()
                .tenantId(tenantA.getId())
                .supplierId(supplierA.getId())
                .dateVersement(LocalDate.now())
                .montant(new BigDecimal("100.000"))
                .methode(PaymentMethod.CASH)
                .statut(PaymentStatus.CONFIRME)
                .createdByUserId(userA.getId())
                .build());

        // Attempt cross-tenant allocation: allocation assigned to Tenant B but pointing to Tenant A payment & invoice
        PaymentAllocation crossAllocation = PaymentAllocation.builder()
                .tenantId(tenantB.getId()) // Cross tenant!
                .supplierId(supplierA.getId())
                .paymentId(paymentA.getId())
                .invoiceId(invoiceA.getId())
                .montantAffecte(new BigDecimal("100.000"))
                .build();

        assertThrows(DataIntegrityViolationException.class, () -> {
            paymentAllocationRepository.saveAndFlush(crossAllocation);
        }, "Database composite foreign key must reject cross-tenant payment allocation");
    }

    @Test
    void testTenantContextFailClosedBehavior() {
        TenantContext.clear();
        assertNull(TenantContext.getTenantId(), "TenantContext must be null when unauthenticated");

        assertThrows(IllegalStateException.class, () -> {
            TenantContext.getRequiredTenantId();
        }, "getRequiredTenantId must throw IllegalStateException when no tenant context exists");

        TenantContext.setTenantId(tenantA.getId());
        assertEquals(tenantA.getId(), TenantContext.getTenantId());
        assertEquals(tenantA.getId(), TenantContext.getRequiredTenantId());

        TenantContext.clear();
        assertNull(TenantContext.getTenantId(), "TenantContext must be null after clear()");
    }

    @Test
    void testTenantCodeUniqueness() {
        Tenant duplicateCodeTenant = Tenant.builder()
                .nom("Duplicate Boutique")
                .code(tenantA.getCode()) // Same code as tenantA
                .statut(TenantStatus.ACTIVE)
                .build();

        assertThrows(DataIntegrityViolationException.class, () -> {
            tenantRepository.saveAndFlush(duplicateCodeTenant);
        }, "Saving two tenants with the same code must violate unique constraint");
    }
}
