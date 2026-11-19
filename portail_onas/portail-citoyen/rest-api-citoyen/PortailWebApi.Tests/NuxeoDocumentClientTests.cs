using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GestionMetier.PaiementDevis;
using IGestionMetier.PaiementDevis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Moq;
using Moq.Protected;
using ObjetMetier;
using ObjetMetier.PaiementDevis;
using PortailWebApi.Controllers.PaiementDevis;
using Xunit;
using BranchementEntity = ObjetMetier.Branchement.Branchement;

namespace PortailWebApi.Tests
{
    public class NuxeoDocumentClientTests
    {
        private readonly NuxeoSettings _settings;
        private readonly IOptions<NuxeoSettings> _options;
        private readonly Mock<ILogger<NuxeoDocumentClient>> _mockLogger;

        public NuxeoDocumentClientTests()
        {
            _settings = new NuxeoSettings
            {
                BaseUrl = "http://172.16.50.15:8082/nuxeo/webservices/nuxeoremoting/getDocumentBlobsPath",
                Username = "ONASUSER",
                Password = "SECRET_PASSWORD",
                TimeoutSeconds = 5,
                MaxDocumentSizeMb = 10
            };
            _options = Options.Create(_settings);
            _mockLogger = new Mock<ILogger<NuxeoDocumentClient>>();
        }

        private HttpClient CreateMockHttpClient(HttpResponseMessage responseMessage)
        {
            var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
            handlerMock
               .Protected()
               .Setup<Task<HttpResponseMessage>>(
                  "SendAsync",
                  ItExpr.IsAny<HttpRequestMessage>(),
                  ItExpr.IsAny<CancellationToken>()
               )
               .ReturnsAsync(responseMessage)
               .Verifiable();

            return new HttpClient(handlerMock.Object);
        }

        [Fact]
        public async Task Test_A_ValidSoap_ExtractsValidPdfBytes()
        {
            // Arrange: Valid PDF %PDF-1.5 in Base64
            var samplePdfBytes = Encoding.ASCII.GetBytes("%PDF-1.5 Sample Content For Testing ONAS Quote Document Retrieval");
            var base64Pdf = Convert.ToBase64String(samplePdfBytes);

            var soapXml = $@"<soap:Envelope xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"">
  <soap:Body>
    <ns2:getDocumentBlobsPathResponse xmlns:ns2=""http://ws.platform.ecm.nuxeo.org/"">
      <return>
        <blob>{base64Pdf}</blob>
        <encoding>UTF-8</encoding>
        <mimeType>application/pdf</mimeType>
        <name>Devis.pdf</name>
      </return>
    </ns2:getDocumentBlobsPathResponse>
  </soap:Body>
</soap:Envelope>";

            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(soapXml, Encoding.UTF8, "text/xml")
            };

            var httpClient = CreateMockHttpClient(response);
            var client = new NuxeoDocumentClient(httpClient, _options, _mockLogger.Object);

