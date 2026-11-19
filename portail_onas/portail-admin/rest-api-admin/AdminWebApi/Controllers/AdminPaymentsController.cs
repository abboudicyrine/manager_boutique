using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier.PaiementDevis;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using ObjetMetier;
using ObjetMetier.PaiementDevis;

namespace AdminWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/admin/payments")]
    [Authorize]
    public class AdminPaymentsController : ControllerBase
    {
        private readonly IAdminPaymentService _paymentService;
        private readonly MongoRepository _repository;
        private readonly ILogger<AdminPaymentsController> _logger;

        public AdminPaymentsController(
            IAdminPaymentService paymentService,
            MongoRepository repository,
            ILogger<AdminPaymentsController> logger)
        {
            _paymentService = paymentService;
            _repository = repository;
            _logger = logger;
        }

        private string GetAdminLogin()
        {
            var identity = HttpContext.User.Identity as ClaimsIdentity;
            return identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        private Administrateur ValidateAdminCaller()
        {
            var login = GetAdminLogin();
            if (string.IsNullOrEmpty(login)) return null;

            var admin = _repository.administrateur.Find(a => a.Login == login).FirstOrDefault();
            if (admin == null || admin.Statut != "1") return null;

            return admin;
        }

        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] AdminPaymentSearchRequestDto criteria, CancellationToken cancellationToken)
        {
            var admin = ValidateAdminCaller();
            if (admin == null) return Unauthorized(new { message = "Administrateur non autorisé." });

            try
            {
                var result = await _paymentService.SearchPaymentsAsync(criteria, cancellationToken);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la recherche des paiements");
                return StatusCode(500, new { message = "Une erreur s'est produite lors de la recherche des paiements." });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetDetail([FromRoute] string id, CancellationToken cancellationToken)
        {
            var admin = ValidateAdminCaller();
            if (admin == null) return Unauthorized(new { message = "Administrateur non autorisé." });

            try
            {
                var detail = await _paymentService.GetPaymentDetailAsync(id, cancellationToken);
                return Ok(detail);
            }
            catch (ArgumentException ae)
            {
                return BadRequest(new { message = ae.Message });
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(new { message = knf.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la consultation du paiement {Id}", id);
                return StatusCode(500, new { message = "Une erreur s'est produite lors de la consultation." });
            }
        }

        [HttpGet("{id}/proof")]
        public async Task<IActionResult> GetProofDocument([FromRoute] string id, [FromQuery] bool download, CancellationToken cancellationToken)
        {
            var admin = ValidateAdminCaller();
            if (admin == null) return Unauthorized(new { message = "Administrateur non autorisé." });

            try
            {
                var (stream, contentType, fileName) = await _paymentService.GetPaymentProofDocumentAsync(id, cancellationToken);
                
                if (download)
                {
                    return File(stream, contentType, fileName);
                }

                Response.Headers["Content-Disposition"] = $"inline; filename=\"{fileName}\"";
                return File(stream, contentType);
            }
            catch (ArgumentException ae)
            {
                return BadRequest(new { message = ae.Message });
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(new { message = knf.Message });
            }
            catch (FileNotFoundException fnf)
            {
                return NotFound(new { message = fnf.Message });
            }
            catch (UnauthorizedAccessException uae)
            {
                return StatusCode(403, new { message = uae.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du streaming de la preuve pour le paiement {Id}", id);
                return StatusCode(500, new { message = "Une erreur s'est produite lors de l'accès au document." });
            }
        }

        [HttpGet("{id}/commitment")]
        public async Task<IActionResult> GetCommitmentDocument([FromRoute] string id, [FromQuery] bool download, CancellationToken cancellationToken)
        {
            var admin = ValidateAdminCaller();
            if (admin == null) return Unauthorized(new { message = "Administrateur non autorisé." });

            try
            {
                var (stream, contentType, fileName) = await _paymentService.GetPaymentCommitmentDocumentAsync(id, cancellationToken);

                if (download)
                {
                    return File(stream, contentType, fileName);
                }

                Response.Headers["Content-Disposition"] = $"inline; filename=\"{fileName}\"";
                return File(stream, contentType);
            }
            catch (ArgumentException ae)
            {
                return BadRequest(new { message = ae.Message });
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(new { message = knf.Message });
            }
            catch (FileNotFoundException fnf)
            {
                return NotFound(new { message = fnf.Message });
            }
            catch (UnauthorizedAccessException uae)
            {
                return StatusCode(403, new { message = uae.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du streaming de l'engagement pour le paiement {Id}", id);
                return StatusCode(500, new { message = "Une erreur s'est produite lors de l'accès à l'engagement." });
            }
        }

        [HttpGet("{id}/document-web")]
        public async Task<IActionResult> GetDocumentWeb([FromRoute] string id, [FromQuery] bool download, CancellationToken cancellationToken)
        {
            var admin = ValidateAdminCaller();
            if (admin == null) return Unauthorized(new { message = "Administrateur non autorisé." });

            try
            {
                var (bytes, contentType, fileName) = await _paymentService.GenerateWebPaymentSlipPdfAsync(id, cancellationToken);

                if (download)
                {
                    return File(bytes, contentType, fileName);
                }

                Response.Headers["Content-Disposition"] = $"inline; filename=\"{fileName}\"";
                return File(bytes, contentType);
            }
            catch (ArgumentException ae)
            {
                return BadRequest(new { message = ae.Message });
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(new { message = knf.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la génération de la fiche de paiement pour {Id}", id);
                return StatusCode(500, new { message = "Une erreur s'est produite lors de la génération du document." });
            }
        }

        [HttpPost("{id}/mark-processed")]
        public async Task<IActionResult> MarkProcessed([FromRoute] string id, [FromBody] MarkPaymentProcessedRequestDto request, CancellationToken cancellationToken)
        {
            var admin = ValidateAdminCaller();
            if (admin == null) return Unauthorized(new { message = "Administrateur non autorisé." });

            try
            {
                var result = await _paymentService.MarkProcessedAsync(id, admin.Login, request?.Notes, cancellationToken);
                return Ok(result);
            }
            catch (ArgumentException ae)
            {
                return BadRequest(new { message = ae.Message });
            }
            catch (InvalidOperationException ioe)
            {
                return BadRequest(new { message = ioe.Message });
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(new { message = knf.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du marquage de traitement pour le paiement {Id}", id);
                return StatusCode(500, new { message = "Une erreur s'est produite lors de la mise à jour." });
            }
        }
    }
}
