using ObjetMetier.Branchement;
using ObjetMetier.Communication;
using ObjetMetier.Notifications;
using IGestionMetier.Communication;
using GestionMetier.Communication;
using IGestionMetier.PaiementDevis;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Moq;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;
using Xunit;

namespace PortailWebApi.Tests
{
    using Branchement = ObjetMetier.Branchement.Branchement;

    public class CommunicationServiceTests
    {
        private readonly Mock<MongoRepository> _mockRepository;
        private readonly Mock<ISicQuoteProvider> _mockSicQuoteProvider;
        private readonly IOptions<Settings> _settingsOptions;

        public CommunicationServiceTests()
        {
            var settings = new Settings
            {
                Server = "localhost:27017",
                Database = "test_db",
                User = "test",
                Password = "test",
                UploadRootPath = Path.GetTempPath()
            };
            _settingsOptions = Options.Create(settings);

            _mockRepository = new Mock<MongoRepository>(_settingsOptions);
            _mockSicQuoteProvider = new Mock<ISicQuoteProvider>();
        }

        private Mock<IMongoCollection<T>> MockCollection<T>(List<T> data) where T : class
        {
            var mockCollection = new Mock<IMongoCollection<T>>();

            // Setup FindAsync
            mockCollection
                .Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<T>>(),
                    It.IsAny<FindOptions<T, T>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((FilterDefinition<T> filter, FindOptions<T, T> options, CancellationToken token) =>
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

            // Setup FindSync
            mockCollection
                .Setup(c => c.FindSync(
                    It.IsAny<FilterDefinition<T>>(),
                    It.IsAny<FindOptions<T, T>>(),
                    It.IsAny<CancellationToken>()))
                .Returns((FilterDefinition<T> filter, FindOptions<T, T> options, CancellationToken token) =>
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

            // Setup InsertOneAsync
            mockCollection
                .Setup(c => c.InsertOneAsync(
                    It.IsAny<T>(),
                    It.IsAny<InsertOneOptions>(),
                    It.IsAny<CancellationToken>()))
                .Callback<T, InsertOneOptions, CancellationToken>((item, options, token) =>
                {
                    if (item is ObjetPersistant op && op.Id == ObjectId.Empty)
                    {
                        op.Id = ObjectId.GenerateNewId();
                    }
                    data.Add(item);
                })
                .Returns(Task.CompletedTask);

            // Setup InsertOne (non-async)
            mockCollection
                .Setup(c => c.InsertOne(
                    It.IsAny<T>(),
                    It.IsAny<InsertOneOptions>(),
                    It.IsAny<CancellationToken>()))
                .Callback<T, InsertOneOptions, CancellationToken>((item, options, token) =>
                {
                    if (item is ObjetPersistant op && op.Id == ObjectId.Empty)
                    {
                        op.Id = ObjectId.GenerateNewId();
                    }
                    data.Add(item);
                });

            // Setup ReplaceOneAsync
            mockCollection
                .Setup(c => c.ReplaceOneAsync(
                    It.IsAny<FilterDefinition<T>>(),
                    It.IsAny<T>(),
                    It.IsAny<ReplaceOptions>(),
                    It.IsAny<CancellationToken>()))
                .Callback<FilterDefinition<T>, T, ReplaceOptions, CancellationToken>((filter, replacement, options, token) =>
                {
                    if (replacement is ObjetPersistant repOp)
                    {
                        var idx = data.FindIndex(x => x is ObjetPersistant op && op.Id == repOp.Id);
                        if (idx >= 0)
                        {
                            data[idx] = replacement;
                        }
                        else
                        {
                            data.Add(replacement);
                        }
                    }
                })
                .ReturnsAsync(new ReplaceOneResult.Acknowledged(1, 1, null));

            return mockCollection;
        }

        [Fact]
        public async Task Create_TextCommunication_Success()
        {
            // Arrange
            var adminLogin = "admin123";
            var admin = new Administrateur
            {
                Login = adminLogin,
                UserName = "Agent Test",
                Statut = "1",
                Roles = new List<string> { "5" }
            };

            var branchementId = ObjectId.GenerateNewId();
            var branchement = new Branchement
            {
                Id = branchementId,
                NumeroDemande = "BR-202608-0002",
                Usr = "citizen_test"
            };

            var citizen = new Utilisateur
            {
                Login = "citizen_test",
                Name = "Citizen Test",
                Mail = "citizen@example.com"
            };

            _mockRepository.Setup(r => r.administrateur).Returns(MockCollection(new List<Administrateur> { admin }).Object);
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { branchement }).Object);
            _mockRepository.Setup(r => r.utilisateurs).Returns(MockCollection(new List<Utilisateur> { citizen }).Object);

            var mockThreads = MockCollection(new List<CommunicationThread>());
            _mockRepository.Setup(r => r.communicationThreads).Returns(mockThreads.Object);

            var mockMessages = MockCollection(new List<CommunicationMessage>());
            _mockRepository.Setup(r => r.communicationMessages).Returns(mockMessages.Object);

            var mockNotifs = MockCollection(new List<Notification>());
            _mockRepository.Setup(r => r.notifications).Returns(mockNotifs.Object);

            var mockTraces = MockCollection(new List<AdminTrace>());
            _mockRepository.Setup(r => r.adminTraces).Returns(mockTraces.Object);

            var service = new CommunicationService(_mockRepository.Object, _mockSicQuoteProvider.Object, _settingsOptions);

            var request = new CreateCommunicationRequest
            {
                Type = "TEXT",
                TargetType = "BRANCHEMENT",
                TargetId = branchementId.ToString(),
                Subject = "Plan topographique requis",
                Message = "Veuillez fournir le document"
            };

            // Act
            var result = await service.CreateAsync(request, adminLogin);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("TEXT", result.Type);
            Assert.Equal("Plan topographique requis", result.Subject);
            Assert.Equal("citizen_test", result.CitizenLogin);
            
            mockNotifs.Verify(m => m.InsertOneAsync(It.IsAny<Notification>(), null, default), Times.Once);
        }

