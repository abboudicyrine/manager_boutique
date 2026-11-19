using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GestionMetier.Document;
using IGestionMetier.Document;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Moq;
using ObjetMetier;
using ObjetMetier.Document;
using Xunit;

namespace PortailWebApi.Tests
{
    public class DocumentServiceTests
    {
        private readonly Mock<MongoRepository> _mockRepository;
        private readonly IOptions<DocumentStorageSettings> _storageSettings;
        private readonly string _tempStoragePath;

        public DocumentServiceTests()
        {
            _tempStoragePath = Path.Combine(Path.GetTempPath(), "OnasTempStorage_" + Guid.NewGuid().ToString("N"));
            var settings = new Settings
            {
                Server = "localhost:27017",
                Database = "test_db",
                User = "test",
                Password = "test",
                UploadRootPath = _tempStoragePath
            };
            var settingsOptions = Options.Create(settings);
            _mockRepository = new Mock<MongoRepository>(settingsOptions);

            _storageSettings = Options.Create(new DocumentStorageSettings
            {
                RootPath = _tempStoragePath,
                MaxFileSizeMb = 2
            });
        }

        [Fact]
        public void TestDocumentModel_CreationAndEnums()
        {
            // Arrange & Act
            var doc = new ObjetMetier.Document.Document
            {
                Id = ObjectId.GenerateNewId(),
                OriginalFileName = "test.pdf",
                Status = DocumentStatus.ACTIVE,
                ValidationStatus = DocumentValidationStatus.PENDING,
                Module = DocumentModule.BRANCHEMENT,
                UploadedAtUtc = DateTime.UtcNow
            };

            // Assert
            Assert.NotNull(doc.IdString);
            Assert.Equal("test.pdf", doc.OriginalFileName);
            Assert.Equal(DocumentStatus.ACTIVE, doc.Status);
            Assert.Equal(DocumentValidationStatus.PENDING, doc.ValidationStatus);
            Assert.Equal(DocumentModule.BRANCHEMENT, doc.Module);
            Assert.True(doc.UploadedAtUtc <= DateTime.UtcNow);
        }

        [Fact]
        public void TestDocumentMapping_ExcludesStoragePath()
        {
            // Act & Assert
            var property = typeof(DocumentDto).GetProperty("StoragePath");
            var physicalProperty = typeof(DocumentDto).GetProperty("PhysicalPath");
            var rootProperty = typeof(DocumentDto).GetProperty("RootPath");

            Assert.Null(property);
            Assert.Null(physicalProperty);
            Assert.Null(rootProperty);
        }

        [Fact]
        public async Task TestLocalDocumentStorage_Operations()
        {
            // Arrange
            var storage = new LocalDocumentStorage(_storageSettings);
            var content = "Antigravity ONAS Document Management V6.1 Unit Test Content";
            var bytes = Encoding.UTF8.GetBytes(content);
            
            var folderName = "test-folder";
            var fileName = "test-doc.txt";
            var relativePath = "test-folder/test-doc.txt";

            try
            {
                // Act - Save file
                using (var ms = new MemoryStream(bytes))
                {
                    var savedPath = await storage.SaveAsync(ms, folderName, fileName, CancellationToken.None);
                    Assert.Equal(relativePath, savedPath);
                }

                // Act - Exists
                bool exists = await storage.ExistsAsync(relativePath, CancellationToken.None);
                Assert.True(exists);

                // Act - Get Size
                long size = await storage.GetSizeAsync(relativePath, CancellationToken.None);
                Assert.Equal(bytes.Length, size);

                // Act - Read
                using (var readStream = await storage.OpenReadAsync(relativePath, CancellationToken.None))
                using (var sr = new StreamReader(readStream))
                {
                    var readContent = await sr.ReadToEndAsync();
                    Assert.Equal(content, readContent);
                }

                // Act - Delete
                bool deleted = await storage.DeleteAsync(relativePath, CancellationToken.None);
                Assert.True(deleted);

                // Act - Exists after delete
                bool existsAfterDelete = await storage.ExistsAsync(relativePath, CancellationToken.None);
                Assert.False(existsAfterDelete);
            }
            finally
            {
                // Cleanup temp directory
                if (Directory.Exists(_tempStoragePath))
                {
                    Directory.Delete(_tempStoragePath, true);
                }
            }
        }

