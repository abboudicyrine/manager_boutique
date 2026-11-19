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
using BranchementEntity = ObjetMetier.Branchement.Branchement;

namespace PortailWebApi.Tests
{
    public class DevisSynchronizationTests
    {
        private readonly Mock<MongoRepository> _mockRepository;
        private readonly Mock<IGestionGmfDevisBranchement> _mockOracleReader;
        private readonly Mock<ILogger<GestionDevisSynchronisation>> _mockLogger;
        private readonly List<BranchementEntity> _branchementsStore;
        private readonly List<Devis> _devisStore;

        public DevisSynchronizationTests()
        {
            var settings = new Settings
            {
                Server = "localhost:27017",
                Database = "test_db",
                User = "test",
                Password = "test",
                UploadRootPath = Path.GetTempPath()
            };
            var settingsOptions = Options.Create(settings);
            _mockRepository = new Mock<MongoRepository>(settingsOptions);
            _mockOracleReader = new Mock<IGestionGmfDevisBranchement>();
            _mockLogger = new Mock<ILogger<GestionDevisSynchronisation>>();

            _branchementsStore = new List<BranchementEntity>();
            _devisStore = new List<Devis>();

            SetupMockRepository();
        }

        private static string GetBsonStr(BsonDocument doc, string key)
        {
            if (doc != null && doc.Contains(key) && !doc[key].IsBsonNull)
            {
                return doc[key].AsString;
            }
            return null;
        }

