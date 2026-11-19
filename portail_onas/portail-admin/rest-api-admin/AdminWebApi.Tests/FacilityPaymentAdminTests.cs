using System;
using System.Collections.Generic;
using System.IO;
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
    public class FacilityPaymentAdminTests : IDisposable
    {
        private readonly Mock<MongoRepository> _mockRepository;
        private readonly Mock<IOptions<Settings>> _mockSettings;
        private readonly Mock<ILogger<AdminPaymentService>> _mockLogger;
        private readonly string _tempUploadDir;

        public FacilityPaymentAdminTests()
        {
            _mockRepository = new Mock<MongoRepository>();
            _mockSettings = new Mock<IOptions<Settings>>();
            _mockLogger = new Mock<ILogger<AdminPaymentService>>();

            _tempUploadDir = Path.Combine(Path.GetTempPath(), "ONAS_FACILITY_TEST_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempUploadDir);

            _mockSettings.Setup(s => s.Value).Returns(new Settings
            {
                Server = "localhost:27017",
                Database = "test_admin",
                User = "admin",
                Password = "pwd",
                UploadRootPath = _tempUploadDir
            });
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_tempUploadDir))
                {
                    Directory.Delete(_tempUploadDir, true);
                }
            }
            catch
            {
                // Ignore cleanup errors
            }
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

        // =========================================================================
        // TEST 1: Demande avec facilité validée -> DTO renvoyé contient paramètres financiers et métadonnées
        // =========================================================================
        [Fact]
        public async Task Test_01_ValidatedFacility_ReturnsCleanDtoWithSnapshotAndDocumentMetadata()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId().ToString();
            var relativePath = "2026/09/BR-202609-001_commitment.pdf";
            var physicalPath = Path.Combine(_tempUploadDir, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(physicalPath)!);
            await File.WriteAllBytesAsync(physicalPath, new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34 }); // %PDF-1.4

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demandeId,
                NumeroDemande = "BR-202609-001",
                QuoteId = "DEV-9988",
                QuoteAmount = 1200.000m,
                Currency = "TND",
                PaymentMethod = PaymentMethod.Facility,
                Status = PaymentStatus.Succeeded,
                PaymentDate = DateTime.UtcNow,
                CreatedAtUtc = DateTime.UtcNow.AddMinutes(-10),
                UpdatedAtUtc = DateTime.UtcNow.AddMinutes(-5),
                CompletedAtUtc = DateTime.UtcNow.AddMinutes(-5),
                FacilitySimulationSnapshot = new FacilitySimulationSnapshot
                {
                    TotalAmount = 1200.000m,
                    FirstPaymentAmount = 360.000m,
                    CreditAmount = 840.000m,
                    CapitalAmount = 800.000m,
                    InterestRate = 5.0m,
                    InterestAmount = 40.000m,
                    DurationYears = 2,
                    InstallmentCount = 8,
                    InstallmentAmount = 105.000m
                },
                CommitmentDocument = new BranchementDocument
                {
                    Code = "FACILITY_COMMITMENT_SIGNED",
                    FileName = "Engagement_Signe_Citoyen.pdf",
                    MimeType = "application/pdf",
                    Size = 1024,
                    FilePath = physicalPath,
                    DateCreation = DateTime.UtcNow.AddMinutes(-5).ToString("o")
                }
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act
            var result = await service.GetFacilityPaymentByDemandeIdAsync(demandeId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Facility", result.PaymentMethod);
            Assert.Equal("Succeeded", result.Status);
            Assert.Equal(1200.000m, result.TotalAmount);
            Assert.Equal(360.000m, result.FirstPaymentAmount);
            Assert.Equal(840.000m, result.CreditAmount);
            Assert.Equal(800.000m, result.CapitalAmount);
            Assert.Equal(40.000m, result.InterestAmount);
            Assert.Equal(5.0m, result.InterestRate);
            Assert.Equal(2, result.DurationYears);
            Assert.Equal(8, result.InstallmentCount);
            Assert.Equal(105.000m, result.InstallmentAmount);
            Assert.NotNull(result.CommitmentDocument);
            Assert.Equal("Engagement_Signe_Citoyen.pdf", result.CommitmentDocument.FileName);
            Assert.True(result.CommitmentDocument.IsAvailable);
        }

        // =========================================================================
        // TEST 2: Montants et échéances renvoyés correspondent exactement au snapshot sans modification
        // =========================================================================
        [Fact]
        public async Task Test_02_FinancialData_MatchesSnapshotExactlyWithoutAlteration()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId().ToString();
            var snapshot = new FacilitySimulationSnapshot
            {
                TotalAmount = 1450.750m,
                FirstPaymentAmount = 435.225m,
                CreditAmount = 1015.525m,
                CapitalAmount = 950.500m,
                InterestRate = 6.84m,
                InterestAmount = 65.025m,
                DurationYears = 2,
                InstallmentCount = 8,
                InstallmentAmount = 126.941m
            };

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demandeId,
                NumeroDemande = "BR-EXACT-001",
                QuoteAmount = 1450.750m,
                PaymentMethod = PaymentMethod.Facility,
                Status = PaymentStatus.Succeeded,
                FacilitySimulationSnapshot = snapshot
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act
            var result = await service.GetFacilityPaymentByDemandeIdAsync(demandeId);

            // Assert: Exact equality down to the decimal without rounding
            Assert.NotNull(result);
            Assert.Equal(1450.750m, result.TotalAmount);
            Assert.Equal(435.225m, result.FirstPaymentAmount);
            Assert.Equal(1015.525m, result.CreditAmount);
            Assert.Equal(950.500m, result.CapitalAmount);
            Assert.Equal(65.025m, result.InterestAmount);
            Assert.Equal(6.84m, result.InterestRate);
            Assert.Equal(126.941m, result.InstallmentAmount);
            Assert.Equal(2, result.DurationYears);
            Assert.Equal(8, result.InstallmentCount);
        }

        // =========================================================================
        // TEST 3: Demande avec paiement comptant (CASH / WebClickToPay) -> FacilityPayment est null
        // =========================================================================
        [Fact]
        public async Task Test_03_NonFacilityDemand_ReturnsNull()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId().ToString();
            var txCash = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demandeId,
                NumeroDemande = "BR-CASH-001",
                QuoteAmount = 850.000m,
                PaymentMethod = PaymentMethod.WebClickToPay, // Cash via CTP
                Status = PaymentStatus.Succeeded,
                FacilitySimulationSnapshot = null
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { txCash });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act
            var result = await service.GetFacilityPaymentByDemandeIdAsync(demandeId);

            // Assert
            Assert.Null(result);
        }

        // =========================================================================
        // TEST 4: Demande sans transaction de paiement -> comportement propre, pas de crash, null
        // =========================================================================
        [Fact]
        public async Task Test_04_InexistentTransaction_ReturnsNullWithoutCrashing()
        {
            // Arrange
            var txCollection = MockCollection(new List<PaymentTransaction>());
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act
            var result = await service.GetFacilityPaymentByDemandeIdAsync("demande_inexistante_999");

            // Assert
            Assert.Null(result);
        }

        // =========================================================================
        // TEST 5: Transaction avec document d'engagement présent -> métadonnées complètes, IsAvailable = true
        // =========================================================================
        [Fact]
        public async Task Test_05_ExistingCommitmentDocument_ReturnsCompleteMetadata()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId().ToString();
            var relativePath = "docs/engagement.pdf";
            var physicalPath = Path.Combine(_tempUploadDir, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(physicalPath)!);
            await File.WriteAllBytesAsync(physicalPath, new byte[] { 0x25, 0x50, 0x44, 0x46 });

            var uploadedTime = new DateTime(2026, 9, 29, 10, 0, 0, DateTimeKind.Utc);
            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demandeId,
                PaymentMethod = PaymentMethod.Facility,
                Status = PaymentStatus.Succeeded,
                FacilitySimulationSnapshot = new FacilitySimulationSnapshot { TotalAmount = 500m, DurationYears = 1 },
                CommitmentDocument = new BranchementDocument
                {
                    Code = "FACILITY_COMMITMENT_SIGNED",
                    FileName = "lettre_engagement_signee.pdf",
                    MimeType = "application/pdf",
                    Size = 2048,
                    FilePath = physicalPath,
                    DateCreation = uploadedTime.ToString("o")
                }
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act
            var result = await service.GetFacilityPaymentByDemandeIdAsync(demandeId);

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(result.CommitmentDocument);
            Assert.Equal("FACILITY_COMMITMENT_SIGNED", result.CommitmentDocument.Id);
            Assert.Equal("lettre_engagement_signee.pdf", result.CommitmentDocument.FileName);
            Assert.Equal("application/pdf", result.CommitmentDocument.ContentType);
            Assert.Equal(2048, result.CommitmentDocument.Size);
            Assert.True(result.CommitmentDocument.IsAvailable);

            // Verify internal server paths are NEVER leaked in public DTO properties
            var dtoType = typeof(FacilityCommitmentDocumentAdminDto);
            Assert.Null(dtoType.GetProperty("PhysicalPath"));
            Assert.Null(dtoType.GetProperty("StoredFileName"));
            Assert.Null(dtoType.GetProperty("UploadRootPath"));
        }

        // =========================================================================
        // TEST 6: Transaction avec document d'engagement absent physiquement -> IsAvailable = false, pas de crash
        // =========================================================================
        [Fact]
        public async Task Test_06_MissingPhysicalFile_IsAvailableFalseGracefulHandling()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId().ToString();
            var nonExistentPath = Path.Combine(_tempUploadDir, "inexistent_file.pdf");

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demandeId,
                PaymentMethod = PaymentMethod.Facility,
                Status = PaymentStatus.Succeeded,
                FacilitySimulationSnapshot = new FacilitySimulationSnapshot { TotalAmount = 700m, DurationYears = 1 },
                CommitmentDocument = new BranchementDocument
                {
                    Code = "FACILITY_COMMITMENT_SIGNED",
                    FileName = "fichier_perdu.pdf",
                    MimeType = "application/pdf",
                    Size = 100,
                    FilePath = nonExistentPath,
                    DateCreation = DateTime.UtcNow.ToString("o")
                }
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act
            var result = await service.GetFacilityPaymentByDemandeIdAsync(demandeId);

            // Assert: Does not crash, sets IsAvailable = false
            Assert.NotNull(result);
            Assert.NotNull(result.CommitmentDocument);
            Assert.False(result.CommitmentDocument.IsAvailable);
            Assert.Equal("fichier_perdu.pdf", result.CommitmentDocument.FileName);
        }

        // =========================================================================
        // TEST 7: Téléchargement document engagement -> stream PDF valide, Content-Type correct, nom de fichier propre
        // =========================================================================
        [Fact]
        public async Task Test_07_CommitmentDownload_ReturnsValidPdfStream()
        {
            // Arrange
            var demandeObjId = ObjectId.GenerateNewId();
            var demandeId = demandeObjId.ToString();
            var filePath = Path.Combine(_tempUploadDir, "valid_commitment.pdf");
            var fileContent = new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x35, 0x0A, 0x25, 0xC2, 0xA5 };
            await File.WriteAllBytesAsync(filePath, fileContent);

            var demand = new Branchement { Id = demandeObjId, NumeroDemande = "BR-TEST-007" };
            var demandCollection = MockCollection(new List<Branchement> { demand });
            _mockRepository.Setup(r => r.branchements).Returns(demandCollection.Object);

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demandeId,
                NumeroDemande = "BR-TEST-007",
                PaymentMethod = PaymentMethod.Facility,
                Status = PaymentStatus.Succeeded,
                CommitmentDocument = new BranchementDocument
                {
                    Code = "FACILITY_COMMITMENT_SIGNED",
                    FileName = "Engagement_Signe.pdf",
                    MimeType = "application/pdf",
                    Size = fileContent.Length,
                    FilePath = filePath
                }
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act
            var (stream, contentType, fileName) = await service.GetFacilityCommitmentByDemandeIdAsync(demandeId);

            // Assert
            Assert.NotNull(stream);
            Assert.Equal("application/pdf", contentType);
            Assert.Equal("Engagement_Signe.pdf", fileName);

            using (var memoryStream = new MemoryStream())
            {
                await stream.CopyToAsync(memoryStream);
                Assert.Equal(fileContent, memoryStream.ToArray());
            }
            stream.Dispose();
        }

        // =========================================================================
        // TEST 8: Téléchargement document inexistant -> FileNotFoundException sans crash serveur
        // =========================================================================
        [Fact]
        public async Task Test_08_DownloadMissingDocument_ThrowsFileNotFoundException()
        {
            // Arrange
            var demandeObjId = ObjectId.GenerateNewId();
            var demandeId = demandeObjId.ToString();

            var demand = new Branchement { Id = demandeObjId, NumeroDemande = "BR-TEST-008" };
            var demandCollection = MockCollection(new List<Branchement> { demand });
            _mockRepository.Setup(r => r.branchements).Returns(demandCollection.Object);

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demandeId,
                NumeroDemande = "BR-TEST-008",
                PaymentMethod = PaymentMethod.Facility,
                Status = PaymentStatus.Succeeded,
                CommitmentDocument = new BranchementDocument
                {
                    Code = "FACILITY_COMMITMENT_SIGNED",
                    FileName = "absent.pdf",
                    FilePath = Path.Combine(_tempUploadDir, "non_existent.pdf")
                }
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act & Assert
            await Assert.ThrowsAsync<FileNotFoundException>(() =>
                service.GetFacilityCommitmentByDemandeIdAsync(demandeId));
        }

        // =========================================================================
        // TEST 9: Demande avec code document invalide (différent de FACILITY_COMMITMENT_SIGNED) -> refusé
        // =========================================================================
        [Fact]
        public async Task Test_09_WrongDocumentCode_RejectedAsFacilityCommitment()
        {
            // Arrange
            var demandeObjId = ObjectId.GenerateNewId();
            var demandeId = demandeObjId.ToString();
            var filePath = Path.Combine(_tempUploadDir, "cin.pdf");
            await File.WriteAllBytesAsync(filePath, new byte[] { 1, 2, 3 });

            var demand = new Branchement { Id = demandeObjId, NumeroDemande = "BR-TEST-009" };
            var demandCollection = MockCollection(new List<Branchement> { demand });
            _mockRepository.Setup(r => r.branchements).Returns(demandCollection.Object);

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demandeId,
                NumeroDemande = "BR-TEST-009",
                PaymentMethod = PaymentMethod.Facility,
                Status = PaymentStatus.Succeeded,
                CommitmentDocument = new BranchementDocument
                {
                    Code = "CIN_COPY", // Invalid code! Must be FACILITY_COMMITMENT_SIGNED
                    FileName = "cin.pdf",
                    FilePath = filePath
                }
            };

            var txCollection = MockCollection(new List<PaymentTransaction> { tx });
            _mockRepository.Setup(r => r.paymentTransactions).Returns(txCollection.Object);

            var service = new AdminPaymentService(_mockRepository.Object, _mockSettings.Object, _mockLogger.Object);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.GetFacilityCommitmentByDemandeIdAsync(demandeId));
            Assert.Contains("lettre d'engagement signée", ex.Message);
        }

        // =========================================================================
        // TEST 10: Endpoint sécurisé -> accès refusé si non authentifié
        // =========================================================================
        [Fact]
        public async Task Test_10_ControllerEndpoints_EnforceAuthentication()
        {
            // Arrange
            var mockService = new Mock<IAdminPaymentService>();
            var mockGestionBranchement = new Mock<IGestionBranchement>();
            var mockNotification = new Mock<IGestionBranchementNotification>();
            var mockLogger = new Mock<ILogger<BranchementController>>();

            var controller = new BranchementController(
                mockLogger.Object,
                mockGestionBranchement.Object,
                _mockSettings.Object,
                mockNotification.Object,
                null,
                mockService.Object
            );

            // Unauthenticated call (no User in HttpContext)
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            var unauthResult = await controller.GetFacilityPayment("demande_123");
            Assert.IsType<UnauthorizedResult>(unauthResult);

            var unauthCommitmentResult = await controller.GetFacilityCommitmentDocument("demande_123");
            Assert.IsType<UnauthorizedResult>(unauthCommitmentResult);
        }
    }
}