        [Fact]
        public void TestSha256_HashConsistency()
        {
            // Arrange
            var content1 = "ONAS V6.1 Foundation Test File SHA-256 Content";
            var content2 = "ONAS V6.1 Foundation Test File SHA-256 Content";
            var content3 = "Different Content";

            // Act
            string hash1 = ComputeSha256(content1);
            string hash2 = ComputeSha256(content2);
            string hash3 = ComputeSha256(content3);

            // Assert
            Assert.Equal(hash1, hash2);
            Assert.NotEqual(hash1, hash3);
        }

        [Fact]
        public async Task TestLegacyDocumentSource_BranchementReader()
        {
            // Arrange
            var mockStorage = new Mock<IDocumentStorage>();
            mockStorage.Setup(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var branchementId = ObjectId.GenerateNewId();
            var b = new ObjetMetier.Branchement.Branchement
            {
                Id = branchementId,
                NumeroDemande = "BR-2026-TEST",
                Usr = "citizen123",
                ListDocument = new List<ObjetMetier.Branchement.BranchementDocument>
                {
                    new ObjetMetier.Branchement.BranchementDocument
                    {
                        Code = "CIN",
                        FileName = "my_cin.pdf",
                        FilePath = "/uploads/ONAS_PORTAIL/DEMANDE_BRANCHEMENT/BR-2026-TEST/stored_cin.pdf",
                        MimeType = "application/pdf",
                        Size = 1000,
                        IsUploaded = true,
                        DateCreation = "24/08/2026 10:00"
                    }
                }
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<ObjetMetier.Branchement.Branchement> { b }).Object);
            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<ObjetMetier.Communication.CommunicationThread>()).Object);
            _mockRepository.Setup(r => r.communicationMessages).Returns(MockCollection(new List<ObjetMetier.Communication.CommunicationMessage>()).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<ObjetMetier.PaiementDevis.PaymentTransaction>()).Object);

            var source = new LegacyDocumentSource(_mockRepository.Object, mockStorage.Object);

            // Act
            var result = await source.SearchLegacyDocumentsAsync(new DocumentSearchRequest());

            // Assert
            Assert.Single(result);
            var doc = result[0];
            Assert.Equal($"LEGACY|BRANCHEMENT|{branchementId}|CIN", doc.Id);
            Assert.Equal("LEGACY", doc.Source);
            Assert.Equal(DocumentModule.BRANCHEMENT, doc.Module);
            Assert.Equal("BR-2026-TEST", doc.NumeroDossier);
            Assert.Equal("citizen123", doc.CitizenId);
            Assert.Equal("CIN", doc.DocumentType);
            Assert.Equal("my_cin.pdf", doc.OriginalFileName);
            Assert.Equal(".pdf", doc.Extension);
            Assert.Equal(DocumentStatus.ACTIVE, doc.Status);
        }

        [Fact]
        public async Task TestLegacyDocumentSource_CommunicationReader()
        {
            // Arrange
            var mockStorage = new Mock<IDocumentStorage>();
            mockStorage.Setup(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var threadId = ObjectId.GenerateNewId();
            var messageId = ObjectId.GenerateNewId();

            var thread = new ObjetMetier.Communication.CommunicationThread
            {
                Id = threadId,
                CitizenLogin = "citizen123",
                TargetReference = "BR-2026-TEST"
            };

            var message = new ObjetMetier.Communication.CommunicationMessage
            {
                Id = messageId,
                ThreadId = threadId,
                SenderLogin = "citizen123",
                Attachments = new List<ObjetMetier.Communication.CommunicationAttachment>
                {
                    new ObjetMetier.Communication.CommunicationAttachment
                    {
                        Id = "att123",
                        FileName = "message_file.jpg",
                        StoredFileName = "stored_file.jpg",
                        MimeType = "image/jpeg",
                        Size = 2500,
                        CreatedAtUtc = DateTime.UtcNow
                    }
                }
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<ObjetMetier.Branchement.Branchement>()).Object);
            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<ObjetMetier.Communication.CommunicationThread> { thread }).Object);
            _mockRepository.Setup(r => r.communicationMessages).Returns(MockCollection(new List<ObjetMetier.Communication.CommunicationMessage> { message }).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<ObjetMetier.PaiementDevis.PaymentTransaction>()).Object);

            var source = new LegacyDocumentSource(_mockRepository.Object, mockStorage.Object);

            // Act
            var result = await source.SearchLegacyDocumentsAsync(new DocumentSearchRequest { Module = "COMMUNICATION" });

            // Assert
            Assert.Single(result);
            var doc = result[0];
            Assert.Equal($"LEGACY|COMMUNICATION|{messageId}|att123", doc.Id);
            Assert.Equal(DocumentModule.COMMUNICATION, doc.Module);
            Assert.Equal("message_file.jpg", doc.OriginalFileName);
            Assert.Equal(".jpg", doc.Extension);
        }

        [Fact]
        public async Task TestLegacyDocumentSource_PaymentReader()
        {
            // Arrange
            var mockStorage = new Mock<IDocumentStorage>();
            mockStorage.Setup(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var paymentId = ObjectId.GenerateNewId();
            var pay = new ObjetMetier.PaiementDevis.PaymentTransaction
            {
                Id = paymentId,
                NumeroDemande = "BR-2026-TEST",
                UserLogin = "citizen123",
                CreatedAtUtc = DateTime.UtcNow,
                ProofDocument = new ObjetMetier.Branchement.BranchementDocument
                {
                    Code = "PROOF_BANK",
                    FileName = "virement.jpg",
                    FilePath = "/uploads/ONAS_PORTAIL/PAYMENT/BR-2026-TEST/virement.jpg",
                    MimeType = "image/jpeg",
                    Size = 4000,
                    IsUploaded = true
                }
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<ObjetMetier.Branchement.Branchement>()).Object);
            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<ObjetMetier.Communication.CommunicationThread>()).Object);
            _mockRepository.Setup(r => r.communicationMessages).Returns(MockCollection(new List<ObjetMetier.Communication.CommunicationMessage>()).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<ObjetMetier.PaiementDevis.PaymentTransaction> { pay }).Object);

            var source = new LegacyDocumentSource(_mockRepository.Object, mockStorage.Object);

            // Act
            var result = await source.SearchLegacyDocumentsAsync(new DocumentSearchRequest { Module = "PAIEMENT" });

            // Assert
            Assert.Single(result);
            var doc = result[0];
            Assert.Equal($"LEGACY|PAIEMENT|{paymentId}|PROOF_BANK", doc.Id);
            Assert.Equal(DocumentModule.PAIEMENT, doc.Module);
            Assert.Equal("virement.jpg", doc.OriginalFileName);
        }

        [Fact]
        public async Task TestDocumentService_SearchUnifiedAsync_DeduplicationAndPagination()
        {
            // Arrange
            var mockStorage = new Mock<IDocumentStorage>();
            var mockLegacySource = new Mock<ILegacyDocumentSource>();

            // Mock 1 central document
            var centralDoc = new ObjetMetier.Document.Document
            {
                Id = ObjectId.GenerateNewId(),
                Module = DocumentModule.BRANCHEMENT,
                EntityId = "entity123",
                DocumentType = "CIN",
                OriginalFileName = "central_cin.pdf",
                Extension = ".pdf",
                UploadedAtUtc = DateTime.UtcNow.AddMinutes(10),
                Status = DocumentStatus.ACTIVE
            };

            // Mock 2 legacy documents (one is a duplicate of the central one by Module/EntityId/DocType)
            var legacy1 = new DocumentReadDto
            {
                Id = "LEGACY|BRANCHEMENT|entity123|CIN",
                Source = "LEGACY",
                Module = DocumentModule.BRANCHEMENT,
                EntityId = "entity123",
                DocumentType = "CIN",
                OriginalFileName = "legacy_cin.pdf",
                Extension = ".pdf",
                UploadedAtUtc = DateTime.UtcNow
            };
            var legacy2 = new DocumentReadDto
            {
                Id = "LEGACY|BRANCHEMENT|entity123|OTHER",
                Source = "LEGACY",
                Module = DocumentModule.BRANCHEMENT,
                EntityId = "entity123",
                DocumentType = "OTHER",
                OriginalFileName = "legacy_other.jpg",
                Extension = ".jpg",
                UploadedAtUtc = DateTime.UtcNow.AddMinutes(-10)
            };

            var mockCentralColl = MockCollection(new List<ObjetMetier.Document.Document> { centralDoc });
            _mockRepository.Setup(r => r.documents).Returns(mockCentralColl.Object);

            var admin = new Administrateur { Login = "admin123", Statut = "1" };
            _mockRepository.Setup(r => r.administrateur).Returns(MockCollection(new List<Administrateur> { admin }).Object);

            mockLegacySource.Setup(s => s.SearchLegacyDocumentsAsync(It.IsAny<DocumentSearchRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<DocumentReadDto> { legacy1, legacy2 });

            var service = new DocumentService(_mockRepository.Object, mockStorage.Object, _storageSettings, mockLegacySource.Object);

            // Act
            var result = await service.SearchUnifiedAsync(new DocumentSearchRequest { Page = 1, PageSize = 10 }, "admin123");

            // Assert
            Assert.Equal(2, result.TotalCount); // Deduplicated count (1 central + 1 unique legacy)
            Assert.Equal(2, result.Items.Count);
            
            // Priority checks: First should be the central one because of UploadedAtUtc and central priority
            Assert.Equal("CENTRAL", result.Items[0].Source);
            Assert.Equal("LEGACY", result.Items[1].Source);
            Assert.Equal("OTHER", result.Items[1].DocumentType);
        }

        [Fact]
        public async Task TestLocalDocumentStorage_PathTraversalProtection()
        {
            // Arrange
            var storage = new LocalDocumentStorage(_storageSettings);

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => storage.OpenReadAsync("../../Windows/system.ini", CancellationToken.None));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => storage.OpenReadAsync("C:/Windows/system.ini", CancellationToken.None));
        }

        [Fact]
        public async Task TestGetUnifiedByIdAsync_Central()
        {
            // Arrange
            var mockStorage = new Mock<IDocumentStorage>();
            mockStorage.Setup(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            var mockLegacySource = new Mock<ILegacyDocumentSource>();

            var docId = ObjectId.GenerateNewId();
            var doc = new ObjetMetier.Document.Document
            {
                Id = docId,
                Module = DocumentModule.BRANCHEMENT,
                EntityType = "Demande",
                EntityId = "entity123",
                NumeroDossier = "ND123",
                CitizenId = "citizen123",
                DocumentType = "CIN",
                OriginalFileName = "cin.pdf",
                Extension = ".pdf",
                MimeType = "application/pdf",
                Size = 1024,
                UploadedBy = "citizen123",
                UploadedAtUtc = DateTime.UtcNow,
                Status = DocumentStatus.ACTIVE
            };

            _mockRepository.Setup(r => r.documents).Returns(MockCollection(new List<ObjetMetier.Document.Document> { doc }).Object);

            var service = new DocumentService(_mockRepository.Object, mockStorage.Object, _storageSettings, mockLegacySource.Object);

            // Act
            var result = await service.GetUnifiedByIdAsync(docId.ToString(), "citizen123", false);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("CENTRAL", result.Source);
            Assert.Equal(docId.ToString(), result.Id);
            Assert.Equal("cin.pdf", result.OriginalFileName);
            Assert.Equal(DocumentStatus.ACTIVE, result.Status);
        }

        [Fact]
        public async Task TestGetUnifiedByIdAsync_Legacy_Branchement()
        {
            // Arrange
            var mockStorage = new Mock<IDocumentStorage>();
            mockStorage.Setup(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            var mockLegacySource = new Mock<ILegacyDocumentSource>();

            var bId = ObjectId.GenerateNewId();
            var b = new ObjetMetier.Branchement.Branchement
            {
                Id = bId,
                NumeroDemande = "BR-2026-TEST",
                Usr = "citizen123",
                ListDocument = new List<ObjetMetier.Branchement.BranchementDocument>
                {
                    new ObjetMetier.Branchement.BranchementDocument
                    {
                        Code = "CIN",
                        FileName = "my_cin.pdf",
                        FilePath = "/uploads/ONAS_PORTAIL/DEMANDE_BRANCHEMENT/BR-2026-TEST/stored_cin.pdf",
                        MimeType = "application/pdf",
                        Size = 1000,
                        IsUploaded = true,
                        DateCreation = "24/08/2026 10:00"
                    }
                }
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<ObjetMetier.Branchement.Branchement> { b }).Object);

            var service = new DocumentService(_mockRepository.Object, mockStorage.Object, _storageSettings, mockLegacySource.Object);

            // Act
            var result = await service.GetUnifiedByIdAsync($"LEGACY|BRANCHEMENT|{bId}|CIN", "citizen123", false);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("LEGACY", result.Source);
            Assert.Equal(DocumentModule.BRANCHEMENT, result.Module);
            Assert.Equal("my_cin.pdf", result.OriginalFileName);
            Assert.Equal(DocumentStatus.ACTIVE, result.Status);
        }

        [Fact]
        public async Task TestGetUnifiedFileAsync_Central_And_Audit()
        {
            // Arrange
            var mockStorage = new Mock<IDocumentStorage>();
            var tempStream = new MemoryStream(Encoding.UTF8.GetBytes("File content"));
            mockStorage.Setup(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            mockStorage.Setup(s => s.OpenReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(tempStream);
            var mockLegacySource = new Mock<ILegacyDocumentSource>();

            var docId = ObjectId.GenerateNewId();
            var doc = new ObjetMetier.Document.Document
            {
                Id = docId,
                Module = DocumentModule.BRANCHEMENT,
                EntityType = "Demande",
                EntityId = "entity123",
                DocumentType = "CIN",
                OriginalFileName = "cin.pdf",
                Extension = ".pdf",
                MimeType = "application/pdf",
                Size = 1024,
                StoragePath = "ONAS_PORTAIL/DEMANDE_BRANCHEMENT/file.pdf",
                Status = DocumentStatus.ACTIVE
            };

            _mockRepository.Setup(r => r.documents).Returns(MockCollection(new List<ObjetMetier.Document.Document> { doc }).Object);
            var mockAuditColl = new Mock<IMongoCollection<DocumentAudit>>();
            _mockRepository.Setup(r => r.documentAudits).Returns(mockAuditColl.Object);

            var service = new DocumentService(_mockRepository.Object, mockStorage.Object, _storageSettings, mockLegacySource.Object);

            // Act
            var (stream, fileName, mimeType) = await service.GetUnifiedFileAsync(docId.ToString(), "admin123", true, "ADMIN_DOWNLOAD_OR_VIEW");

            // Assert
            Assert.NotNull(stream);
            Assert.Equal("cin.pdf", fileName);
            Assert.Equal("application/pdf", mimeType);

            // Verify audit logging
            mockAuditColl.Verify(c => c.InsertOneAsync(
                It.Is<DocumentAudit>(a => a.DocumentId == docId.ToString() && a.Action == "ADMIN_DOWNLOAD_OR_VIEW" && a.UserId == "admin123"),
                It.IsAny<InsertOneOptions>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task TestGetUnifiedFileAsync_MissingFile_ThrowsFileNotFound()
        {
            // Arrange
            var mockStorage = new Mock<IDocumentStorage>();
            mockStorage.Setup(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
            var mockLegacySource = new Mock<ILegacyDocumentSource>();

            var docId = ObjectId.GenerateNewId();
            var doc = new ObjetMetier.Document.Document
            {
                Id = docId,
                Module = DocumentModule.BRANCHEMENT,
                EntityType = "Demande",
                EntityId = "entity123",
                DocumentType = "CIN",
                OriginalFileName = "cin.pdf",
                Extension = ".pdf",
                MimeType = "application/pdf",
                StoragePath = "ONAS_PORTAIL/DEMANDE_BRANCHEMENT/file.pdf",
                Status = DocumentStatus.ACTIVE
            };

            _mockRepository.Setup(r => r.documents).Returns(MockCollection(new List<ObjetMetier.Document.Document> { doc }).Object);

            var service = new DocumentService(_mockRepository.Object, mockStorage.Object, _storageSettings, mockLegacySource.Object);

            // Act & Assert
            await Assert.ThrowsAsync<FileNotFoundException>(() => service.GetUnifiedFileAsync(docId.ToString(), "admin123", true));
        }

        [Fact]
        public async Task TestSoftDeleteAsync_Legacy_ThrowsInvalidOperationException()
        {
            // Arrange
            var mockStorage = new Mock<IDocumentStorage>();
            var mockLegacySource = new Mock<ILegacyDocumentSource>();
            var service = new DocumentService(_mockRepository.Object, mockStorage.Object, _storageSettings, mockLegacySource.Object);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.SoftDeleteAsync("LEGACY|BRANCHEMENT|123|CIN", "admin123", true, "Reason"));
            Assert.Equal("Cette opération n'est pas disponible pour un document historique.", ex.Message);
        }

        [Fact]
        public async Task TestArchiveAsync_Legacy_ThrowsInvalidOperationException()
        {
            // Arrange
            var mockStorage = new Mock<IDocumentStorage>();
            var mockLegacySource = new Mock<ILegacyDocumentSource>();
            var service = new DocumentService(_mockRepository.Object, mockStorage.Object, _storageSettings, mockLegacySource.Object);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.ArchiveAsync("LEGACY|BRANCHEMENT|123|CIN", "admin123"));
            Assert.Equal("Cette opération n'est pas disponible pour un document historique.", ex.Message);
        }

        [Fact]
        public async Task TestRestoreAsync_Legacy_ThrowsInvalidOperationException()
        {
            // Arrange
            var mockStorage = new Mock<IDocumentStorage>();
            var mockLegacySource = new Mock<ILegacyDocumentSource>();
            var service = new DocumentService(_mockRepository.Object, mockStorage.Object, _storageSettings, mockLegacySource.Object);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.RestoreAsync("LEGACY|BRANCHEMENT|123|CIN", "admin123"));
            Assert.Equal("Cette opération n'est pas disponible pour un document historique.", ex.Message);
        }

        [Fact]
        public async Task TestGetUnifiedAuditsAsync()
        {
            // Arrange
            var mockStorage = new Mock<IDocumentStorage>();
            var mockLegacySource = new Mock<ILegacyDocumentSource>();

            var docId = ObjectId.GenerateNewId().ToString();
            var audits = new List<DocumentAudit>
            {
                new DocumentAudit
                {
                    Id = ObjectId.GenerateNewId(),
                    DocumentId = docId,
                    Action = "DOWNLOAD",
                    UserId = "admin123",
                    DateUtc = DateTime.UtcNow.AddMinutes(-5),
                    Reason = "Download check"
                },
                new DocumentAudit
                {
                    Id = ObjectId.GenerateNewId(),
                    DocumentId = docId,
                    Action = "VIEW",
                    UserId = "admin123",
                    DateUtc = DateTime.UtcNow,
                    Reason = "Preview check"
                }
            };

            _mockRepository.Setup(r => r.documentAudits).Returns(MockCollection(audits).Object);
            var service = new DocumentService(_mockRepository.Object, mockStorage.Object, _storageSettings, mockLegacySource.Object);

            // Act
            var result = await service.GetUnifiedAuditsAsync(docId, 1, 10);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.TotalCount);
            Assert.Equal("DOWNLOAD", result.Items[0].Action);
            Assert.Equal("VIEW", result.Items[1].Action);
        }

        [Fact]
        public async Task TestGetUnifiedIntegrityAsync_Central_FileMissing()
        {
            // Arrange
            var mockStorage = new Mock<IDocumentStorage>();
            mockStorage.Setup(s => s.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
            var mockLegacySource = new Mock<ILegacyDocumentSource>();

            var docId = ObjectId.GenerateNewId();
            var doc = new ObjetMetier.Document.Document
            {
                Id = docId,
                Module = DocumentModule.BRANCHEMENT,
                EntityType = "Demande",
                EntityId = "entity123",
                DocumentType = "CIN",
                OriginalFileName = "cin.pdf",
                Extension = ".pdf",
                MimeType = "application/pdf",
                StoragePath = "ONAS_PORTAIL/DEMANDE_BRANCHEMENT/file.pdf",
                Status = DocumentStatus.ACTIVE
            };

            _mockRepository.Setup(r => r.documents).Returns(MockCollection(new List<ObjetMetier.Document.Document> { doc }).Object);
            var mockAuditColl = new Mock<IMongoCollection<DocumentAudit>>();
            _mockRepository.Setup(r => r.documentAudits).Returns(mockAuditColl.Object);

            var service = new DocumentService(_mockRepository.Object, mockStorage.Object, _storageSettings, mockLegacySource.Object);

            // Act
            var result = await service.GetUnifiedIntegrityAsync(docId.ToString());

            // Assert
            Assert.NotNull(result);
            Assert.False(result.Exists);
            Assert.Equal("FILE_MISSING", result.Status);
        }

        [Fact]
        public void TestDtoLeakage_ReflectionAndSecurity()
        {
            // Verify that DocumentReadDto does not contain any properties indicating physical paths
            var type = typeof(DocumentReadDto);
            var properties = type.GetProperties();

            foreach (var prop in properties)
            {
                Assert.NotEqual("StoragePath", prop.Name, StringComparer.OrdinalIgnoreCase);
                Assert.NotEqual("FilePath", prop.Name, StringComparer.OrdinalIgnoreCase);
                Assert.NotEqual("PhysicalPath", prop.Name, StringComparer.OrdinalIgnoreCase);
                Assert.NotEqual("RootPath", prop.Name, StringComparer.OrdinalIgnoreCase);
            }
        }

        private Mock<IMongoCollection<T>> MockCollection<T>(List<T> data) where T : class
        {
            var mockCollection = new Mock<IMongoCollection<T>>();

            mockCollection
                .Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<T>>(),
                    It.IsAny<FindOptions<T, T>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(() =>
                {
                    var mockCursor = new Mock<IAsyncCursor<T>>();
                    mockCursor.Setup(_ => _.Current).Returns(data);
                    mockCursor
                        .SetupSequence(_ => _.MoveNext(It.IsAny<CancellationToken>()))
                        .Returns(true)
                        .Returns(false);
                    mockCursor
                        .SetupSequence(_ => _.MoveNextAsync(It.IsAny<CancellationToken>()))
                        .ReturnsAsync(true)
                        .ReturnsAsync(false);
                    return mockCursor.Object;
                });

            mockCollection
                .Setup(c => c.FindSync(
                    It.IsAny<FilterDefinition<T>>(),
                    It.IsAny<FindOptions<T, T>>(),
                    It.IsAny<CancellationToken>()))
                .Returns(() =>
                {
                    var mockCursor = new Mock<IAsyncCursor<T>>();
                    mockCursor.Setup(_ => _.Current).Returns(data);
                    mockCursor
                        .SetupSequence(_ => _.MoveNext(It.IsAny<CancellationToken>()))
                        .Returns(true)
                        .Returns(false);
                    mockCursor
                        .SetupSequence(_ => _.MoveNextAsync(It.IsAny<CancellationToken>()))
                        .ReturnsAsync(true)
                        .ReturnsAsync(false);
                    return mockCursor.Object;
                });

            mockCollection
                .Setup(c => c.CountDocumentsAsync(
                    It.IsAny<FilterDefinition<T>>(),
                    It.IsAny<CountOptions>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((FilterDefinition<T> f, CountOptions o, CancellationToken c) => data.Count);

            return mockCollection;
        }

        private string ComputeSha256(string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            using (var sha256 = SHA256.Create())
            {
                var hashBytes = sha256.ComputeHash(bytes);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
