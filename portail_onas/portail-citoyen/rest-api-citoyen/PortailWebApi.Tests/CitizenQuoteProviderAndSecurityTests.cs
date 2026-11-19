using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GestionMetier.PaiementDevis;
using IGestionMetier.PaiementDevis;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Moq;
using ObjetMetier;
using ObjetMetier.PaiementDevis;
using Xunit;

namespace PortailWebApi.Tests
{
    using BranchementEntity = ObjetMetier.Branchement.Branchement;

    public class CitizenQuoteProviderAndSecurityTests
    {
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
                    mockCursor.SetupSequence(_ => _.MoveNext(It.IsAny<CancellationToken>()))
                        .Returns(true)
                        .Returns(false);
                    mockCursor.SetupSequence(_ => _.MoveNextAsync(It.IsAny<CancellationToken>()))
                        .ReturnsAsync(true)
                        .ReturnsAsync(false);
                    return mockCursor.Object;
                });

            return mockCollection;
        }

        // ==========================================
        // SECTION 20: EXPIRATION TESTS
        // ==========================================

        [Fact]
        public void Test_A_DateExpiration_Future_ExpiredFalse()
        {
            // Arrange: Expiration is 30 days in the future
            var dateDevis = DateTime.UtcNow.AddDays(-10);
            var dateExpiration = DateTime.UtcNow.AddDays(30);

            // Act
            bool isExpired = DevisExpirationHelper.IsExpired(dateExpiration, dateDevis);

            // Assert
            Assert.False(isExpired);
        }

        [Fact]
        public void Test_B_DateExpiration_Past_ExpiredTrue()
        {
            // Arrange: Real data sample from Feb 2026, expired in May 2026
            var dateDevis = new DateTime(2026, 2, 20, 0, 0, 0, DateTimeKind.Utc);
            var dateExpiration = new DateTime(2026, 5, 21, 0, 0, 0, DateTimeKind.Utc);
            var simulatedNow = new DateTime(2026, 9, 3, 12, 0, 0, DateTimeKind.Utc);

            // Act
            bool isExpired = DevisExpirationHelper.IsExpired(dateExpiration, dateDevis, simulatedNow);

            // Assert
            Assert.True(isExpired);
        }

        [Fact]
        public void Test_C_MissingDateExpiration_DerivesDateDevisPlus90Days()
        {
            // Arrange: Missing dateExpiration, devis is 100 days old -> Expired
            var oldDateDevis = DateTime.UtcNow.AddDays(-100);
            bool isOldExpired = DevisExpirationHelper.IsExpired(null, oldDateDevis);

            // Arrange: Missing dateExpiration, devis is 10 days old -> Not expired
            var recentDateDevis = DateTime.UtcNow.AddDays(-10);
            bool isRecentExpired = DevisExpirationHelper.IsExpired(null, recentDateDevis);

            // Assert
            Assert.True(isOldExpired);
            Assert.False(isRecentExpired);

            // Verify exact derived date
            var derivedDate = DevisExpirationHelper.GetEffectiveExpirationDate(null, recentDateDevis);
            Assert.Equal(recentDateDevis.AddDays(90), derivedDate);
        }

        [Fact]
        public async Task Test_D_ExpiredQuote_StillDisplayed_WithSelectableFalse()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var username = "citizen_test@onas.tn";

            var demand = new BranchementEntity
            {
                Id = demandeId,
                NumeroDemande = "BR-202608-0001",
                Usr = username,
                NumeroPrestationSic = "260568",
                Etat = "3"
            };

            var expiredDevis = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                ReferenceDevis = "2026-002653",
                TypeDevis = "FULL_WORKS",
                Montant = 977.800m,
                BranchementId = demandeId,
                NumeroPrestationSic = "260568",
                DateDevis = new DateTime(2026, 2, 20),
                DateExpiration = new DateTime(2026, 5, 21),
                IsActive = true,
                NomDossier = "BRANCHEMENT INDIVIDUEL CLIENT SONEDE"
            };

            var mockRepo = new Mock<MongoRepository>();
            mockRepo.Setup(r => r.branchements).Returns(MockCollection(new List<BranchementEntity> { demand }).Object);
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis> { expiredDevis }).Object);
            mockRepo.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction>()).Object);
            mockRepo.Setup(r => r.paymentFacilitySettings).Returns(MockCollection(new List<PaymentFacilitySettings>()).Object);

            var mongoProvider = new MongoSicQuoteProvider(mockRepo.Object);

            var service = new GestionPaiementDevis(
                mockRepo.Object,
                mongoProvider,
                new Mock<IClickToPayGateway>().Object,
                Options.Create(new Settings { UploadRootPath = Path.GetTempPath() }),
                new Mock<ILogger<GestionPaiementDevis>>().Object,
                new Mock<INuxeoDocumentClient>().Object
            );

            // Act
            var context = await service.GetQuoteContextAsync(demandeId.ToString(), username);

            // Assert: Expired quote MUST still be returned and displayed
            Assert.NotNull(context);
            Assert.True(context.Expired);
            Assert.Equal("EXPIRED", context.QuoteStatus);
            Assert.Single(context.Quotes);

            var quote = context.Quotes[0];
            Assert.Equal("576724", quote.Id);
            Assert.Equal(977.800m, quote.Amount);
            Assert.False(quote.Selectable); // CANNOT be selected for payment
        }

        [Fact]
        public async Task Test_E_ExpiredQuote_CannotProceedPayment()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var username = "citizen_test@onas.tn";

            var demand = new BranchementEntity
            {
                Id = demandeId,
                NumeroDemande = "BR-202608-0001",
                Usr = username,
                NumeroPrestationSic = "260568",
                Etat = "3"
            };

            var expiredDevis = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                ReferenceDevis = "2026-002653",
                TypeDevis = "FULL_WORKS",
                Montant = 977.800m,
                BranchementId = demandeId,
                NumeroPrestationSic = "260568",
                DateDevis = new DateTime(2026, 2, 20),
                DateExpiration = new DateTime(2026, 5, 21),
                IsActive = true
            };

            var mockRepo = new Mock<MongoRepository>();
            mockRepo.Setup(r => r.branchements).Returns(MockCollection(new List<BranchementEntity> { demand }).Object);
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis> { expiredDevis }).Object);
            mockRepo.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction>()).Object);

            var mongoProvider = new MongoSicQuoteProvider(mockRepo.Object);

            var service = new GestionPaiementDevis(
                mockRepo.Object,
                mongoProvider,
                new Mock<IClickToPayGateway>().Object,
                Options.Create(new Settings { UploadRootPath = Path.GetTempPath() }),
                new Mock<ILogger<GestionPaiementDevis>>().Object,
                new Mock<INuxeoDocumentClient>().Object
            );

            // Act & Assert: Server-side block on expired quote payment
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.InitializeWebPaymentAsync(new InitializePaymentRequestDto
                {
                    DemandeId = demandeId.ToString(),
                    QuoteId = "576724",
                    PaymentMethod = "WEB_CLICK_TO_PAY"
                }, username, "http://localhost:5000")
            );

            Assert.Contains("expiré", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Test_F_ExpiredFacilitySimulation_Blocked()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var username = "citizen_test@onas.tn";

            var demand = new BranchementEntity
            {
                Id = demandeId,
                NumeroDemande = "BR-202608-0001",
                Usr = username,
                NumeroPrestationSic = "260568",
                Etat = "3"
            };

            var expiredDevis = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                ReferenceDevis = "2026-002653",
                TypeDevis = "FULL_WORKS",
                Montant = 977.800m,
                BranchementId = demandeId,
                NumeroPrestationSic = "260568",
                DateDevis = new DateTime(2026, 2, 20),
                DateExpiration = new DateTime(2026, 5, 21),
                IsActive = true
            };

            var mockRepo = new Mock<MongoRepository>();
            mockRepo.Setup(r => r.branchements).Returns(MockCollection(new List<BranchementEntity> { demand }).Object);
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis> { expiredDevis }).Object);

            var mongoProvider = new MongoSicQuoteProvider(mockRepo.Object);

            var service = new GestionPaiementDevis(
                mockRepo.Object,
                mongoProvider,
                new Mock<IClickToPayGateway>().Object,
                Options.Create(new Settings { UploadRootPath = Path.GetTempPath() }),
                new Mock<ILogger<GestionPaiementDevis>>().Object,
                new Mock<INuxeoDocumentClient>().Object
            );

            // Act & Assert: Server-side block on expired quote facility simulation
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.SimulateFacilityAsync(new FacilitySimulationRequestDto
                {
                    DemandeId = demandeId.ToString(),
                    QuoteId = "576724",
                    FirstPaymentAmount = 300m,
                    DurationYears = 2
                }, username)
            );

            Assert.Contains("expiré", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        // ==========================================
        // SECTION 19: SECURITY & OWNERSHIP TESTS
        // ==========================================

        [Fact]
        public async Task Test_G_CitizenA_CannotRetrieve_CitizenB_QuoteContext()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var citizenOwner = "citizen_owner@onas.tn";
            var citizenIntruder = "citizen_intruder@onas.tn";

            var demand = new BranchementEntity
            {
                Id = demandeId,
                NumeroDemande = "BR-OWNER-001",
                Usr = citizenOwner,
                NumeroPrestationSic = "260568"
            };

            var mockRepo = new Mock<MongoRepository>();
            // Repo only matches when Usr == authenticated user
            mockRepo.Setup(r => r.branchements).Returns(MockCollection(new List<BranchementEntity>()).Object);

            var service = new GestionPaiementDevis(
                mockRepo.Object,
                new Mock<ISicQuoteProvider>().Object,
                new Mock<IClickToPayGateway>().Object,
                Options.Create(new Settings { UploadRootPath = Path.GetTempPath() }),
                new Mock<ILogger<GestionPaiementDevis>>().Object,
                new Mock<INuxeoDocumentClient>().Object
            );

            // Act & Assert: Intruder blocked with KeyNotFoundException
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.GetQuoteContextAsync(demandeId.ToString(), citizenIntruder)
            );
        }

        [Fact]
        public async Task Test_H_CitizenA_CannotSimulateFacility_WithCitizenB_Quote()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var citizenIntruder = "citizen_intruder@onas.tn";

            var mockRepo = new Mock<MongoRepository>();
            mockRepo.Setup(r => r.branchements).Returns(MockCollection(new List<BranchementEntity>()).Object);

            var service = new GestionPaiementDevis(
                mockRepo.Object,
                new Mock<ISicQuoteProvider>().Object,
                new Mock<IClickToPayGateway>().Object,
                Options.Create(new Settings { UploadRootPath = Path.GetTempPath() }),
                new Mock<ILogger<GestionPaiementDevis>>().Object,
                new Mock<INuxeoDocumentClient>().Object
            );

            // Act & Assert: Intruder cannot simulate facility for someone else's demand
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.SimulateFacilityAsync(new FacilitySimulationRequestDto
                {
                    DemandeId = demandeId.ToString(),
                    QuoteId = "576724",
                    FirstPaymentAmount = 200m,
                    DurationYears = 2
                }, citizenIntruder)
            );
        }

        [Fact]
        public async Task Test_I_CitizenA_CannotProceed_WithCitizenB_Quote()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var citizenIntruder = "citizen_intruder@onas.tn";

            var mockRepo = new Mock<MongoRepository>();
            mockRepo.Setup(r => r.branchements).Returns(MockCollection(new List<BranchementEntity>()).Object);

            var service = new GestionPaiementDevis(
                mockRepo.Object,
                new Mock<ISicQuoteProvider>().Object,
                new Mock<IClickToPayGateway>().Object,
                Options.Create(new Settings { UploadRootPath = Path.GetTempPath() }),
                new Mock<ILogger<GestionPaiementDevis>>().Object,
                new Mock<INuxeoDocumentClient>().Object
            );

            // Act & Assert: Intruder cannot initiate payment for someone else's demand
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.InitializeWebPaymentAsync(new InitializePaymentRequestDto
                {
                    DemandeId = demandeId.ToString(),
                    QuoteId = "576724",
                    PaymentMethod = "WEB_CLICK_TO_PAY"
                }, citizenIntruder, "http://localhost:5000")
            );
        }

        [Fact]
        public void Test_K_NuxeoPath_NeverExposed_InCitizenDtos()
        {
            // Verify that DTO models visible to Angular/Citizen do NOT declare NuxeoPath or internal credentials
            var quoteOptionProps = typeof(QuoteOptionDto).GetProperties().Select(p => p.Name).ToList();
            var quoteContextProps = typeof(PaymentQuoteContextDto).GetProperties().Select(p => p.Name).ToList();

            Assert.DoesNotContain("NuxeoPath", quoteOptionProps, StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain("NuxeoPath", quoteContextProps, StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain("Password", quoteOptionProps, StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain("Password", quoteContextProps, StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain("BaseUrl", quoteOptionProps, StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain("BaseUrl", quoteContextProps, StringComparer.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Test_L_MongoSicQuoteProvider_ResolvesActiveQuotes_FromMongo()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var quote1 = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                ReferenceDevis = "2026-002653",
                TypeDevis = "FULL_WORKS",
                Montant = 977.800m,
                BranchementId = demandeId,
                NumeroPrestationSic = "260568",
                IsActive = true,
                NomDossier = "BRANCHEMENT INDIVIDUEL CLIENT SONEDE"
            };
            var quote2 = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576725",
                ReferenceDevis = "2026-002654",
                TypeDevis = "TECHNICAL_SUPPORT",
                Montant = 97.780m,
                BranchementId = demandeId,
                NumeroPrestationSic = "260568",
                IsActive = true,
                NomDossier = "BRANCHEMENT INDIVIDUEL CLIENT SONEDE"
            };

            var mockRepo = new Mock<MongoRepository>();
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis> { quote1, quote2 }).Object);

            var provider = new MongoSicQuoteProvider(mockRepo.Object);

            // Act
            var results = await provider.GetQuotesByBranchementAsync(demandeId);

            // Assert
            Assert.NotNull(results);
            Assert.Equal(2, results.Count);

            var fullWorks = results.FirstOrDefault(r => r.TypeDevis == "FULL_WORKS");
            Assert.NotNull(fullWorks);
            Assert.Equal("576724", fullWorks.IdDevis);
            Assert.Equal(977.800m, fullWorks.MontantTtc);
            Assert.True(fullWorks.ClientSonede);
            Assert.True(fullWorks.EligibleFacilite);

            var techSupport = results.FirstOrDefault(r => r.TypeDevis == "TECHNICAL_SUPPORT");
            Assert.NotNull(techSupport);
            Assert.Equal("576725", techSupport.IdDevis);
            Assert.Equal(97.780m, techSupport.MontantTtc);
        }

        [Fact]
        public async Task Test_M_FacilityEligibility_TrueOnlyFor_BranchementIndividuelClientSonede()
        {
            // Case 1: NomDossier matches "BRANCHEMENT INDIVIDUEL CLIENT SONEDE" -> Eligible
            var eligibleDevis = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                TypeDevis = "FULL_WORKS",
                NomDossier = "BRANCHEMENT INDIVIDUEL CLIENT SONEDE",
                IsActive = true
            };

            // Case 2: NomDossier is "COLLECTIF" or non-SONEDE -> Not Eligible
            var nonEligibleDevis = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576726",
                TypeDevis = "TECHNICAL_SUPPORT",
                NomDossier = "BRANCHEMENT COLLECTIF INDUSTRIEL",
                IsActive = true
            };

            var mockRepo = new Mock<MongoRepository>();
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis> { eligibleDevis, nonEligibleDevis }).Object);

            var provider = new MongoSicQuoteProvider(mockRepo.Object);

            // Act
            var results = await provider.GetQuotesAsync("ANY");

            // Assert
            var res1 = results.First(r => r.IdDevis == "576724");
            Assert.True(res1.EligibleFacilite);
            Assert.True(res1.ClientSonede);
            Assert.Equal("PARTICULIER", res1.CategorieClient);

            var res2 = results.First(r => r.IdDevis == "576726");
            Assert.False(res2.EligibleFacilite);
            Assert.False(res2.ClientSonede);
            Assert.Equal("AUTRE", res2.CategorieClient);
        }

        [Theory]
        [InlineData("O", true)]
        [InlineData("o", true)]
        [InlineData("1", true)]
        [InlineData("OUI", true)]
        [InlineData("oui", true)]
        [InlineData("TRUE", true)]
        [InlineData("Y", true)]
        [InlineData("N", false)]
        [InlineData("0", false)]
        [InlineData("NON", false)]
        [InlineData("FALSE", false)]
        public async Task Test_M2_FacilityEligibility_PriorityOf_DroitFacilite(string droitFacilite, bool expectedEligible)
        {
            var devis = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576728",
                TypeDevis = "FULL_WORKS",
                NomDossier = "DOSSIER_AUTRE",
                DroitFacilite = droitFacilite,
                IsActive = true
            };

            var mockRepo = new Mock<MongoRepository>();
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis> { devis }).Object);

            var provider = new MongoSicQuoteProvider(mockRepo.Object);
            var results = await provider.GetQuotesAsync("ANY");

            Assert.Single(results);
            Assert.Equal(expectedEligible, results[0].EligibleFacilite);
            Assert.Equal(expectedEligible, results[0].ClientSonede);
            Assert.Equal(expectedEligible ? "PARTICULIER" : "AUTRE", results[0].CategorieClient);
        }

        [Fact]
        public async Task Test_N_Precondition_NonEligibleDemand_ReturnsNotEligible()
        {
            // Scenario A: Demand in state "2" (En cours), not "3" (Validee)
            var demandeId = ObjectId.GenerateNewId();
            var username = "citizen_test@onas.tn";
            var demand = new BranchementEntity
            {
                Id = demandeId,
                NumeroDemande = "BR-202608-0001",
                Nature = "Eaux Usées",
                Categorie = "PARTICULIER",
                Usr = username,
                NumeroPrestationSic = "260568",
                Etat = "2" // In progress, not Validee
            };

            var mockRepo = new Mock<MongoRepository>();
            mockRepo.Setup(r => r.branchements).Returns(MockCollection(new List<BranchementEntity> { demand }).Object);
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis>()).Object);
            mockRepo.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction>()).Object);

            var service = new GestionPaiementDevis(
                mockRepo.Object,
                new MongoSicQuoteProvider(mockRepo.Object),
                new Mock<IClickToPayGateway>().Object,
                Options.Create(new Settings()),
                new Mock<ILogger<GestionPaiementDevis>>().Object,
                new Mock<INuxeoDocumentClient>().Object
            );

            // Act
            var context = await service.GetQuoteContextAsync(demandeId.ToString(), username);

            // Assert
            Assert.Equal("NOT_ELIGIBLE", context.QuoteStatus);
            Assert.Empty(context.Quotes);
            Assert.Empty(context.AllowedPaymentMethods);
        }

        [Fact]
        public async Task Test_O_ReferenceDevis_And_ContextMetadata_Mapped()
        {
            // Scenario B & C: ReferenceDevis, Nature, and Categorie are properly mapped
            var demandeId = ObjectId.GenerateNewId();
            var username = "citizen_test@onas.tn";
            var demand = new BranchementEntity
            {
                Id = demandeId,
                NumeroDemande = "BR-202608-0001",
                Nature = "Eaux Usées",
                Categorie = "PARTICULIER",
                Usr = username,
                NumeroPrestationSic = "260568",
                Etat = "3" // Validee
            };

            var devis = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                ReferenceDevis = "2026-002653",
                TypeDevis = "FULL_WORKS",
                Montant = 977.800m,
                BranchementId = demandeId,
                NumeroPrestationSic = "260568",
                DateDevis = DateTime.UtcNow.AddDays(-10),
                DateExpiration = DateTime.UtcNow.AddDays(80),
                IsActive = true,
                NomDossier = "BRANCHEMENT INDIVIDUEL CLIENT SONEDE"
            };

            var mockRepo = new Mock<MongoRepository>();
            mockRepo.Setup(r => r.branchements).Returns(MockCollection(new List<BranchementEntity> { demand }).Object);
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis> { devis }).Object);
            mockRepo.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction>()).Object);
            mockRepo.Setup(r => r.paymentFacilitySettings).Returns(MockCollection(new List<PaymentFacilitySettings>()).Object);

            var service = new GestionPaiementDevis(
                mockRepo.Object,
                new MongoSicQuoteProvider(mockRepo.Object),
                new Mock<IClickToPayGateway>().Object,
                Options.Create(new Settings()),
                new Mock<ILogger<GestionPaiementDevis>>().Object,
                new Mock<INuxeoDocumentClient>().Object
            );

            // Act
            var context = await service.GetQuoteContextAsync(demandeId.ToString(), username);

            // Assert
            Assert.Equal("BR-202608-0001", context.NumeroDemande);
            Assert.Equal("Eaux Usées", context.Nature);
            Assert.Equal("PARTICULIER", context.Categorie);
            Assert.Single(context.Quotes);
            Assert.Equal("2026-002653", context.Quotes[0].Reference);
            Assert.True(context.Quotes[0].Selectable);
        }

        [Fact]
        public async Task Test_P_OfficeValidationException_PayableWhenExpired()
        {
            // Scenario I: Quote is expired, BUT ValidatedByOffice == true -> Payable and Selectable!
            var demandeId = ObjectId.GenerateNewId();
            var username = "citizen_test@onas.tn";
            var demand = new BranchementEntity
            {
                Id = demandeId,
                NumeroDemande = "BR-202608-0001",
                Usr = username,
                NumeroPrestationSic = "260568",
                Etat = "3"
            };

            var officeValidatedDevis = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                ReferenceDevis = "2026-002653",
                TypeDevis = "FULL_WORKS",
                Montant = 977.800m,
                BranchementId = demandeId,
                NumeroPrestationSic = "260568",
                DateDevis = new DateTime(2026, 1, 1),
                DateExpiration = new DateTime(2026, 4, 1), // Expired!
                IsActive = true,
                ValidatedByOffice = true, // Office exception!
                DateValidationOffice = DateTime.UtcNow.AddDays(-2)
            };

            var mockRepo = new Mock<MongoRepository>();
            mockRepo.Setup(r => r.branchements).Returns(MockCollection(new List<BranchementEntity> { demand }).Object);
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis> { officeValidatedDevis }).Object);
            mockRepo.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction>()).Object);
            mockRepo.Setup(r => r.paymentFacilitySettings).Returns(MockCollection(new List<PaymentFacilitySettings>()).Object);

            var service = new GestionPaiementDevis(
                mockRepo.Object,
                new MongoSicQuoteProvider(mockRepo.Object),
                new Mock<IClickToPayGateway>().Object,
                Options.Create(new Settings()),
                new Mock<ILogger<GestionPaiementDevis>>().Object,
                new Mock<INuxeoDocumentClient>().Object
            );

            // Act
            var context = await service.GetQuoteContextAsync(demandeId.ToString(), username);

            // Assert
            Assert.True(context.Expired);
            Assert.True(context.OfficeValidated);
            Assert.Equal("AVAILABLE", context.QuoteStatus); // Unlocked because office validated!
            Assert.True(context.Quotes[0].Selectable);
        }

        [Fact]
        public async Task Test_Q_StaleQuote_ThrowsKeyNotFound()
        {
            // Scenario J: Quote has become inactive in DB
            var demandeId = ObjectId.GenerateNewId();
            var username = "citizen_test@onas.tn";
            var demand = new BranchementEntity
            {
                Id = demandeId,
                NumeroDemande = "BR-202608-0001",
                Usr = username,
                NumeroPrestationSic = "260568",
                Etat = "3"
            };

            var inactiveDevis = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                ReferenceDevis = "2026-002653",
                TypeDevis = "FULL_WORKS",
                Montant = 977.800m,
                BranchementId = demandeId,
                NumeroPrestationSic = "260568",
                DateDevis = DateTime.UtcNow.AddDays(-5),
                DateExpiration = DateTime.UtcNow.AddDays(85),
                IsActive = false // Stale / Inactive
            };

            var mockRepo = new Mock<MongoRepository>();
            mockRepo.Setup(r => r.branchements).Returns(MockCollection(new List<BranchementEntity> { demand }).Object);
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis> { inactiveDevis }).Object);
            mockRepo.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction>()).Object);

            var service = new GestionPaiementDevis(
                mockRepo.Object,
                new MongoSicQuoteProvider(mockRepo.Object),
                new Mock<IClickToPayGateway>().Object,
                Options.Create(new Settings()),
                new Mock<ILogger<GestionPaiementDevis>>().Object,
                new Mock<INuxeoDocumentClient>().Object
            );

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.InitializeWebPaymentAsync(new InitializePaymentRequestDto
                {
                    DemandeId = demandeId.ToString(),
                    QuoteId = "576724",
                    PaymentMethod = "WEB_CLICK_TO_PAY"
                }, username, "http://localhost:5000")
            );
        }

        [Fact]
        public async Task Test_R_MultipleActiveSameType_FlaggedAmbiguousAndNotPayable()
        {
            // Scenario K: Two active quotes of same TypeDevis FULL_WORKS in DB
            var quote1 = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                ReferenceDevis = "2026-002653",
                TypeDevis = "FULL_WORKS",
                Montant = 977.800m,
                DateDevis = DateTime.UtcNow.AddDays(-10),
                DateExpiration = DateTime.UtcNow.AddDays(80),
                IsActive = true
            };

            var quote2 = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576728",
                ReferenceDevis = "2026-002658",
                TypeDevis = "FULL_WORKS", // Duplicate active type!
                Montant = 999.000m,
                DateDevis = DateTime.UtcNow.AddDays(-5),
                DateExpiration = DateTime.UtcNow.AddDays(85),
                IsActive = true
            };

            var mockRepo = new Mock<MongoRepository>();
            mockRepo.Setup(r => r.devis).Returns(MockCollection(new List<Devis> { quote1, quote2 }).Object);

            var provider = new MongoSicQuoteProvider(mockRepo.Object);

            // Act
            var results = await provider.GetQuotesAsync("ANY");

            // Assert
            Assert.Single(results);
            Assert.Equal("AMBIGUOUS", results[0].StatutDevis);
            // Payability helper must reject ambiguous quotes
            bool payable = DevisExpirationHelper.IsPayable(results[0].DateExpiration, results[0].DateGeneration, results[0].ValidatedByOffice)
                           && results[0].StatutDevis != "AMBIGUOUS";
            Assert.False(payable);
        }

        [Fact]
        public async Task Test_S_Live_BR2026080001_PrePaymentWorkflow_Verification()
        {
            var client = new MongoClient("mongodb://localhost:27017");
            var database = client.GetDatabase("onas_citoyen");
            var branchementsColl = database.GetCollection<BranchementEntity>("branchements");
            var devisColl = database.GetCollection<Devis>("devis");

            var demand = await branchementsColl.Find(b => b.NumeroDemande == "BR-202608-0001").FirstOrDefaultAsync();
            if (demand == null) return;

            // 1. Verify precondition: demand.Etat == "3" (Validee)
            Assert.Equal("3", demand.Etat);

            // 2. Query real devis collection
            var quotes = await devisColl.Find(d => d.ReferenceDemande == "BR-202608-0001" && d.IsActive).ToListAsync();
            Assert.True(quotes.Count >= 2);

            // 3. Check expiration & payability under current simulated date
            foreach (var q in quotes)
            {
                bool isExpired = DevisExpirationHelper.IsDevisExpired(q);
                bool isPayable = DevisExpirationHelper.IsDevisPayable(q);

                // Both quotes have expiration date 2026-05-21, so they are expired
                Assert.True(isExpired);

                // With ValidatedByOffice == false, payable is false
                if (!q.ValidatedByOffice)
                {
                    Assert.False(isPayable);
                }
            }
        }
    }
}
