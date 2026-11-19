using ObjetMetier.Branchement;
using ObjetMetier.PaiementDevis;
using IGestionMetier.PaiementDevis;
using GestionMetier.PaiementDevis;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GestionMetier;
using IGestionMetier;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;
using Xunit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using PortailWebApi.Controllers.PaiementDevis;

namespace PortailWebApi.Tests
{
    using Branchement = ObjetMetier.Branchement.Branchement;
    public class PaymentDevisServiceTests
    {
        private readonly Mock<MongoRepository> _mockRepository;
        private readonly Mock<ISicQuoteProvider> _mockSicQuoteProvider;
        private readonly Mock<IClickToPayGateway> _mockClickToPayGateway;
        private readonly Mock<ILogger<GestionPaiementDevis>> _mockLogger;
        private readonly Mock<IGestionGmfFacilitePaiement> _mockGmfFacilitePaiement;
        private readonly IOptions<Settings> _settingsOptions;

        public PaymentDevisServiceTests()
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
            _mockGmfFacilitePaiement = new Mock<IGestionGmfFacilitePaiement>();

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement>()).Object);
            _mockRepository.Setup(r => r.devis).Returns(MockCollection(new List<Devis>()).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction>()).Object);
            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<ObjetMetier.Communication.CommunicationThread>()).Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(new List<ObjetMetier.Notifications.Notification>()).Object);
            _mockRepository.Setup(r => r.adminTraces).Returns(MockCollection(new List<AdminTrace>()).Object);
            _mockRepository.Setup(r => r.paymentFacilitySettings).Returns(MockCollection(new List<PaymentFacilitySettings>()).Object);
        }

        private GestionPaiementDevis CreatePaymentDevisService(IGestionGmfFacilitePaiement gmfFacilite = null)
        {
            return new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object,
                null,
                null,
                gmfFacilite ?? _mockGmfFacilitePaiement.Object
            );
        }

        [Fact]
        public async Task TestGetQuoteContext_EligibleForFacility()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-TEST-001",
                Usr = username,
                Etat = "3", // Validated
                NumeroPrestationSic = "PAY-FACILITY-001",
                Categorie = "PARTICULIER"
            };

            var mockBranchementCollection = MockCollection(new List<Branchement> { demand });
            _mockRepository.Setup(r => r.branchements).Returns(mockBranchementCollection.Object);

            var mockTxCollection = MockCollection(new List<PaymentTransaction>());
            _mockRepository.Setup(r => r.paymentTransactions).Returns(mockTxCollection.Object);

            var settings = new PaymentFacilitySettings
            {
                IsEnabled = true,
                InterestRate = 0.05m,
                MinimumFirstPaymentAmount = 400m,
                MinimumFirstPaymentPercentage = 10m,
                MinimumDurationYears = 2,
                MaximumDurationYears = 5,
                InstallmentsPerYear = 4
            };
            var mockSettingsCollection = MockCollection(new List<PaymentFacilitySettings> { settings });
            _mockRepository.Setup(r => r.paymentFacilitySettings).Returns(mockSettingsCollection.Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PAY-FACILITY-001",
                    NumeroDemande = "BR-TEST-001",
                    IdDevis = "Q-001",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 2000.000m,
                    DateExpiration = DateTime.UtcNow.AddDays(30),
                    ValidatedByOffice = false,
                    ClientSonede = true,
                    EligibleFacilite = true,
                    CategorieClient = "PARTICULIER"
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-FACILITY-001", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            // Act
            var result = await service.GetQuoteContextAsync(demandeIdStr, username);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.FacilityEligible);
            Assert.Contains("FACILITY", result.AllowedPaymentMethods);
            Assert.Contains("WEB_CLICK_TO_PAY", result.AllowedPaymentMethods);
        }

        [Fact]
        public async Task TestSimulateFacility_FirstPaymentZero_Accepted()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-TEST-001",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PAY-FACILITY-001"
            };
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PAY-FACILITY-001",
                    IdDevis = "Q-001",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 2000.000m,
                    DateExpiration = DateTime.UtcNow.AddDays(30)
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-FACILITY-001", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            _mockGmfFacilitePaiement.Setup(p => p.CalculerAmortissementAsync(2000.000m, 0m, 3, It.IsAny<CancellationToken>()))
                                    .ReturnsAsync(new GmfCalculAmortissementResult
                                    {
                                        MontantFacture = 2000.000m,
                                        MontantPremierVersement = 0m,
                                        NombreAnnees = 3,
                                        MontantCredit = 2000.000m,
                                        MontantCapital = 2000.000m,
                                        MontantInteret = 240.000m,
                                        NombreEcheances = 12
                                    });

            var service = CreatePaymentDevisService();
            var req = new FacilitySimulationRequestDto
            {
                DemandeId = demandeIdStr,
                QuoteId = "Q-001",
                FirstPaymentAmount = 0m, // 0 DT accepted
                DurationYears = 3
            };

            // Act
            var result = await service.SimulateFacilityAsync(req, username);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Valid);
            Assert.Empty(result.ValidationMessages);
            Assert.Equal(0m, result.FirstPaymentAmount);
            Assert.Equal(2000.000m, result.CreditAmount);
            Assert.Equal(2000.000m, result.CapitalAmount);
            Assert.Equal(240.000m, result.InterestAmount);
            Assert.Equal(12, result.InstallmentCount);
            Assert.Equal(3, result.DurationYears);
            _mockGmfFacilitePaiement.Verify(p => p.CalculerAmortissementAsync(2000.000m, 0m, 3, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task TestSimulateFacility_FirstPaymentEqualsQuoteAmount_Accepted()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-TEST-002",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PAY-FACILITY-002"
            };
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PAY-FACILITY-002",
                    IdDevis = "Q-002",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 1500.000m,
                    DateExpiration = DateTime.UtcNow.AddDays(30)
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-FACILITY-002", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            _mockGmfFacilitePaiement.Setup(p => p.CalculerAmortissementAsync(1500.000m, 1500.000m, 1, It.IsAny<CancellationToken>()))
                                    .ReturnsAsync(new GmfCalculAmortissementResult
                                    {
                                        MontantFacture = 1500.000m,
                                        MontantPremierVersement = 1500.000m,
                                        NombreAnnees = 1,
                                        MontantCredit = 0m,
                                        MontantCapital = 0m,
                                        MontantInteret = 0m,
                                        NombreEcheances = 0
                                    });

            var service = CreatePaymentDevisService();
            var req = new FacilitySimulationRequestDto
            {
                DemandeId = demandeIdStr,
                QuoteId = "Q-002",
                FirstPaymentAmount = 1500.000m, // Exactly equal to quote amount
                DurationYears = 1
            };

            // Act
            var result = await service.SimulateFacilityAsync(req, username);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Valid);
            Assert.Empty(result.ValidationMessages);
            Assert.Equal(1500.000m, result.FirstPaymentAmount);
            Assert.Equal(0m, result.CreditAmount);
        }

        [Fact]
        public async Task TestSimulateFacility_FirstPaymentGreaterThanQuoteAmount_Rejected()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-TEST-003",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PAY-FACILITY-003"
            };
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PAY-FACILITY-003",
                    IdDevis = "Q-003",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 1000.000m,
                    DateExpiration = DateTime.UtcNow.AddDays(30)
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-FACILITY-003", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            var service = CreatePaymentDevisService();
            var req = new FacilitySimulationRequestDto
            {
                DemandeId = demandeIdStr,
                QuoteId = "Q-003",
                FirstPaymentAmount = 1200.000m, // > 1000.000m
                DurationYears = 2
            };

            // Act
            var result = await service.SimulateFacilityAsync(req, username);

            // Assert
            Assert.NotNull(result);
            Assert.False(result.Valid);
            Assert.Contains(result.ValidationMessages, m => m.Contains("ne peut pas être supérieur au montant total"));
            _mockGmfFacilitePaiement.Verify(p => p.CalculerAmortissementAsync(It.IsAny<decimal>(), It.IsAny<decimal>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task TestSimulateFacility_FirstPaymentNegative_Rejected()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-TEST-004",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PAY-FACILITY-004"
            };
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PAY-FACILITY-004",
                    IdDevis = "Q-004",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 1000.000m,
                    DateExpiration = DateTime.UtcNow.AddDays(30)
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-FACILITY-004", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            var service = CreatePaymentDevisService();
            var req = new FacilitySimulationRequestDto
            {
                DemandeId = demandeIdStr,
                QuoteId = "Q-004",
                FirstPaymentAmount = -10.000m, // Negative amount
                DurationYears = 2
            };

            // Act
            var result = await service.SimulateFacilityAsync(req, username);

            // Assert
            Assert.NotNull(result);
            Assert.False(result.Valid);
            Assert.Contains(result.ValidationMessages, m => m.Contains("ne peut pas être négatif"));
            _mockGmfFacilitePaiement.Verify(p => p.CalculerAmortissementAsync(It.IsAny<decimal>(), It.IsAny<decimal>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task TestSimulateFacility_DurationYears_Minimum1_Accepted()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-TEST-005",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PAY-FACILITY-005"
            };
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PAY-FACILITY-005",
                    IdDevis = "Q-005",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 1000.000m,
                    DateExpiration = DateTime.UtcNow.AddDays(30)
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-FACILITY-005", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            _mockGmfFacilitePaiement.Setup(p => p.CalculerAmortissementAsync(1000.000m, 200.000m, 1, It.IsAny<CancellationToken>()))
                                    .ReturnsAsync(new GmfCalculAmortissementResult
                                    {
                                        MontantFacture = 1000.000m,
                                        MontantPremierVersement = 200.000m,
                                        NombreAnnees = 1,
                                        MontantCredit = 800.000m,
                                        MontantCapital = 800.000m,
                                        MontantInteret = 40.000m,
                                        NombreEcheances = 4
                                    });

            var service = CreatePaymentDevisService();
            var req = new FacilitySimulationRequestDto
            {
                DemandeId = demandeIdStr,
                QuoteId = "Q-005",
                FirstPaymentAmount = 200.000m,
                DurationYears = 1 // Min boundary
            };

            // Act
            var result = await service.SimulateFacilityAsync(req, username);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Valid);
            Assert.Equal(1, result.DurationYears);
            _mockGmfFacilitePaiement.Verify(p => p.CalculerAmortissementAsync(1000.000m, 200.000m, 1, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task TestSimulateFacility_DurationYears_Maximum8_Accepted()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-TEST-006",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PAY-FACILITY-006"
            };
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PAY-FACILITY-006",
                    IdDevis = "Q-006",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 3000.000m,
                    DateExpiration = DateTime.UtcNow.AddDays(30)
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-FACILITY-006", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            _mockGmfFacilitePaiement.Setup(p => p.CalculerAmortissementAsync(3000.000m, 500.000m, 8, It.IsAny<CancellationToken>()))
                                    .ReturnsAsync(new GmfCalculAmortissementResult
                                    {
                                        MontantFacture = 3000.000m,
                                        MontantPremierVersement = 500.000m,
                                        NombreAnnees = 8,
                                        MontantCredit = 2500.000m,
                                        MontantCapital = 2500.000m,
                                        MontantInteret = 600.000m,
                                        NombreEcheances = 32
                                    });

            var service = CreatePaymentDevisService();
            var req = new FacilitySimulationRequestDto
            {
                DemandeId = demandeIdStr,
                QuoteId = "Q-006",
                FirstPaymentAmount = 500.000m,
                DurationYears = 8 // Max boundary
            };

            // Act
            var result = await service.SimulateFacilityAsync(req, username);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Valid);
            Assert.Equal(8, result.DurationYears);
            _mockGmfFacilitePaiement.Verify(p => p.CalculerAmortissementAsync(3000.000m, 500.000m, 8, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task TestSimulateFacility_DurationYears_Zero_Rejected()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-TEST-007",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PAY-FACILITY-007"
            };
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PAY-FACILITY-007",
                    IdDevis = "Q-007",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 1000.000m,
                    DateExpiration = DateTime.UtcNow.AddDays(30)
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-FACILITY-007", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            var service = CreatePaymentDevisService();
            var req = new FacilitySimulationRequestDto
            {
                DemandeId = demandeIdStr,
                QuoteId = "Q-007",
                FirstPaymentAmount = 200.000m,
                DurationYears = 0 // Below min 1
            };

            // Act
            var result = await service.SimulateFacilityAsync(req, username);

            // Assert
            Assert.NotNull(result);
            Assert.False(result.Valid);
            Assert.Contains(result.ValidationMessages, m => m.Contains("entre 1 et 8 ans"));
            _mockGmfFacilitePaiement.Verify(p => p.CalculerAmortissementAsync(It.IsAny<decimal>(), It.IsAny<decimal>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task TestSimulateFacility_DurationYears_Nine_Rejected()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-TEST-008",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PAY-FACILITY-008"
            };
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PAY-FACILITY-008",
                    IdDevis = "Q-008",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 1000.000m,
                    DateExpiration = DateTime.UtcNow.AddDays(30)
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-FACILITY-008", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            var service = CreatePaymentDevisService();
            var req = new FacilitySimulationRequestDto
            {
                DemandeId = demandeIdStr,
                QuoteId = "Q-008",
                FirstPaymentAmount = 200.000m,
                DurationYears = 9 // Above max 8
            };

            // Act
            var result = await service.SimulateFacilityAsync(req, username);

            // Assert
            Assert.NotNull(result);
            Assert.False(result.Valid);
            Assert.Contains(result.ValidationMessages, m => m.Contains("entre 1 et 8 ans"));
            _mockGmfFacilitePaiement.Verify(p => p.CalculerAmortissementAsync(It.IsAny<decimal>(), It.IsAny<decimal>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public void TestSimulateFacility_DurationYears_DecimalInput_RejectedByJsonDeserializer()
        {
            // Assert that DurationYears is typed as int
            var prop = typeof(FacilitySimulationRequestDto).GetProperty(nameof(FacilitySimulationRequestDto.DurationYears));
            Assert.NotNull(prop);
            Assert.Equal(typeof(int), prop.PropertyType);

            // Assert that deserializing a decimal into int via System.Text.Json throws a JsonException
            var jsonWithDecimal = "{\"demandeId\":\"123\",\"quoteId\":\"Q-001\",\"firstPaymentAmount\":100.0,\"durationYears\":2.5}";
            Assert.Throws<System.Text.Json.JsonException>(() =>
                System.Text.Json.JsonSerializer.Deserialize<FacilitySimulationRequestDto>(
                    jsonWithDecimal,
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                )
            );
        }

        [Fact]
        public async Task TestSimulateFacility_ResultMatchesExactSicMock_NoNetInterestFormulaApplied()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-TEST-009",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PAY-FACILITY-009"
            };
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            // Total amount = 2000 DT, First Payment = 400 DT, Duration = 2 years
            // Old C# formula calculated:
            // creditAmount = 1600 DT
            // installmentCount = (2 * 4) - 1 = 7
            // interestAmount = 1600 * 0.05 * 2 = 160 DT
            // installmentAmount = (1600 + 160) / 7 = 251.429 DT
            //
            // SIC procedure returns custom authoritative values distinct from the old formula:
            var sicResult = new GmfCalculAmortissementResult
            {
                MontantFacture = 2000.000m,
                MontantPremierVersement = 400.000m,
                NombreAnnees = 2,
                MontantCredit = 1600.000m,
                MontantCapital = 1550.000m, // Intentionally distinct from creditAmount (1600)
                MontantInteret = 185.350m,  // Intentionally distinct from old 160 DT
                NombreEcheances = 8         // Intentionally distinct from old 7
            };

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PAY-FACILITY-009",
                    IdDevis = "Q-009",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 2000.000m,
                    DateExpiration = DateTime.UtcNow.AddDays(30)
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-FACILITY-009", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            _mockGmfFacilitePaiement.Setup(p => p.CalculerAmortissementAsync(2000.000m, 400.000m, 2, It.IsAny<CancellationToken>()))
                                    .ReturnsAsync(sicResult);

            var service = CreatePaymentDevisService();
            var req = new FacilitySimulationRequestDto
            {
                DemandeId = demandeIdStr,
                QuoteId = "Q-009",
                FirstPaymentAmount = 400.000m,
                DurationYears = 2
            };

            // Act
            var result = await service.SimulateFacilityAsync(req, username);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Valid);

            // Check exact mapping from SIC result (and divergence from old C# formulas)
            Assert.Equal(1600.000m, result.CreditAmount);
            Assert.Equal(1550.000m, result.CapitalAmount);      // Exactly 1550, NOT 1600
            Assert.NotEqual(1600.000m, result.CapitalAmount);
            Assert.Equal(185.350m, result.InterestAmount);       // Exactly 185.350, NOT 160.000
            Assert.NotEqual(160.000m, result.InterestAmount);
            Assert.Equal(8, result.InstallmentCount);            // Exactly 8, NOT 7
            Assert.NotEqual(7, result.InstallmentCount);
            Assert.Null(result.InterestRate);                    // No fake rate invented
            Assert.Equal(1735.350m, result.InstallmentAmount);   // CapitalAmount (1550) + InterestAmount (185.350)
            Assert.Empty(result.QuarterlyDetails);               // No unconfirmed quarterly details generated
        }

        [Fact]
        public async Task TestSimulateFacility_SicProviderThrows_ReturnsCleanBusinessError()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-TEST-010",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PAY-FACILITY-010"
            };
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PAY-FACILITY-010",
                    IdDevis = "Q-010",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 1000.000m,
                    DateExpiration = DateTime.UtcNow.AddDays(30)
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-FACILITY-010", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            _mockGmfFacilitePaiement.Setup(p => p.CalculerAmortissementAsync(It.IsAny<decimal>(), It.IsAny<decimal>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                                    .ThrowsAsync(new InvalidOperationException("Le calcul de la facilité de paiement est temporairement indisponible."));

            var service = CreatePaymentDevisService();
            var req = new FacilitySimulationRequestDto
            {
                DemandeId = demandeIdStr,
                QuoteId = "Q-010",
                FirstPaymentAmount = 200.000m,
                DurationYears = 2
            };

            // Act
            var result = await service.SimulateFacilityAsync(req, username);

            // Assert
            Assert.NotNull(result);
            Assert.False(result.Valid);
            Assert.Contains(result.ValidationMessages, m => m.Contains("indisponible"));
        }

        [Fact]
        public async Task TestSimulateFacility_InstallmentAmount_OfficialSicComponentsCalculation()
        {
            // Arrange: Exact scenario from ONAS business specifications
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-OFFICIAL-001",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PAY-OFFICIAL-001"
            };
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            decimal montantFacture = 1582.625m;
            decimal premierVersement = 300.000m;
            int nbrAnnee = 8;

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PAY-OFFICIAL-001",
                    IdDevis = "Q-OFFICIAL-001",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = montantFacture,
                    DateExpiration = DateTime.UtcNow.AddDays(30)
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-OFFICIAL-001", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            var sicResult = new GmfCalculAmortissementResult
            {
                MontantFacture = montantFacture,
                MontantPremierVersement = premierVersement,
                NombreAnnees = nbrAnnee,
                MontantCredit = 1282.625m,
                MontantCapital = 41.375m,
                MontantInteret = 11.585m,
                NombreEcheances = 31
            };

            _mockGmfFacilitePaiement.Setup(p => p.CalculerAmortissementAsync(montantFacture, premierVersement, nbrAnnee, It.IsAny<CancellationToken>()))
                                    .ReturnsAsync(sicResult);

            var service = CreatePaymentDevisService();
            var req = new FacilitySimulationRequestDto
            {
                DemandeId = demandeIdStr,
                QuoteId = "Q-OFFICIAL-001",
                FirstPaymentAmount = premierVersement,
                DurationYears = nbrAnnee
            };

            // Act
            var result = await service.SimulateFacilityAsync(req, username);

            // Assert: Vérification stricte des sorties SIC et du montant de l'échéance composé
            Assert.NotNull(result);
            Assert.True(result.Valid);
            Assert.Equal(1282.625m, result.CreditAmount);
            Assert.Equal(41.375m, result.CapitalAmount);
            Assert.Equal(11.585m, result.InterestAmount);
            Assert.Equal(31, result.InstallmentCount);

            // Vérification explicite : 41.375m + 11.585m == 52.960m
            decimal expectedInstallmentAmount = 41.375m + 11.585m;
            Assert.Equal(52.960m, expectedInstallmentAmount);
            Assert.Equal(52.960m, result.InstallmentAmount);

            // Confirmer qu'AUCUNE division par NombreEcheances n'est effectuée
            decimal dividedAmount = (41.375m + 11.585m) / 31m;
            Assert.NotEqual(dividedAmount, result.InstallmentAmount);

            // QuarterlyDetails reste vide (pas de génération artificielle)
            Assert.Empty(result.QuarterlyDetails);
        }

        [Fact]
        public async Task TestSimulateFacility_SicReturnsNegativeValue_ValidationFails()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-INVALID-SIC-001",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PAY-INVALID-SIC-001"
            };
            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PAY-INVALID-SIC-001",
                    IdDevis = "Q-001",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 1000m,
                    DateExpiration = DateTime.UtcNow.AddDays(30)
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-INVALID-SIC-001", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            _mockGmfFacilitePaiement.Setup(p => p.CalculerAmortissementAsync(It.IsAny<decimal>(), It.IsAny<decimal>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                                    .ReturnsAsync(new GmfCalculAmortissementResult
                                    {
                                        MontantFacture = 1000m,
                                        MontantPremierVersement = 200m,
                                        NombreAnnees = 2,
                                        MontantCredit = 800m,
                                        MontantCapital = -10m, // Invalide
                                        MontantInteret = 50m,
                                        NombreEcheances = 8
                                    });

            var service = CreatePaymentDevisService();
            var req = new FacilitySimulationRequestDto
            {
                DemandeId = demandeIdStr,
                QuoteId = "Q-001",
                FirstPaymentAmount = 200m,
                DurationYears = 2
            };

            // Act
            var result = await service.SimulateFacilityAsync(req, username);

            // Assert
            Assert.NotNull(result);
            Assert.False(result.Valid);
            Assert.Contains(result.ValidationMessages, m => m.Contains("invalides"));
        }

        [Fact]
        public async Task TestGetQuoteContext_ExpiredQuote_NotOfficeValidated_DeactivatesPayment()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-TEST-001",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PAY-EXPIRED-001"
            };

            var mockBranchementCollection = MockCollection(new List<Branchement> { demand });
            _mockRepository.Setup(r => r.branchements).Returns(mockBranchementCollection.Object);

            var mockTxCollection = MockCollection(new List<PaymentTransaction>());
            _mockRepository.Setup(r => r.paymentTransactions).Returns(mockTxCollection.Object);

            var settings = new PaymentFacilitySettings { IsEnabled = true };
            var mockSettingsCollection = MockCollection(new List<PaymentFacilitySettings> { settings });
            _mockRepository.Setup(r => r.paymentFacilitySettings).Returns(mockSettingsCollection.Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PAY-EXPIRED-001",
                    IdDevis = "Q-001",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 1000m,
                    DateExpiration = DateTime.UtcNow.AddDays(-5), // Expired 5 days ago
                    ValidatedByOffice = false
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-EXPIRED-001", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            // Act
            var result = await service.GetQuoteContextAsync(demandeIdStr, username);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Expired);
            Assert.Equal("EXPIRED", result.QuoteStatus);
            Assert.Empty(result.AllowedPaymentMethods);
        }

        [Fact]
        public async Task TestExpiredDevis_ValidatedByOffice_BecomesPayable()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var demandeIdStr = demandeId.ToString();
            var username = "citizen_office_valid";

            var branchement = new Branchement
            {
                Id = demandeId,
                NumeroDemande = "BR-OFFICE-001",
                NumeroPrestationSic = "PAY-OFFICE-001",
                Usr = username,
                Etat = BranchementEtats.Validee,
                Nature = "SIMPLE_BRANCHEMENT",
                Categorie = "PARTICULIER"
            };

            var branchementsCollection = MockCollection(new List<Branchement> { branchement });
            _mockRepository.Setup(r => r.branchements).Returns(branchementsCollection.Object);

            var mockTxCollection = MockCollection(new List<PaymentTransaction>());
            _mockRepository.Setup(r => r.paymentTransactions).Returns(mockTxCollection.Object);

            var facilitySettings = new PaymentFacilitySettings { IsEnabled = true };
            var mockSettingsCollection = MockCollection(new List<PaymentFacilitySettings> { facilitySettings });
            _mockRepository.Setup(r => r.paymentFacilitySettings).Returns(mockSettingsCollection.Object);

            var validationDate = DateTime.UtcNow.AddHours(-1);
            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    IdDevis = "Q-OFFICE-001",
                    ReferenceDevis = "REF-OFFICE-001",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 977.800m,
                    DateGeneration = DateTime.UtcNow.AddDays(-100),
                    DateExpiration = DateTime.UtcNow.AddDays(-10),
                    PdfReference = "/nuxeo/doc.pdf",
                    ValidatedByOffice = true,
                    DateValidationOffice = validationDate,
                    ClientSonede = true,
                    EligibleFacilite = true,
                    StatutDevis = "ACTIF"
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demandeId, It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesAsync("PAY-OFFICE-001", It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            // Act
            var result = await service.GetQuoteContextAsync(demandeIdStr, username);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Expired);
            Assert.True(result.OfficeValidated);
            Assert.Equal("AVAILABLE", result.QuoteStatus);
            Assert.Single(result.Quotes);
            Assert.True(result.Quotes[0].Selectable);
            Assert.True(result.Quotes[0].OfficeValidated);
            Assert.NotEmpty(result.AllowedPaymentMethods);
        }

        [Fact]
        public async Task Test_UploadPaymentProof_BindsFullWorksQuoteId_CcpTransfer()
        {
            // Arrange
            var demandId = ObjectId.GenerateNewId();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "BR-TEST-001",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-001"
            };

            var quotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    IdDevis = "576724",
                    NumeroPrestation = "PRES-001",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 977.800m,
                    DateGeneration = DateTime.UtcNow.AddDays(-10),
                    DateExpiration = DateTime.UtcNow.AddDays(80)
                }
            };

            var txList = new List<PaymentTransaction>();
            var demandList = new List<Branchement> { demand };

            var mockTxCol = MockCollection(txList);
            mockTxCol.Setup(c => c.InsertOneAsync(It.IsAny<PaymentTransaction>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
                     .Callback<PaymentTransaction, InsertOneOptions, CancellationToken>((t, _, _) => txList.Add(t))
                     .Returns(Task.CompletedTask);

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(demandList).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(mockTxCol.Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(new List<ObjetMetier.Notifications.Notification>()).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(quotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3, 4 });

            // Act
            var tx = await service.UploadPaymentProofAsync(
                demand.IdString,
                "CcpTransfer",
                "CCP-REF-999",
                "proof.pdf",
                stream,
                "application/pdf",
                4,
                username,
                "576724"
            );

            // Assert
            Assert.NotNull(tx);
            Assert.Equal("576724", tx.QuoteId);
            Assert.Equal(QuoteType.FullWorks, tx.QuoteType);
            Assert.Equal(977.800m, tx.QuoteAmount);
            Assert.Equal(PaymentMethod.CcpTransfer, tx.PaymentMethod);
            Assert.Equal(PaymentStatus.Succeeded, tx.Status);
            Assert.Equal(BranchementEtats.PaiementConfirme, demand.Etat);
            Assert.Equal(BranchementPaymentStatuses.Paye, demand.StatutPaiement);
            Assert.Equal("CCP-REF-999", tx.ExternalTransactionId);
        }

        [Fact]
        public async Task Test_UploadPaymentProof_BindsTechnicalSupportQuoteId_BankTransfer()
        {
            // Arrange
            var demandId = ObjectId.GenerateNewId();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "BR-TEST-002",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-002"
            };

            var quotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    IdDevis = "576724",
                    NumeroPrestation = "PRES-002",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 977.800m,
                    DateGeneration = DateTime.UtcNow.AddDays(-10),
                    DateExpiration = DateTime.UtcNow.AddDays(80)
                },
                new SicQuoteContextResult
                {
                    IdDevis = "576725",
                    NumeroPrestation = "PRES-002",
                    TypeDevis = "TECHNICAL_SUPPORT",
                    MontantTtc = 450.000m,
                    DateGeneration = DateTime.UtcNow.AddDays(-10),
                    DateExpiration = DateTime.UtcNow.AddDays(80)
                }
            };

            var txList = new List<PaymentTransaction>();
            var demandList = new List<Branchement> { demand };

            var mockTxCol = MockCollection(txList);
            mockTxCol.Setup(c => c.InsertOneAsync(It.IsAny<PaymentTransaction>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
                     .Callback<PaymentTransaction, InsertOneOptions, CancellationToken>((t, _, _) => txList.Add(t))
                     .Returns(Task.CompletedTask);

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(demandList).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(mockTxCol.Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(new List<ObjetMetier.Notifications.Notification>()).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(quotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3, 4 });

            // Act
            var tx = await service.UploadPaymentProofAsync(
                demand.IdString,
                "BankTransfer",
                "VIR-REF-888",
                "proof_bank.png",
                stream,
                "image/png",
                4,
                username,
                "576725"
            );

            // Assert
            Assert.NotNull(tx);
            Assert.Equal("576725", tx.QuoteId);
            Assert.Equal(QuoteType.TechnicalSupport, tx.QuoteType);
            Assert.Equal(450.000m, tx.QuoteAmount);
            Assert.Equal(PaymentMethod.BankTransfer, tx.PaymentMethod);
            Assert.Equal(PaymentStatus.Succeeded, tx.Status);
            Assert.Equal(BranchementEtats.PaiementConfirme, demand.Etat);
            Assert.Equal(BranchementPaymentStatuses.Paye, demand.StatutPaiement);
            Assert.Equal("VIR-REF-888", tx.ExternalTransactionId);
        }

        [Fact]
        public async Task Test_UploadPaymentProof_RejectsInvalidQuoteId()
        {
            // Arrange
            var demandId = ObjectId.GenerateNewId();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "BR-TEST-003",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-003"
            };

            var quotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    IdDevis = "576724",
                    NumeroPrestation = "PRES-003",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 977.800m,
                    DateGeneration = DateTime.UtcNow.AddDays(-10),
                    DateExpiration = DateTime.UtcNow.AddDays(80)
                }
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(quotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.UploadPaymentProofAsync(
                    demand.IdString,
                    "CcpTransfer",
                    "REF",
                    "proof.pdf",
                    stream,
                    "application/pdf",
                    3,
                    username,
                    "NON_EXISTENT_QUOTE_ID"
                )
            );
        }

        [Fact]
        public async Task Test_UploadPaymentProof_RejectsExpiredQuote_WithoutOfficeValidation()
        {
            // Arrange
            var demandId = ObjectId.GenerateNewId();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "BR-TEST-004",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-004"
            };

            var quotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    IdDevis = "576724",
                    NumeroPrestation = "PRES-004",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 977.800m,
                    DateGeneration = DateTime.UtcNow.AddDays(-120),
                    DateExpiration = DateTime.UtcNow.AddDays(-30),
                    ValidatedByOffice = false
                }
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(quotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.UploadPaymentProofAsync(
                    demand.IdString,
                    "CcpTransfer",
                    "REF",
                    "proof.pdf",
                    stream,
                    "application/pdf",
                    3,
                    username,
                    "576724"
                )
            );
        }

        [Fact]
        public async Task Test_UploadPaymentProof_Idempotent_UpdatesExistingPendingTransaction()
        {
            // Arrange
            var demandId = ObjectId.GenerateNewId();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "BR-TEST-005",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-005"
            };

            var quotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    IdDevis = "576724",
                    NumeroPrestation = "PRES-005",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 977.800m,
                    DateGeneration = DateTime.UtcNow.AddDays(-10),
                    DateExpiration = DateTime.UtcNow.AddDays(80)
                }
            };

            var existingTxId = ObjectId.GenerateNewId();
            var existingTx = new PaymentTransaction
            {
                Id = existingTxId,
                DemandeId = demand.IdString,
                UserLogin = username,
                QuoteId = "576724",
                PaymentMethod = PaymentMethod.CcpTransfer,
                Status = PaymentStatus.AwaitingProofValidation,
                ExternalTransactionId = "INITIAL_REF",
                ProofDocument = new BranchementDocument { Code = "PROOF_CCP", FilePath = "/uploads/test.pdf" },
                CreatedAtUtc = DateTime.UtcNow.AddHours(-2),
                UpdatedAtUtc = DateTime.UtcNow.AddHours(-2)
            };

            var txList = new List<PaymentTransaction> { existingTx };
            var mockTxCol = MockCollection(txList);

            bool replaced = false;
            mockTxCol.Setup(c => c.ReplaceOneAsync(It.IsAny<FilterDefinition<PaymentTransaction>>(), It.IsAny<PaymentTransaction>(), It.IsAny<ReplaceOptions>(), It.IsAny<CancellationToken>()))
                     .Callback<FilterDefinition<PaymentTransaction>, PaymentTransaction, ReplaceOptions, CancellationToken>((_, t, _, _) => replaced = true)
                     .ReturnsAsync(new ReplaceOneResult.Acknowledged(1, 1, null));

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(mockTxCol.Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(quotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3, 4 });

            // Act: Submit again with new reference
            var resTx = await service.UploadPaymentProofAsync(
                demand.IdString,
                "CcpTransfer",
                "NEW_UPDATED_REF",
                "new_proof.pdf",
                stream,
                "application/pdf",
                4,
                username,
                "576724"
            );

            // Assert: Transaction ID preserved, fields updated, no insert called
            Assert.Equal(existingTxId, resTx.Id);
            Assert.Equal("NEW_UPDATED_REF", resTx.ExternalTransactionId);
            Assert.True(replaced);
            mockTxCol.Verify(c => c.InsertOneAsync(It.IsAny<PaymentTransaction>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Test_GetQuoteContext_ExposesPendingOfflinePaymentDetails()
        {
            // Arrange
            var demandId = ObjectId.GenerateNewId();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "BR-TEST-006",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-006"
            };

            var quotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    IdDevis = "576724",
                    NumeroPrestation = "PRES-006",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 977.800m,
                    DateGeneration = DateTime.UtcNow.AddDays(-10),
                    DateExpiration = DateTime.UtcNow.AddDays(80)
                }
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
                PaymentMethod = PaymentMethod.BankTransfer,
                Status = PaymentStatus.AwaitingProofValidation,
                ExternalTransactionId = "VIR-PENDING-REF",
                CreatedAtUtc = DateTime.UtcNow
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction> { pendingTx }).Object);
            _mockRepository.Setup(r => r.paymentFacilitySettings).Returns(MockCollection(new List<PaymentFacilitySettings>()).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(quotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            // Act
            var ctx = await service.GetQuoteContextAsync(demand.IdString, username);

            // Assert
            Assert.NotNull(ctx);
            Assert.True(ctx.AwaitingOfflineProofValidation);
            Assert.NotNull(ctx.PendingOfflinePayment);
            Assert.Equal("VIR-PENDING-REF", ctx.PendingOfflinePayment.Reference);
            Assert.Equal("BankTransfer", ctx.PendingOfflinePayment.PaymentMethod);
            Assert.Equal(977.800m, ctx.PendingOfflinePayment.Amount);
            Assert.Equal("576724", ctx.PendingOfflinePayment.QuoteId);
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

            mockCollection
                .Setup(c => c.InsertOneAsync(
                    It.IsAny<T>(),
                    It.IsAny<InsertOneOptions>(),
                    It.IsAny<CancellationToken>()))
                .Callback<T, InsertOneOptions, CancellationToken>((item, options, token) =>
                {
                    data.Add(item);
                })
                .Returns(Task.CompletedTask);

            mockCollection
                .Setup(c => c.CountDocumentsAsync(
                    It.IsAny<FilterDefinition<T>>(),
                    It.IsAny<CountOptions>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((FilterDefinition<T> filter, CountOptions options, CancellationToken token) =>
                {
                    return (long)FilterData(filter).Count;
                });

            return mockCollection;
        }

        [Fact]
        public async Task Test_Controlled_E2E_Phase8B_RealMongo()
        {
            var realSettings = new Settings
            {
                Server = "localhost:27017",
                Database = "ng2_portail",
                User = "arabsoft",
                Password = "arabsoft",
                UploadRootPath = @"C:\ARABSOFT\flux_onas"
            };
            var settingsOptions = Options.Create(realSettings);

            var repository = new MongoRepository(settingsOptions);

            // Verify connectivity
            var demand = await repository.branchements.Find(x => x.NumeroDemande == "BR-202608-0001").FirstOrDefaultAsync();
            if (demand == null)
            {
                // Skip if DB not accessible or demand absent
                return;
            }

            var devisList = await repository.devis.Find(d => d.ReferenceDemande == "BR-202608-0001" || d.NumeroPrestationSic == demand.NumeroPrestationSic).ToListAsync();
            var d1Original = devisList.FirstOrDefault(d => d.SicDevisId == "576724");
            var d2Original = devisList.FirstOrDefault(d => d.SicDevisId == "576725");
            bool origVal1 = d1Original?.ValidatedByOffice ?? false;
            bool origVal2 = d2Original?.ValidatedByOffice ?? false;

            // Temporarily enable ValidatedByOffice so expired quotes can be processed according to business rules
            await repository.devis.UpdateOneAsync(d => d.SicDevisId == "576724", Builders<Devis>.Update.Set(d => d.ValidatedByOffice, true));
            await repository.devis.UpdateOneAsync(d => d.SicDevisId == "576725", Builders<Devis>.Update.Set(d => d.ValidatedByOffice, true));

            // Clean up any leftover test transactions for this demand
            await repository.paymentTransactions.DeleteManyAsync(t => t.DemandeId == demand.IdString);

            var originalVoirie = demand.StatutVoirie;
            if (demand.Etat != BranchementEtats.Validee || demand.StatutVoirie == VoirieStatuses.Requise || demand.StatutVoirie == VoirieStatuses.Soumise)
            {
                demand.Etat = BranchementEtats.Validee;
                demand.StatutPaiement = BranchementPaymentStatuses.DevisDisponible;
                demand.StatutVoirie = VoirieStatuses.Validee;
                await repository.branchements.ReplaceOneAsync(x => x.Id == demand.Id, demand);
            }

            var originalEtat = BranchementEtats.Validee;
            var originalStatutPaiement = demand.StatutPaiement;
            var originalHistoCount = demand.Historique?.Count ?? 0;

            var sicQuoteProvider = new MongoSicQuoteProvider(repository);

            var service = new GestionPaiementDevis(
                repository,
                sicQuoteProvider,
                _mockClickToPayGateway.Object,
                settingsOptions,
                _mockLogger.Object
            );

            var testTxIds = new List<ObjectId>();
            var testFiles = new List<string>();

            try
            {
                // -------------------------------------------------------------
                // 1. CASE 1: Quote 576724 (FULL_WORKS) + CCP_TRANSFER
                // -------------------------------------------------------------
                using (var ms1 = new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x31 }))
                {
                    var txCcp = await service.UploadPaymentProofAsync(
                        demand.IdString,
                        "CcpTransfer",
                        "CCP-E2E-PH8B-01",
                        "recu_ccp.pdf",
                        ms1,
                        "application/pdf",
                        5,
                        demand.Usr,
                        "576724"
                    );

                    Assert.NotNull(txCcp);
                    testTxIds.Add(txCcp.Id);
                    if (!string.IsNullOrEmpty(txCcp.ProofDocument?.FilePath))
                    {
                        var cleanRel = txCcp.ProofDocument.FilePath.TrimStart('/').Replace('/', '\\');
                        if (cleanRel.StartsWith("uploads\\", StringComparison.OrdinalIgnoreCase)) cleanRel = cleanRel.Substring("uploads\\".Length);
                        testFiles.Add(Path.Combine(realSettings.UploadRootPath, cleanRel));
                    }

                    Assert.Equal("576724", txCcp.QuoteId);
                    Assert.Equal(QuoteType.FullWorks, txCcp.QuoteType);
                    Assert.Equal(977.800m, txCcp.QuoteAmount);
                    Assert.Equal(PaymentMethod.CcpTransfer, txCcp.PaymentMethod);
                    Assert.Equal(PaymentStatus.Succeeded, txCcp.Status);
                    Assert.Equal("CCP-E2E-PH8B-01", txCcp.ExternalTransactionId);

                    // Verify demand state after CCP upload
                    var demandAfterCcp = await repository.branchements.Find(x => x.Id == demand.Id).FirstOrDefaultAsync();
                    Assert.Equal(BranchementEtats.PaiementConfirme, demandAfterCcp.Etat);
                    Assert.Equal(BranchementPaymentStatuses.Paye, demandAfterCcp.StatutPaiement);

                    // Verify isolated devis payment flag
                    var devis1AfterCcp = await repository.devis.Find(d => d.SicDevisId == "576724").FirstOrDefaultAsync();
                    Assert.True(devis1AfterCcp.IsPaid);
                    Assert.Equal(txCcp.IdString, devis1AfterCcp.PaymentTransactionId);

                    var devis2AfterCcp = await repository.devis.Find(d => d.SicDevisId == "576725").FirstOrDefaultAsync();
                    Assert.False(devis2AfterCcp.IsPaid);

                    // Verify Citizen paid context
                    var ctx = await service.GetQuoteContextAsync(demand.IdString, demand.Usr);
                    Assert.Equal("PAID", ctx.QuoteStatus);
                    Assert.NotNull(ctx.PaidOfflinePayment);
                    Assert.Equal("CCP-E2E-PH8B-01", ctx.PaidOfflinePayment.Reference);
                    Assert.Equal(977.800m, ctx.PaidOfflinePayment.Amount);
                    Assert.Equal("576724", ctx.PaidOfflinePayment.QuoteId);

                    // Idempotency: resubmit updated proof for same demand + quote + method
                    using (var msRetry = new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x32 }))
                    {
                        var txRetry = await service.UploadPaymentProofAsync(
                            demand.IdString,
                            "CcpTransfer",
                            "CCP-E2E-PH8B-01-RETRY",
                            "recu_ccp_v2.pdf",
                            msRetry,
                            "application/pdf",
                            5,
                            demand.Usr,
                            "576724"
                        );

                        Assert.Equal(txCcp.Id, txRetry.Id); // Same ID!
                        Assert.Equal(PaymentStatus.Succeeded, txRetry.Status);

                        var ccpCount = await repository.paymentTransactions.CountDocumentsAsync(
                            t => t.DemandeId == demand.IdString && t.QuoteId == "576724" && t.PaymentMethod == PaymentMethod.CcpTransfer);
                        Assert.Equal(1, ccpCount); // No duplicate transaction!
                    }

                    // Administrative Mark Processed simulation
                    var now = DateTime.UtcNow;
                    var txToMark = await repository.paymentTransactions.Find(t => t.Id == txCcp.Id).FirstOrDefaultAsync();
                    Assert.False(txToMark.IsProcessedByAdmin);

                    // Precondition check on CCP: Status is Succeeded
                    Assert.Equal(PaymentStatus.Succeeded, txToMark.Status);
                    Assert.NotNull(txToMark.ProofDocument);

                    txToMark.IsProcessedByAdmin = true;
                    txToMark.ProcessedAtUtc = now;
                    txToMark.ProcessedByAdminLogin = "admin_finance";
                    txToMark.AdminProcessingNotes = "Saisie manuelle test E2E SIC";

                    await repository.paymentTransactions.ReplaceOneAsync(t => t.Id == txToMark.Id, txToMark);

                    // Verify status preservation
                    var freshTx = await repository.paymentTransactions.Find(t => t.Id == txCcp.Id).FirstOrDefaultAsync();
                    Assert.True(freshTx.IsProcessedByAdmin);
                    Assert.Equal(PaymentStatus.Succeeded, freshTx.Status); // PRESERVED!

                    var freshDemand = await repository.branchements.Find(x => x.Id == demand.Id).FirstOrDefaultAsync();
                    Assert.Equal(BranchementPaymentStatuses.Paye, freshDemand.StatutPaiement); // PRESERVED!
                    Assert.Equal(BranchementEtats.PaiementConfirme, freshDemand.Etat);
                }

                // -------------------------------------------------------------
                // 2. CASE 2: Quote 576725 (TECHNICAL_SUPPORT) + BANK_TRANSFER
                // Reset demand to Validee so Case 2 can test bank transfer flow independently
                // -------------------------------------------------------------
                var resetDemand = await repository.branchements.Find(x => x.Id == demand.Id).FirstOrDefaultAsync();
                resetDemand.Etat = BranchementEtats.Validee;
                resetDemand.StatutPaiement = BranchementPaymentStatuses.DevisDisponible;
                await repository.branchements.ReplaceOneAsync(x => x.Id == demand.Id, resetDemand);

                using (var ms2 = new MemoryStream(new byte[] { 0x89, 0x50, 0x4E, 0x47 }))
                {
                    var txBank = await service.UploadPaymentProofAsync(
                        demand.IdString,
                        "BankTransfer",
                        "VIR-E2E-PH8B-02",
                        "virement.png",
                        ms2,
                        "image/png",
                        4,
                        demand.Usr,
                        "576725"
                    );

                    Assert.NotNull(txBank);
                    testTxIds.Add(txBank.Id);
                    if (!string.IsNullOrEmpty(txBank.ProofDocument?.FilePath))
                    {
                        var cleanRel = txBank.ProofDocument.FilePath.TrimStart('/').Replace('/', '\\');
                        if (cleanRel.StartsWith("uploads\\", StringComparison.OrdinalIgnoreCase)) cleanRel = cleanRel.Substring("uploads\\".Length);
                        testFiles.Add(Path.Combine(realSettings.UploadRootPath, cleanRel));
                    }

                    Assert.Equal("576725", txBank.QuoteId);
                    Assert.Equal(QuoteType.TechnicalSupport, txBank.QuoteType);
                    Assert.Equal(d2Original.Montant, txBank.QuoteAmount);
                    Assert.Equal(PaymentMethod.BankTransfer, txBank.PaymentMethod);
                    Assert.Equal(PaymentStatus.Succeeded, txBank.Status);
                    Assert.Equal("VIR-E2E-PH8B-02", txBank.ExternalTransactionId);
                }
            }
            finally
            {
                // -------------------------------------------------------------
                // 3. CONSERVATIVE TEST CLEANUP
                // -------------------------------------------------------------
                foreach (var tid in testTxIds)
                {
                    await repository.paymentTransactions.DeleteOneAsync(t => t.Id == tid);
                }

                foreach (var f in testFiles.Distinct())
                {
                    try
                    {
                        if (File.Exists(f)) File.Delete(f);
                    }
                    catch { }
                }

                var cleanDemand = await repository.branchements.Find(x => x.Id == demand.Id).FirstOrDefaultAsync();
                if (cleanDemand != null)
                {
                    cleanDemand.Etat = originalEtat;
                    cleanDemand.StatutPaiement = originalStatutPaiement;
                    cleanDemand.StatutVoirie = originalVoirie;
                    if (cleanDemand.Historique != null && cleanDemand.Historique.Count > originalHistoCount)
                    {
                        cleanDemand.Historique.RemoveRange(originalHistoCount, cleanDemand.Historique.Count - originalHistoCount);
                    }
                    await repository.branchements.ReplaceOneAsync(x => x.Id == cleanDemand.Id, cleanDemand);
                }

                // Restore ValidatedByOffice and IsPaid on quotes to pristine state
                await repository.devis.UpdateOneAsync(d => d.SicDevisId == "576724", 
                    Builders<Devis>.Update.Set(d => d.ValidatedByOffice, origVal1).Set(d => d.IsPaid, false).Set(d => d.PaidAtUtc, (DateTime?)null).Set(d => d.PaymentTransactionId, (string)null));
                await repository.devis.UpdateOneAsync(d => d.SicDevisId == "576725", 
                    Builders<Devis>.Update.Set(d => d.ValidatedByOffice, origVal2).Set(d => d.IsPaid, false).Set(d => d.PaidAtUtc, (DateTime?)null).Set(d => d.PaymentTransactionId, (string)null));

                // Verify devis 576724 and 576725 are preserved
                var d1 = await repository.devis.Find(d => d.SicDevisId == "576724").FirstOrDefaultAsync();
                var d2 = await repository.devis.Find(d => d.SicDevisId == "576725").FirstOrDefaultAsync();
                Assert.NotNull(d1);
                Assert.NotNull(d2);
                Assert.Equal(origVal1, d1.ValidatedByOffice);
                Assert.Equal(origVal2, d2.ValidatedByOffice);
                Assert.False(d1.IsPaid);
                Assert.False(d2.IsPaid);
            }
        }

        [Theory]
        [InlineData("BANK_TRANSFER", true, PaymentMethod.BankTransfer)]
        [InlineData("BankTransfer", true, PaymentMethod.BankTransfer)]
        [InlineData("bank_transfer", true, PaymentMethod.BankTransfer)]
        [InlineData("CCP_TRANSFER", true, PaymentMethod.CcpTransfer)]
        [InlineData("CcpTransfer", true, PaymentMethod.CcpTransfer)]
        [InlineData("ccp_transfer", true, PaymentMethod.CcpTransfer)]
        [InlineData("WEB_CLICK_TO_PAY", false, default(PaymentMethod))]
        [InlineData("WebClickToPay", false, default(PaymentMethod))]
        [InlineData("FACILITY", false, default(PaymentMethod))]
        [InlineData("Facility", false, default(PaymentMethod))]
        [InlineData("UNKNOWN", false, default(PaymentMethod))]
        [InlineData("", false, default(PaymentMethod))]
        [InlineData(null, false, default(PaymentMethod))]
        public void Test_TryParseOfflinePaymentMethod_Normalization(string input, bool expectedSuccess, PaymentMethod expectedMethod)
        {
            var success = GestionPaiementDevis.TryParseOfflinePaymentMethod(input, out var method);
            Assert.Equal(expectedSuccess, success);
            if (expectedSuccess)
            {
                Assert.Equal(expectedMethod, method);
            }
        }

        [Fact]
        public async Task Test_UploadPaymentProof_Accepts_BANK_TRANSFER_ScreamingSnakeCase()
        {
            var demandId = ObjectId.GenerateNewId();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "BR-TEST-BANK",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-BANK"
            };

            var quotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    IdDevis = "576724",
                    NumeroPrestation = "PRES-BANK",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 500.000m,
                    DateGeneration = DateTime.UtcNow.AddDays(-10),
                    DateExpiration = DateTime.UtcNow.AddDays(80)
                }
            };

            var txList = new List<PaymentTransaction>();
            var mockTxCol = MockCollection(txList);
            mockTxCol.Setup(c => c.InsertOneAsync(It.IsAny<PaymentTransaction>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
                     .Callback<PaymentTransaction, InsertOneOptions, CancellationToken>((t, _, _) => txList.Add(t))
                     .Returns(Task.CompletedTask);

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(mockTxCol.Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(new List<ObjetMetier.Notifications.Notification>()).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(quotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3, 4 });
            var tx = await service.UploadPaymentProofAsync(
                demand.IdString,
                "BANK_TRANSFER",
                "VIR-BANK-12345",
                "proof.png",
                stream,
                "image/png",
                4,
                username,
                "576724"
            );

            Assert.NotNull(tx);
            Assert.Equal(PaymentMethod.BankTransfer, tx.PaymentMethod);
            Assert.Equal(PaymentStatus.Succeeded, tx.Status);
            Assert.Equal(BranchementEtats.PaiementConfirme, demand.Etat);
            Assert.Equal(BranchementPaymentStatuses.Paye, demand.StatutPaiement);
            Assert.Equal("VIR-BANK-12345", tx.ExternalTransactionId);
        }

        [Fact]
        public async Task Test_UploadPaymentProof_Accepts_CCP_TRANSFER_ScreamingSnakeCase()
        {
            var demandId = ObjectId.GenerateNewId();
            var username = "citizen_test";
            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "BR-TEST-CCP",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-CCP"
            };

            var quotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    IdDevis = "576725",
                    NumeroPrestation = "PRES-CCP",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 350.000m,
                    DateGeneration = DateTime.UtcNow.AddDays(-10),
                    DateExpiration = DateTime.UtcNow.AddDays(80)
                }
            };

            var txList = new List<PaymentTransaction>();
            var mockTxCol = MockCollection(txList);
            mockTxCol.Setup(c => c.InsertOneAsync(It.IsAny<PaymentTransaction>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
                     .Callback<PaymentTransaction, InsertOneOptions, CancellationToken>((t, _, _) => txList.Add(t))
                     .Returns(Task.CompletedTask);

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(mockTxCol.Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(new List<ObjetMetier.Notifications.Notification>()).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(quotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3, 4 });
            var tx = await service.UploadPaymentProofAsync(
                demand.IdString,
                "CCP_TRANSFER",
                "CCP-REF-9999",
                "proof_ccp.pdf",
                stream,
                "application/pdf",
                4,
                username,
                "576725"
            );

            Assert.NotNull(tx);
            Assert.Equal(PaymentMethod.CcpTransfer, tx.PaymentMethod);
            Assert.Equal(PaymentStatus.Succeeded, tx.Status);
            Assert.Equal(BranchementEtats.PaiementConfirme, demand.Etat);
            Assert.Equal(BranchementPaymentStatuses.Paye, demand.StatutPaiement);
            Assert.Equal("CCP-REF-9999", tx.ExternalTransactionId);
        }

        [Theory]
        [InlineData("WEB_CLICK_TO_PAY")]
        [InlineData("WebClickToPay")]
        [InlineData("FACILITY")]
        [InlineData("Facility")]
        [InlineData("UNKNOWN_METHOD")]
        [InlineData("")]
        public async Task Test_UploadPaymentProof_Rejects_NonOfflineMethods(string method)
        {
            var demandId = ObjectId.GenerateNewId();
            var username = "citizen_test";

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3 });
            var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
                service.UploadPaymentProofAsync(
                    demandId.ToString(),
                    method,
                    "REF",
                    "proof.pdf",
                    stream,
                    "application/pdf",
                    3,
                    username,
                    "576724"
                )
            );

            Assert.Contains("Méthode de paiement hors ligne invalide", ex.Message);
        }

        [Fact]
        public async Task Test_UploadPaymentProof_Rejects_EmptyOrNullFile()
        {
            var demandId = ObjectId.GenerateNewId();
            var username = "citizen_test";

            var demand = new Branchement
            {
                Id = demandId,
                NumeroDemande = "BR-TEST-EMPTY-FILE",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PRES-001"
            };

            var quotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    IdDevis = "576724",
                    NumeroPrestation = "PRES-001",
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 500.000m,
                    DateGeneration = DateTime.UtcNow.AddDays(-10),
                    DateExpiration = DateTime.UtcNow.AddDays(80)
                }
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                 .ReturnsAsync(quotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            using var stream = new MemoryStream();
            var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
                service.UploadPaymentProofAsync(
                    demand.IdString,
                    "BANK_TRANSFER",
                    "REF",
                    "empty.pdf",
                    stream,
                    "application/pdf",
                    0,
                    username,
                    "576724"
                )
            );

            Assert.Contains("Le fichier transmis est vide", ex.Message);
        }

        [Fact]
        public async Task Test_Controller_UploadPaymentProof_MissingFile_ReturnsInvalidFile()
        {
            var mockService = new Mock<IPaiementDevisService>();
            var mockLogger = new Mock<ILogger<PaiementDevisController>>();
            var controller = new PaiementDevisController(mockService.Object, mockLogger.Object);
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["LoginHeader"] = "citizen@test.tn";
            httpContext.Request.Form = new FormCollection(new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>(), new FormFileCollection());
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

            var result = await controller.UploadPaymentProof("demand_123", "BANK_TRANSFER", "REF123", "576724", CancellationToken.None);

            var badReq = Assert.IsType<BadRequestObjectResult>(result);
            var err = Assert.IsType<ErrorResponseDto>(badReq.Value);
            Assert.Equal("INVALID_FILE", err.Code);
            Assert.False(err.Success);
        }

        [Fact]
        public async Task Test_Controller_UploadPaymentProof_InvalidMethod_ReturnsInvalidPaymentMethod()
        {
            var mockService = new Mock<IPaiementDevisService>();
            var mockLogger = new Mock<ILogger<PaiementDevisController>>();
            var controller = new PaiementDevisController(mockService.Object, mockLogger.Object);
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["LoginHeader"] = "citizen@test.tn";

            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.Length).Returns(100);
            fileMock.Setup(f => f.FileName).Returns("proof.png");
            fileMock.Setup(f => f.ContentType).Returns("image/png");
            fileMock.Setup(f => f.OpenReadStream()).Returns(new MemoryStream(new byte[] { 1, 2, 3 }));

            var formFiles = new FormFileCollection { fileMock.Object };
            httpContext.Request.Form = new FormCollection(new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>(), formFiles);
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

            mockService.Setup(s => s.UploadPaymentProofAsync(
                It.IsAny<string>(),
                "WEB_CLICK_TO_PAY",
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
                .ThrowsAsync(new ArgumentException("Méthode de paiement hors ligne invalide.", "paymentMethod"));

            var result = await controller.UploadPaymentProof("demand_123", "WEB_CLICK_TO_PAY", "REF123", "576724", CancellationToken.None);

            var badReq = Assert.IsType<BadRequestObjectResult>(result);
            var err = Assert.IsType<ErrorResponseDto>(badReq.Value);
            Assert.Equal("INVALID_PAYMENT_METHOD", err.Code);
            Assert.False(err.Success);
            Assert.Contains("Méthode de paiement hors ligne invalide", err.Message);
        }

        [Fact]
        public async Task Test_Controller_UploadPaymentProof_ValidBankTransfer_ReturnsOk()
        {
            var mockService = new Mock<IPaiementDevisService>();
            var mockLogger = new Mock<ILogger<PaiementDevisController>>();
            var controller = new PaiementDevisController(mockService.Object, mockLogger.Object);
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["LoginHeader"] = "citizen@test.tn";

            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.Length).Returns(100);
            fileMock.Setup(f => f.FileName).Returns("proof.png");
            fileMock.Setup(f => f.ContentType).Returns("image/png");
            fileMock.Setup(f => f.OpenReadStream()).Returns(new MemoryStream(new byte[] { 1, 2, 3 }));

            var formFiles = new FormFileCollection { fileMock.Object };
            httpContext.Request.Form = new FormCollection(new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>(), formFiles);
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

            var newTxId = ObjectId.GenerateNewId();
            mockService.Setup(s => s.UploadPaymentProofAsync(
                It.IsAny<string>(),
                "BANK_TRANSFER",
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PaymentTransaction { Id = newTxId, Status = PaymentStatus.Succeeded });

            var result = await controller.UploadPaymentProof("demand_123", "BANK_TRANSFER", "VIR-OK-123", "576724", CancellationToken.None);

            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(okResult.Value);
        }

        [Fact]
        public async Task TestGetQuoteContext_WhenVoirieRequiredAndNotValidated_ReturnsAwaitingRoadAuthorization()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_voirie_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-VOIRIE-001",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PREST-VOIRIE-001",
                StatutVoirie = VoirieStatuses.Requise
            };

            var mockBranchementCollection = MockCollection(new List<Branchement> { demand });
            _mockRepository.Setup(r => r.branchements).Returns(mockBranchementCollection.Object);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            // Act
            var context = await service.GetQuoteContextAsync(demandeIdStr, username, CancellationToken.None);

            // Assert
            Assert.NotNull(context);
            Assert.Equal("AWAITING_ROAD_AUTHORIZATION", context.QuoteStatus);
            Assert.Empty(context.AllowedPaymentMethods);
        }

        [Fact]
        public async Task TestInitializeWebPayment_WhenVoirieRequiredAndNotValidated_ThrowsVoirieNotValidated()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_voirie_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-VOIRIE-002",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PREST-VOIRIE-002",
                StatutVoirie = VoirieStatuses.Requise
            };

            var mockBranchementCollection = MockCollection(new List<Branchement> { demand });
            _mockRepository.Setup(r => r.branchements).Returns(mockBranchementCollection.Object);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.InitializeWebPaymentAsync(
                    new InitializePaymentRequestDto
                    {
                        DemandeId = demandeIdStr,
                        QuoteId = "Q-001",
                        PaymentMethod = "WEB"
                    },
                    username,
                    "https://return.url",
                    CancellationToken.None));
            Assert.StartsWith("VOIRIE_NOT_VALIDATED", ex.Message);
        }

        [Fact]
        public async Task TestUploadPaymentProof_WhenVoirieRequiredAndNotValidated_ThrowsVoirieNotValidated()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_voirie_test";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-VOIRIE-003",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PREST-VOIRIE-003",
                StatutVoirie = VoirieStatuses.Soumise
            };

            var mockBranchementCollection = MockCollection(new List<Branchement> { demand });
            _mockRepository.Setup(r => r.branchements).Returns(mockBranchementCollection.Object);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.UploadPaymentProofAsync(
                    demandeIdStr,
                    "BankTransfer",
                    "REF-12345",
                    "proof.pdf",
                    stream,
                    "application/pdf",
                    3,
                    username,
                    "576724",
                    CancellationToken.None));

            Assert.StartsWith("VOIRIE_NOT_VALIDATED", ex.Message);
        }

        [Fact]
        public async Task TestUploadFacilityCommitmentByQuote_WhenValidPdf_SavesAndReturnsCommitmentDto()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_facility_upload_test";
            var quoteId = "Q-FACILITY-100";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-FAC-100",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PREST-FAC-100"
            };

            var mockBranchementCollection = MockCollection(new List<Branchement> { demand });
            _mockRepository.Setup(r => r.branchements).Returns(mockBranchementCollection.Object);

            var transactionsList = new List<PaymentTransaction>();
            var mockTxCollection = MockCollection(transactionsList);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(mockTxCollection.Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PREST-FAC-100",
                    IdDevis = quoteId,
                    TypeDevis = "FULL_WORKS",
                    MontantTtc = 1500.000m,
                    DateExpiration = DateTime.UtcNow.AddDays(30)
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            _mockGmfFacilitePaiement.Setup(p => p.CalculerAmortissementAsync(1500.000m, 300.000m, 3, It.IsAny<CancellationToken>()))
                                    .ReturnsAsync(new GmfCalculAmortissementResult
                                    {
                                        MontantFacture = 1500.000m,
                                        MontantPremierVersement = 300.000m,
                                        NombreAnnees = 3,
                                        MontantCredit = 1200.000m,
                                        MontantCapital = 100.000m,
                                        MontantInteret = 10.000m,
                                        NombreEcheances = 12
                                    });

            var service = CreatePaymentDevisService();

            // Valid PDF magic bytes
            var pdfBytes = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\nTest PDF Content for Commitment\n%%EOF");
            using var fileStream = new MemoryStream(pdfBytes);

            // Act
            var commitment = await service.UploadFacilityCommitmentByQuoteAsync(
                quoteId,
                demandeIdStr,
                300.000m,
                3,
                "engagement_signe.pdf",
                fileStream,
                "application/pdf",
                pdfBytes.Length,
                username,
                CancellationToken.None);

            // Assert
            Assert.NotNull(commitment);
            Assert.Equal(quoteId, commitment.QuoteId);
            Assert.Equal("engagement_signe.pdf", commitment.FileName);
            Assert.Equal(300.000m, commitment.FirstPaymentAmount);
            Assert.Equal(3, commitment.DurationYears);
            Assert.Equal("UPLOADED", commitment.Status);

            // Verify transaction was saved
            Assert.Single(transactionsList);
            var savedTx = transactionsList[0];
            Assert.Equal(PaymentMethod.Facility, savedTx.PaymentMethod);
            Assert.Equal(PaymentStatus.AwaitingFirstInstallment, savedTx.Status);
            Assert.NotNull(savedTx.CommitmentDocument);
            Assert.Equal("FACILITY_COMMITMENT_SIGNED", savedTx.CommitmentDocument.Code);
            Assert.NotNull(savedTx.FacilitySimulationSnapshot);
            Assert.Equal(300.000m, savedTx.FacilitySimulationSnapshot.FirstPaymentAmount);
            Assert.Equal(3, savedTx.FacilitySimulationSnapshot.DurationYears);
            Assert.Equal(1200.000m, savedTx.FacilitySimulationSnapshot.CreditAmount);
            Assert.Equal(100.000m, savedTx.FacilitySimulationSnapshot.CapitalAmount);
            Assert.Equal(10.000m, savedTx.FacilitySimulationSnapshot.InterestAmount);
            Assert.Equal(12, savedTx.FacilitySimulationSnapshot.InstallmentCount);
            Assert.Equal(110.000m, savedTx.FacilitySimulationSnapshot.InstallmentAmount);
        }

        [Fact]
        public async Task TestUploadFacilityCommitmentByQuote_WhenNotPdf_ThrowsArgumentException()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_facility_upload_test";
            var quoteId = "Q-FACILITY-200";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-FAC-200",
                Usr = username,
                Etat = "3",
                NumeroPrestationSic = "PREST-FAC-200"
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction>()).Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    NumeroPrestation = "PREST-FAC-200",
                    IdDevis = quoteId,
                    MontantTtc = 1000m
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            // Invalid magic bytes (e.g. plain text or image)
            var textBytes = System.Text.Encoding.ASCII.GetBytes("This is not a PDF file.");
            using var fileStream = new MemoryStream(textBytes);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
                service.UploadFacilityCommitmentByQuoteAsync(
                    quoteId,
                    demandeIdStr,
                    200m,
                    2,
                    "engagement.pdf",
                    fileStream,
                    "application/pdf",
                    textBytes.Length,
                    username,
                    CancellationToken.None));

            Assert.Contains("PDF valide", ex.Message);
        }

        [Fact]
        public async Task TestUploadFacilityCommitmentByQuote_WhenSizeExceeds5Mb_ThrowsArgumentException()
        {
            // Arrange
            var demandeIdStr = ObjectId.GenerateNewId().ToString();
            var username = "citizen_facility_upload_test";
            var quoteId = "Q-FACILITY-300";
            var demand = new Branchement
            {
                Id = ObjectId.Parse(demandeIdStr),
                NumeroDemande = "BR-FAC-300",
                Usr = username,
                Etat = "3"
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    IdDevis = quoteId,
                    MontantTtc = 1000m
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            using var fileStream = new MemoryStream(new byte[] { 1, 2, 3 });
            long oversized = 6 * 1024 * 1024; // 6 MB

            // Act & Assert
            var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
                service.UploadFacilityCommitmentByQuoteAsync(
                    quoteId,
                    demandeIdStr,
                    200m,
                    2,
                    "engagement.pdf",
                    fileStream,
                    "application/pdf",
                    oversized,
                    username,
                    CancellationToken.None));

            Assert.Contains("5 Mo", ex.Message);
        }

        [Fact]
        public async Task TestGetFacilityCommitmentStatusByQuote_ReturnsSavedCommitment()
        {
            // Arrange
            var username = "citizen_status_test";
            var quoteId = "Q-FAC-400";
            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                QuoteId = quoteId,
                UserLogin = username,
                PaymentMethod = PaymentMethod.Facility,
                CommitmentDocument = new BranchementDocument
                {
                    FileName = "mon_engagement_signe.pdf",
                    MimeType = "application/pdf",
                    Size = 102400,
                    FilePath = "/uploads/test.pdf"
                },
                FacilitySimulationSnapshot = new FacilitySimulationSnapshot
                {
                    FirstPaymentAmount = 250m,
                    DurationYears = 4
                },
                UpdatedAtUtc = DateTime.UtcNow
            };

            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction> { tx }).Object);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            // Act
            var status = await service.GetFacilityCommitmentStatusByQuoteAsync(quoteId, username, CancellationToken.None);

            // Assert
            Assert.NotNull(status);
            Assert.Equal(quoteId, status.QuoteId);
            Assert.Equal("mon_engagement_signe.pdf", status.FileName);
            Assert.Equal(250m, status.FirstPaymentAmount);
            Assert.Equal(4, status.DurationYears);
            Assert.Equal(102400, status.Size);
        }

        [Fact]
        public async Task TestValidateFacilityByQuote_Success_TransitionsDemandAndTransaction()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var username = "citizen_validate_test";
            var quoteId = "Q-VAL-100";
            var demand = new Branchement
            {
                Id = demandeId,
                NumeroDemande = "BR-VAL-100",
                Usr = username,
                Etat = BranchementEtats.Validee,
                StatutPaiement = BranchementPaymentStatuses.DevisDisponible,
                NumeroPrestationSic = "PREST-VAL-100"
            };

            var tempDir = Path.Combine(Path.GetTempPath(), "ONAS_PORTAIL", "PAYMENT", demand.NumeroDemande);
            Directory.CreateDirectory(tempDir);
            var tempPdf = Path.Combine(tempDir, "commitment_signed_test.pdf");
            await File.WriteAllBytesAsync(tempPdf, System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\nValidated commitment test"));

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demand.IdString,
                NumeroDemande = demand.NumeroDemande,
                UserLogin = username,
                QuoteId = quoteId,
                QuoteAmount = 1500.000m,
                PaymentMethod = PaymentMethod.Facility,
                Status = PaymentStatus.AwaitingFirstInstallment,
                FacilitySimulationSnapshot = new FacilitySimulationSnapshot
                {
                    TotalAmount = 1500.000m,
                    FirstPaymentAmount = 300.000m,
                    DurationYears = 3,
                    CreditAmount = 1200.000m
                },
                CommitmentDocument = new BranchementDocument
                {
                    Code = "FACILITY_COMMITMENT_SIGNED",
                    FileName = "commitment_signed_test.pdf",
                    FilePath = $"/uploads/ONAS_PORTAIL/PAYMENT/{demand.NumeroDemande}/commitment_signed_test.pdf",
                    MimeType = "application/pdf",
                    IsUploaded = true
                },
                UpdatedAtUtc = DateTime.UtcNow
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction> { tx }).Object);
            _mockRepository.Setup(r => r.devis).Returns(MockCollection(new List<Devis>()).Object);
            _mockRepository.Setup(r => r.notifications).Returns(MockCollection(new List<ObjetMetier.Notifications.Notification>()).Object);
            _mockRepository.Setup(r => r.communicationThreads).Returns(MockCollection(new List<ObjetMetier.Communication.CommunicationThread>()).Object);

            var sicQuotes = new List<SicQuoteContextResult>
            {
                new SicQuoteContextResult
                {
                    IdDevis = quoteId,
                    MontantTtc = 1500.000m,
                    NumeroPrestation = "PREST-VAL-100"
                }
            };
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                .ReturnsAsync(sicQuotes);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            try
            {
                // Act
                var result = await service.ValidateFacilityByQuoteAsync(quoteId, username, demand.IdString, CancellationToken.None);

                // Assert
                Assert.NotNull(result);
                Assert.True(result.Success);
                Assert.False(result.AlreadyValidated);
                Assert.Equal(BranchementEtats.PaiementConfirme, demand.Etat);
                Assert.Equal(BranchementPaymentStatuses.Paye, demand.StatutPaiement);
                Assert.Equal(PaymentStatus.Succeeded, tx.Status);
                Assert.NotNull(demand.Historique);
                Assert.Contains(demand.Historique, h => h.Action == BranchementWorkflowAction.PaymentCompleted && h.StatutNouveau == BranchementEtats.PaiementConfirme);
            }
            finally
            {
                if (File.Exists(tempPdf)) File.Delete(tempPdf);
            }
        }

        [Fact]
        public async Task TestValidateFacilityByQuote_WithoutCommitment_ThrowsInvalidOperationException()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var username = "citizen_no_commit_test";
            var quoteId = "Q-VAL-200";
            var demand = new Branchement
            {
                Id = demandeId,
                NumeroDemande = "BR-VAL-200",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PREST-VAL-200"
            };

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demand.IdString,
                UserLogin = username,
                QuoteId = quoteId,
                PaymentMethod = PaymentMethod.Facility,
                Status = PaymentStatus.AwaitingFirstInstallment,
                FacilitySimulationSnapshot = new FacilitySimulationSnapshot
                {
                    FirstPaymentAmount = 200m,
                    DurationYears = 2
                },
                CommitmentDocument = null // No document
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction> { tx }).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                .ReturnsAsync(new List<SicQuoteContextResult> { new SicQuoteContextResult { IdDevis = quoteId, MontantTtc = 1000m } });

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.ValidateFacilityByQuoteAsync(quoteId, username, demand.IdString, CancellationToken.None));
        }

        [Fact]
        public async Task TestValidateFacilityByQuote_PhysicalFileNotFound_ThrowsFileNotFoundException()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var username = "citizen_missing_file_test";
            var quoteId = "Q-VAL-300";
            var demand = new Branchement
            {
                Id = demandeId,
                NumeroDemande = "BR-VAL-300",
                Usr = username,
                Etat = BranchementEtats.Validee,
                NumeroPrestationSic = "PREST-VAL-300"
            };

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demand.IdString,
                UserLogin = username,
                QuoteId = quoteId,
                PaymentMethod = PaymentMethod.Facility,
                Status = PaymentStatus.AwaitingFirstInstallment,
                FacilitySimulationSnapshot = new FacilitySimulationSnapshot
                {
                    FirstPaymentAmount = 200m,
                    DurationYears = 2
                },
                CommitmentDocument = new BranchementDocument
                {
                    Code = "FACILITY_COMMITMENT_SIGNED",
                    FilePath = "/uploads/ONAS_PORTAIL/PAYMENT/BR-VAL-300/non_existent.pdf",
                    IsUploaded = true
                }
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction> { tx }).Object);
            _mockSicQuoteProvider.Setup(p => p.GetQuotesByBranchementAsync(demand.Id, It.IsAny<CancellationToken>()))
                                .ReturnsAsync(new List<SicQuoteContextResult> { new SicQuoteContextResult { IdDevis = quoteId, MontantTtc = 1000m } });

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            // Act & Assert
            await Assert.ThrowsAsync<FileNotFoundException>(() =>
                service.ValidateFacilityByQuoteAsync(quoteId, username, demand.IdString, CancellationToken.None));
        }

        [Fact]
        public async Task TestValidateFacilityByQuote_WrongUser_ThrowsKeyNotFoundOrUnauthorized()
        {
            // Arrange
            var quoteId = "Q-VAL-400";
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction>()).Object);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            // Act & Assert (tx not found for this user)
            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.ValidateFacilityByQuoteAsync(quoteId, "wrong_user", null, CancellationToken.None));
        }

        [Fact]
        public async Task TestValidateFacilityByQuote_Idempotence_ReturnsAlreadyValidated()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var username = "citizen_idempotent_test";
            var quoteId = "Q-VAL-500";
            var demand = new Branchement
            {
                Id = demandeId,
                NumeroDemande = "BR-VAL-500",
                Usr = username,
                Etat = BranchementEtats.PaiementConfirme,
                StatutPaiement = BranchementPaymentStatuses.Paye,
                NumeroPrestationSic = "PREST-VAL-500"
            };

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demand.IdString,
                NumeroDemande = demand.NumeroDemande,
                UserLogin = username,
                QuoteId = quoteId,
                PaymentMethod = PaymentMethod.Facility,
                Status = PaymentStatus.Succeeded,
                CompletedAtUtc = DateTime.UtcNow.AddMinutes(-5),
                FacilitySimulationSnapshot = new FacilitySimulationSnapshot
                {
                    FirstPaymentAmount = 400m,
                    DurationYears = 4
                }
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);
            _mockRepository.Setup(r => r.paymentTransactions).Returns(MockCollection(new List<PaymentTransaction> { tx }).Object);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            // Act
            var result = await service.ValidateFacilityByQuoteAsync(quoteId, username, demand.IdString, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Success);
            Assert.True(result.AlreadyValidated);
            Assert.Equal("10", result.Etat);
            Assert.Equal(BranchementPaymentStatuses.Paye, result.StatutPaiement);
        }

        [Fact]
        public async Task TestUploadCommitment_AfterValidation_ThrowsInvalidOperationException()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var username = "citizen_lock_test";
            var quoteId = "Q-VAL-600";
            var demand = new Branchement
            {
                Id = demandeId,
                NumeroDemande = "BR-VAL-600",
                Usr = username,
                Etat = BranchementEtats.PaiementConfirme, // Already validated
                StatutPaiement = BranchementPaymentStatuses.Paye,
                NumeroPrestationSic = "PREST-VAL-600"
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            using var stream = new MemoryStream(System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\nTest"));

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.UploadFacilityCommitmentByQuoteAsync(
                    quoteId,
                    demand.IdString,
                    100m,
                    2,
                    "new_engagement.pdf",
                    stream,
                    "application/pdf",
                    100,
                    username,
                    CancellationToken.None));
        }

        [Fact]
        public async Task TestSimulateFacility_AfterValidation_ThrowsInvalidOperationException()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var username = "citizen_sim_lock_test";
            var demand = new Branchement
            {
                Id = demandeId,
                NumeroDemande = "BR-VAL-700",
                Usr = username,
                Etat = BranchementEtats.PaiementConfirme, // Already validated
                StatutPaiement = BranchementPaymentStatuses.Paye
            };

            _mockRepository.Setup(r => r.branchements).Returns(MockCollection(new List<Branchement> { demand }).Object);

            var service = new GestionPaiementDevis(
                _mockRepository.Object,
                _mockSicQuoteProvider.Object,
                _mockClickToPayGateway.Object,
                _settingsOptions,
                _mockLogger.Object
            );

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.SimulateFacilityAsync(new FacilitySimulationRequestDto
                {
                    DemandeId = demand.IdString,
                    QuoteId = "Q-VAL-700",
                    FirstPaymentAmount = 100m,
                    DurationYears = 2
                }, username, CancellationToken.None));
        }
    }
}