            // Act
            var result = await client.GetDocumentPdfBytesAsync("/onasdomaine/workspaces/Onas/Devis.pdf");

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Length >= 5);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(result, 0, 5));
            Assert.Equal(samplePdfBytes, result);
        }

        [Fact]
        public async Task Test_B_InvalidBase64_ThrowsControlledException()
        {
            // Arrange: Valid XML with invalid Base64 string
            var soapXml = @"<soap:Envelope xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"">
  <soap:Body>
    <ns2:getDocumentBlobsPathResponse xmlns:ns2=""http://ws.platform.ecm.nuxeo.org/"">
      <return>
        <blob>NOT_A_VALID_BASE64_STRING_WITH_INVALID_CHARS???===</blob>
      </return>
    </ns2:getDocumentBlobsPathResponse>
  </soap:Body>
</soap:Envelope>";

            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(soapXml, Encoding.UTF8, "text/xml")
            };

            var httpClient = CreateMockHttpClient(response);
            var client = new NuxeoDocumentClient(httpClient, _options, _mockLogger.Object);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => client.GetDocumentPdfBytesAsync("/path/to/corrupted.pdf")
            );

            Assert.Contains("Base64 invalide", ex.Message);
            Assert.DoesNotContain("SECRET_PASSWORD", ex.Message);
        }

        [Fact]
        public async Task Test_C_MissingReturnNode_ThrowsControlledException()
        {
            // Arrange: Response without <return> node
            var soapXml = @"<soap:Envelope xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"">
  <soap:Body>
    <ns2:getDocumentBlobsPathResponse xmlns:ns2=""http://ws.platform.ecm.nuxeo.org/"">
      <empty>Nothing here</empty>
    </ns2:getDocumentBlobsPathResponse>
  </soap:Body>
</soap:Envelope>";

            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(soapXml, Encoding.UTF8, "text/xml")
            };

            var httpClient = CreateMockHttpClient(response);
            var client = new NuxeoDocumentClient(httpClient, _options, _mockLogger.Object);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => client.GetDocumentPdfBytesAsync("/path/to/empty.pdf")
            );

            Assert.Contains("manquant", ex.Message);
        }

        [Fact]
        public async Task Test_D_HttpFailure_ThrowsControlledException()
        {
            // Arrange: HTTP 500 Internal Server Error
            var response = new HttpResponseMessage(HttpStatusCode.InternalServerError)
            {
                Content = new StringContent("Server Error", Encoding.UTF8, "text/plain")
            };

            var httpClient = CreateMockHttpClient(response);
            var client = new NuxeoDocumentClient(httpClient, _options, _mockLogger.Object);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<HttpRequestException>(
                () => client.GetDocumentPdfBytesAsync("/path/to/server_error.pdf")
            );

            Assert.Contains("500", ex.Message);
        }

        [Fact]
        public async Task Test_E_PdfMagicInvalid_Rejected()
        {
            // Arrange: Valid Base64, but plain text instead of PDF
            var nonPdfBytes = Encoding.ASCII.GetBytes("<!DOCTYPE html><html><body>This is an HTML page, not a PDF</body></html>");
            var base64NonPdf = Convert.ToBase64String(nonPdfBytes);

            var soapXml = $@"<soap:Envelope xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"">
  <soap:Body>
    <ns2:getDocumentBlobsPathResponse xmlns:ns2=""http://ws.platform.ecm.nuxeo.org/"">
      <return>
        <blob>{base64NonPdf}</blob>
      </return>
    </ns2:getDocumentBlobsPathResponse>
  </soap:Body>
</soap:Envelope>";

            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(soapXml, Encoding.UTF8, "text/xml")
            };

            var httpClient = CreateMockHttpClient(response);
            var client = new NuxeoDocumentClient(httpClient, _options, _mockLogger.Object);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => client.GetDocumentPdfBytesAsync("/path/not_pdf.txt")
            );

            Assert.Contains("pas un fichier PDF valide", ex.Message);
        }

        [Fact]
        public async Task Test_F_AuthorizationOwnership_Success()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var username = "authenticated_citizen@test.tn";

            var demand = new BranchementEntity
            {
                Id = demandeId,
                NumeroDemande = "BR-AUTH-001",
                Usr = username,
                NumeroPrestationSic = "PREST-999"
            };

            var devis = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                ReferenceDevis = "2026-002653",
                BranchementId = demandeId,
                NumeroPrestationSic = "PREST-999",
                NuxeoPath = "/onasdomaine/workspaces/Onas/Devis.pdf",
                CitizenLogin = username
            };

            var settingsOptions = Options.Create(new Settings { UploadRootPath = Path.GetTempPath() });
            var mockRepo = new Mock<MongoRepository>();

            var mockBranchementCol = MockCollection(new List<BranchementEntity> { demand });
            mockRepo.Setup(r => r.branchements).Returns(mockBranchementCol.Object);

            var mockDevisCol = MockCollection(new List<Devis> { devis });
            mockRepo.Setup(r => r.devis).Returns(mockDevisCol.Object);

            var validPdf = Encoding.ASCII.GetBytes("%PDF-1.5 Real Synchronized Devis ONAS PDF Content");
            var mockNuxeo = new Mock<INuxeoDocumentClient>();
            mockNuxeo.Setup(n => n.GetDocumentPdfBytesAsync(devis.NuxeoPath, It.IsAny<CancellationToken>()))
                     .ReturnsAsync(validPdf);

            var service = new GestionPaiementDevis(
                mockRepo.Object,
                new Mock<ISicQuoteProvider>().Object,
                new Mock<IClickToPayGateway>().Object,
                settingsOptions,
                new Mock<ILogger<GestionPaiementDevis>>().Object,
                mockNuxeo.Object
            );

            // Act
            var result = await service.GetQuotePdfAsync(demandeId.ToString(), "576724", username);

            // Assert
            Assert.NotNull(result.FileStream);
            Assert.Equal("application/pdf", result.MimeType);
            Assert.Equal("Devis_ONAS_2026-002653.pdf", result.FileName);

            using var ms = new MemoryStream();
            await result.FileStream.CopyToAsync(ms);
            Assert.Equal(validPdf, ms.ToArray());
        }

        [Fact]
        public async Task Test_G_AuthorizationOwnership_Failure_OtherCitizenBlocked()
        {
            // Arrange
            var demandeId = ObjectId.GenerateNewId();
            var legitOwner = "legit_citizen@test.tn";
            var attacker = "attacker_citizen@test.tn";

            var demand = new BranchementEntity
            {
                Id = demandeId,
                NumeroDemande = "BR-AUTH-002",
                Usr = legitOwner,
                NumeroPrestationSic = "PREST-777"
            };

            var devis = new Devis
            {
                Id = ObjectId.GenerateNewId(),
                SicDevisId = "576724",
                BranchementId = demandeId,
                NuxeoPath = "/secret/devis.pdf",
                CitizenLogin = legitOwner
            };

            var settingsOptions = Options.Create(new Settings { UploadRootPath = Path.GetTempPath() });
            var mockRepo = new Mock<MongoRepository>();

            var mockBranchementCol = MockCollection(new List<BranchementEntity> { demand });
            mockRepo.Setup(r => r.branchements).Returns(mockBranchementCol.Object);

            var mockDevisCol = MockCollection(new List<Devis> { devis });
            mockRepo.Setup(r => r.devis).Returns(mockDevisCol.Object);

            var mockNuxeo = new Mock<INuxeoDocumentClient>();

            var service = new GestionPaiementDevis(
                mockRepo.Object,
                new Mock<ISicQuoteProvider>().Object,
                new Mock<IClickToPayGateway>().Object,
                settingsOptions,
                new Mock<ILogger<GestionPaiementDevis>>().Object,
                mockNuxeo.Object
            );

            // Act & Assert: Attacker attempts to access legit owner's devis
            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => service.GetQuotePdfAsync(demandeId.ToString(), "576724", attacker)
            );

            // Verify Nuxeo was NEVER called
            mockNuxeo.Verify(n => n.GetDocumentPdfBytesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public void Test_H_CredentialsNeverReturnedInDtoOrError()
        {
            // Verify that Devis entity and DTO classes do not expose password/username
            var devisProperties = typeof(Devis).GetProperties();
            Assert.DoesNotContain(devisProperties, p => p.Name.Equals("Password", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(devisProperties, p => p.Name.Equals("Username", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(devisProperties, p => p.Name.Equals("Url", StringComparison.OrdinalIgnoreCase));

            var contextProperties = typeof(PaymentQuoteContextDto).GetProperties();
            Assert.DoesNotContain(contextProperties, p => p.Name.Equals("Password", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(contextProperties, p => p.Name.Equals("Username", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(contextProperties, p => p.Name.Equals("BaseUrl", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void Test_I_NuxeoPathNeverReturnedInCitizenDto()
        {
            // Verify NuxeoPath is not present on citizen-facing DTOs
            var contextProperties = typeof(PaymentQuoteContextDto).GetProperties();
            Assert.DoesNotContain(contextProperties, p => p.Name.Equals("NuxeoPath", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(contextProperties, p => p.Name.Equals("AllPath", StringComparison.OrdinalIgnoreCase));

            var quoteResultProperties = typeof(SicQuoteContextResult).GetProperties();
            Assert.DoesNotContain(quoteResultProperties, p => p.Name.Equals("NuxeoPath", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(quoteResultProperties, p => p.Name.Equals("AllPath", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public async Task Test_J_PreviewAndDownloadDispositionCorrect()
        {
            // Arrange
            var mockService = new Mock<IPaiementDevisService>();
            var sampleStream = new MemoryStream(Encoding.ASCII.GetBytes("%PDF-1.5 Dummy"));
            mockService.Setup(s => s.GetQuotePdfAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                       .ReturnsAsync((sampleStream, "application/pdf", "Devis_ONAS_2026-002653.pdf"));

            var controller = new PaiementDevisController(mockService.Object, new Mock<ILogger<PaiementDevisController>>().Object);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };
            controller.HttpContext.Request.Headers["Authorization"] = "Bearer test_token";
            controller.HttpContext.Request.Headers["LoginHeader"] = "citizen@test.tn";

            // Act 1: download = false (Preview)
            var previewResult = await controller.DownloadQuotePdf("demande_id", "quote_id", download: false, CancellationToken.None);

            // Assert 1: Inline disposition
            Assert.IsType<FileStreamResult>(previewResult);
            var fileStreamResult = (FileStreamResult)previewResult;
            Assert.Equal("application/pdf", fileStreamResult.ContentType);
            Assert.Contains("inline", controller.Response.Headers["Content-Disposition"].ToString());

            // Act 2: download = true (Download attachment)
            var downloadResult = await controller.DownloadQuotePdf("demande_id", "quote_id", download: true, CancellationToken.None);

            // Assert 2: Attachment disposition with filename
            Assert.IsType<FileStreamResult>(downloadResult);
            var downloadStreamResult = (FileStreamResult)downloadResult;
            Assert.Equal("application/pdf", downloadStreamResult.ContentType);
            Assert.Equal("Devis_ONAS_2026-002653.pdf", downloadStreamResult.FileDownloadName);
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

            return mockCollection;
        }
    }
}
