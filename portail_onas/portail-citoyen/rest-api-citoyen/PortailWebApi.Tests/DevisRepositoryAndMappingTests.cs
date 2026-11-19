using GMF.GestionMetierGmf.PaiementDevis;
using MongoDB.Bson;
using Moq;
using ObjetMetier;
using ObjetMetier.PaiementDevis;
using System;
using System.Data;
using Xunit;

namespace PortailWebApi.Tests
{
    public class DevisRepositoryAndMappingTests
    {
        [Theory]
        [InlineData("DEVIS TRAVAUX", DevisTypeMapping.FullWorks)]
        [InlineData("devis travaux", DevisTypeMapping.FullWorks)]
        [InlineData(" DEVIS TRAVAUX ", DevisTypeMapping.FullWorks)]
        [InlineData("TRAVAUX COMPLETS", DevisTypeMapping.FullWorks)]
        public void TypeMapping_DevisTravaux_MapsTo_FullWorks(string oracleLib, string expected)
        {
            var result = DevisTypeMapping.MapOracleLibToTypeDevis(oracleLib);
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData("DEVIS SURVEILLANCE", DevisTypeMapping.TechnicalSupport)]
        [InlineData("devis surveillance", DevisTypeMapping.TechnicalSupport)]
        [InlineData(" DEVIS SURVEILLANCE ", DevisTypeMapping.TechnicalSupport)]
        [InlineData("ACCOMPAGNEMENT TECHNIQUE", DevisTypeMapping.TechnicalSupport)]
        public void TypeMapping_DevisSurveillance_MapsTo_TechnicalSupport(string oracleLib, string expected)
        {
            var result = DevisTypeMapping.MapOracleLibToTypeDevis(oracleLib);
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData("DEVIS INCONNU")]
        [InlineData("AUTRE PRESTATION")]
        [InlineData("RANDOM_TEXT")]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void TypeMapping_UnknownOrInvalid_Returns_Unknown_NeverDefaultsToFullWorks(string oracleLib)
        {
            var result = DevisTypeMapping.MapOracleLibToTypeDevis(oracleLib);
            Assert.Equal(DevisTypeMapping.Unknown, result);
            Assert.NotEqual(DevisTypeMapping.FullWorks, result);
            Assert.NotEqual(DevisTypeMapping.TechnicalSupport, result);
        }

        [Fact]
        public void SicDevisBranchementRow_ToDevisEntity_NeverCopiesCredentials()
        {
            var row = new SicDevisBranchementRow
            {
                IdDevis = "543540",
                RefDevis = "DEV-2026-001",
                LibDevis = "DEVIS TRAVAUX",
                MntDevis = 3346.600m,
                NumDos = "260568",
                DteDevis = new DateTime(2026, 8, 15),
                NomDos = "SIMPLE_BRANCHEMENT",
                Usr = "citoyen@test.tn",
                Username = "ONASUSER",
                Password = "SECRET_PASSWORD_123",
                Url = "http://172.16.50.15:8082/nuxeo/webservices",
                AllPath = "/onasdomaine/workspaces/Onas/7517513/3590721/Devis/Devis.pdf"
            };

            var demandeObjectId = ObjectId.GenerateNewId();
            var devis = row.ToDevisEntity(demandeObjectId, "BR-202608-0001");

            // Assert credentials are NOT in Devis entity
            var devisType = typeof(Devis);
            Assert.Null(devisType.GetProperty("Username"));
            Assert.Null(devisType.GetProperty("Password"));
            Assert.Null(devisType.GetProperty("Url"));

            // Assert NuxeoPath is copied from AllPath
            Assert.Equal("/onasdomaine/workspaces/Onas/7517513/3590721/Devis/Devis.pdf", devis.NuxeoPath);

            // Assert financial amount is exact decimal
            Assert.Equal(3346.600m, devis.Montant);
            Assert.Equal("TND", devis.Devise);

            // Assert identifiers and relations
            Assert.Equal("543540", devis.SicDevisId);
            Assert.Equal("260568", devis.NumeroPrestationSic);
            Assert.Equal(demandeObjectId, devis.BranchementId);
            Assert.Equal("BR-202608-0001", devis.ReferenceDemande);
            Assert.Equal("citoyen@test.tn", devis.CitizenLogin);
            Assert.Equal("FULL_WORKS", devis.TypeDevis);

            // Assert passive lifecycle
            Assert.False(devis.IsExpired);
            Assert.False(devis.ValidatedByOffice);
            Assert.True(devis.IsActive);
            Assert.Equal(new DateTime(2026, 8, 15).AddDays(90), devis.DateExpiration);
        }

