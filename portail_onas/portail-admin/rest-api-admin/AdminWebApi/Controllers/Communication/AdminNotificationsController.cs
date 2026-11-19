using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Collections.Generic;
using IGestionMetier.Communication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace AdminWebApi.Controllers.Communication
{
    [Produces("application/json")]
    [Route("api/admin/notifications")]
    [Authorize]
    public class AdminNotificationsController : ControllerBase
    {
        private readonly ICommunicationService _communicationService;
        private readonly ILogger<AdminNotificationsController> _logger;

        public AdminNotificationsController(
            ICommunicationService communicationService,
            ILogger<AdminNotificationsController> logger)
        {
            _communicationService = communicationService ?? throw new ArgumentNullException(nameof(communicationService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        private string GetAdminLogin()
        {
            var identity = HttpContext.User.Identity as ClaimsIdentity;
            var claim = identity?.FindFirst(ClaimTypes.NameIdentifier);
            return claim?.Value;
        }

        [HttpGet, Route("search")]
        public async Task<IActionResult> Search([FromQuery] SearchCommunicationRequest request)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                if (request == null) request = new SearchCommunicationRequest();
                var result = await _communicationService.SearchAsync(request, login);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la recherche des communications");
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateCommunicationRequest request)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var result = await _communicationService.CreateAsync(request, login);
                return StatusCode(201, result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création de la communication");
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPut, Route("{id}")]
        public async Task<IActionResult> Update(string id, [FromBody] UpdateCommunicationRequest request)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var result = await _communicationService.UpdateAsync(id, request, login);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (InvalidOperationException ex) when (ex.Message == "COMMUNICATION_ALREADY_READ")
            {
                return BadRequest(new { code = "COMMUNICATION_ALREADY_READ", message = "Modification interdite : le citoyen a déjà lu la communication." });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la modification de la communication");
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpGet, Route("{id}/thread")]
        public async Task<IActionResult> GetThread(string id)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var result = await _communicationService.GetThreadAsync(id, login, isAdmin: true);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du fil d'échange");
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPost, Route("{id}/close")]
        public async Task<IActionResult> Close(string id)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var result = await _communicationService.CloseAsync(id, login);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la clôture de la communication");
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPost, Route("{id}/reply")]
        public async Task<IActionResult> Reply(string id, [FromBody] ReplyPayload payload)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var result = await _communicationService.ReplyByAdminAsync(id, payload?.Message, login);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la réponse de l'agent");
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPut, Route("{threadId}/messages/{messageId}")]
        public async Task<IActionResult> EditMessage(string threadId, string messageId, [FromBody] EditMessagePayload payload)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                if (payload == null || string.IsNullOrWhiteSpace(payload.Content))
                {
                    return BadRequest(new { message = "Le contenu du message ne peut pas être vide." });
                }

                var result = await _communicationService.EditMessageAsync(threadId, messageId, payload.Content, login);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la modification du message");
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpGet, Route("{threadId}/attachments/{attachmentId}")]
        public async Task<IActionResult> GetAttachment(string threadId, string attachmentId)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var (stream, mimeType, fileName) = await _communicationService.GetAttachmentAsync(threadId, attachmentId, login, isAdmin: true);
                if (stream == null) return NotFound();

                if (string.IsNullOrEmpty(mimeType)) mimeType = "application/octet-stream";

                var sanitizedFileName = string.Concat((fileName ?? "attachment").Select(c => (c < 32 || c > 126) ? '_' : c));

                var contentDisposition = new System.Net.Mime.ContentDisposition
                {
                    FileName = sanitizedFileName,
                    Inline = true
                };
                Response.Headers.Add("Content-Disposition", contentDisposition.ToString());

                return File(stream, mimeType);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (FileNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération de la pièce jointe");
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }
    }

    public class ReplyPayload
    {
        public string Message { get; set; }
    }

    public class EditMessagePayload
    {
        public string Content { get; set; }
    }
}
