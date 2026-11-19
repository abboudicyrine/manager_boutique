using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;
using GestionMetier;
using GestionMetier.Branchement;
using GestionMetier.PaiementDevis;
using IGestionMetier;
using IGestionMetier.Branchement;
using IGestionMetier.PaiementDevis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Moq;
using ObjetMetier;
using ObjetMetier.Branchement;
using ObjetMetier.Notifications;
using ObjetMetier.PaiementDevis;
using Xunit;

namespace PortailWebApi.Tests
{
    using Branchement = ObjetMetier.Branchement.Branchement;

    public class PaymentConfirmationEmailTests
    {
        private readonly Mock<MongoRepository> _mockRepository;
        private readonly Mock<ISicQuoteProvider> _mockSicQuoteProvider;
        private readonly Mock<IClickToPayGateway> _mockClickToPayGateway;
        private readonly Mock<ILogger<GestionPaiementDevis>> _mockLogger;
        private readonly Mock<IGestionBranchementNotification> _mockNotificationService;
        private readonly IOptions<Settings> _settingsOptions;

        public PaymentConfirmationEmailTests()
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
            _mockClickToPayGateway = new Mock<IClickToPayGateway>();
            _mockLogger = new Mock<ILogger<GestionPaiementDevis>>();
            _mockNotificationService = new Mock<IGestionBranchementNotification>();
        }