        [Fact]
        public async Task Create_AttachmentCommunication_Success()
        {
            // Arrange
            var adminLogin = "admin123";
            var admin = new Administrateur
            {
                Login = adminLogin,
                UserName = "Agent Test",
                Statut = "1",
                Roles = new List<string> { "5" }
            };

            var branchementId = ObjectId.GenerateNewId();
            var branchement = new Branchement
            {
                Id = branchementId,
                NumeroDemande = "BR-202608-0002",
                Usr = "citizen_test"
            };

            var citizen = new Utilisateur
            {
                Login = "citizen_test",
                Name = "Citizen Test",
                Mail = "citizen@example.com"
            };

            _mockRepository.Setup(r => r.administrateur).Returns(MockCollection(new List<Administrateur> { admin }).Object);
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { branchement }).Object);
            _mockRepository.Setup(r => r.utilisateurs).Returns(MockCollection(new List<Utilisateur> { citizen }).Object);

            var mockThreads = MockCollection(new List<CommunicationThread>());
            _mockRepository.Setup(r => r.communicationThreads).Returns(mockThreads.Object);

            var mockMessages = MockCollection(new List<CommunicationMessage>());
            _mockRepository.Setup(r => r.communicationMessages).Returns(mockMessages.Object);

            var mockNotifs = MockCollection(new List<Notification>());
            _mockRepository.Setup(r => r.notifications).Returns(mockNotifs.Object);

            var mockTraces = MockCollection(new List<AdminTrace>());
            _mockRepository.Setup(r => r.adminTraces).Returns(mockTraces.Object);

            var service = new CommunicationService(_mockRepository.Object, _mockSicQuoteProvider.Object, _settingsOptions);

            var request = new CreateCommunicationRequest
            {
                Type = "ATTACHMENT",
                TargetType = "BRANCHEMENT",
                TargetId = branchementId.ToString(),
                Subject = "Plan topographique requis",
                Message = "Veuillez fournir le document"
            };

