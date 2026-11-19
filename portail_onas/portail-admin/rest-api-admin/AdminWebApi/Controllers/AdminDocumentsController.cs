using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier.Document;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ObjetMetier.Document;

namespace AdminWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/admin/documents")]
    [Authorize]
    public class AdminDocumentsController : ControllerBase
    {
        private readonly ILogger<AdminDocumentsController> _logger;
        private readonly IDocumentService _documentService;

        public AdminDocumentsController(ILogger<AdminDocumentsController> logger, IDocumentService documentService)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _documentService = documentService ?? throw new ArgumentNullException(nameof(documentService));
        }

        private string GetAdminLogin()
        {
            var identity = HttpContext.User.Identity as ClaimsIdentity;
            var claim = identity?.FindFirst(ClaimTypes.NameIdentifier);
            return claim?.Value;
        }

        [HttpGet]
        public async Task<IActionResult> Search([FromQuery] DocumentSearchRequest criteria, CancellationToken cancellationToken)
        {
            try
            {
                var adminLogin = GetAdminLogin();
                if (string.IsNullOrEmpty(adminLogin))
                {
                    return Unauthorized();
                }

                if (criteria == null) criteria = new DocumentSearchRequest();

                // Validation/Sanitization of pagination limits
                if (criteria.Page < 1) criteria.Page = 1;
                if (criteria.PageSize < 1) criteria.PageSize = 20;
                if (criteria.PageSize > 100) criteria.PageSize = 100;

                _logger.LogInformation("Document list requested by admin {AdminLogin} with page size {PageSize}", adminLogin, criteria.PageSize);

                var result = await _documentService.SearchUnifiedAsync(criteria, adminLogin, cancellationToken);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching unified documents.");
                return StatusCode(500, new { message = "Une erreur est survenue lors de la recherche des documents." });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
        {
            try
            {
                var adminLogin = GetAdminLogin();
                if (string.IsNullOrEmpty(adminLogin))
                {
                    return Unauthorized();
                }

                if (string.IsNullOrWhiteSpace(id))
                {
                    return BadRequest(new { message = "L'identifiant du document est requis." });
                }

                _logger.LogInformation("Document detail requested for {Id} by admin {AdminLogin}", id, adminLogin);

                var doc = await _documentService.GetUnifiedByIdAsync(id, adminLogin, true, cancellationToken);
                if (doc == null)
                {
                    _logger.LogWarning("Document not found for id {Id}", id);
                    return NotFound(new { message = "Document introuvable." });
                }

                return Ok(doc);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid parameters for document detail: {Message}", ex.Message);
                return BadRequest(new { message = "Format de document invalide." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting document detail for {Id}.", id);
                return StatusCode(500, new { message = "Une erreur interne est survenue." });
            }
        }

        [HttpGet("{id}/preview")]
        public async Task<IActionResult> Preview(string id, CancellationToken cancellationToken)
        {
            try
            {
                var adminLogin = GetAdminLogin();
                if (string.IsNullOrEmpty(adminLogin))
                {
                    return Unauthorized();
                }

                if (string.IsNullOrWhiteSpace(id))
                {
                    return BadRequest(new { message = "L'identifiant du document est requis." });
                }

                // Check extension for preview capability
                var doc = await _documentService.GetUnifiedByIdAsync(id, adminLogin, true, cancellationToken);
                if (doc == null)
                {
                    _logger.LogWarning("Document not found for preview: {Id}", id);
                    return NotFound(new { message = "Document introuvable." });
                }

                if (!doc.CanPreview)
                {
                    _logger.LogWarning("Preview not supported for document {Id} with extension {Ext}", id, doc.Extension);
                    return BadRequest(new { message = "La visualisation n'est pas prise en charge pour ce type de fichier." });
                }

                _logger.LogInformation("Document preview requested for {Id} by admin {AdminLogin}", id, adminLogin);

                var (fileStream, _, mimeType) = await _documentService.GetUnifiedFileAsync(id, adminLogin, true, "VIEW", cancellationToken);

                // Return inline preview
                Response.Headers.Add("Content-Disposition", "inline");
                return File(fileStream, mimeType);
            }
            catch (FileNotFoundException ex)
            {
                _logger.LogWarning(ex, "Physical file not found for preview: {Id}", id);
                return NotFound(new { message = "Fichier physique introuvable." });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid parameter during preview: {Message}", ex.Message);
                return BadRequest(new { message = "Identifiant de document invalide." });
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Security block during preview access for document: {Id}", id);
                return Forbid();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error previewing document {Id}", id);
                return StatusCode(500, new { message = "Erreur lors de la visualisation du document." });
            }
        }

        [HttpGet("{id}/download")]
        public async Task<IActionResult> Download(string id, CancellationToken cancellationToken)
        {
            try
            {
                var adminLogin = GetAdminLogin();
                if (string.IsNullOrEmpty(adminLogin))
                {
                    return Unauthorized();
                }

                if (string.IsNullOrWhiteSpace(id))
                {
                    return BadRequest(new { message = "L'identifiant du document est requis." });
                }

                _logger.LogInformation("Document download requested for {Id} by admin {AdminLogin}", id, adminLogin);

                var (fileStream, fileName, mimeType) = await _documentService.GetUnifiedFileAsync(id, adminLogin, true, "DOWNLOAD", cancellationToken);

                return File(fileStream, mimeType, fileName);
            }
            catch (FileNotFoundException ex)
            {
                _logger.LogWarning(ex, "Physical file not found for download: {Id}", id);
                return NotFound(new { message = "Fichier physique introuvable." });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid parameter during download: {Message}", ex.Message);
                return BadRequest(new { message = "Identifiant de document invalide." });
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Security block during download access for document: {Id}", id);
                return Forbid();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading document {Id}", id);
                return StatusCode(500, new { message = "Erreur lors du téléchargement du document." });
            }
        }

        [HttpPost("{id}/archive")]
        public async Task<IActionResult> Archive(string id, [FromBody] ArchiveDocumentRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var adminLogin = GetAdminLogin();
                if (string.IsNullOrEmpty(adminLogin)) return Unauthorized();

                _logger.LogInformation("Archive requested for document {Id} by admin {AdminLogin}", id, adminLogin);
                var result = await _documentService.ArchiveAsync(id, adminLogin, cancellationToken);
                return Ok(new { message = "Document archivé avec succès." });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Conflict during archiving document {Id}: {Message}", id, ex.Message);
                return Conflict(new { message = ex.Message });
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { message = "Document introuvable." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error archiving document {Id}", id);
                return StatusCode(500, new { message = "Erreur interne lors de l'archivage." });
            }
        }

        [HttpPost("{id}/restore")]
        public async Task<IActionResult> Restore(string id, CancellationToken cancellationToken)
        {
            try
            {
                var adminLogin = GetAdminLogin();
                if (string.IsNullOrEmpty(adminLogin)) return Unauthorized();

                _logger.LogInformation("Restore requested for document {Id} by admin {AdminLogin}", id, adminLogin);
                var result = await _documentService.RestoreAsync(id, adminLogin, cancellationToken);
                return Ok(new { message = "Document restauré avec succès." });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Conflict during restoring document {Id}: {Message}", id, ex.Message);
                return Conflict(new { message = ex.Message });
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { message = "Document introuvable." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring document {Id}", id);
                return StatusCode(500, new { message = "Erreur interne lors de la restauration." });
            }
        }

        [HttpPost("{id}/soft-delete")]
        public async Task<IActionResult> SoftDelete(string id, [FromBody] SoftDeleteDocumentRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var adminLogin = GetAdminLogin();
                if (string.IsNullOrEmpty(adminLogin)) return Unauthorized();

                _logger.LogInformation("Soft delete requested for document {Id} by admin {AdminLogin}", id, adminLogin);
                var result = await _documentService.SoftDeleteAsync(id, adminLogin, true, request?.Reason ?? "Suppression administrative.", cancellationToken);
                return Ok(new { message = "Document supprimé avec succès." });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Conflict during soft deleting document {Id}: {Message}", id, ex.Message);
                return Conflict(new { message = ex.Message });
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { message = "Document introuvable." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error soft deleting document {Id}", id);
                return StatusCode(500, new { message = "Erreur interne lors de la suppression." });
            }
        }

        [HttpGet("{id}/audit")]
        public async Task<IActionResult> GetAuditLogs(string id, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken cancellationToken = default)
        {
            try
            {
                var adminLogin = GetAdminLogin();
                if (string.IsNullOrEmpty(adminLogin)) return Unauthorized();

                _logger.LogInformation("Audit logs requested for document {Id} by admin {AdminLogin}", id, adminLogin);
                var result = await _documentService.GetUnifiedAuditsAsync(id, page, pageSize, cancellationToken);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting audit logs for document {Id}", id);
                return StatusCode(500, new { message = "Erreur interne lors de la récupération des audits." });
            }
        }

        [HttpPost("{id}/integrity-check")]
        public async Task<IActionResult> IntegrityCheck(string id, CancellationToken cancellationToken)
        {
            try
            {
                var adminLogin = GetAdminLogin();
                if (string.IsNullOrEmpty(adminLogin)) return Unauthorized();

                _logger.LogInformation("Integrity check requested for document {Id} by admin {AdminLogin}", id, adminLogin);
                var result = await _documentService.GetUnifiedIntegrityAsync(id, cancellationToken);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error running integrity check for document {Id}", id);
                return StatusCode(500, new { message = "Erreur interne lors de la vérification d'intégrité." });
            }
        }

        [HttpGet("integrity/summary")]
        public async Task<IActionResult> GetIntegritySummary(CancellationToken cancellationToken)
        {
            try
            {
                var adminLogin = GetAdminLogin();
                if (string.IsNullOrEmpty(adminLogin)) return Unauthorized();

                _logger.LogInformation("Integrity summary requested by admin {AdminLogin}", adminLogin);
                var result = await _documentService.GetIntegritySummaryAsync(cancellationToken);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting integrity summary.");
                return StatusCode(500, new { message = "Erreur interne lors du chargement de la synthèse d'intégrité." });
            }
        }

        [HttpPost("integrity/scan")]
        public async Task<IActionResult> StartIntegrityScan(CancellationToken cancellationToken)
        {
            try
            {
                var adminLogin = GetAdminLogin();
                if (string.IsNullOrEmpty(adminLogin)) return Unauthorized();

                _logger.LogInformation("Start integrity scan requested by admin {AdminLogin}", adminLogin);
                var started = await _documentService.StartIntegrityScanAsync(cancellationToken);
                if (!started)
                {
                    return Conflict(new { message = "Un scan d'intégrité est déjà en cours." });
                }
                return Ok(new { message = "Scan d'intégrité démarré avec succès." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting integrity scan.");
                return StatusCode(500, new { message = "Erreur interne lors du démarrage du scan." });
            }
        }

        [HttpGet("integrity/status")]
        public async Task<IActionResult> GetIntegrityScanStatus(CancellationToken cancellationToken)
        {
            try
            {
                var adminLogin = GetAdminLogin();
                if (string.IsNullOrEmpty(adminLogin)) return Unauthorized();

                var result = await _documentService.GetIntegrityScanStatusAsync(cancellationToken);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting integrity scan status.");
                return StatusCode(500, new { message = "Erreur interne." });
            }
        }
    }
}