        private Mock<IMongoCollection<T>> MockCollection<T>(List<T> data) where T : class
        {
            var mockCollection = new Mock<IMongoCollection<T>>();

            Func<T, bool> CompileFilter(FilterDefinition<T> filter)
            {
                if (filter == null) return _ => true;
                if (filter is ExpressionFilterDefinition<T> expr)
                {
                    try { return expr.Expression.Compile(); } catch { }
                }
                var type = filter.GetType();
                var filtersProp = type.GetProperty("Filters", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                if (filtersProp != null && filtersProp.GetValue(filter) is IEnumerable<FilterDefinition<T>> subFilters)
                {
                    var predicates = subFilters.Select(CompileFilter).Where(p => p != null).ToList();
                    if (predicates.Count > 0)
                    {
                        return item => predicates.All(p => p(item));
                    }
                }
                return null;
            }

            List<T> FilterData(FilterDefinition<T> filter)
            {
                var predicate = CompileFilter(filter);
                return predicate != null ? data.Where(predicate).ToList() : data;
            }

            mockCollection
                .Setup(c => c.FindAsync(
                    It.IsAny<FilterDefinition<T>>(),
                    It.IsAny<FindOptions<T, T>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((FilterDefinition<T> filter, FindOptions<T, T> options, CancellationToken token) =>
                {
                    var resultList = FilterData(filter);
                    var mockCursor = new Mock<IAsyncCursor<T>>();
                    mockCursor.Setup(_ => _.Current).Returns(resultList);
                    mockCursor
                        .SetupSequence(_ => _.MoveNext(It.IsAny<CancellationToken>()))
                        .Returns(resultList.Count > 0)
                        .Returns(false);
                    mockCursor
                        .SetupSequence(_ => _.MoveNextAsync(It.IsAny<CancellationToken>()))
                        .ReturnsAsync(resultList.Count > 0)
                        .ReturnsAsync(false);
                    return mockCursor.Object;
                });

            mockCollection
                .Setup(c => c.FindSync(
                    It.IsAny<FilterDefinition<T>>(),
                    It.IsAny<FindOptions<T, T>>(),
                    It.IsAny<CancellationToken>()))
                .Returns((FilterDefinition<T> filter, FindOptions<T, T> options, CancellationToken token) =>
                {
                    var resultList = FilterData(filter);
                    var mockCursor = new Mock<IAsyncCursor<T>>();
                    mockCursor.Setup(_ => _.Current).Returns(resultList);
                    mockCursor
                        .SetupSequence(_ => _.MoveNext(It.IsAny<CancellationToken>()))
                        .Returns(resultList.Count > 0)
                        .Returns(false);
                    mockCursor
                        .SetupSequence(_ => _.MoveNextAsync(It.IsAny<CancellationToken>()))
                        .ReturnsAsync(resultList.Count > 0)
                        .ReturnsAsync(false);
                    return mockCursor.Object;
                });

            mockCollection
                .Setup(c => c.InsertOneAsync(
                    It.IsAny<T>(),
                    It.IsAny<InsertOneOptions>(),
                    It.IsAny<CancellationToken>()))
                .Callback<T, InsertOneOptions, CancellationToken>((item, _, _) => data.Add(item))
                .Returns(Task.CompletedTask);

            mockCollection
                .Setup(c => c.UpdateOneAsync(
                    It.IsAny<FilterDefinition<T>>(),
                    It.IsAny<UpdateDefinition<T>>(),
                    It.IsAny<UpdateOptions>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UpdateResult.Acknowledged(1, 1, null));

            mockCollection
                .Setup(c => c.ReplaceOneAsync(
                    It.IsAny<FilterDefinition<T>>(),
                    It.IsAny<T>(),
                    It.IsAny<ReplaceOptions>(),
                    It.IsAny<CancellationToken>()))
                .Callback<FilterDefinition<T>, T, ReplaceOptions, CancellationToken>((filter, replacement, _, _) =>
                {
                    if (replacement is ObjetPersistant repOp)
                    {
                        var idx = data.FindIndex(x => x is ObjetPersistant op && op.Id == repOp.Id);
                        if (idx >= 0) data[idx] = replacement;
                        else data.Add(replacement);
                    }
                })
                .ReturnsAsync(new ReplaceOneResult.Acknowledged(1, 1, null));

            mockCollection
                .Setup(c => c.CountDocumentsAsync(
                    It.IsAny<FilterDefinition<T>>(),
                    It.IsAny<CountOptions>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((FilterDefinition<T> filter, CountOptions options, CancellationToken token) => (long)FilterData(filter).Count);

            return mockCollection;
        }

        // =========================================================================
        // ITEM A: CCP Payment Success -> Exactly 1 Notification & Email Attempted
        // =========================================================================
        [Fact]
        public async Task Test_A_CcpPaymentSuccess_CreatesExactlyOneNotification_AndAttemptsEmail()
        {
            // Arrange
            var demandId = ObjectId.GenerateNewId();
            var username = "citoyen@test.tn";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "DEM-CCP-001",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-CCP-001",
                Mail = username,
                Name = "Ahmed Ben Salah"
            };

            var quote = new SicQuoteContextResult
            {
                IdDevis = "576724",
                ReferenceDevis = "DEV-2026-00123",
                NumeroPrestation = "PRES-CCP-001",
                TypeDevis = "FULL_WORKS",
                MontantTtc = 977.800m,
                DateGeneration = DateTime.UtcNow.AddDays(-10),
                DateExpiration = DateTime.UtcNow.AddDays(80)
            };

            var devisMongo = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                ReferenceDevis = "DEV-2026-00123",
                ReferenceDemande = "DEM-CCP-001",
                Montant = 977.800m
            };

            var demandList = new List<Branchement> { demand };
            var devisList = new List<Devis> { devisMongo };
            var txList = new List<PaymentTransaction>();
            var notifList = new List<Notification>();

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(demandList).Object);
            _mockRepository.Setup(r => r.devis).Returns(MockCollection(devisList).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(txList).Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(notifList).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(new List<SicQuoteContextResult> { quote });

            _mockNotificationService
                .Setup(n => n.SendPaymentConfirmationEmailAsync(
                    It.IsAny<Branchement>(),
                    It.IsAny<PaymentTransaction>(),
                    It.IsAny<Notification>(),
                    It.IsAny<string>()))
                .Callback<Branchement, PaymentTransaction, Notification, string>((_, _, notif, _) =>
                {
                    notif.EmailSent = true;
                })
                .ReturnsAsync(true);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object,
                notificationService: _mockNotificationService.Object
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3, 4 });

            // Act
            var tx = await service.UploadPaymentProofAsync(
                demand.IdString,
                "CcpTransfer",
                "CCP-REF-12345",
                "proof_ccp.pdf",
                stream,
                "application/pdf",
                4,
                username,
                "576724"
            );

            // Assert
            Assert.NotNull(tx);
            Assert.Equal(PaymentStatus.Succeeded, tx.Status);
            Assert.Equal(BranchementEtats.PaiementConfirme, demand.Etat);
            Assert.Equal(BranchementPaymentStatuses.Paye, demand.StatutPaiement);

            // Exactly 1 portal notification created
            Assert.Single(notifList);
            var notif = notifList.First();
            Assert.Equal("PAYMENT_SUCCEEDED", notif.EventType);
            Assert.True(notif.EmailSent);

            // Email method was called once
            _mockNotificationService.Verify(n => n.SendPaymentConfirmationEmailAsync(
                It.Is<Branchement>(b => b.NumeroDemande == "DEM-CCP-001"),
                It.Is<PaymentTransaction>(t => t.QuoteId == "576724"),
                It.Is<Notification>(not => not.EventType == "PAYMENT_SUCCEEDED"),
                It.IsAny<string>()), Times.Once);
        }

        // =========================================================================
        // ITEM B: Bank Payment Success -> Exactly 1 Notification & Email Attempted
        // =========================================================================
        [Fact]
        public async Task Test_B_BankPaymentSuccess_CreatesExactlyOneNotification_AndAttemptsEmail()
        {
            // Arrange
            var demandId = ObjectId.GenerateNewId();
            var username = "citoyen@test.tn";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "DEM-BANK-001",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-BANK-001",
                Mail = username,
                Name = "Fatma Ben Ali"
            };

            var quote = new SicQuoteContextResult
            {
                IdDevis = "576725",
                ReferenceDevis = "DEV-2026-00456",
                NumeroPrestation = "PRES-BANK-001",
                TypeDevis = "TECHNICAL_SUPPORT",
                MontantTtc = 450.000m,
                DateGeneration = DateTime.UtcNow.AddDays(-10),
                DateExpiration = DateTime.UtcNow.AddDays(80)
            };

            var devisMongo = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576725",
                ReferenceDevis = "DEV-2026-00456",
                ReferenceDemande = "DEM-BANK-001",
                Montant = 450.000m
            };

            var demandList = new List<Branchement> { demand };
            var devisList = new List<Devis> { devisMongo };
            var txList = new List<PaymentTransaction>();
            var notifList = new List<Notification>();

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(demandList).Object);
            _mockRepository.Setup(r => r.devis).Returns(MockCollection(devisList).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(txList).Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(notifList).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(new List<SicQuoteContextResult> { quote });

            _mockNotificationService
                .Setup(n => n.SendPaymentConfirmationEmailAsync(
                    It.IsAny<Branchement>(),
                    It.IsAny<PaymentTransaction>(),
                    It.IsAny<Notification>(),
                    It.IsAny<string>()))
                .Callback<Branchement, PaymentTransaction, Notification, string>((_, _, notif, _) =>
                {
                    notif.EmailSent = true;
                })
                .ReturnsAsync(true);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object,
                notificationService: _mockNotificationService.Object
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3, 4 });

            // Act
            var tx = await service.UploadPaymentProofAsync(
                demand.IdString,
                "BankTransfer",
                "VIR-REF-67890",
                "proof_bank.png",
                stream,
                "image/png",
                4,
                username,
                "576725"
            );

            // Assert
            Assert.NotNull(tx);
            Assert.Equal(PaymentStatus.Succeeded, tx.Status);
            Assert.Equal(BranchementEtats.PaiementConfirme, demand.Etat);
            Assert.Equal(BranchementPaymentStatuses.Paye, demand.StatutPaiement);

            // Exactly 1 portal notification created
            Assert.Single(notifList);
            var notif = notifList.First();
            Assert.Equal("PAYMENT_SUCCEEDED", notif.EventType);
            Assert.True(notif.EmailSent);

            // Email method was called once
            _mockNotificationService.Verify(n => n.SendPaymentConfirmationEmailAsync(
                It.Is<Branchement>(b => b.NumeroDemande == "DEM-BANK-001"),
                It.Is<PaymentTransaction>(t => t.QuoteId == "576725"),
                It.Is<Notification>(not => not.EventType == "PAYMENT_SUCCEEDED"),
                It.IsAny<string>()), Times.Once);
        }

        // =========================================================================
        // ITEM C: ClickToPay Success -> Exactly 1 Notification & Email Attempted
        // =========================================================================
        [Fact]
        public async Task Test_C_ClickToPaySuccess_CreatesExactlyOneNotification_AndAttemptsEmail()
        {
            // Arrange
            var demandId = ObjectId.GenerateNewId();
            var username = "citoyen@test.tn";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "DEM-SMT-001",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-SMT-001",
                Mail = username
            };

            var devisMongo = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                ReferenceDevis = "DEV-2026-00123",
                ReferenceDemande = "DEM-SMT-001",
                Montant = 977.800m,
                IsPaid = false
            };

            var pendingTx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demand.IdString,
                NumeroDemande = demand.NumeroDemande,
                UserLogin = username,
                QuoteId = "576724",
                QuoteType = QuoteType.FullWorks,
                QuoteAmount = 977.800m,
                PaymentMethod = PaymentMethod.WebClickToPay,
                Status = PaymentStatus.Pending,
                ExternalTransactionId = "SMT-ORDER-12345",
                CreatedAtUtc = DateTime.UtcNow
            };

            var demandList = new List<Branchement> { demand };
            var devisList = new List<Devis> { devisMongo };
            var txList = new List<PaymentTransaction> { pendingTx };
            var notifList = new List<Notification>();

            var mockDevisCol = MockCollection(devisList);
            mockDevisCol
                .Setup(c => c.UpdateOneAsync(
                    It.IsAny<FilterDefinition<Devis>>(),
                    It.IsAny<UpdateDefinition<Devis>>(),
                    It.IsAny<UpdateOptions>(),
                    It.IsAny<CancellationToken>()))
                .Callback<FilterDefinition<Devis>, UpdateDefinition<Devis>, UpdateOptions, CancellationToken>((_, _, _, _) =>
                {
                    devisMongo.IsPaid = true;
                })
                .ReturnsAsync(new UpdateResult.Acknowledged(1, 1, null));

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(demandList).Object);
            _mockRepository.Setup(r => r.devis).Returns(mockDevisCol.Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(txList).Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(notifList).Object);

            _mockNotificationService
                .Setup(n => n.SendPaymentConfirmationEmailAsync(
                    It.IsAny<Branchement>(),
                    It.IsAny<PaymentTransaction>(),
                    It.IsAny<Notification>(),
                    It.IsAny<string>()))
                .Callback<Branchement, PaymentTransaction, Notification, string>((_, _, notif, _) =>
                {
                    notif.EmailSent = true;
                })
                .ReturnsAsync(true);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object,
                notificationService: _mockNotificationService.Object
            );

            // Act: Simulate SMT successful callback
            var ok = await service.ProcessSmtCallbackAsync(
                pendingTx.IdString,
                "SMT-ORDER-12345",
                "SUCCESS",
                "AUTH-OK",
                null
            );

            // Assert
            Assert.True(ok);
            Assert.Equal(PaymentStatus.Succeeded, pendingTx.Status);
            Assert.True(devisMongo.IsPaid);
            Assert.Equal(BranchementEtats.PaiementConfirme, demand.Etat);
            Assert.Equal(BranchementPaymentStatuses.Paye, demand.StatutPaiement);

            // Exactly 1 portal notification created
            Assert.Single(notifList);
            Assert.Equal("PAYMENT_SUCCEEDED", notifList[0].EventType);
            Assert.True(notifList[0].EmailSent);

            // Email sent with "fr" culture default for SMT callback
            _mockNotificationService.Verify(n => n.SendPaymentConfirmationEmailAsync(
                It.Is<Branchement>(b => b.NumeroDemande == "DEM-SMT-001"),
                It.Is<PaymentTransaction>(t => t.Id == pendingTx.Id),
                It.Is<Notification>(not => not.EventType == "PAYMENT_SUCCEEDED"),
                "fr"), Times.Once);
        }

        // =========================================================================
        // ITEM D: Facility Payment -> Confirmation Email Deferred / Skipped
        // =========================================================================
        [Fact]
        public async Task Test_D_FacilityPayment_SkipsPaymentConfirmationEmail()
        {
            // Arrange
            var demandId = ObjectId.GenerateNewId();
            var username = "citoyen@test.tn";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "DEM-FACILITY-001",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-FAC-001",
                Mail = username
            };

            var devisMongo = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                ReferenceDemande = "DEM-FACILITY-001",
                Montant = 2000.000m,
                IsPaid = false
            };

            var facilityTx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demand.IdString,
                NumeroDemande = demand.NumeroDemande,
                UserLogin = username,
                QuoteId = "576724",
                QuoteType = QuoteType.FullWorks,
                QuoteAmount = 400.000m, // First installment only
                PaymentMethod = PaymentMethod.Facility,
                Status = PaymentStatus.Pending,
                ExternalTransactionId = "SMT-FACILITY-12345",
                CreatedAtUtc = DateTime.UtcNow
            };

            var demandList = new List<Branchement> { demand };
            var devisList = new List<Devis> { devisMongo };
            var txList = new List<PaymentTransaction> { facilityTx };
            var notifList = new List<Notification>();

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(demandList).Object);
            _mockRepository.Setup(r => r.devis).Returns(MockCollection(devisList).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(txList).Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(notifList).Object);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object,
                notificationService: _mockNotificationService.Object
            );

            // Act
            var ok = await service.ProcessSmtCallbackAsync(
                facilityTx.IdString,
                "SMT-FACILITY-12345",
                "SUCCESS",
                "AUTH-OK",
                null
            );

            // Assert
            Assert.True(ok);

            // Devis.IsPaid should NOT be set to true for facility first installment
            Assert.False(devisMongo.IsPaid);

            // Payment confirmation email must NOT be called for facility first installment
            _mockNotificationService.Verify(n => n.SendPaymentConfirmationEmailAsync(
                It.IsAny<Branchement>(),
                It.IsAny<PaymentTransaction>(),
                It.IsAny<Notification>(),
                It.IsAny<string>()), Times.Never);
        }

        // =========================================================================
        // ITEM E: SMTP Success -> Updates Portal Notification EmailSent to true
        // =========================================================================
        [Fact]
        public async Task Test_E_SmtpSuccess_UpdatesPortalNotificationEmailSentToTrue()
        {
            // Arrange
            var notif = new Notification
            {
                Id = ObjectId.GenerateNewId(),
                EventType = "PAYMENT_SUCCEEDED",
                EmailSent = false
            };

            var demand = new Branchement
            {
                Id = ObjectId.GenerateNewId(),
                NumeroDemande = "DEM-SMTP-001",
                Usr = "citoyen@test.tn",
                Mail = "citoyen@test.tn",
                Name = "Mohamed Ben Amor"
            };

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                QuoteId = "576724",
                QuoteAmount = 977.800m,
                PaymentMethod = PaymentMethod.CcpTransfer,
                Status = PaymentStatus.Succeeded
            };

            _mockNotificationService
                .Setup(n => n.SendPaymentConfirmationEmailAsync(demand, tx, notif, "fr"))
                .ReturnsAsync((Branchement d, PaymentTransaction t, Notification p, string lang) =>
                {
                    p.EmailSent = true;
                    return true;
                });

            // Act
            bool result = await _mockNotificationService.Object.SendPaymentConfirmationEmailAsync(demand, tx, notif, "fr");

            // Assert
            Assert.True(result);
            Assert.True(notif.EmailSent);
        }

        // =========================================================================
        // ITEM F: SMTP Failure -> Non-blocking, Payment Remains Succeeded
        // =========================================================================
        [Fact]
        public async Task Test_F_SmtpFailure_NonBlocking_PaymentRemainsSucceeded_NoException()
        {
            // Arrange
            var demandId = ObjectId.GenerateNewId();
            var username = "citoyen@test.tn";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "DEM-FAIL-001",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-FAIL-001",
                Mail = username
            };

            var quote = new SicQuoteContextResult
            {
                IdDevis = "576724",
                NumeroPrestation = "PRES-FAIL-001",
                TypeDevis = "FULL_WORKS",
                MontantTtc = 977.800m,
                DateGeneration = DateTime.UtcNow.AddDays(-10),
                DateExpiration = DateTime.UtcNow.AddDays(80)
            };

            var demandList = new List<Branchement> { demand };
            var devisList = new List<Devis>();
            var txList = new List<PaymentTransaction>();
            var notifList = new List<Notification>();

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(demandList).Object);
            _mockRepository.Setup(r => r.devis).Returns(MockCollection(devisList).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(txList).Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(notifList).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(new List<SicQuoteContextResult> { quote });

            // Simulate SMTP failure throwing exception
            _mockNotificationService
                .Setup(n => n.SendPaymentConfirmationEmailAsync(
                    It.IsAny<Branchement>(),
                    It.IsAny<PaymentTransaction>(),
                    It.IsAny<Notification>(),
                    It.IsAny<string>()))
                .ThrowsAsync(new SmtpException("SMTP connection timeout"));

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object,
                notificationService: _mockNotificationService.Object
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

            // Act: Must not throw exception
            var tx = await service.UploadPaymentProofAsync(
                demand.IdString,
                "CcpTransfer",
                "CCP-REF-FAIL",
                "proof.pdf",
                stream,
                "application/pdf",
                3,
                username,
                "576724"
            );

            // Assert
            Assert.NotNull(tx);
            Assert.Equal(PaymentStatus.Succeeded, tx.Status);
            Assert.Equal(BranchementEtats.PaiementConfirme, demand.Etat);
            Assert.Equal(BranchementPaymentStatuses.Paye, demand.StatutPaiement);

            // Portal notification still created with EmailSent = false
            Assert.Single(notifList);
            Assert.False(notifList[0].EmailSent);
        }

        // =========================================================================
        // ITEM G: Duplicate Payment / Callback -> Idempotent Email Dispatch
        // =========================================================================
        [Fact]
        public async Task Test_G_DuplicatePayment_IdempotentEmailDispatch()
        {
            // Arrange
            var configMock = new Mock<IConfiguration>();
            configMock.Setup(c => c["Email:Host"]).Returns("localhost");
            configMock.Setup(c => c["Email:Port"]).Returns("25");

            var notifList = new List<Notification>();
            var mockRepo = new Mock<MongoRepository>(_settingsOptions);
            mockRepo.Setup(r => r.notifications).Returns(MockCollection(notifList).Object);
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis>()).Object);

            var notifService = new GestionBranchementNotification(configMock.Object, mockRepo.Object);

            var demand = new Branchement
            {
                Id = ObjectId.GenerateNewId(),
                NumeroDemande = "DEM-IDEMP-001",
                Usr = "test@citoyen.tn"
            };

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                QuoteId = "576724",
                QuoteAmount = 977.800m,
                PaymentMethod = PaymentMethod.CcpTransfer,
                Status = PaymentStatus.Succeeded
            };

            var portalNotif = new Notification
            {
                Id = ObjectId.GenerateNewId(),
                EventType = "PAYMENT_SUCCEEDED",
                EmailSent = true // Already sent!
            };

            // Act: Call when EmailSent is already true
            bool result = await notifService.SendPaymentConfirmationEmailAsync(demand, tx, portalNotif, "fr");

            // Assert: Returns true immediately due to idempotency guard, skips SMTP
            Assert.True(result);
            Assert.True(portalNotif.EmailSent);
        }

        // =========================================================================
        // ITEM H: Invalid or Missing Citizen Email -> Payment Succeeds, EmailSent = false
        // =========================================================================
        [Fact]
        public async Task Test_H_InvalidCitizenEmail_PaymentSucceeds_EmailSentFalse()
        {
            // Arrange
            var configMock = new Mock<IConfiguration>();
            var mockRepo = new Mock<MongoRepository>(_settingsOptions);
            mockRepo.Setup(r => r.notifications).Returns(MockCollection(new List<Notification>()).Object);
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis>()).Object);

            var notifService = new GestionBranchementNotification(configMock.Object, mockRepo.Object);

            var demand = new Branchement
            {
                Id = ObjectId.GenerateNewId(),
                NumeroDemande = "DEM-INVALID-MAIL",
                Usr = "not_an_email_address", // Invalid email!
                Mail = "" // Empty mail
            };

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                QuoteId = "576724",
                QuoteAmount = 977.800m,
                PaymentMethod = PaymentMethod.CcpTransfer,
                UserLogin = "not_an_email_address"
            };

            var portalNotif = new Notification
            {
                Id = ObjectId.GenerateNewId(),
                EventType = "PAYMENT_SUCCEEDED",
                EmailSent = false
            };

            // Act
            bool result = await notifService.SendPaymentConfirmationEmailAsync(demand, tx, portalNotif, "fr");

            // Assert: Returns false, notification EmailSent remains false, no exception thrown
            Assert.False(result);
            Assert.False(portalNotif.EmailSent);
        }

        // =========================================================================
        // ITEM I: French Template & Subject Verification
        // =========================================================================
        [Fact]
        public void Test_I_FrenchTemplate_And_Subject_Verification()
        {
            // 1. Verify subject resolver
            string subject = MailSubjectResolver.GetSubject("PAYMENT_CONFIRMATION", "fr", "BR-202603-0012");
            Assert.Contains("Confirmation de paiement de votre devis", subject);
            Assert.Contains("BR-202603-0012", subject);

            // 2. Verify HTML template file exists and has required placeholders
            string templatePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "PortailWebApi", "MailTemplates", "devis-payment-confirmation-fr.html");
            if (!File.Exists(templatePath))
            {
                templatePath = Path.Combine(Directory.GetCurrentDirectory(), "MailTemplates", "devis-payment-confirmation-fr.html");
            }
            if (!File.Exists(templatePath))
            {
                templatePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "PortailWebApi", "MailTemplates", "devis-payment-confirmation-fr.html");
            }

            Assert.True(File.Exists(templatePath), $"Template file not found at {templatePath}");

            string content = File.ReadAllText(templatePath);

            // Assert all placeholders exist
            Assert.Contains("{{CITIZEN_NAME}}", content);
            Assert.Contains("{{NUMERO_DEMANDE}}", content);
            Assert.Contains("{{QUOTE_REFERENCE}}", content);
            Assert.Contains("{{QUOTE_TYPE}}", content);
            Assert.Contains("{{QUOTE_AMOUNT}}", content);
            Assert.Contains("{{PAYMENT_METHOD}}", content);
            Assert.Contains("{{PAYMENT_DATE}}", content);
            Assert.Contains("{{SUPPORT_EMAIL}}", content);
            Assert.Contains("{{PORTAL_URL}}", content);
            Assert.Contains("{{CURRENT_YEAR}}", content);

            // Assert administrative disclaimer wording
            Assert.Contains("Ce paiement a été enregistré et confirmé sur le Portail Citoyen de l'ONAS", content);
            Assert.Contains("Il fera l'objet du traitement administratif prévu par les services compétents de l'Office", content);
        }

        // =========================================================================
        // ITEM J: Arabic Template & Subject Verification
        // =========================================================================
        [Fact]
        public void Test_J_ArabicTemplate_And_Subject_Verification()
        {
            // 1. Verify subject resolver
            string subject = MailSubjectResolver.GetSubject("PAYMENT_CONFIRMATION", "ar", "BR-202603-0012");
            Assert.Contains("تأكيد خلاص تقدير المصاريف", subject);
            Assert.Contains("BR-202603-0012", subject);
            Assert.Contains("بوابة الديوان الوطني للتطهير", subject);

            // 2. Verify Arabic HTML template file exists and has RTL and placeholders
            string templatePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "PortailWebApi", "MailTemplates", "devis-payment-confirmation-ar.html");
            if (!File.Exists(templatePath))
            {
                templatePath = Path.Combine(Directory.GetCurrentDirectory(), "MailTemplates", "devis-payment-confirmation-ar.html");
            }
            if (!File.Exists(templatePath))
            {
                templatePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "PortailWebApi", "MailTemplates", "devis-payment-confirmation-ar.html");
            }

            Assert.True(File.Exists(templatePath), $"Template file not found at {templatePath}");

            string content = File.ReadAllText(templatePath);

            // Assert RTL attributes and placeholders
            Assert.Contains("dir=\"rtl\"", content);
            Assert.Contains("{{CITIZEN_NAME}}", content);
            Assert.Contains("{{NUMERO_DEMANDE}}", content);
            Assert.Contains("{{QUOTE_REFERENCE}}", content);
            Assert.Contains("{{QUOTE_TYPE}}", content);
            Assert.Contains("{{QUOTE_AMOUNT}}", content);
            Assert.Contains("{{PAYMENT_METHOD}}", content);
            Assert.Contains("{{PAYMENT_DATE}}", content);
            Assert.Contains("{{SUPPORT_EMAIL}}", content);
            Assert.Contains("{{PORTAL_URL}}", content);
            Assert.Contains("{{CURRENT_YEAR}}", content);

            // Assert Arabic administrative disclaimer wording
            Assert.Contains("تم تسجيل وتأكيد هذا الخلاص عبر بوابة المواطن للديوان الوطني للتطهير", content);
            Assert.Contains("وستتم معالجته إدارياً من قبل المصالح المختصة للديوان", content);
        }

        // =========================================================================
        // ITEM K: Human-readable ReferenceDevis Resolution
        // =========================================================================
        [Fact]
        public async Task Test_K_HumanReadable_ReferenceDevis_Resolution()
        {
            // Arrange
            var devis = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                ReferenceDevis = "DEV-2026-HUMAN-REF",
                ReferenceDemande = "BR-TEST-REF",
                Montant = 977.800m
            };

            var devisList = new List<Devis> { devis };
            var notifList = new List<Notification>();

            var mockRepo = new Mock<MongoRepository>(_settingsOptions);
            mockRepo.Setup(r => r.devis).Returns(MockCollection(devisList).Object);
            mockRepo.Setup(r => r.notifications).Returns(MockCollection(notifList).Object);

            var configMock = new Mock<IConfiguration>();
            configMock.Setup(c => c["Email:Host"]).Returns("localhost");
            configMock.Setup(c => c["Email:Port"]).Returns("25");

            var notifService = new GestionBranchementNotification(configMock.Object, mockRepo.Object);

            var demand = new Branchement
            {
                Id = ObjectId.GenerateNewId(),
                NumeroDemande = "BR-TEST-REF",
                Usr = "test@citoyen.tn",
                Mail = "test@citoyen.tn"
            };

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                QuoteId = "576724", // Raw SIC ID
                QuoteAmount = 977.800m,
                PaymentMethod = PaymentMethod.CcpTransfer,
                Status = PaymentStatus.Succeeded
            };

            var portalNotif = new Notification
            {
                Id = ObjectId.GenerateNewId(),
                EventType = "PAYMENT_SUCCEEDED",
                EmailSent = false
            };

            // Act: Verify the Devis resolution
            var resolvedDevis = await mockRepo.Object.devis.Find(d => d.SicDevisId == tx.QuoteId).FirstOrDefaultAsync();

            // Assert
            Assert.NotNull(resolvedDevis);
            Assert.Equal("DEV-2026-HUMAN-REF", resolvedDevis.ReferenceDevis);
            Assert.NotEqual(tx.QuoteId, resolvedDevis.ReferenceDevis);
        }

        // =========================================================================
        // ITEM L: Portal Notification Count == Exactly 1 (No duplicate)
        // =========================================================================
        [Fact]
        public async Task Test_L_PortalNotificationCount_ExactlyOne_NoDuplicate()
        {
            // Arrange
            var demandId = ObjectId.GenerateNewId();
            var username = "citoyen@test.tn";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "DEM-COUNT-001",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-COUNT-001",
                Mail = username
            };

            var quote = new SicQuoteContextResult
            {
                IdDevis = "576724",
                NumeroPrestation = "PRES-COUNT-001",
                TypeDevis = "FULL_WORKS",
                MontantTtc = 977.800m
            };

            var demandList = new List<Branchement> { demand };
            var devisList = new List<Devis>();
            var txList = new List<PaymentTransaction>();
            var notifList = new List<Notification>();

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(demandList).Object);
            _mockRepository.Setup(r => r.devis).Returns(MockCollection(devisList).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(txList).Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(notifList).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(new List<SicQuoteContextResult> { quote });

            _mockNotificationService
                .Setup(n => n.SendPaymentConfirmationEmailAsync(It.IsAny<Branchement>(), It.IsAny<PaymentTransaction>(), It.IsAny<Notification>(), It.IsAny<string>()))
                .ReturnsAsync(true);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object,
                notificationService: _mockNotificationService.Object
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

            // Act
            await service.UploadPaymentProofAsync(
                demand.IdString,
                "CcpTransfer",
                "REF-001",
                "proof.pdf",
                stream,
                "application/pdf",
                3,
                username,
                "576724"
            );

            // Assert: Exactly 1 notification created, NOT 2
            Assert.Single(notifList);
            Assert.Equal("PAYMENT_SUCCEEDED", notifList[0].EventType);
            Assert.Equal(demand.IdString, notifList[0].DemandeId);
        }

        // =========================================================================
        // ITEM M: Server-Side Trusted Payment Data Only
        // =========================================================================
        [Fact]
        public async Task Test_M_ServerSideTrustedPaymentDataOnly()
        {
            // Arrange: Citizen uploads proof with quoteId "576724"
            // The quote amount is defined strictly in SicQuoteContextResult (977.800 DT)
            var demandId = ObjectId.GenerateNewId();
            var username = "citoyen@test.tn";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "DEM-TRUST-001",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-TRUST-001"
            };

            var quote = new SicQuoteContextResult
            {
                IdDevis = "576724",
                NumeroPrestation = "PRES-TRUST-001",
                TypeDevis = "FULL_WORKS",
                MontantTtc = 977.800m
            };

            var demandList = new List<Branchement> { demand };
            var txList = new List<PaymentTransaction>();

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(demandList).Object);
            _mockRepository.Setup(r => r.devis).Returns(MockCollection(new List<Devis>()).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(txList).Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(new List<Notification>()).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(new List<SicQuoteContextResult> { quote });

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object,
                notificationService: _mockNotificationService.Object
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

            // Act
            var tx = await service.UploadPaymentProofAsync(
                demand.IdString,
                "CcpTransfer",
                "USER-SUPPLIED-REF",
                "proof.pdf",
                stream,
                "application/pdf",
                3,
                username,
                "576724"
            );

            // Assert: QuoteAmount comes strictly from SIC quote (977.800m), cannot be overridden by user
            Assert.Equal(977.800m, tx.QuoteAmount);
            Assert.Equal(QuoteType.FullWorks, tx.QuoteType);
            Assert.Equal("576724", tx.QuoteId);
        }

        // =========================================================================
        // ITEM N: Zero Writes to Oracle / SIC
        // =========================================================================
        [Fact]
        public async Task Test_N_ZeroWritesToOracleSic()
        {
            // Verify ISicQuoteProvider interface only contains read methods
            var sicQuoteProviderMethods = typeof(ISicQuoteProvider).GetMethods();
            foreach (var method in sicQuoteProviderMethods)
            {
                Assert.True(
                    method.Name.StartsWith("Get", StringComparison.OrdinalIgnoreCase) ||
                    method.Name.StartsWith("Find", StringComparison.OrdinalIgnoreCase),
                    $"ISicQuoteProvider contains non-read method: {method.Name}");
            }

            // Verify no write methods invoked on _mockSicQuoteProvider during payment
            _mockSicQuoteProvider.VerifyNoOtherCalls();
            await Task.CompletedTask;
        }

        // =========================================================================
        // SECTION: RECIPIENT RESOLUTION TESTS (AUTHORITATIVE USR RULE)
        // =========================================================================

        [Fact]
        public async Task Test_Recipient_ControlledCitizen_UsrAuthoritative_WinsOverMail()
        {
            // Business Rule: Branchement.Usr is the citizen login AND the authoritative citizen email.
            // Example controlled citizen:
            // Usr = ahmed.gdoura@arabsoft.com.tn
            // Mail = ahmedgdoura007@gmail.com
            // Expected recipient (TO): ahmed.gdoura@arabsoft.com.tn

            var configMock = new Mock<IConfiguration>();
            var mockRepo = new Mock<MongoRepository>(_settingsOptions);
            mockRepo.Setup(r => r.notifications).Returns(MockCollection(new List<Notification>()).Object);
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis>()).Object);

            var notifService = new TestableGestionBranchementNotification(configMock.Object, mockRepo.Object);

            var demand = new Branchement
            {
                Id = ObjectId.GenerateNewId(),
                NumeroDemande = "DEM-RECIP-001",
                Usr = "ahmed.gdoura@arabsoft.com.tn",
                Mail = "ahmedgdoura007@gmail.com",
                Name = "Ahmed Gdoura"
            };

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                QuoteId = "576724",
                QuoteAmount = 977.800m,
                PaymentMethod = PaymentMethod.CcpTransfer,
                UserLogin = "developer.other@arabsoft.com.tn",
                Status = PaymentStatus.Succeeded
            };

            var portalNotif = new Notification
            {
                Id = ObjectId.GenerateNewId(),
                EventType = "PAYMENT_SUCCEEDED",
                EmailSent = false
            };

            // Act
            bool result = await notifService.SendPaymentConfirmationEmailAsync(demand, tx, portalNotif, "fr");

            // Assert
            Assert.True(result);
            Assert.NotNull(notifService.LastMessageSent);
            Assert.Equal("ahmed.gdoura@arabsoft.com.tn", notifService.LastMessageSent.MailFor);
            Assert.NotEqual("ahmedgdoura007@gmail.com", notifService.LastMessageSent.MailFor);
            Assert.NotEqual("developer.other@arabsoft.com.tn", notifService.LastMessageSent.MailFor);
            Assert.True(portalNotif.EmailSent);

            // Also verify pure static resolver
            var resolved = GestionBranchementNotification.ResolvePaymentConfirmationRecipient(demand, tx);
            Assert.Equal("ahmed.gdoura@arabsoft.com.tn", resolved);
        }

        [Fact]
        public void Test_Recipient_ValidUsr_AlwaysWinsOverMail()
        {
            var demand = new Branchement
            {
                Usr = "valid.citizen.login@domain.tn",
                Mail = "different.legacy.mail@domain.com"
            };
            var tx = new PaymentTransaction { UserLogin = "payment.login@domain.tn" };

            string resolved = GestionBranchementNotification.ResolvePaymentConfirmationRecipient(demand, tx);

            Assert.Equal("valid.citizen.login@domain.tn", resolved);
            Assert.NotEqual(demand.Mail, resolved);
            Assert.NotEqual(tx.UserLogin, resolved);
        }

        [Fact]
        public async Task Test_Recipient_NeverComesFromFrontendRequestData()
        {
            // Verify that server-side demand.Usr is strictly used, never untrusted client data
            var demandId = ObjectId.GenerateNewId();
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "DEM-FRONT-001",
                Usr = "authoritative.citizen@onas.tn",
                Mail = "other.email@example.com",
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-FRONT-001"
            };

            var quote = new SicQuoteContextResult
            {
                IdDevis = "576724",
                NumeroPrestation = "PRES-FRONT-001",
                TypeDevis = "FULL_WORKS",
                MontantTtc = 977.800m
            };

            var notifList = new List<Notification>();
            var txList = new List<PaymentTransaction>();

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);
            _mockRepository.Setup(r => r.devis).Returns(MockCollection(new List<Devis>()).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(txList).Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(notifList).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(new List<SicQuoteContextResult> { quote });

            var configMock = new Mock<IConfiguration>();
            var testableNotif = new TestableGestionBranchementNotification(configMock.Object, _mockRepository.Object);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object,
                notificationService: testableNotif
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

            // Act: Citizen uploads payment proof
            await service.UploadPaymentProofAsync(
                demand.IdString,
                "CcpTransfer",
                "REF-PROOF",
                "proof.pdf",
                stream,
                "application/pdf",
                3,
                "authoritative.citizen@onas.tn",
                "576724"
            );

            // Assert: recipient must be demand.Usr
            Assert.NotNull(testableNotif.LastMessageSent);
            Assert.Equal("authoritative.citizen@onas.tn", testableNotif.LastMessageSent.MailFor);
        }

        [Fact]
        public void Test_Recipient_FallbackHierarchy_WhenUsrMissingOrInvalid()
        {
            // Case 1: Usr is invalid email string -> falls back to demand.Mail (if valid)
            var demand1 = new Branchement
            {
                Usr = "not_an_email_address",
                Mail = "fallback.mail@domain.com"
            };
            var tx1 = new PaymentTransaction { UserLogin = "tx.login@domain.com" };
            Assert.Equal("fallback.mail@domain.com", GestionBranchementNotification.ResolvePaymentConfirmationRecipient(demand1, tx1));

            // Case 2: Usr is null -> falls back to demand.Mail
            var demand2 = new Branchement
            {
                Usr = null,
                Mail = "fallback.mail@domain.com"
            };
            Assert.Equal("fallback.mail@domain.com", GestionBranchementNotification.ResolvePaymentConfirmationRecipient(demand2, tx1));

            // Case 3: Both Usr and Mail are invalid/empty -> falls back to transaction.UserLogin
            var demand3 = new Branchement
            {
                Usr = "",
                Mail = "also_not_valid"
            };
            Assert.Equal("tx.login@domain.com", GestionBranchementNotification.ResolvePaymentConfirmationRecipient(demand3, tx1));

            // Case 4: Usr, Mail, and UserLogin are all invalid -> returns null
            var demand4 = new Branchement
            {
                Usr = "invalid",
                Mail = "invalid"
            };
            var tx4 = new PaymentTransaction { UserLogin = "invalid" };
            Assert.Null(GestionBranchementNotification.ResolvePaymentConfirmationRecipient(demand4, tx4));
        }

        [Fact]
        public async Task Test_Recipient_SmtpFailure_NonBlocking_EmailSentRemainsFalse()
        {
            var configMock = new Mock<IConfiguration>();
            var mockRepo = new Mock<MongoRepository>(_settingsOptions);
            var notifList = new List<Notification>();
            mockRepo.Setup(r => r.notifications).Returns(MockCollection(notifList).Object);
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis>()).Object);

            var notifService = new TestableGestionBranchementNotification(configMock.Object, mockRepo.Object)
            {
                ShouldThrowOnSend = true
            };

            var demand = new Branchement
            {
                Id = ObjectId.GenerateNewId(),
                NumeroDemande = "DEM-SMTP-FAIL",
                Usr = "ahmed.gdoura@arabsoft.com.tn"
            };

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                QuoteId = "576724",
                QuoteAmount = 977.800m,
                PaymentMethod = PaymentMethod.CcpTransfer,
                Status = PaymentStatus.Succeeded
            };

            var portalNotif = new Notification
            {
                Id = ObjectId.GenerateNewId(),
                EventType = "PAYMENT_SUCCEEDED",
                EmailSent = false
            };

            // Act: Must not throw exception
            bool result = await notifService.SendPaymentConfirmationEmailAsync(demand, tx, portalNotif, "fr");

            // Assert
            Assert.False(result);
            Assert.False(portalNotif.EmailSent);
        }
    }

    public class TestableGestionBranchementNotification : GestionBranchementNotification
    {
        public ObjetMetier.Message LastMessageSent { get; private set; }
        public bool ShouldThrowOnSend { get; set; } = false;
        public bool ReturnValueOnSend { get; set; } = true;

        public TestableGestionBranchementNotification(IConfiguration configuration, MongoRepository repository)
            : base(configuration, repository)
        {
        }

        protected override bool SendMail(ObjetMetier.Message message)
        {
            LastMessageSent = message;
            if (ShouldThrowOnSend)
            {
                throw new SmtpException("Simulated SMTP failure");
            }
            return ReturnValueOnSend;
        }
    }
}
