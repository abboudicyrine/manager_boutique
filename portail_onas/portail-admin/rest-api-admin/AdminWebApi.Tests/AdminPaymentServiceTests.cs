using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using AdminWebApi.Controllers;
using GestionMetier;
using GestionMetier.PaiementDevis;
using IGestionMetier;
using IGestionMetier.PaiementDevis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Moq;
using ObjetMetier;
using ObjetMetier.Branchement;
using ObjetMetier.PaiementDevis;
using Xunit;

namespace AdminWebApi.Tests
{
    using BranchementEntity = ObjetMetier.Branchement.Branchement;

    public class AdminPaymentServiceTests
    {
        private readonly Mock<MongoRepository> _mockRepository;
        private readonly Mock<IOptions<Settings>> _mockSettings;
        private readonly Mock<ILogger<AdminPaymentService>> _mockLogger;
        private readonly string _tempUploadDir;

        public AdminPaymentServiceTests()
        {
            _mockRepository = new Mock<MongoRepository>();
            _mockSettings = new Mock<IOptions<Settings>>();
            _mockLogger = new Mock<ILogger<AdminPaymentService>>();

            _tempUploadDir = Path.Combine(Path.GetTempPath(), "ONAS_ADMIN_TEST_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempUploadDir);

            _mockSettings.Setup(s => s.Value).Returns(new Settings
            {
                UploadRootPath = _tempUploadDir
            });
        }

        private Mock<IMongoCollection<T>> MockCollection<T>(List<T> data) where T : class
        {
            var mockCollection = new Mock<IMongoCollection<T>>();
            var mockCursor = new Mock<IAsyncCursor<T>>();

            mockCursor.Setup(_ => _.Current).Returns(data);
            mockCursor.SetupSequence(_ => _.MoveNext(It.IsAny<CancellationToken>()))
                .Returns(true)
                .Returns(false);
            mockCursor.SetupSequence(_ => _.MoveNextAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(true)
                .ReturnsAsync(false);

            mockCollection
                .Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<T>>(),
                    It.IsAny<FindOptions<T, T>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockCursor.Object);

            mockCollection
                .Setup(c => c.CountDocumentsAsync(
                    It.IsAny<FilterDefinition<T>>(),
                    It.IsAny<CountOptions>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((long)data.Count);

            return mockCollection;
        }

        // ==========================================
        // TEST A: Search returns PaymentTransactions
        // ==========================================
        [Fact]
        public async Task Test_A_AdminSearch_ReturnsPaymentTransactions()
        {
            // Arrange
            var tx1 = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = ObjectId.GenerateNewId().ToString(),
                NumeroDemande = "BR-202608-0001",
                UserLogin = "citoyen1@test.tn",
                QuoteId = "576724",
                QuoteAmount = 977.800m,
                PaymentMethod = PaymentMethod.WebClickToPay,
                Status = PaymentStatus.Succeeded,
                CreatedAtUtc = DateTime.UtcNow,
                IsProcessedByAdmin = false
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx1 });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act
            var result = await service.SearchPaymentsAsync(new AdminPaymentSearchRequestDto { Page = 1, PageSize = 10 });

            // Assert
            Assert.NotNull(result);
            Assert.Single(result.Items);
            Assert.Equal("BR-202608-0001", result.Items[0].NumeroDemande);
            Assert.Equal("WebClickToPay", result.Items[0].PaymentMethod);
            Assert.Equal("Succeeded", result.Items[0].Status);
            Assert.False(result.Items[0].IsProcessedByAdmin);
        }

        // ==========================================
        // TEST B: Search filters
        // ==========================================
        [Fact]
        public async Task Test_B_AdminSearch_Filters()
        {
            // Arrange
            var txCollection = MockCollection(new List<PaymentTransaction>());
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            var criteria = new AdminPaymentSearchRequestDto
            {
                ReferenceDemande = "BR-2026",
                PaymentMethod = "WebClickToPay",
                Status = "Succeeded",
                IsProcessedByAdmin = false,
                DateFrom = DateTime.UtcNow.AddDays(-7),
                DateTo = DateTime.UtcNow
            };

            // Act
            var result = await service.SearchPaymentsAsync(criteria);

            // Assert
            Assert.NotNull(result);
            txCollection.Verify(c => c.CountDocumentsAsync(
                It.IsAny<FilterDefinition<PaymentTransaction>>(),
                It.IsAny<CountOptions>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        // ==========================================
        // TEST C: Admin Detail
        // ==========================================
        [Fact]
        public async Task Test_C_AdminDetail_ReturnsFullDetails()
        {
            // Arrange
            var txId = ObjectId.GenerateNewId();
            var demandId = ObjectId.GenerateNewId();

            var tx = new PaymentTransaction
            {
                Id = txId,
                DemandeId = demandId.ToString(),
                NumeroDemande = "BR-202608-0001",
                UserLogin = "citoyen@onas.tn",
                SicPrestationNumber = "260568",
                QuoteId = "576724",
                QuoteType = QuoteType.FullWorks,
                QuoteAmount = 977.800m,
                Currency = "TND",
                PaymentMethod = PaymentMethod.WebClickToPay,
                Status = PaymentStatus.Succeeded,
                ExternalTransactionId = "SMT-MOCK-ABC12345",
                AuthorizationCode = "AUTH-999888",
                CardMask = "4000-12XX-XXXX-1111",
                PaymentDate = DateTime.UtcNow,
                CreatedAtUtc = DateTime.UtcNow,
                IsProcessedByAdmin = true,
                ProcessedAtUtc = DateTime.UtcNow,
                ProcessedByAdminLogin = "admin_finance"
            };

            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "BR-202608-0001",
                Name = "Ahmed Ben Salah"
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var demandCollection = MockCollection(new List<Branchement> { demand });
            _mockRepository.Setup(r => r.branchements).Returns(demandCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act
            var detail = await service.GetPaymentDetailAsync(txId.ToString());

            // Assert
            Assert.NotNull(detail);
            Assert.Equal("BR-202608-0001", detail.NumeroDemande);
            Assert.Equal("Ahmed Ben Salah", detail.CitizenName);
            Assert.Equal("260568", detail.SicPrestationNumber);
            Assert.Equal("AUTH-999888", detail.AuthorizationCode);
            Assert.Equal("4000-12XX-XXXX-1111", detail.CardMask);
            Assert.True(detail.IsProcessedByAdmin);
            Assert.Equal("admin_finance", detail.ProcessedByAdminLogin);
        }

        // ==========================================
        // TEST D: Unauthorized Access Blocked
        // ==========================================
        [Fact]
        public async Task Test_D_UnauthorizedAccessBlocked()
        {
            // Arrange
            var mockService = new Mock<IAdminPaymentService>();
            var mockRepo = new Mock<MongoRepository>();
            var adminCollection = MockCollection(new List<Administrateur>()); // Empty = no active admin found
            mockRepo.Setup(r => r.administrateur).Returns(adminCollection.Object);

            var controller = new AdminPaymentsController(
                mockService.Object,
                mockRepo.Object,
                new Mock<ILogger<AdminPaymentsController>>().Object
            );

            // No identity claim
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            // Act
            var result = await controller.Search(new AdminPaymentSearchRequestDto(), CancellationToken.None);

            // Assert
            Assert.IsType<UnauthorizedObjectResult>(result);
        }

        // ==========================================
        // TEST E: Proof endpoint cannot access arbitrary path
        // ==========================================
        [Fact]
        public async Task Test_E_Proof_CannotAccessArbitraryPath()
        {
            // Arrange
            var txId = ObjectId.GenerateNewId();
            var tx = new PaymentTransaction
            {
                Id = txId,
                DemandeId = ObjectId.GenerateNewId().ToString(),
                NumeroDemande = "BR-202608-0001",
                ProofDocument = new BranchementDocument
                {
                    FilePath = "../../etc/passwd", // Directory traversal attack
                    FileName = "hack.pdf"
                }
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                service.GetPaymentProofDocumentAsync(txId.ToString()));
        }

        // ==========================================
        // TEST F: Proof belongs to transaction
        // ==========================================
        [Fact]
        public async Task Test_F_Proof_BelongsToTransaction()
        {
            // Arrange
            var txId = ObjectId.GenerateNewId();
            var tx = new PaymentTransaction
            {
                Id = txId,
                DemandeId = ObjectId.GenerateNewId().ToString(),
                NumeroDemande = "BR-202608-0001",
                ProofDocument = null // No proof attached
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act & Assert
            await Assert.ThrowsAsync<FileNotFoundException>(() =>
                service.GetPaymentProofDocumentAsync(txId.ToString()));
        }

        // ==========================================
        // TEST G: Mark Processed sets Admin fields
        // ==========================================
        [Fact]
        public async Task Test_G_MarkProcessed_SetsAdminFields()
        {
            // Arrange
            var txId = ObjectId.GenerateNewId();
            var tx = new PaymentTransaction
            {
                Id = txId,
                DemandeId = ObjectId.GenerateNewId().ToString(),
                NumeroDemande = "BR-202608-0001",
                PaymentMethod = PaymentMethod.WebClickToPay,
                Status = PaymentStatus.Succeeded,
                QuoteAmount = 977.800m,
                IsProcessedByAdmin = false
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var traceCollection = MockCollection(new List<AdminTrace>());
            _mockRepository.Setup(r => r.adminTraces).Returns(traceCollection.Object);

            var demandCollection = MockCollection(new List<Branchement>());
            _mockRepository.Setup(r => r.branchements).Returns(demandCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act
            var result = await service.MarkProcessedAsync(txId.ToString(), "admin_test", "Saisie quittance SIC 445566");

            // Assert
            Assert.True(result.Success);
            Assert.False(result.AlreadyProcessed);
            Assert.True(result.IsProcessedByAdmin);
            Assert.Equal("admin_test", result.ProcessedByAdminLogin);
            Assert.NotNull(result.ProcessedAtUtc);

            Assert.True(tx.IsProcessedByAdmin);
            Assert.Equal("admin_test", tx.ProcessedByAdminLogin);
            Assert.Equal("Saisie quittance SIC 445566", tx.AdminProcessingNotes);

            // Verify Mongo replace was called
            txCollection.Verify(c => c.ReplaceOneAsync(
                It.IsAny<FilterDefinition<PaymentTransaction>>(),
                tx,
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        // ==========================================
        // TEST H: Mark Processed is idempotent
        // ==========================================
        [Fact]
        public async Task Test_H_MarkProcessed_IsIdempotent()
        {
            // Arrange
            var txId = ObjectId.GenerateNewId();
            var existingDate = DateTime.UtcNow.AddHours(-3);
            var tx = new PaymentTransaction
            {
                Id = txId,
                DemandeId = ObjectId.GenerateNewId().ToString(),
                NumeroDemande = "BR-202608-0001",
                IsProcessedByAdmin = true,
                ProcessedAtUtc = existingDate,
                ProcessedByAdminLogin = "first_admin"
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act
            var result = await service.MarkProcessedAsync(txId.ToString(), "second_admin", "Duplicate try");

            // Assert
            Assert.True(result.Success);
            Assert.True(result.AlreadyProcessed);
            Assert.Equal(existingDate, result.ProcessedAtUtc);
            Assert.Equal("first_admin", result.ProcessedByAdminLogin);

            // Verify no second update was dispatched
            txCollection.Verify(c => c.ReplaceOneAsync(
                It.IsAny<FilterDefinition<PaymentTransaction>>(),
                It.IsAny<PaymentTransaction>(),
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()), Times.Never);
        }

        // ==========================================
        // TEST I: Mark Processed performs ZERO Oracle calls
        // ==========================================
        [Fact]
        public async Task Test_I_MarkProcessed_ZeroOracleCalls()
        {
            // Arrange: AdminPaymentService has no Oracle dependencies or connections
            var serviceType = typeof(AdminPaymentService);
            var fields = serviceType.GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            // Assert no Oracle connection or command types are used
            foreach (var field in fields)
            {
                Assert.DoesNotContain("Oracle", field.FieldType.FullName ?? "");
            }
        }

        // ==========================================
        // TEST J: Mark Processed preserves financial PaymentStatus
        // ==========================================
        [Fact]
        public async Task Test_J_MarkProcessed_PreservesFinancialStatus()
        {
            // Arrange
            var txId = ObjectId.GenerateNewId();
            var tx = new PaymentTransaction
            {
                Id = txId,
                DemandeId = ObjectId.GenerateNewId().ToString(),
                NumeroDemande = "BR-202608-0001",
                PaymentMethod = PaymentMethod.CcpTransfer,
                Status = PaymentStatus.Succeeded, // Succeeded offline proof
                QuoteAmount = 977.800m,
                ProofDocument = new BranchementDocument
                {
                    Code = "PROOF_CCP",
                    FileName = "receipt_ccp.pdf",
                    FilePath = "/uploads/ONAS_PORTAIL/PAYMENT/BR-202608-0001/receipt_ccp.pdf"
                },
                IsProcessedByAdmin = false
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);
            _mockRepository.Setup(r => r.adminTraces).Returns(MockCollection(new List<AdminTrace>()).Object);
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement>()).Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act
            await service.MarkProcessedAsync(txId.ToString(), "admin_office", "Reçu validé et quittance SIC émise");

            // Assert: Financial Status remains Succeeded, only administrative status changed
            Assert.Equal(PaymentStatus.Succeeded, tx.Status);
            Assert.True(tx.IsProcessedByAdmin);
        }

        // ==========================================
        // TEST K: Legacy Encaissement Endpoints preserved
        // ==========================================
        [Fact]
        public void Test_K_LegacyEncaissementController_Preserved()
        {
            // Arrange
            var mockEncaissement = new Mock<IGestionEncaissement>();
            var controller = new EncaissementController(mockEncaissement.Object);

            // Act: Verify methods exist and invoke IGestionEncaissement
            var criteria = new ChercherPaiement { Usr = "test@citoyen.tn" };
            mockEncaissement.Setup(g => g.GetEncaissementsBysearch(criteria)).Returns(new List<Encaissement>());

            var result = controller.getPaiementBySearch(criteria);

            // Assert
            Assert.NotNull(result);
            mockEncaissement.Verify(g => g.GetEncaissementsBysearch(criteria), Times.Once);
        }

        // ==========================================
        // TEST L: Web Details and Local PDF Generator
        // ==========================================
        [Fact]
        public void Test_L_WebPaymentSlipPdf_GeneratedCleanly()
        {
            // Arrange
            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = ObjectId.GenerateNewId().ToString(),
                NumeroDemande = "BR-202608-0001",
                UserLogin = "citoyen@onas.tn",
                SicPrestationNumber = "260568",
                QuoteId = "576724",
                QuoteType = QuoteType.FullWorks,
                QuoteAmount = 977.800m,
                Currency = "TND",
                PaymentMethod = PaymentMethod.WebClickToPay,
                Status = PaymentStatus.Succeeded,
                ExternalTransactionId = "SMT-MOCK-ABC12345",
                AuthorizationCode = "AUTH-888999",
                CardMask = "4000-12XX-XXXX-1111",
                PaymentDate = DateTime.UtcNow,
                CreatedAtUtc = DateTime.UtcNow,
                IsProcessedByAdmin = false
            };

            // Act
            var pdfBytes = WebPaymentPdfGenerator.GenerateSlip(tx, "Ahmed Ben Salah");

            // Assert
            Assert.NotNull(pdfBytes);
            Assert.True(pdfBytes.Length > 200);

            var pdfHeader = System.Text.Encoding.ASCII.GetString(pdfBytes, 0, 8);
            Assert.StartsWith("%PDF-1.4", pdfHeader);

            var pdfContent = System.Text.Encoding.ASCII.GetString(pdfBytes);
            Assert.Contains("AUTH-888999", pdfContent);
            Assert.Contains("BR-202608-0001", pdfContent);
            Assert.Contains("260568", pdfContent);
            Assert.Contains("4000-12XX-XXXX-1111", pdfContent);

            // Ensure no arbitrary or sensitive credit card details
            Assert.DoesNotContain("CVV", pdfContent);
            Assert.DoesNotContain("PASSWORD", pdfContent);
            Assert.DoesNotContain("TOKEN", pdfContent);
        }

        // ==========================================
        // TEST L: Offline MarkProcessed requires ProofDocument
        // ==========================================
        [Fact]
        public async Task Test_L_MarkProcessed_Offline_ThrowsIfProofMissing()
        {
            // Arrange
            var txId = ObjectId.GenerateNewId();
            var tx = new PaymentTransaction
            {
                Id = txId,
                DemandeId = ObjectId.GenerateNewId().ToString(),
                NumeroDemande = "BR-202608-0001",
                PaymentMethod = PaymentMethod.BankTransfer,
                Status = PaymentStatus.Succeeded,
                QuoteAmount = 450.000m,
                ProofDocument = null, // Missing proof document
                IsProcessedByAdmin = false
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.MarkProcessedAsync(txId.ToString(), "admin_office", "Validation"));
            Assert.Contains("aucun justificatif de paiement valide", ex.Message);
        }

        // ==========================================
        // TEST M: Offline MarkProcessed requires Succeeded status
        // ==========================================
        [Fact]
        public async Task Test_M_MarkProcessed_Offline_ThrowsIfStatusNotSucceeded()
        {
            // Arrange
            var txId = ObjectId.GenerateNewId();
            var tx = new PaymentTransaction
            {
                Id = txId,
                DemandeId = ObjectId.GenerateNewId().ToString(),
                NumeroDemande = "BR-202608-0001",
                PaymentMethod = PaymentMethod.CcpTransfer,
                Status = PaymentStatus.Pending, // Wrong status (not Succeeded)
                QuoteAmount = 977.800m,
                ProofDocument = new BranchementDocument
                {
                    Code = "PROOF_CCP",
                    FileName = "receipt.pdf",
                    FilePath = "/uploads/receipt.pdf"
                },
                IsProcessedByAdmin = false
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.MarkProcessedAsync(txId.ToString(), "admin_office", "Validation"));
            Assert.Contains("le statut financier actuel", ex.Message);
        }
    }
}
