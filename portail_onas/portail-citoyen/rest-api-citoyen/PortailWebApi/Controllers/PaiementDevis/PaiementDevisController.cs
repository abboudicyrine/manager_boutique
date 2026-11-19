using ObjetMetier.PaiementDevis;
using IGestionMetier.PaiementDevis;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ObjetMetier;

namespace PortailWebApi.Controllers.PaiementDevis
{
    [Produces("application/json")]
    [Route("api/paiement")]
    [Authorize]
    public class PaiementDevisController : Controller
    {
        private readonly IPaiementDevisService _paiementDevisService;
        private readonly ILogger<PaiementDevisController> _logger;

        public PaiementDevisController(
            IPaiementDevisService paiementDevisService,
            ILogger<PaiementDevisController> logger)
        {
            _paiementDevisService = paiementDevisService;
            _logger = logger;
        }

        [HttpGet("devis/{idDemande}")]
        public async Task<IActionResult> GetQuoteContext([FromRoute] string idDemande, CancellationToken cancellationToken)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username)) return Unauthorized();

                var result = await _paiementDevisService.GetQuoteContextAsync(idDemande, username, cancellationToken);
                return Ok(result);
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(new ErrorResponseDto { Code = "DEMANDE_NOT_FOUND", Message = knf.Message });
            }
            catch (UnauthorizedAccessException uae)
            {
                return StatusCode(403, new ErrorResponseDto { Code = "UNAUTHORIZED_DEMANDE", Message = uae.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving quote context for demand {Id}", idDemande);
                return StatusCode(500, new ErrorResponseDto { Code = "INTERNAL_SERVER_ERROR", Message = "Une erreur s'est produite lors de la récupération du devis." });
            }
        }

        [HttpPost("facilite/simulate")]
        public async Task<IActionResult> SimulateFacility([FromBody] FacilitySimulationRequestDto request, CancellationToken cancellationToken)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username)) return Unauthorized();

                if (request == null) return BadRequest(new ErrorResponseDto { Code = "INVALID_REQUEST", Message = "Payload manquant." });

                var result = await _paiementDevisService.SimulateFacilityAsync(request, username, cancellationToken);
                return Ok(result);
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(new ErrorResponseDto { Code = "RECORD_NOT_FOUND", Message = knf.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error simulating facility");
                return StatusCode(500, new ErrorResponseDto { Code = "INTERNAL_SERVER_ERROR", Message = "Une erreur s'est produite lors de la simulation de facilité." });
            }
        }

        [HttpPost("facilite/engagement/generate")]
        public async Task<IActionResult> GenerateFacilityCommitment([FromBody] FacilitySimulationRequestDto request, CancellationToken cancellationToken)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username)) return Unauthorized();

                var tx = await _paiementDevisService.GenerateFacilityCommitmentAsync(
                    request.DemandeId,
                    request.QuoteId,
                    request.FirstPaymentAmount,
                    request.DurationYears,
                    username,
                    cancellationToken
                );

                return Ok(new { success = true, paymentId = tx.IdString });
            }
            catch (InvalidOperationException ioe)
            {
                return BadRequest(new ErrorResponseDto { Code = "SIMULATION_INVALID", Message = ioe.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating commitment");
                return StatusCode(500, new ErrorResponseDto { Code = "INTERNAL_SERVER_ERROR", Message = "Une erreur s'est produite lors de la génération de l'engagement." });
            }
        }

        [HttpPost("facilite/engagement/upload")]
        [DisableRequestSizeLimit]
        public async Task<IActionResult> UploadFacilityCommitment([FromForm] string paymentId, CancellationToken cancellationToken)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username)) return Unauthorized();

                if (Request.Form.Files.Count == 0)
                {
                    return BadRequest(new ErrorResponseDto { Code = "COMMITMENT_REQUIRED", Message = "Aucun document d'engagement n'a été fourni." });
                }

                var file = Request.Form.Files[0];
                using (var stream = file.OpenReadStream())
                {
                    var tx = await _paiementDevisService.UploadFacilityCommitmentAsync(
                        paymentId,
                        file.FileName,
                        stream,
                        file.ContentType,
                        file.Length,
                        username,
                        cancellationToken
                    );

                    return Ok(new { success = true, paymentId = tx.IdString });
                }
            }
            catch (ArgumentException ae)
            {
                return BadRequest(new ErrorResponseDto { Code = "INVALID_FILE", Message = ae.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading commitment");
                return StatusCode(500, new ErrorResponseDto { Code = "INTERNAL_SERVER_ERROR", Message = "Une erreur s'est produite lors du dépôt de l'engagement." });
            }
        }

        [HttpGet("facilite/engagement/{paymentId}/document")]
        public async Task<IActionResult> GetFacilityCommitmentDocument([FromRoute] string paymentId, CancellationToken cancellationToken)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username)) return Unauthorized();

                var (stream, mimeType, fileName) = await _paiementDevisService.GetFacilityCommitmentDocumentAsync(paymentId, username, cancellationToken);
                return File(stream, mimeType, fileName);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading commitment file");
                return StatusCode(500, "Une erreur s'est produite.");
            }
        }

        [HttpPost("devis/{quoteId}/facility/commitment")]
        [DisableRequestSizeLimit]
        public async Task<IActionResult> UploadFacilityCommitmentByQuote(
            [FromRoute] string quoteId,
            [FromForm] string demandeId,
            [FromForm] decimal firstPaymentAmount,
            [FromForm] int durationYears,
            CancellationToken cancellationToken)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username)) return Unauthorized();

                if (Request.Form == null || Request.Form.Files == null || Request.Form.Files.Count == 0)
                {
                    return BadRequest(new ErrorResponseDto { Code = "COMMITMENT_REQUIRED", Message = "Aucun document d'engagement n'a été fourni." });
                }

                var file = Request.Form.Files[0];
                if (file == null || file.Length == 0)
                {
                    return BadRequest(new ErrorResponseDto { Code = "INVALID_FILE", Message = "Le fichier d'engagement est vide." });
                }

                using (var stream = file.OpenReadStream())
                {
                    var commitment = await _paiementDevisService.UploadFacilityCommitmentByQuoteAsync(
                        quoteId,
                        demandeId,
                        firstPaymentAmount,
                        durationYears,
                        file.FileName,
                        stream,
                        file.ContentType,
                        file.Length,
                        username,
                        cancellationToken
                    );

                    return Ok(new { success = true, paymentId = commitment.Id, commitment = commitment });
                }
            }
            catch (ArgumentException ae)
            {
                return BadRequest(new ErrorResponseDto { Code = "INVALID_FILE", Message = ae.Message });
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(new ErrorResponseDto { Code = "RECORD_NOT_FOUND", Message = knf.Message });
            }
            catch (UnauthorizedAccessException uae)
            {
                return StatusCode(403, new ErrorResponseDto { Code = "UNAUTHORIZED", Message = uae.Message });
            }
            catch (InvalidOperationException ioe)
            {
                return BadRequest(new ErrorResponseDto { Code = "INVALID_OPERATION", Message = ioe.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading commitment for quote {QuoteId}", quoteId);
                return StatusCode(500, new ErrorResponseDto { Code = "INTERNAL_SERVER_ERROR", Message = "Une erreur s'est produite lors du dépôt de l'engagement." });
            }
        }

        [HttpGet("devis/{quoteId}/facility/commitment")]
        public async Task<IActionResult> GetFacilityCommitmentDocumentByQuote(
            [FromRoute] string quoteId,
            [FromQuery] bool download = false,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username)) return Unauthorized();

                var (stream, mimeType, fileName) = await _paiementDevisService.GetFacilityCommitmentDocumentByQuoteAsync(quoteId, username, cancellationToken);
                if (download)
                {
                    return File(stream, mimeType, fileName);
                }
                Response.Headers["Content-Disposition"] = $"inline; filename=\"{fileName}\"";
                return File(stream, mimeType);
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(new ErrorResponseDto { Code = "COMMITMENT_NOT_FOUND", Message = knf.Message });
            }
            catch (UnauthorizedAccessException uae)
            {
                return StatusCode(403, new ErrorResponseDto { Code = "UNAUTHORIZED", Message = uae.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading commitment file for quote {QuoteId}", quoteId);
                return StatusCode(500, new ErrorResponseDto { Code = "INTERNAL_SERVER_ERROR", Message = "Une erreur s'est produite lors de la récupération de la lettre d'engagement." });
            }
        }

        [HttpGet("devis/{quoteId}/facility/commitment/status")]
        public async Task<IActionResult> GetFacilityCommitmentStatusByQuote(
            [FromRoute] string quoteId,
            CancellationToken cancellationToken)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username)) return Unauthorized();

                var status = await _paiementDevisService.GetFacilityCommitmentStatusByQuoteAsync(quoteId, username, cancellationToken);
                return Ok(status);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking commitment status for quote {QuoteId}", quoteId);
                return StatusCode(500, new ErrorResponseDto { Code = "INTERNAL_SERVER_ERROR", Message = "Une erreur s'est produite lors de la vérification du statut." });
            }
        }

        [HttpPost("devis/{quoteId}/facility/validate")]
        public async Task<IActionResult> ValidateFacilityByQuote(
            [FromRoute] string quoteId,
            [FromQuery] string demandeId = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username)) return Unauthorized();

                var result = await _paiementDevisService.ValidateFacilityByQuoteAsync(
                    quoteId,
                    username,
                    demandeId,
                    cancellationToken
                );

                return Ok(result);
            }
            catch (ArgumentException ae)
            {
                return BadRequest(new ErrorResponseDto { Code = "INVALID_ARGUMENT", Message = ae.Message });
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(new ErrorResponseDto { Code = "RECORD_NOT_FOUND", Message = knf.Message });
            }
            catch (UnauthorizedAccessException uae)
            {
                return StatusCode(403, new ErrorResponseDto { Code = "UNAUTHORIZED", Message = uae.Message });
            }
            catch (FileNotFoundException fnf)
            {
                return NotFound(new ErrorResponseDto { Code = "DOCUMENT_NOT_FOUND", Message = fnf.Message });
            }
            catch (InvalidOperationException ioe)
            {
                return BadRequest(new ErrorResponseDto { Code = "INVALID_OPERATION", Message = ioe.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating facility for quote {QuoteId}", quoteId);
                return StatusCode(500, new ErrorResponseDto { Code = "INTERNAL_SERVER_ERROR", Message = "Une erreur s'est produite lors de la validation de la facilité." });
            }
        }

        [HttpPost("{paymentId}/proof")]
        [DisableRequestSizeLimit]
        public async Task<IActionResult> UploadPaymentProof(
            [FromRoute] string paymentId,
            [FromForm] string paymentMethod,
            [FromForm] string reference,
            [FromForm] string quoteId,
            CancellationToken cancellationToken)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username)) return Unauthorized();

                if (Request.Form == null || Request.Form.Files == null || Request.Form.Files.Count == 0)
                {
                    return BadRequest(new ErrorResponseDto { Code = "INVALID_FILE", Message = "Justificatif de paiement manquant." });
                }

                var file = Request.Form.Files[0];
                if (file == null || file.Length == 0)
                {
                    return BadRequest(new ErrorResponseDto { Code = "INVALID_FILE", Message = "Le fichier transmis est vide." });
                }

                using (var stream = file.OpenReadStream())
                {
                    var tx = await _paiementDevisService.UploadPaymentProofAsync(
                        paymentId,
                        paymentMethod,
                        reference,
                        file.FileName,
                        stream,
                        file.ContentType,
                        file.Length,
                        username,
                        quoteId,
                        cancellationToken
                    );

                    return Ok(new { success = true, transactionId = tx.IdString, status = tx.Status.ToString() });
                }
            }
            catch (ArgumentException ae)
            {
                var isMethodError = string.Equals(ae.ParamName, "paymentMethod", StringComparison.OrdinalIgnoreCase)
                    || ae.Message.Contains("Méthode", StringComparison.OrdinalIgnoreCase)
                    || ae.Message.Contains("paiement", StringComparison.OrdinalIgnoreCase);

                var code = isMethodError ? "INVALID_PAYMENT_METHOD" : "INVALID_FILE";
                var message = ae.Message;
                if (!string.IsNullOrEmpty(ae.ParamName) && message.Contains(" (Parameter "))
                {
                    message = message.Substring(0, message.IndexOf(" (Parameter "));
                }
                return BadRequest(new ErrorResponseDto { Code = code, Message = message });
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(new ErrorResponseDto { Code = "QUOTE_OR_DEMAND_NOT_FOUND", Message = knf.Message });
            }
            catch (InvalidOperationException ioe)
            {
                var code = ioe.Message.StartsWith("VOIRIE_NOT_VALIDATED") ? "VOIRIE_NOT_VALIDATED" : "INVALID_OPERATION";
                return BadRequest(new ErrorResponseDto { Code = code, Message = ioe.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading payment proof");
                return StatusCode(500, new ErrorResponseDto { Code = "INTERNAL_SERVER_ERROR", Message = "Une erreur s'est produite lors de la transmission du justificatif." });
            }
        }

        [HttpPost("proceed")]
        public async Task<IActionResult> ProceedWebPayment([FromBody] InitializePaymentRequestDto request, CancellationToken cancellationToken)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username)) return Unauthorized();

                var appBaseUrl = Utility.GetBaseUrl(); // Backend or frontend? The appsettings AppBaseUrl is frontend (http://localhost:4200)
                // Let's pass the host header for callback resolving or standard configuration base url
                var localBackendUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

                var result = await _paiementDevisService.InitializeWebPaymentAsync(request, username, localBackendUrl, cancellationToken);
                return Ok(result);
            }
            catch (InvalidOperationException ioe)
            {
                var code = ioe.Message.StartsWith("VOIRIE_NOT_VALIDATED") ? "VOIRIE_NOT_VALIDATED" : "PAYMENT_NOT_ALLOWED";
                return BadRequest(new ErrorResponseDto { Code = code, Message = ioe.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error proceeding web payment");
                return StatusCode(500, new ErrorResponseDto { Code = "INTERNAL_SERVER_ERROR", Message = "Une erreur s'est produite lors du lancement du paiement." });
            }
        }

        [HttpPost("callback")]
        [AllowAnonymous]
        public async Task<IActionResult> Callback(
            [FromQuery] string paymentId,
            [FromQuery] string externalTransactionId,
            [FromQuery] string responseCode,
            [FromQuery] string authCode,
            [FromQuery] string failureReason,
            [FromForm] string paymentIdForm,
            [FromForm] string externalTransactionIdForm,
            [FromForm] string responseCodeForm,
            [FromForm] string authCodeForm,
            [FromForm] string failureReasonForm,
            CancellationToken cancellationToken)
        {
            try
            {
                // Resolve parameters favoring Form inputs (SMT typical)
                var resolvedPaymentId = paymentIdForm ?? paymentId;
                var resolvedExtId = externalTransactionIdForm ?? externalTransactionId;
                var resolvedCode = responseCodeForm ?? responseCode;
                var resolvedAuth = authCodeForm ?? authCode;
                var resolvedReason = failureReasonForm ?? failureReason;

                _logger.LogInformation($"SMT Callback received: PaymentId={resolvedPaymentId}, ExtTxId={resolvedExtId}, Code={resolvedCode}");

                var ok = await _paiementDevisService.ProcessSmtCallbackAsync(
                    resolvedPaymentId,
                    resolvedExtId,
                    resolvedCode,
                    resolvedAuth,
                    resolvedReason,
                    cancellationToken
                );

                if (ok) return Ok(new { success = true });
                return BadRequest(new { success = false, message = "Callback verification or processing failed." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing SMT Callback");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpGet("return/success")]
        [AllowAnonymous]
        public IActionResult ReturnSuccess([FromQuery] string paymentId, [FromQuery] string extTxId)
        {
            // Redirect back to frontend success view
            var frontendUrl = Utility.GetBaseUrl(); // Configured to http://localhost:4200
            return Redirect($"{frontendUrl}/branchement/paiement/success?paymentId={paymentId}&extTxId={extTxId}");
        }

        [HttpGet("return/failure")]
        [AllowAnonymous]
        public IActionResult ReturnFailure([FromQuery] string paymentId, [FromQuery] string extTxId, [FromQuery] string message)
        {
            var frontendUrl = Utility.GetBaseUrl();
            return Redirect($"{frontendUrl}/branchement/paiement/failure?paymentId={paymentId}&extTxId={extTxId}&message={Uri.EscapeDataString(message ?? "")}");
        }

        [HttpGet("devis/{demandeId}/{quoteId}/document")]
        public async Task<IActionResult> DownloadQuotePdf([FromRoute] string demandeId, [FromRoute] string quoteId, [FromQuery] bool download, CancellationToken cancellationToken)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username)) return Unauthorized();

                var (stream, mimeType, fileName) = await _paiementDevisService.GetQuotePdfAsync(demandeId, quoteId, username, cancellationToken);
                
                if (download)
                {
                    return File(stream, mimeType, fileName);
                }
                
                Response.Headers["Content-Disposition"] = $"inline; filename=\"{fileName}\"";
                return File(stream, mimeType); // For inline browser view
            }
            catch (ArgumentException ae)
            {
                return BadRequest(ae.Message);
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(knf.Message);
            }
            catch (UnauthorizedAccessException uae)
            {
                return StatusCode(403, uae.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading quote pdf");
                return StatusCode(500, "Une erreur s'est produite lors de la récupération du PDF.");
            }
        }
    }
}
