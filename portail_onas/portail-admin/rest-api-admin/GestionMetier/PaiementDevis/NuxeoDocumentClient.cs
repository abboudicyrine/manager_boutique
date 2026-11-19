using IGestionMetier.PaiementDevis;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObjetMetier.PaiementDevis;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace GestionMetier.PaiementDevis
{
    public class NuxeoDocumentClient : INuxeoDocumentClient
    {
        private readonly HttpClient _httpClient;
        private readonly NuxeoSettings _settings;
        private readonly ILogger<NuxeoDocumentClient> _logger;

        public NuxeoDocumentClient(
            HttpClient httpClient,
            IOptions<NuxeoSettings> settings,
            ILogger<NuxeoDocumentClient> logger = null)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _settings = settings?.Value ?? new NuxeoSettings();
            _logger = logger;
        }

        public async Task<byte[]> GetDocumentPdfBytesAsync(string nuxeoPath, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(nuxeoPath))
            {
                throw new ArgumentException("Le chemin Nuxeo ne peut pas être vide.", nameof(nuxeoPath));
            }

            var stopwatch = Stopwatch.StartNew();
            _logger?.LogInformation("Début récupération document Nuxeo");

            var soapPayload = BuildSoapEnvelope(_settings.Username, _settings.Password, nuxeoPath);
            using var request = new HttpRequestMessage(HttpMethod.Post, _settings.BaseUrl);
            request.Content = new StringContent(soapPayload, Encoding.UTF8, "text/xml");

            HttpResponseMessage response;
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                int timeoutSec = _settings.TimeoutSeconds > 0 ? _settings.TimeoutSeconds : 60;
                cts.CancelAfter(TimeSpan.FromSeconds(timeoutSec));

                response = await _httpClient.SendAsync(request, cts.Token);
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger?.LogError(ex, "Timeout lors de la communication avec le serveur Nuxeo.");
                throw new TimeoutException("Le serveur Nuxeo n'a pas répondu dans le délai imparti.");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur de communication avec le serveur Nuxeo.");
                throw new HttpRequestException("Impossible de contacter le serveur Nuxeo.", ex);
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger?.LogError("Nuxeo a répondu avec le statut HTTP {StatusCode}", (int)response.StatusCode);
                throw new HttpRequestException($"Le serveur Nuxeo a retourné une erreur HTTP {(int)response.StatusCode}.");
            }

            var responseXml = await response.Content.ReadAsStringAsync();
            var pdfBytes = ExtractAndValidatePdf(responseXml);

            stopwatch.Stop();
            _logger?.LogInformation("Document Nuxeo extrait et validé avec succès ({ByteCount} octets en {ElapsedMs}ms)",
                pdfBytes.Length, stopwatch.ElapsedMilliseconds);

            return pdfBytes;
        }

        public static string BuildSoapEnvelope(string username, string password, string nuxeoPath)
        {
            XNamespace soapenv = "http://schemas.xmlsoap.org/soap/envelope/";
            XNamespace ws = "http://ws.platform.ecm.nuxeo.org/";

            var doc = new XDocument(
                new XDeclaration("1.0", "UTF-8", null),
                new XElement(soapenv + "Envelope",
                    new XAttribute(XNamespace.Xmlns + "soapenv", soapenv.NamespaceName),
                    new XAttribute(XNamespace.Xmlns + "ws", ws.NamespaceName),
                    new XElement(soapenv + "Header"),
                    new XElement(soapenv + "Body",
                        new XElement(ws + "getDocumentBlobsPath",
                            new XElement("username", username ?? string.Empty),
                            new XElement("password", password ?? string.Empty),
                            new XElement("path", nuxeoPath ?? string.Empty)
                        )
                    )
                )
            );

            return doc.ToString();
        }

        public byte[] ExtractAndValidatePdf(string soapResponseXml)
        {
            if (string.IsNullOrWhiteSpace(soapResponseXml))
            {
                throw new InvalidOperationException("La réponse reçue du serveur Nuxeo est vide.");
            }

            XDocument doc;
            try
            {
                doc = XDocument.Parse(soapResponseXml);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Échec de l'analyse du XML SOAP retourné par Nuxeo.");
                throw new InvalidOperationException("Réponse XML SOAP Nuxeo invalide ou corrompue.");
            }

            // Look for <return> element anywhere in document (namespace-agnostic)
            var returnElem = doc.Descendants()
                .FirstOrDefault(e => string.Equals(e.Name.LocalName, "return", StringComparison.OrdinalIgnoreCase));

            if (returnElem == null)
            {
                _logger?.LogError("Élément <return> introuvable dans la réponse SOAP Nuxeo.");
                throw new InvalidOperationException("Élément <return> manquant dans la réponse Nuxeo.");
            }

            // Look for <blob> inside <return>, otherwise use <return> text directly
            var blobElem = returnElem.Descendants()
                .FirstOrDefault(e => string.Equals(e.Name.LocalName, "blob", StringComparison.OrdinalIgnoreCase));

            string base64Content = blobElem != null ? blobElem.Value?.Trim() : returnElem.Value?.Trim();

            if (string.IsNullOrWhiteSpace(base64Content))
            {
                _logger?.LogError("Le contenu du document dans la réponse Nuxeo est vide.");
                throw new InvalidOperationException("Le document retourné par Nuxeo est vide.");
            }

            byte[] pdfBytes;
            try
            {
                pdfBytes = Convert.FromBase64String(base64Content);
            }
            catch (FormatException ex)
            {
                _logger?.LogError(ex, "Format Base64 invalide pour le document Nuxeo.");
                throw new InvalidOperationException("Contenu du document Nuxeo corrompu ou format Base64 invalide.");
            }

            if (pdfBytes == null || pdfBytes.Length == 0)
            {
                throw new InvalidOperationException("Le document Nuxeo décodé est vide.");
            }

            long maxSizeBytes = (_settings.MaxDocumentSizeMb > 0 ? _settings.MaxDocumentSizeMb : 20) * 1024L * 1024L;
            if (pdfBytes.Length > maxSizeBytes)
            {
                _logger?.LogError("Taille du document ({Size} octets) supérieure à la limite ({MaxSize} octets).", pdfBytes.Length, maxSizeBytes);
                throw new InvalidOperationException("La taille du document dépasse la limite maximale autorisée.");
            }

            if (!IsValidPdf(pdfBytes))
            {
                _logger?.LogError("Le fichier décodé ne contient pas l'en-tête PDF magique %PDF-.");
                throw new InvalidOperationException("Le document extrait de Nuxeo n'est pas un fichier PDF valide.");
            }

            return pdfBytes;
        }

        public static bool IsValidPdf(byte[] data)
        {
            if (data == null || data.Length < 5) return false;

            // Check header within first 1024 bytes
            int searchLen = Math.Min(data.Length - 4, 1024);
            for (int i = 0; i < searchLen; i++)
            {
                if (data[i] == 0x25 && // %
                    data[i + 1] == 0x50 && // P
                    data[i + 2] == 0x44 && // D
                    data[i + 3] == 0x46 && // F
                    data[i + 4] == 0x2D)   // -
                {
                    return true;
                }
            }
            return false;
        }
    }
}