            // Act
            var result = await service.CreateAsync(request, adminLogin);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("ATTACHMENT", result.Type);
        }

        [Fact]
        public async Task Search_Paginated_Success()
        {
            // Arrange
            var adminLogin = "admin123";
            var admin = new Administrateur
            {
                Login = adminLogin,
                UserName = "Agent Test",
                Statut = "1",
                Roles = new List<string> { "5" }
            };

            var thread = new CommunicationThread
            {
                Id = ObjectId.GenerateNewId(),
                Type = CommunicationType.TEXT,
                Subject = "Test Search",
                CitizenLogin = "citizen_test",
                TargetReference = "BR-001",
                Status = CommunicationStatus.SENT,
                UpdatedAtUtc = DateTime.UtcNow
            };

            _mockRepository.Setup(r => r.administrateur).Returns(MockCollection(new List<Administrateur> { admin }).Object);
            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<CommunicationThread> { thread }).Object);
            _mockRepository.Setup(r => r.communicationMessages).Returns(MockCollection(new List<CommunicationMessage>()).Object);
            _mockRepository.Setup(r => r.utilisateurs).Returns(MockCollection(new List<Utilisateur>()).Object);

            var service = new CommunicationService(_mockRepository.Object, _mockSicQuoteProvider.Object, _settingsOptions);
            var searchRequest = new SearchCommunicationRequest { Page = 1, PageSize = 10 };

            // Act
            var result = await service.SearchAsync(searchRequest, adminLogin);

            // Assert
            Assert.NotNull(result);
            Assert.Single(result.Items);
            Assert.Equal("Test Search", result.Items[0].Subject);
        }

        [Fact]
        public async Task Update_BeforeRead_Success()
        {
            // Arrange
            var adminLogin = "admin123";
            var admin = new Administrateur
            {
                Login = adminLogin,
                UserName = "Agent Test",
                Statut = "1",
                Roles = new List<string> { "5" }
            };

            var threadId = ObjectId.GenerateNewId();
            var thread = new CommunicationThread
            {
                Id = threadId,
                Type = CommunicationType.TEXT,
                Subject = "Old Subject",
                Status = CommunicationStatus.SENT,
                ReadAtUtc = null
            };

            var message = new CommunicationMessage
            {
                Id = ObjectId.GenerateNewId(),
                ThreadId = threadId,
                Body = "Old Message",
                CreatedAtUtc = DateTime.UtcNow
            };

            _mockRepository.Setup(r => r.administrateur).Returns(MockCollection(new List<Administrateur> { admin }).Object);
            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<CommunicationThread> { thread }).Object);
            _mockRepository.Setup(r => r.communicationMessages).Returns(MockCollection(new List<CommunicationMessage> { message }).Object);
            _mockRepository.Setup(r => r.utilisateurs).Returns(MockCollection(new List<Utilisateur>()).Object);
            _mockRepository.Setup(r => r.adminTraces).Returns(MockCollection(new List<AdminTrace>()).Object);

            var service = new CommunicationService(_mockRepository.Object, _mockSicQuoteProvider.Object, _settingsOptions);
            var updateRequest = new UpdateCommunicationRequest { Subject = "New Subject", Message = "New Message" };

            // Act
            var result = await service.UpdateAsync(threadId.ToString(), updateRequest, adminLogin);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("New Subject", result.Subject);
        }

        [Fact]
        public async Task Update_AfterRead_ThrowsInvalidOperationException()
        {
            // Arrange
            var adminLogin = "admin123";
            var admin = new Administrateur
            {
                Login = adminLogin,
                UserName = "Agent Test",
                Statut = "1",
                Roles = new List<string> { "5" }
            };

            var threadId = ObjectId.GenerateNewId();
            var thread = new CommunicationThread
            {
                Id = threadId,
                Type = CommunicationType.TEXT,
                Subject = "Old Subject",
                Status = CommunicationStatus.READ,
                ReadAtUtc = DateTime.UtcNow
            };

            _mockRepository.Setup(r => r.administrateur).Returns(MockCollection(new List<Administrateur> { admin }).Object);
            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<CommunicationThread> { thread }).Object);

            var service = new CommunicationService(_mockRepository.Object, _mockSicQuoteProvider.Object, _settingsOptions);
            var updateRequest = new UpdateCommunicationRequest { Subject = "New Subject", Message = "New Message" };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(threadId.ToString(), updateRequest, adminLogin));
            Assert.Equal("COMMUNICATION_ALREADY_READ", ex.Message);
        }

        [Fact]
        public async Task GetThread_CitizenRead_TriggersReadStatus()
        {
            // Arrange
            var citizenLogin = "citizen_test";
            var threadId = ObjectId.GenerateNewId();
            var thread = new CommunicationThread
            {
                Id = threadId,
                Type = CommunicationType.TEXT,
                Subject = "Alert",
                CitizenLogin = citizenLogin,
                Status = CommunicationStatus.SENT,
                ReadAtUtc = null
            };

            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<CommunicationThread> { thread }).Object);
            _mockRepository.Setup(r => r.communicationMessages).Returns(MockCollection(new List<CommunicationMessage>()).Object);
            _mockRepository.Setup(r => r.utilisateurs).Returns(MockCollection(new List<Utilisateur>()).Object);
            _mockRepository.Setup(r => r.adminTraces).Returns(MockCollection(new List<AdminTrace>()).Object);

            var service = new CommunicationService(_mockRepository.Object, _mockSicQuoteProvider.Object, _settingsOptions);

            // Act
            var result = await service.GetThreadAsync(threadId.ToString(), citizenLogin, isAdmin: false);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("READ", result.Status);
            Assert.NotNull(result.ReadAtUtc);
        }

        [Fact]
        public async Task GetThread_CitizenAccessingOtherThread_ThrowsUnauthorizedAccessException()
        {
            // Arrange
            var citizenLogin = "citizen_test";
            var threadId = ObjectId.GenerateNewId();
            var thread = new CommunicationThread
            {
                Id = threadId,
                Type = CommunicationType.TEXT,
                Subject = "Alert",
                CitizenLogin = "other_citizen"
            };

            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<CommunicationThread> { thread }).Object);

            var service = new CommunicationService(_mockRepository.Object, _mockSicQuoteProvider.Object, _settingsOptions);

            // Act & Assert
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetThreadAsync(threadId.ToString(), citizenLogin, isAdmin: false));
        }

        [Fact]
        public async Task Reply_Citizen_Success()
        {
            // Arrange
            var citizenLogin = "citizen_test";
            var threadId = ObjectId.GenerateNewId();
            var thread = new CommunicationThread
            {
                Id = threadId,
                Type = CommunicationType.ATTACHMENT,
                Subject = "Upload requested",
                CitizenLogin = citizenLogin,
                Status = CommunicationStatus.READ
            };

            var citizen = new Utilisateur
            {
                Login = citizenLogin,
                Name = "Citizen Test"
            };

            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<CommunicationThread> { thread }).Object);
            _mockRepository.Setup(r => r.utilisateurs).Returns(MockCollection(new List<Utilisateur> { citizen }).Object);
            _mockRepository.Setup(r => r.communicationMessages).Returns(MockCollection(new List<CommunicationMessage>()).Object);
            _mockRepository.Setup(r => r.adminTraces).Returns(MockCollection(new List<AdminTrace>()).Object);

            var service = new CommunicationService(_mockRepository.Object, _mockSicQuoteProvider.Object, _settingsOptions);

            var fileStream = new MemoryStream(new byte[] { 1, 2, 3 });
            var attachments = new List<AttachmentUploadInput>
            {
                new AttachmentUploadInput
                {
                    FileName = "plan.pdf",
                    MimeType = "application/pdf",
                    Size = fileStream.Length,
                    Stream = fileStream
                }
            };

            // Act
            var result = await service.ReplyByCitizenAsync(threadId.ToString(), "Here is my file", attachments, citizenLogin);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("CITIZEN", result.SenderType);
            Assert.Single(result.Attachments);
            Assert.Equal("plan.pdf", result.Attachments[0].FileName);
        }

        [Fact]
        public async Task Reply_Citizen_InvalidMime_ThrowsArgumentException()
        {
            // Arrange
            var citizenLogin = "citizen_test";
            var threadId = ObjectId.GenerateNewId();
            var thread = new CommunicationThread
            {
                Id = threadId,
                Type = CommunicationType.ATTACHMENT,
                CitizenLogin = citizenLogin
            };

            var citizen = new Utilisateur
            {
                Login = citizenLogin,
                Name = "Citizen Test"
            };

            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<CommunicationThread> { thread }).Object);
            _mockRepository.Setup(r => r.utilisateurs).Returns(MockCollection(new List<Utilisateur> { citizen }).Object);

            var service = new CommunicationService(_mockRepository.Object, _mockSicQuoteProvider.Object, _settingsOptions);

            var fileStream = new MemoryStream(new byte[] { 1, 2, 3 });
            var attachments = new List<AttachmentUploadInput>
            {
                new AttachmentUploadInput
                {
                    FileName = "plan.exe",
                    MimeType = "application/octet-stream",
                    Size = fileStream.Length,
                    Stream = fileStream
                }
            };

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(() => service.ReplyByCitizenAsync(threadId.ToString(), "Here is my file", attachments, citizenLogin));
        }

        [Fact]
        public async Task Reply_Citizen_SizeExceeded_ThrowsArgumentException()
        {
            // Arrange
            var citizenLogin = "citizen_test";
            var threadId = ObjectId.GenerateNewId();
            var thread = new CommunicationThread
            {
                Id = threadId,
                Type = CommunicationType.ATTACHMENT,
                CitizenLogin = citizenLogin
            };

            var citizen = new Utilisateur
            {
                Login = citizenLogin,
                Name = "Citizen Test"
            };

            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<CommunicationThread> { thread }).Object);
            _mockRepository.Setup(r => r.utilisateurs).Returns(MockCollection(new List<Utilisateur> { citizen }).Object);

            var service = new CommunicationService(_mockRepository.Object, _mockSicQuoteProvider.Object, _settingsOptions);

            var fileStream = new MemoryStream();
            var attachments = new List<AttachmentUploadInput>
            {
                new AttachmentUploadInput
                {
                    FileName = "large.pdf",
                    MimeType = "application/pdf",
                    Size = 6 * 1024 * 1024, // 6 MB
                    Stream = fileStream
                }
            };

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(() => service.ReplyByCitizenAsync(threadId.ToString(), "Here is my file", attachments, citizenLogin));
        }

        [Fact]
        public async Task Reply_Admin_Success()
        {
            // Arrange
            var adminLogin = "admin123";
            var admin = new Administrateur
            {
                Login = adminLogin,
                UserName = "Agent Test",
                Statut = "1",
                Roles = new List<string> { "5" }
            };

            var citizen = new Utilisateur { Login = "citizen123", Mail = "citizen@example.com" };
            var threadId = ObjectId.GenerateNewId();
            var thread = new CommunicationThread
            {
                Id = threadId,
                Type = CommunicationType.TEXT,
                Subject = "Question",
                Status = CommunicationStatus.RESPONDED,
                CitizenLogin = "citizen123"
            };

            _mockRepository.Setup(r => r.administrateur).Returns(MockCollection(new List<Administrateur> { admin }).Object);
            _mockRepository.Setup(r => r.utilisateurs).Returns(MockCollection(new List<Utilisateur> { citizen }).Object);
            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<CommunicationThread> { thread }).Object);
            _mockRepository.Setup(r => r.communicationMessages).Returns(MockCollection(new List<CommunicationMessage>()).Object);
            _mockRepository.Setup(r => r.adminTraces).Returns(MockCollection(new List<AdminTrace>()).Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(new List<Notification>()).Object);

            var service = new CommunicationService(_mockRepository.Object, _mockSicQuoteProvider.Object, _settingsOptions);

            // Act
            var result = await service.ReplyByAdminAsync(threadId.ToString(), "Response from ONAS", adminLogin);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("AGENT", result.SenderType);
            Assert.Equal("Response from ONAS", result.Body);
            Assert.Equal(CommunicationStatus.SENT, thread.Status); // Thread state returned to SENT
        }

        [Fact]
        public async Task Close_Thread_Success()
        {
            // Arrange
            var adminLogin = "admin123";
            var admin = new Administrateur
            {
                Login = adminLogin,
                UserName = "Agent Test",
                Statut = "1",
                Roles = new List<string> { "5" }
            };

            var threadId = ObjectId.GenerateNewId();
            var thread = new CommunicationThread
            {
                Id = threadId,
                Type = CommunicationType.TEXT,
                Subject = "To close",
                Status = CommunicationStatus.SENT
            };

            _mockRepository.Setup(r => r.administrateur).Returns(MockCollection(new List<Administrateur> { admin }).Object);
            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<CommunicationThread> { thread }).Object);
            _mockRepository.Setup(r => r.communicationMessages).Returns(MockCollection(new List<CommunicationMessage>()).Object);
            _mockRepository.Setup(r => r.utilisateurs).Returns(MockCollection(new List<Utilisateur>()).Object);
            _mockRepository.Setup(r => r.adminTraces).Returns(MockCollection(new List<AdminTrace>()).Object);

            var service = new CommunicationService(_mockRepository.Object, _mockSicQuoteProvider.Object, _settingsOptions);

            // Act
            var result = await service.CloseAsync(threadId.ToString(), adminLogin);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("CLOSED", result.Status);
            Assert.NotNull(result.ClosedAtUtc);
            Assert.Equal(adminLogin, result.ClosedByLogin);
        }

        [Fact]
        public async Task Reply_AfterClose_ThrowsInvalidOperationException()
        {
            // Arrange
            var adminLogin = "admin123";
            var admin = new Administrateur
            {
                Login = adminLogin,
                UserName = "Agent Test",
                Statut = "1",
                Roles = new List<string> { "5" }
            };

            var threadId = ObjectId.GenerateNewId();
            var thread = new CommunicationThread
            {
                Id = threadId,
                Type = CommunicationType.TEXT,
                Subject = "Closed Thread",
                Status = CommunicationStatus.CLOSED
            };

            _mockRepository.Setup(r => r.administrateur).Returns(MockCollection(new List<Administrateur> { admin }).Object);
            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<CommunicationThread> { thread }).Object);

            var service = new CommunicationService(_mockRepository.Object, _mockSicQuoteProvider.Object, _settingsOptions);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.ReplyByAdminAsync(threadId.ToString(), "Fail reply", adminLogin));
        }
    }
}
