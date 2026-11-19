using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using IGestionMetier.Communication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace PortailWebApi.Controllers.Communication
{
    [Produces("application/json")]
    [Route("api/citizen/notifications")]
    [Authorize]
    public class CitizenCommunicationController : Controller
    {
        private readonly ICommunicationService _communicationService;
        private readonly ILogger<CitizenCommunicationController> _logger;

        public CitizenCommunicationController(
            ICommunicationService communicationService,
            ILogger<CitizenCommunicationController> logger)
        {
            _communicationService = communicationService ?? throw new ArgumentNullException(nameof(communicationService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        [HttpGet]
        [Route("message-center")]
        [Route("~/api/citizen/communications/message-center")]
        public async Task<IActionResult> GetMessageCenter()
        {
            try
            {
                var login = Utility.GetUserLoginFromHeader(Request).ToLower();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var items = await _communicationService.GetMessageCenterItemsAsync(login);
                return Ok(items);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement de la messagerie");
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpGet]
        [Route("unread-count")]
        [Route("~/api/citizen/communications/unread-count")]
        public async Task<IActionResult> GetUnreadCount()
        {
            try
            {
                var login = Utility.GetUserLoginFromHeader(Request).ToLower();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                int count = await _communicationService.GetUnreadCountForCitizenAsync(login);
                return Ok(new { unreadCount = count });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du calcul du nombre de messages non lus");
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPost]
        [Route("{id}/mark-as-read")]
        [Route("~/api/citizen/communications/{id}/mark-as-read")]
        public async Task<IActionResult> MarkAsRead(string id)
        {
            try
            {
                var login = Utility.GetUserLoginFromHeader(Request).ToLower();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                await _communicationService.MarkMessagesAsReadForCitizenAsync(id, login);
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du marquage des messages comme lus");
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpGet, Route("{id}/thread")]
        public async Task<IActionResult> GetThread(string id)
        {
            try
            {
                var login = Utility.GetUserLoginFromHeader(Request).ToLower();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var result = await _communicationService.GetThreadAsync(id, login, isAdmin: false);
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
                _logger.LogError(ex, "Erreur lors du chargement du fil citoyen");
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPost, Route("{id}/reply")]
        [DisableRequestSizeLimit]
        public async Task<IActionResult> Reply(string id, [FromForm] string message)
        {
            try
            {
                var login = Utility.GetUserLoginFromHeader(Request).ToLower();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var uploadInputs = new List<AttachmentUploadInput>();
                var files = Request.Form.Files;
                if (files != null && files.Count > 0)
                {
                    foreach (var file in files)
                    {
                        uploadInputs.Add(new AttachmentUploadInput
                        {
                            FileName = file.FileName,
                            MimeType = file.ContentType,
                            Size = file.Length,
                            Stream = file.OpenReadStream()
                        });
                    }
                }

                var result = await _communicationService.ReplyByCitizenAsync(id, message, uploadInputs, login);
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
                _logger.LogError(ex, "Erreur lors de la réponse du citoyen");
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpGet, Route("{threadId}/attachments/{attachmentId}")]
        public async Task<IActionResult> GetAttachment(string threadId, string attachmentId)
        {
            try
            {
                var login = Utility.GetUserLoginFromHeader(Request).ToLower();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var (stream, mimeType, fileName) = await _communicationService.GetAttachmentAsync(threadId, attachmentId, login, isAdmin: false);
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
                _logger.LogError(ex, "Erreur lors du téléchargement de la pièce jointe");
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }
    }
}