        [Fact]
        public void GestionGmfDevisBranchement_CreateFromReader_ParsesFinancialDecimalsAndStringsCorrectly()
        {
            var mockReader = new Mock<IDataReader>();

            // Setup ordinals
            mockReader.Setup(r => r.GetOrdinal("ID_DEVIS")).Returns(0);
            mockReader.Setup(r => r.GetOrdinal("REF_DEVIS")).Returns(1);
            mockReader.Setup(r => r.GetOrdinal("LIB_DEVIS")).Returns(2);
            mockReader.Setup(r => r.GetOrdinal("MNT_DEVIS")).Returns(3);
            mockReader.Setup(r => r.GetOrdinal("NUM_DOS")).Returns(4);
            mockReader.Setup(r => r.GetOrdinal("DTE_DEVIS")).Returns(5);
            mockReader.Setup(r => r.GetOrdinal("NOM_DOS")).Returns(6);
            mockReader.Setup(r => r.GetOrdinal("USR")).Returns(7);
            mockReader.Setup(r => r.GetOrdinal("USERNAME")).Returns(8);
            mockReader.Setup(r => r.GetOrdinal("PASSWORD")).Returns(9);
            mockReader.Setup(r => r.GetOrdinal("URL")).Returns(10);
            mockReader.Setup(r => r.GetOrdinal("ALL_PATH")).Returns(11);

            // Not DBNull
            mockReader.Setup(r => r.IsDBNull(It.IsAny<int>())).Returns(false);

            // Return values
            mockReader.Setup(r => r.GetValue(0)).Returns("  543540  ");
            mockReader.Setup(r => r.GetValue(1)).Returns("REF-DEV-099");
            mockReader.Setup(r => r.GetValue(2)).Returns("DEVIS SURVEILLANCE");
            mockReader.Setup(r => r.GetValue(3)).Returns(1699.173m);
            mockReader.Setup(r => r.GetValue(4)).Returns(" 209510 ");
            mockReader.Setup(r => r.GetValue(5)).Returns(new DateTime(2026, 7, 20));
            mockReader.Setup(r => r.GetValue(6)).Returns("DEMANDE_BRANCHEMENT");
            mockReader.Setup(r => r.GetValue(7)).Returns("hamdi.amine@onas.tn");
            mockReader.Setup(r => r.GetValue(8)).Returns("ONASUSER");
            mockReader.Setup(r => r.GetValue(9)).Returns("ONASUSER");
            mockReader.Setup(r => r.GetValue(10)).Returns("http://172.16.50.15:8082");
            mockReader.Setup(r => r.GetValue(11)).Returns("/path/to/doc.pdf");

            var row = GestionGmfDevisBranchement.CreateFromReader(mockReader.Object);

            Assert.NotNull(row);
            Assert.Equal("543540", row.IdDevis);
            Assert.Equal("REF-DEV-099", row.RefDevis);
            Assert.Equal("DEVIS SURVEILLANCE", row.LibDevis);
            Assert.Equal(1699.173m, row.MntDevis);
            Assert.Equal("209510", row.NumDos);
            Assert.Equal(new DateTime(2026, 7, 20), row.DteDevis);
            Assert.Equal("DEMANDE_BRANCHEMENT", row.NomDos);
            Assert.Equal("hamdi.amine@onas.tn", row.Usr);
            Assert.Equal("/path/to/doc.pdf", row.AllPath);

            // Conversion to Devis entity
            var devis = row.ToDevisEntity();
            Assert.Equal(DevisTypeMapping.TechnicalSupport, devis.TypeDevis);
            Assert.Equal(1699.173m, devis.Montant);
            Assert.Equal("209510", devis.NumeroPrestationSic);
            Assert.Equal("543540", devis.SicDevisId);
        }

        [Fact]
        public void Devis_DefaultValues_AreProperlyInitialized()
        {
            var devis = new Devis();
            Assert.Equal("TND", devis.Devise);
            Assert.True(devis.IsActive);
            Assert.False(devis.IsExpired);
            Assert.False(devis.ValidatedByOffice);
            Assert.Null(devis.IdString);
            Assert.Null(devis.DroitFacilite);
        }

        [Fact]
        public void SicDevisBranchementRow_Copies_DroitFacilite()
        {
            var row = new SicDevisBranchementRow
            {
                IdDevis = "12345",
                RefDevis = "DEV-01",
                LibDevis = "DEVIS TRAVAUX",
                DroitFacilite = "O"
            };

            var devis = row.ToDevisEntity();
            Assert.Equal("O", devis.DroitFacilite);
        }

        [Fact]
        public void LiveOracle_CreateFromReader_Parses_DroitFacilite_For_576724()
        {
            string connStr = "User Id=gmf_crm;Password=gmf_crm;Data Source=10.4.3.20:1521/DBSIC;";
            using (var con = new Oracle.ManagedDataAccess.Client.OracleConnection(connStr))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = "SELECT ID_DEVIS, REF_DEVIS, LIB_DEVIS, MNT_DEVIS, NUM_DOS, DTE_DEVIS, NOM_DOS, USR, USERNAME, PASSWORD, URL, ALL_PATH, DROIT_FACILITE FROM GMF_CRM.V_PORT_DEVIS_BRANCHEMENT WHERE ID_DEVIS = 576724";
                    using (var reader = cmd.ExecuteReader())
                    {
                        Assert.True(reader.Read(), "Oracle row 576724 must exist.");
                        var row = GestionGmfDevisBranchement.CreateFromReader(reader);
                        Assert.Equal("576724", row.IdDevis);
                        Assert.Equal("2026-002653", row.RefDevis);
                        Assert.Equal("1", row.DroitFacilite);

                        var entity = row.ToDevisEntity();
                        Assert.Equal("1", entity.DroitFacilite);
                    }
                }
            }
        }

        [Fact]
        public async System.Threading.Tasks.Task LiveSync_Quote_576724_Persists_DroitFacilite_In_MongoDB()
        {
            var repo = new MongoRepository("localhost:27017", "ng2_portail", "arabsoft", "arabsoft");
            var oracleRepo = new GestionGmfDevisBranchement();
            var sync = new GestionMetier.PaiementDevis.GestionDevisSynchronisation(repo, oracleRepo);
            var syncResult = await sync.SynchroniserDevisAsync();
            Assert.True((syncResult.QuotesInserted + syncResult.QuotesUpdated) > 0);

            var filter = MongoDB.Driver.Builders<Devis>.Filter.Eq(d => d.SicDevisId, "576724");
            using (var cursor = await repo.devis.FindAsync<Devis>(filter))
            {
                Assert.True(await cursor.MoveNextAsync());
                var devisInDb = System.Linq.Enumerable.FirstOrDefault(cursor.Current);
                Assert.NotNull(devisInDb);
                Assert.Equal("1", devisInDb.DroitFacilite);
            }
        }
    }
}