        private void SetupMockRepository()
        {
            // Mock Branchement collection
            var mockBranchementCol = new Mock<IMongoCollection<BranchementEntity>>();
            mockBranchementCol.Setup(c => c.FindAsync(
                It.IsAny<FilterDefinition<BranchementEntity>>(),
                It.IsAny<FindOptions<BranchementEntity, BranchementEntity>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((FilterDefinition<BranchementEntity> filter, FindOptions<BranchementEntity, BranchementEntity> opt, CancellationToken ct) =>
            {
                return CreateCursor(_branchementsStore);
            });

            _mockRepository.Setup(r => r.branchements).Returns(mockBranchementCol.Object);

            // Mock Devis collection
            var mockDevisCol = new Mock<IMongoCollection<Devis>>();
            mockDevisCol.Setup(c => c.FindAsync(
                It.IsAny<FilterDefinition<Devis>>(),
                It.IsAny<FindOptions<Devis, Devis>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((FilterDefinition<Devis> filter, FindOptions<Devis, Devis> opt, CancellationToken ct) =>
            {
                return CreateCursor(_devisStore);
            });

            // Mock BulkWriteAsync to update in-memory store
            mockDevisCol.Setup(c => c.BulkWriteAsync(
                It.IsAny<IEnumerable<WriteModel<Devis>>>(),
                It.IsAny<BulkWriteOptions>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<WriteModel<Devis>> requests, BulkWriteOptions opt, CancellationToken ct) =>
            {
                foreach (var req in requests)
                {
                    if (req is UpdateOneModel<Devis> updateReq)
                    {
                        var rendered = updateReq.Update.Render(
                            MongoDB.Bson.Serialization.BsonSerializer.SerializerRegistry.GetSerializer<Devis>(),
                            MongoDB.Bson.Serialization.BsonSerializer.SerializerRegistry
                        );

                        var setDoc = rendered["$set"].AsBsonDocument;
                        string sicDevisId = null;

                        // Extract SicDevisId
                        var filterRendered = updateReq.Filter.Render(
                            MongoDB.Bson.Serialization.BsonSerializer.SerializerRegistry.GetSerializer<Devis>(),
                            MongoDB.Bson.Serialization.BsonSerializer.SerializerRegistry
                        );
                        if (filterRendered.Contains("SicDevisId"))
                        {
                            sicDevisId = filterRendered["SicDevisId"].AsString;
                        }

                        var existing = _devisStore.FirstOrDefault(d => d.SicDevisId == sicDevisId);
                        if (existing != null)
                        {
                            // Update existing (preserving local state)
                            if (setDoc.Contains("Montant") && !setDoc["Montant"].IsBsonNull) existing.Montant = setDoc["Montant"].AsDecimal;
                            if (setDoc.Contains("ReferenceDevis")) existing.ReferenceDevis = GetBsonStr(setDoc, "ReferenceDevis");
                            if (setDoc.Contains("TypeDevis")) existing.TypeDevis = GetBsonStr(setDoc, "TypeDevis");
                            if (setDoc.Contains("DateDevis") && !setDoc["DateDevis"].IsBsonNull) existing.DateDevis = setDoc["DateDevis"].ToUniversalTime();
                            if (setDoc.Contains("NuxeoPath")) existing.NuxeoPath = GetBsonStr(setDoc, "NuxeoPath");
                            if (setDoc.Contains("DroitFacilite")) existing.DroitFacilite = GetBsonStr(setDoc, "DroitFacilite");
                            if (setDoc.Contains("SyncedAtUtc") && !setDoc["SyncedAtUtc"].IsBsonNull) existing.SyncedAtUtc = setDoc["SyncedAtUtc"].ToUniversalTime();
                        }
                        else
                        {
                            // Insert new
                            var newDevis = new Devis
                            {
                                Id = ObjectId.GenerateNewId(),
                                SicDevisId = sicDevisId,
                                ReferenceDevis = GetBsonStr(setDoc, "ReferenceDevis"),
                                TypeDevis = GetBsonStr(setDoc, "TypeDevis"),
                                LibelleDevisSic = GetBsonStr(setDoc, "LibelleDevisSic"),
                                Montant = setDoc.Contains("Montant") && !setDoc["Montant"].IsBsonNull ? setDoc["Montant"].AsDecimal : 0m,
                                NumeroPrestationSic = GetBsonStr(setDoc, "NumeroPrestationSic"),
                                BranchementId = setDoc.Contains("BranchementId") && !setDoc["BranchementId"].IsBsonNull ? setDoc["BranchementId"].AsObjectId : (ObjectId?)null,
                                ReferenceDemande = GetBsonStr(setDoc, "ReferenceDemande"),
                                CitizenLogin = GetBsonStr(setDoc, "CitizenLogin"),
                                NomDossier = GetBsonStr(setDoc, "NomDossier"),
                                NuxeoPath = GetBsonStr(setDoc, "NuxeoPath"),
                                DroitFacilite = GetBsonStr(setDoc, "DroitFacilite"),
                                IsActive = true,
                                IsExpired = false,
                                ValidatedByOffice = false,
                                DateValidationOffice = null,
                                DateDevis = setDoc.Contains("DateDevis") && !setDoc["DateDevis"].IsBsonNull ? setDoc["DateDevis"].ToUniversalTime() : DateTime.MinValue,
                                SyncedAtUtc = DateTime.UtcNow
                            };
                            _devisStore.Add(newDevis);
                        }
                    }
                }
                var ack = new BulkWriteResult<Devis>.Acknowledged(
                    requests.Count(),
                    0,
                    0,
                    0,
                    (long?)requests.Count(),
                    requests,
                    new List<BulkWriteUpsert>()
                );
                return ack;
            });

            // Mock UpdateManyAsync (for recalculation deactivation)
            mockDevisCol.Setup(c => c.UpdateManyAsync(
                It.IsAny<FilterDefinition<Devis>>(),
                It.IsAny<UpdateDefinition<Devis>>(),
                It.IsAny<UpdateOptions>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((FilterDefinition<Devis> filter, UpdateDefinition<Devis> update, UpdateOptions opt, CancellationToken ct) =>
            {
                // In-memory simulation of deactivating older same-type quotes
                int modified = 0;
                var latestDate = _devisStore.Max(d => d.DateDevis);
                var latestId = _devisStore.OrderByDescending(d => d.DateDevis).FirstOrDefault()?.SicDevisId;
                var latestType = _devisStore.OrderByDescending(d => d.DateDevis).FirstOrDefault()?.TypeDevis;

                foreach (var d in _devisStore.Where(d => d.SicDevisId != latestId && d.TypeDevis == latestType && d.DateDevis < latestDate && d.IsActive))
                {
                    d.IsActive = false;
                    modified++;
                }

                return new UpdateResult.Acknowledged(modified, modified, null);
            });

            _mockRepository.Setup(r => r.devis).Returns(mockDevisCol.Object);
        }

        private IAsyncCursor<T> CreateCursor<T>(List<T> items)
        {
            var mockCursor = new Mock<IAsyncCursor<T>>();
            mockCursor.Setup(_ => _.Current).Returns(items.ToList());
            mockCursor.SetupSequence(_ => _.MoveNext(It.IsAny<CancellationToken>()))
                .Returns(true)
                .Returns(false);
            mockCursor.SetupSequence(_ => _.MoveNextAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(true)
                .ReturnsAsync(false);
            return mockCursor.Object;
        }

        [Fact]
        public async Task Test_A_NewQuote_InsertsExactlyOne()
        {
            // Arrange
            var branchement = new BranchementEntity
            {
                Id = ObjectId.GenerateNewId(),
                NumeroDemande = "BR-202608-0001",
                NumeroPrestationSic = "260568",
                Usr = "citoyen@test.tn"
            };
            _branchementsStore.Add(branchement);

            var oracleRows = new List<SicDevisBranchementRow>
            {
                new SicDevisBranchementRow
                {
                    IdDevis = "576724",
                    RefDevis = "DEV-2026-001",
                    LibDevis = "DEVIS TRAVAUX",
                    MntDevis = 3346.600m,
                    NumDos = "260568",
                    DteDevis = new DateTime(2026, 8, 15),
                    NomDos = "BRANCHEMENT",
                    Usr = "citoyen@test.tn",
                    AllPath = "/nuxeo/path/doc.pdf"
                }
            };
            _mockOracleReader.Setup(r => r.ListAllDevisDepuisGmfAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(oracleRows);

            var syncService = new GestionDevisSynchronisation(_mockRepository.Object, _mockOracleReader.Object, _mockLogger.Object);

            // Act
            var result = await syncService.SynchroniserDevisAsync();

            // Assert
            Assert.Equal(1, result.OracleRowsRead);
            Assert.Equal(1, result.QuotesInserted);
            Assert.Equal(0, result.QuotesUpdated);
            Assert.Single(_devisStore);
            Assert.Equal("576724", _devisStore[0].SicDevisId);
            Assert.Equal(3346.600m, _devisStore[0].Montant);
        }

        [Fact]
        public async Task Test_B_SameSyncTwice_StillExactlyOne_Idempotent()
        {
            // Arrange
            var branchement = new BranchementEntity
            {
                Id = ObjectId.GenerateNewId(),
                NumeroDemande = "BR-202608-0001",
                NumeroPrestationSic = "260568",
                Usr = "citoyen@test.tn"
            };
            _branchementsStore.Add(branchement);

            var oracleRows = new List<SicDevisBranchementRow>
            {
                new SicDevisBranchementRow
                {
                    IdDevis = "576724",
                    RefDevis = "DEV-2026-001",
                    LibDevis = "DEVIS TRAVAUX",
                    MntDevis = 3346.600m,
                    NumDos = "260568",
                    DteDevis = new DateTime(2026, 8, 15),
                    Usr = "citoyen@test.tn",
                    AllPath = "/nuxeo/doc.pdf"
                }
            };
            _mockOracleReader.Setup(r => r.ListAllDevisDepuisGmfAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(oracleRows);

            var syncService = new GestionDevisSynchronisation(_mockRepository.Object, _mockOracleReader.Object, _mockLogger.Object);

            // Act 1
            var res1 = await syncService.SynchroniserDevisAsync();

            // Act 2 (immediate re-run)
            var res2 = await syncService.SynchroniserDevisAsync();

            // Assert
            Assert.Equal(1, res1.QuotesInserted);
            Assert.Equal(1, res2.QuotesUpdated);
            Assert.Single(_devisStore); // Exactly one item, zero duplicates
        }

        [Fact]
        public async Task Test_C_AmountChanged_SameIdDevis_UpdatesQuote()
        {
            // Arrange
            var branchement = new BranchementEntity
            {
                Id = ObjectId.GenerateNewId(),
                NumeroDemande = "BR-202608-0001",
                NumeroPrestationSic = "260568",
                Usr = "citoyen@test.tn"
            };
            _branchementsStore.Add(branchement);

            var quote = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                ReferenceDevis = "DEV-2026-001",
                Montant = 3000.000m,
                NumeroPrestationSic = "260568",
                ValidatedByOffice = true, // Local state
                DateValidationOffice = DateTime.UtcNow
            };
            _devisStore.Add(quote);

            var oracleRows = new List<SicDevisBranchementRow>
            {
                new SicDevisBranchementRow
                {
                    IdDevis = "576724",
                    RefDevis = "DEV-2026-001",
                    LibDevis = "DEVIS TRAVAUX",
                    MntDevis = 3500.500m, // Changed amount
                    NumDos = "260568",
                    DteDevis = new DateTime(2026, 8, 20),
                    Usr = "citoyen@test.tn",
                    AllPath = "/nuxeo/path2.pdf"
                }
            };
            _mockOracleReader.Setup(r => r.ListAllDevisDepuisGmfAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(oracleRows);

            var syncService = new GestionDevisSynchronisation(_mockRepository.Object, _mockOracleReader.Object, _mockLogger.Object);

            // Act
            var res = await syncService.SynchroniserDevisAsync();

            // Assert
            Assert.Equal(1, res.QuotesUpdated);
            Assert.Equal(3500.500m, _devisStore[0].Montant);
            Assert.True(_devisStore[0].ValidatedByOffice); // Preserved local state
        }

        [Fact]
        public async Task Test_D_NumDosFindsOneBranchement_LinksCorrectly()
        {
            // Arrange
            var bId = ObjectId.GenerateNewId();
            var branchement = new BranchementEntity
            {
                Id = bId,
                NumeroDemande = "BR-202608-0099",
                NumeroPrestationSic = "209510",
                Usr = "amine@test.tn"
            };
            _branchementsStore.Add(branchement);

            var oracleRows = new List<SicDevisBranchementRow>
            {
                new SicDevisBranchementRow
                {
                    IdDevis = "999888",
                    RefDevis = "DEV-099",
                    LibDevis = "DEVIS SURVEILLANCE",
                    MntDevis = 1699.173m,
                    NumDos = "209510",
                    DteDevis = new DateTime(2026, 8, 1),
                    Usr = "amine@test.tn"
                }
            };
            _mockOracleReader.Setup(r => r.ListAllDevisDepuisGmfAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(oracleRows);

            var syncService = new GestionDevisSynchronisation(_mockRepository.Object, _mockOracleReader.Object, _mockLogger.Object);

            // Act
            var res = await syncService.SynchroniserDevisAsync();

            // Assert
            Assert.Equal(1, res.QuotesInserted);
            Assert.Equal(bId, _devisStore[0].BranchementId);
            Assert.Equal("BR-202608-0099", _devisStore[0].ReferenceDemande);
            Assert.Equal("209510", _devisStore[0].NumeroPrestationSic);
            Assert.Equal("amine@test.tn", _devisStore[0].CitizenLogin);
            Assert.Equal(DevisTypeMapping.TechnicalSupport, _devisStore[0].TypeDevis);
        }

        [Fact]
        public async Task Test_E_NumDosNoMatch_NotInserted_MarkedUnresolved()
        {
            // Arrange (no matching branchement in store)
            var oracleRows = new List<SicDevisBranchementRow>
            {
                new SicDevisBranchementRow
                {
                    IdDevis = "111222",
                    RefDevis = "DEV-111",
                    NumDos = "UNKNOWN_NUM_DOS",
                    MntDevis = 500m
                }
            };
            _mockOracleReader.Setup(r => r.ListAllDevisDepuisGmfAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(oracleRows);

            var syncService = new GestionDevisSynchronisation(_mockRepository.Object, _mockOracleReader.Object, _mockLogger.Object);

            // Act
            var res = await syncService.SynchroniserDevisAsync();

            // Assert
            Assert.Equal(1, res.QuotesUnresolved);
            Assert.Equal(0, res.QuotesInserted);
            Assert.Empty(_devisStore); // No incorrect or orphan business insertion
        }

        [Fact]
        public async Task Test_F_MultipleBranchementsForSameNumDos_Skipped_IntegrityWarning()
        {
            // Arrange
            _branchementsStore.Add(new BranchementEntity { Id = ObjectId.GenerateNewId(), NumeroPrestationSic = "DUP_NUM", Usr = "user1@test.tn" });
            _branchementsStore.Add(new BranchementEntity { Id = ObjectId.GenerateNewId(), NumeroPrestationSic = "DUP_NUM", Usr = "user2@test.tn" });

            var oracleRows = new List<SicDevisBranchementRow>
            {
                new SicDevisBranchementRow
                {
                    IdDevis = "333444",
                    RefDevis = "DEV-333",
                    NumDos = "DUP_NUM",
                    Usr = "unrelated_user@test.tn" // Conflicting/ambiguous
                }
            };
            _mockOracleReader.Setup(r => r.ListAllDevisDepuisGmfAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(oracleRows);

            var syncService = new GestionDevisSynchronisation(_mockRepository.Object, _mockOracleReader.Object, _mockLogger.Object);

            // Act
            var res = await syncService.SynchroniserDevisAsync();

            // Assert
            Assert.Equal(1, res.QuotesAmbiguous);
            Assert.Equal(0, res.QuotesInserted);
            Assert.Empty(_devisStore);
        }

        [Fact]
        public async Task Test_G_NewFullWorks_ReplacesOlderFullWorks_OldInactive_NewActive()
        {
            // Arrange
            var branchement = new BranchementEntity
            {
                Id = ObjectId.GenerateNewId(),
                NumeroDemande = "BR-RECALC-001",
                NumeroPrestationSic = "PREST-123",
                Usr = "user@test.tn"
            };
            _branchementsStore.Add(branchement);

            // Existing active FULL_WORKS quote
            var oldQuote = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "OLD-Q1",
                TypeDevis = DevisTypeMapping.FullWorks,
                NumeroPrestationSic = "PREST-123",
                DateDevis = new DateTime(2026, 1, 10),
                IsActive = true
            };
            _devisStore.Add(oldQuote);

            // New recalculation FULL_WORKS quote
            var oracleRows = new List<SicDevisBranchementRow>
            {
                new SicDevisBranchementRow
                {
                    IdDevis = "NEW-Q2",
                    RefDevis = "DEV-RECALC-002",
                    LibDevis = "DEVIS TRAVAUX", // FULL_WORKS
                    MntDevis = 4500m,
                    NumDos = "PREST-123",
                    DteDevis = new DateTime(2026, 8, 15), // Newer
                    Usr = "user@test.tn"
                }
            };
            _mockOracleReader.Setup(r => r.ListAllDevisDepuisGmfAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(oracleRows);

            var syncService = new GestionDevisSynchronisation(_mockRepository.Object, _mockOracleReader.Object, _mockLogger.Object);

            // Act
            var res = await syncService.SynchroniserDevisAsync();

            // Assert
            Assert.Equal(1, res.QuotesInserted);
            Assert.False(oldQuote.IsActive); // Old quote deactivated
            var newQuote = _devisStore.FirstOrDefault(d => d.SicDevisId == "NEW-Q2");
            Assert.NotNull(newQuote);
            Assert.True(newQuote.IsActive); // New quote active
        }

        [Fact]
        public async Task Test_H_TechnicalSupport_RemainsActive_WhenFullWorksRecalculated()
        {
            // Arrange
            var branchement = new BranchementEntity
            {
                Id = ObjectId.GenerateNewId(),
                NumeroDemande = "BR-BOTH-001",
                NumeroPrestationSic = "PREST-BOTH",
                Usr = "user@test.tn"
            };
            _branchementsStore.Add(branchement);

            // Existing TECHNICAL_SUPPORT quote
            var techSupportQuote = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "TECH-001",
                TypeDevis = DevisTypeMapping.TechnicalSupport,
                NumeroPrestationSic = "PREST-BOTH",
                DateDevis = new DateTime(2026, 1, 10),
                IsActive = true
            };
            _devisStore.Add(techSupportQuote);

            // Existing old FULL_WORKS quote
            var oldFullWorks = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "OLD-FW",
                TypeDevis = DevisTypeMapping.FullWorks,
                NumeroPrestationSic = "PREST-BOTH",
                DateDevis = new DateTime(2026, 1, 10),
                IsActive = true
            };
            _devisStore.Add(oldFullWorks);

            // New FULL_WORKS quote
            var oracleRows = new List<SicDevisBranchementRow>
            {
                new SicDevisBranchementRow
                {
                    IdDevis = "NEW-FW",
                    RefDevis = "DEV-FW-NEW",
                    LibDevis = "DEVIS TRAVAUX",
                    MntDevis = 5000m,
                    NumDos = "PREST-BOTH",
                    DteDevis = new DateTime(2026, 8, 20),
                    Usr = "user@test.tn"
                }
            };
            _mockOracleReader.Setup(r => r.ListAllDevisDepuisGmfAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(oracleRows);

            var syncService = new GestionDevisSynchronisation(_mockRepository.Object, _mockOracleReader.Object, _mockLogger.Object);

            // Act
            var res = await syncService.SynchroniserDevisAsync();

            // Assert
            Assert.True(techSupportQuote.IsActive); // TECHNICAL_SUPPORT preserved and untouched!
            Assert.False(oldFullWorks.IsActive);   // Older same-type quote deactivated
        }

        [Fact]
        public async Task Test_I_Credentials_NeverStoredInDevis()
        {
            // Arrange
            var branchement = new BranchementEntity { Id = ObjectId.GenerateNewId(), NumeroPrestationSic = "P1", Usr = "u1" };
            _branchementsStore.Add(branchement);

            var oracleRows = new List<SicDevisBranchementRow>
            {
                new SicDevisBranchementRow
                {
                    IdDevis = "ID_SEC_1",
                    NumDos = "P1",
                    Username = "TOP_SECRET_USER",
                    Password = "TOP_SECRET_PASSWORD",
                    Url = "http://internal-oracle:8080/secret",
                    AllPath = "/nuxeo/doc.pdf"
                }
            };
            _mockOracleReader.Setup(r => r.ListAllDevisDepuisGmfAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(oracleRows);

            var syncService = new GestionDevisSynchronisation(_mockRepository.Object, _mockOracleReader.Object, _mockLogger.Object);

            // Act
            await syncService.SynchroniserDevisAsync();

            // Assert
            var devis = _devisStore[0];
            Assert.Null(typeof(Devis).GetProperty("Username"));
            Assert.Null(typeof(Devis).GetProperty("Password"));
            Assert.Null(typeof(Devis).GetProperty("Url"));
        }

        [Fact]
        public async Task Test_J_NuxeoPath_StoredCorrectlyFromAllPath()
        {
            // Arrange
            var branchement = new BranchementEntity { Id = ObjectId.GenerateNewId(), NumeroPrestationSic = "P2", Usr = "u2" };
            _branchementsStore.Add(branchement);

            var expectedPath = "/onasdomaine/workspaces/Onas/7517513/3590721/Devis/Devis.pdf";
            var oracleRows = new List<SicDevisBranchementRow>
            {
                new SicDevisBranchementRow
                {
                    IdDevis = "ID_PATH_1",
                    NumDos = "P2",
                    AllPath = expectedPath
                }
            };
            _mockOracleReader.Setup(r => r.ListAllDevisDepuisGmfAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(oracleRows);

            var syncService = new GestionDevisSynchronisation(_mockRepository.Object, _mockOracleReader.Object, _mockLogger.Object);

            // Act
            await syncService.SynchroniserDevisAsync();

            // Assert
            Assert.Equal(expectedPath, _devisStore[0].NuxeoPath);
        }

        [Fact]
        public async Task Test_K_Resync_Preserves_Office_Validation()
        {
            // Arrange
            var branchementId = ObjectId.GenerateNewId();
            var branchement = new BranchementEntity { Id = branchementId, NumeroPrestationSic = "P_RESYNC_1", Usr = "user_k" };
            _branchementsStore.Add(branchement);

            var validationDate = DateTime.UtcNow.AddDays(-2);
            var existingDevis = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "SIC_RESYNC_1",
                ReferenceDevis = "REF-2026-001",
                TypeDevis = "FULL_WORKS",
                NumeroPrestationSic = "P_RESYNC_1",
                BranchementId = branchementId,
                Montant = 977.800m,
                ValidatedByOffice = true,
                DateValidationOffice = validationDate,
                IsActive = true
            };
            _devisStore.Add(existingDevis);

            var oracleRows = new List<SicDevisBranchementRow>
            {
                new SicDevisBranchementRow
                {
                    IdDevis = "SIC_RESYNC_1",
                    RefDevis = "REF-2026-001",
                    NumDos = "P_RESYNC_1",
                    LibDevis = "DEVIS TRAVAUX",
                    MntDevis = 977.800m,
                    DteDevis = DateTime.UtcNow.AddDays(-100),
                    AllPath = "/nuxeo/doc.pdf"
                }
            };
            _mockOracleReader.Setup(r => r.ListAllDevisDepuisGmfAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(oracleRows);

            var syncService = new GestionDevisSynchronisation(_mockRepository.Object, _mockOracleReader.Object, _mockLogger.Object);

            // Act: re-synchronize from Oracle
            await syncService.SynchroniserDevisAsync();

            // Assert: ValidatedByOffice and DateValidationOffice were preserved!
            var syncedQuote = _devisStore.First(d => d.SicDevisId == "SIC_RESYNC_1");
            Assert.True(syncedQuote.ValidatedByOffice);
            Assert.Equal(validationDate, syncedQuote.DateValidationOffice);
        }

        [Fact]
        public async Task Test_L_New_Sic_Recalculation_Does_Not_Inherit_Office_Validation()
        {
            // Arrange
            var branchementId = ObjectId.GenerateNewId();
            var branchement = new BranchementEntity { Id = branchementId, NumeroPrestationSic = "P_RECALC_1", Usr = "user_l" };
            _branchementsStore.Add(branchement);

            // Old quote had been office-validated
            var oldQuote = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "SIC_OLD_1",
                ReferenceDevis = "REF-OLD",
                TypeDevis = "FULL_WORKS",
                NumeroPrestationSic = "P_RECALC_1",
                BranchementId = branchementId,
                Montant = 900.000m,
                ValidatedByOffice = true,
                DateValidationOffice = DateTime.UtcNow.AddDays(-5),
                IsActive = true
            };
            _devisStore.Add(oldQuote);

            // Oracle SIC sends a new recalculated quote with a different ID
            var oracleRows = new List<SicDevisBranchementRow>
            {
                new SicDevisBranchementRow
                {
                    IdDevis = "SIC_NEW_2",
                    RefDevis = "REF-NEW",
                    NumDos = "P_RECALC_1",
                    LibDevis = "DEVIS TRAVAUX",
                    MntDevis = 950.000m,
                    DteDevis = DateTime.UtcNow,
                    AllPath = "/nuxeo/doc_new.pdf"
                }
            };
            _mockOracleReader.Setup(r => r.ListAllDevisDepuisGmfAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(oracleRows);

            var syncService = new GestionDevisSynchronisation(_mockRepository.Object, _mockOracleReader.Object, _mockLogger.Object);

            // Act
            await syncService.SynchroniserDevisAsync();

            // Assert: New quote does NOT inherit office validation!
            var newQuote = _devisStore.First(d => d.SicDevisId == "SIC_NEW_2");
            Assert.False(newQuote.ValidatedByOffice);
            Assert.Null(newQuote.DateValidationOffice);
            Assert.True(newQuote.IsActive);
        }

        [Theory]
        [InlineData("1")]
        [InlineData("0")]
        [InlineData("O")]
        [InlineData("N")]
        [InlineData(null)]
        public async Task SynchroniserDevis_Persists_DroitFacilite_From_Oracle(string oracleDroitFacilite)
        {
            // Arrange
            var branchId = ObjectId.GenerateNewId();
            _branchementsStore.Add(new BranchementEntity
            {
                Id = branchId,
                NumeroDemande = "BR-2026-FAC",
                NumeroPrestationSic = "PREST_FAC_1",
                Usr = "citoyen1"
            });

            var oracleRows = new List<SicDevisBranchementRow>
            {
                new SicDevisBranchementRow
                {
                    IdDevis = "SIC_FAC_100",
                    RefDevis = "DEV-FAC-100",
                    NumDos = "PREST_FAC_1",
                    LibDevis = "DEVIS TRAVAUX",
                    MntDevis = 977.800m,
                    DteDevis = DateTime.UtcNow,
                    NomDos = "BRANCHEMENT INDIVIDUEL CLIENT SONEDE",
                    DroitFacilite = oracleDroitFacilite
                }
            };

            _mockOracleReader.Setup(r => r.ListAllDevisDepuisGmfAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(oracleRows);

            var syncService = new GestionDevisSynchronisation(_mockRepository.Object, _mockOracleReader.Object, _mockLogger.Object);

            // Act
            var result = await syncService.SynchroniserDevisAsync();

            // Assert
            Assert.Equal(1, result.QuotesInserted);
            var saved = _devisStore.FirstOrDefault(d => d.SicDevisId == "SIC_FAC_100");
            Assert.NotNull(saved);
            Assert.Equal(oracleDroitFacilite, saved.DroitFacilite);
        }
    }
}
