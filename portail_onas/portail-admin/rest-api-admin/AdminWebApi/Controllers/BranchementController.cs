using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using IGestionMetier;
using IGestionMetier.PaiementDevis;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;
using ObjetMetier.PaiementDevis;
using Oracle.ManagedDataAccess.Client;
using AdminWebApi.Contracts.Responses;
using AdminWebApi.Mappers;
using GestionMetier.Exceptions;
using GestionMetier.PaiementDevis;

namespace AdminWebApi.Controllers
{
    using ObjetMetier.Branchement;
    using BranchementEntity = ObjetMetier.Branchement.Branchement;
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class BranchementController : ControllerBase
    {
        private readonly ILogger<BranchementController> _logger;
        private readonly IGestionBranchement _gestionBranchement;
        private readonly MongoRepository _repository;
        private readonly IGestionBranchementNotification _notificationService;
        private readonly INuxeoDocumentClient _nuxeoClient;
        private readonly IAdminPaymentService _paymentService;

        public BranchementController(
            ILogger<BranchementController> logger,
            IGestionBranchement gestionBranchement,
            IOptions<Settings> settings,
            IGestionBranchementNotification notificationService,
            INuxeoDocumentClient nuxeoClient = null,
            IAdminPaymentService paymentService = null)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _gestionBranchement = gestionBranchement ?? throw new ArgumentNullException(nameof(gestionBranchement));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            _repository = new MongoRepository(settings);
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
            _nuxeoClient = nuxeoClient;
            _paymentService = paymentService ?? (!string.IsNullOrWhiteSpace(settings?.Value?.UploadRootPath) ? new AdminPaymentService(_repository, settings, null) : null);
        }

        private string GetAdminLogin()
        {
            var identity = HttpContext.User.Identity as ClaimsIdentity;
            var claim = identity?.FindFirst(ClaimTypes.NameIdentifier);
            return claim?.Value;
        }

        [HttpPost, Route("recherche")]
        public IActionResult Recherche([FromBody] RechercheCriteria criteria)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                if (criteria == null) criteria = new RechercheCriteria();

                long totalCount;
                var list = _gestionBranchement.Search(
                    criteria.NumeroDemande,
                    criteria.Demandeur,
                    criteria.NumeroPieceIdentite,
                    criteria.Nature,
                    criteria.Categorie,
                    criteria.Statut,
                    criteria.Arrondissement,
                    criteria.DateDu,
                    criteria.DateAu,
                    out totalCount,
                    criteria.Page,
                    criteria.PageSize,
                    login
                );

                var items = list.Select(MapToListDto).ToList();

                var result = new PagedResultDto<BranchementAdminListDto>
                {
                    Items = items,
                    TotalCount = totalCount,
                    Page = criteria.Page,
                    PageSize = criteria.PageSize
                };

                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpGet, Route("{id}")]
        public IActionResult GetById(string id)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var item = _gestionBranchement.GetById(id, login);
                if (item == null) return NotFound(new { message = "Demande introuvable." });

                var dto = MapToDetailDto(item);
                return Ok(dto);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpGet, Route("{id}/documents/{documentId}")]
        public IActionResult GetDocument(string id, string documentId)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                _logger.LogInformation($"[Server] GetDocument request for branchement {id}, documentId {documentId}");
                var (fileStream, mimeType, fileName) = _gestionBranchement.GetDocumentFile(id, documentId, login);
                if (fileStream == null)
                {
                    _logger.LogWarning($"[Server] Document lookup failed for documentId {documentId}");
                    return NotFound(new { message = "Document introuvable ou non disponible." });
                }

                _logger.LogInformation($"[Server] Successfully matched document file: {fileName}");
                if (string.IsNullOrEmpty(mimeType)) mimeType = "application/octet-stream";

                // Sanitize filename to ASCII characters only to ensure Content-Disposition compatibility
                var sanitizedFileName = string.Concat((fileName ?? "document").Select(c => (c < 32 || c > 126) ? '_' : c));

                var contentDisposition = new System.Net.Mime.ContentDisposition
                {
                    FileName = sanitizedFileName,
                    Inline = true
                };
                Response.Headers.Add("Content-Disposition", contentDisposition.ToString());

                return File(fileStream, mimeType);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPost, Route("{id}/valider")]
        public async Task<IActionResult> Valider(string id, [FromBody] ValiderRequestPayload payload)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                if (payload == null || string.IsNullOrWhiteSpace(payload.NumeroPrestationSic))
                {
                    return BadRequest(new ApiBusinessErrorResponse
                    {
                        Code = "INVALID_SIC_PRESTATION",
                        MessageFr = "Veuillez saisir un numéro de prestation SIC valide.",
                        MessageAr = "يرجى إدخال رقم خدمة SIC صالح.",
                        Message = "Veuillez saisir un numéro de prestation SIC valide."
                    });
                }

                var item = await _gestionBranchement.Validate(id, payload.NumeroPrestationSic.Trim(), login);
                if (item == null) return NotFound(new { message = "Demande introuvable." });

                bool emailSent = false;
                string emailWarning = null;
                try
                {
                    string lang = "fr";
                    var acceptLang = Request.Headers["Accept-Language"].ToString();
                    if (!string.IsNullOrEmpty(acceptLang) && acceptLang.StartsWith("ar", StringComparison.OrdinalIgnoreCase))
                    {
                        lang = "ar";
                    }

                    if (_notificationService != null)
                    {
                        emailSent = _notificationService.SendStatusNotification(item, "VALIDEE", lang);
                        if (!emailSent)
                        {
                            emailWarning = "La demande a été validée, mais le-mail na pas pu être envoyé.";
                        }
                    }
                    else
                    {
                        emailWarning = "Le service de notification par e-mail n'est pas configuré.";
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur d'envoi de l'email de notification pour validation");
                    emailWarning = "La demande a été validée, mais le-mail na pas pu être envoyé.";
                }

                return Ok(new
                {
                    success = true,
                    businessActionCompleted = true,
                    emailSent = emailSent,
                    message = emailSent ? "La demande a été validée et le citoyen a été informé." : "La demande a été validée, mais le-mail na pas pu être envoyé.",
                    warning = emailWarning,
                    data = MapToDetailDto(item)
                });
            }
            catch (GestionMetier.IdempotentValidationException ex)
            {
                return Ok(new
                {
                    success = true,
                    businessActionCompleted = true,
                    alreadyProcessed = true,
                    emailSent = false,
                    message = "Cette demande est déjà validée."
                });
            }
            catch (BusinessException ex)
            {
                var response = ApiBusinessMessageMapper.From(ex);
                if (ex.StatusCode == 400)
                {
                    return BadRequest(response);
                }
                return StatusCode(ex.StatusCode, response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new ApiBusinessErrorResponse
                {
                    Code = "INVALID_INPUT",
                    MessageFr = ex.Message,
                    MessageAr = "إدخال غير صالح.",
                    Message = ex.Message
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Erreur Oracle lors de la validation");
                int errNumber = 0;
                try { errNumber = ex.Number; } catch { }
                if (errNumber == 1013 || errNumber == 12170 || errNumber == 12535 || ex.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase))
                {
                    return StatusCode(504, new ApiBusinessErrorResponse
                    {
                        Code = "SIC_SERVICE_TIMEOUT",
                        MessageFr = "Le délai de réponse du service SIC a été dépassé. Veuillez réessayer.",
                        MessageAr = "انتهت مهلة انتظار خدمة SIC. يرجى إعادة المحاولة.",
                        Message = "Le délai de réponse du service SIC a été dépassé. Veuillez réessayer."
                    });
                }
                return StatusCode(503, new ApiBusinessErrorResponse
                {
                    Code = "SIC_SERVICE_UNAVAILABLE",
                    MessageFr = "Le service SIC est temporairement indisponible. Veuillez réessayer ultérieurement.",
                    MessageAr = "خدمة SIC غير متاحة مؤقتا. يرجى المحاولة لاحقا.",
                    Message = "Le service SIC est temporairement indisponible. Veuillez réessayer ultérieurement."
                });
            }
            catch (TimeoutException ex)
            {
                _logger.LogError(ex, "Timeout lors de la validation");
                return StatusCode(504, new ApiBusinessErrorResponse
                {
                    Code = "SIC_SERVICE_TIMEOUT",
                    MessageFr = "Le délai de réponse du service SIC a été dépassé. Veuillez réessayer.",
                    MessageAr = "انتهت مهلة انتظار خدمة SIC. يرجى إعادة المحاولة.",
                    Message = "Le délai de réponse du service SIC a été dépassé. Veuillez réessayer."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPut, Route("{id}/numero-prestation-sic")]
        public async Task<IActionResult> UpdateNumeroPrestationSic(string id, [FromBody] UpdateNumeroPrestationSicDto payload)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                if (payload == null)
                {
                    return BadRequest(new ApiBusinessErrorResponse
                    {
                        Code = "INVALID_INPUT",
                        MessageFr = "Payload invalide.",
                        MessageAr = "محتوى غير صالح.",
                        Message = "Payload invalide."
                    });
                }

                if (string.IsNullOrWhiteSpace(payload.NumeroPrestationSic))
                {
                    return BadRequest(new ApiBusinessErrorResponse
                    {
                        Code = "INVALID_SIC_PRESTATION",
                        MessageFr = "Veuillez saisir un numéro de prestation SIC valide.",
                        MessageAr = "يرجى إدخال رقم خدمة SIC صالح.",
                        Message = "Veuillez saisir un numéro de prestation SIC valide."
                    });
                }

                if (string.IsNullOrWhiteSpace(payload.Motif))
                {
                    return BadRequest(new ApiBusinessErrorResponse
                    {
                        Code = "INVALID_MOTIF",
                        MessageFr = "Le motif de modification est obligatoire.",
                        MessageAr = "سبب التعديل إجباري.",
                        Message = "Le motif de modification est obligatoire."
                    });
                }

                var item = await _gestionBranchement.UpdateNumeroPrestationSicAsync(id, payload.NumeroPrestationSic, payload.Motif, login);
                if (item == null) return NotFound(new { message = "Demande introuvable." });

                return Ok(new
                {
                    success = true,
                    numeroPrestationSic = item.NumeroPrestationSic,
                    message = "Le numéro de prestation SIC a été modifié avec succès.",
                    data = MapToDetailDto(item)
                });
            }
            catch (BusinessException ex)
            {
                var response = ApiBusinessMessageMapper.From(ex);
                if (ex.StatusCode == 400)
                {
                    return BadRequest(response);
                }
                return StatusCode(ex.StatusCode, response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new ApiBusinessErrorResponse
                {
                    Code = "INVALID_INPUT",
                    MessageFr = ex.Message,
                    MessageAr = "إدخال غير صالح.",
                    Message = ex.Message
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Erreur Oracle lors de la correction du numéro de prestation");
                int errNumber = 0;
                try { errNumber = ex.Number; } catch { }
                if (errNumber == 1013 || errNumber == 12170 || errNumber == 12535 || ex.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase))
                {
                    return StatusCode(504, new ApiBusinessErrorResponse
                    {
                        Code = "SIC_SERVICE_TIMEOUT",
                        MessageFr = "Le délai de réponse du service SIC a été dépassé. Veuillez réessayer.",
                        MessageAr = "انتهت مهلة انتظار خدمة SIC. يرجى إعادة المحاولة.",
                        Message = "Le délai de réponse du service SIC a été dépassé. Veuillez réessayer."
                    });
                }
                return StatusCode(503, new ApiBusinessErrorResponse
                {
                    Code = "SIC_SERVICE_UNAVAILABLE",
                    MessageFr = "Le service SIC est temporairement indisponible. Veuillez réessayer ultérieurement.",
                    MessageAr = "خدمة SIC غير متاحة مؤقتا. يرجى المحاولة لاحقا.",
                    Message = "Le service SIC est temporairement indisponible. Veuillez réessayer ultérieurement."
                });
            }
            catch (TimeoutException ex)
            {
                _logger.LogError(ex, "Timeout lors de la correction du numéro de prestation");
                return StatusCode(504, new ApiBusinessErrorResponse
                {
                    Code = "SIC_SERVICE_TIMEOUT",
                    MessageFr = "Le délai de réponse du service SIC a été dépassé. Veuillez réessayer.",
                    MessageAr = "انتهت مهلة انتظار خدمة SIC. يرجى إعادة المحاولة.",
                    Message = "Le délai de réponse du service SIC a été dépassé. Veuillez réessayer."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPost, Route("{id}/demander-complement")]
        public IActionResult DemanderComplement(string id, [FromBody] ComplementRequestPayload payload)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                if (payload == null || payload.Documents == null || payload.Documents.Count == 0 || string.IsNullOrWhiteSpace(payload.Commentaire))
                {
                    return BadRequest(new { message = "La liste des documents et le commentaire sont obligatoires." });
                }

                var docs = payload.Documents.Select(d => new BranchementDocument
                {
                    Code = d.Code,
                    Libelle = d.Libelle,
                    LibelleAr = d.LibelleAr,
                    IsRequired = d.IsRequired,
                    IsUploaded = false
                }).ToList();

                var item = _gestionBranchement.RequestComplement(id, docs, payload.Commentaire.Trim(), login);
                if (item == null) return NotFound(new { message = "Demande introuvable." });

                bool emailSent = false;
                string emailWarning = null;
                try
                {
                    string lang = "fr";
                    var acceptLang = Request.Headers["Accept-Language"].ToString();
                    if (!string.IsNullOrEmpty(acceptLang) && acceptLang.StartsWith("ar", StringComparison.OrdinalIgnoreCase))
                    {
                        lang = "ar";
                    }

                    if (_notificationService != null)
                    {
                        emailSent = _notificationService.SendStatusNotification(item, "COMPLEMENT_DEMANDE", lang);
                        if (!emailSent)
                        {
                            emailWarning = "La demande de complément a été enregistrée, mais l'envoi de l'e-mail de notification a échoué.";
                        }
                    }
                    else
                    {
                        emailWarning = "Le service de notification par e-mail n'est pas configuré.";
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur d'envoi de l'email de notification pour complément");
                    emailWarning = "La demande de complément a été enregistrée, mais l'envoi de l'e-mail de notification a échoué.";
                }

                var detailDto = MapToDetailDto(item);
                return Ok(new
                {
                    success = true,
                    code = "BRANCHEMENT_COMPLEMENT_REQUESTED",
                    emailSent = emailSent,
                    warning = emailWarning,
                    messageFr = emailWarning ?? "La demande de documents complémentaires a été envoyée.",
                    messageAr = emailWarning != null ? "تم طلب وثائق إضافية، ولكن فشل إرسال البريد الإلكتروني للتنبيه." : "تم طلب وثائق إضافية وإشعار المواطن.",
                    message = emailWarning ?? "La demande de documents complémentaires a été envoyée.",
                    data = detailDto
                });
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(409, new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPost, Route("{id}/rejeter")]
        public IActionResult Rejeter(string id, [FromBody] RejeterRequestPayload payload)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                if (payload == null || string.IsNullOrWhiteSpace(payload.Motif))
                {
                    return BadRequest(new { message = "Le motif du rejet est obligatoire." });
                }

                var item = _gestionBranchement.Reject(id, payload.Motif.Trim(), payload.CommentaireInterne?.Trim(), login);
                if (item == null) return NotFound(new { message = "Demande introuvable." });

                bool emailSent = false;
                string emailWarning = null;
                try
                {
                    string lang = "fr";
                    var acceptLang = Request.Headers["Accept-Language"].ToString();
                    if (!string.IsNullOrEmpty(acceptLang) && acceptLang.StartsWith("ar", StringComparison.OrdinalIgnoreCase))
                    {
                        lang = "ar";
                    }

                    if (_notificationService != null)
                    {
                        emailSent = _notificationService.SendStatusNotification(item, "REJETEE", lang);
                        if (!emailSent)
                        {
                            emailWarning = "La demande a été rejetée, mais l'envoi de l'e-mail de notification a échoué.";
                        }
                    }
                    else
                    {
                        emailWarning = "Le service de notification par e-mail n'est pas configuré.";
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur d'envoi de l'email de notification pour rejet");
                    emailWarning = "La demande a été rejetée, mais l'envoi de l'e-mail de notification a échoué.";
                }

                var detailDto = MapToDetailDto(item);
                return Ok(new
                {
                    success = true,
                    code = "BRANCHEMENT_REJECTED",
                    emailSent = emailSent,
                    warning = emailWarning,
                    messageFr = emailWarning ?? "La demande a été rejetée et le citoyen a été notifié.",
                    messageAr = emailWarning != null ? "تم رفض الطلب، ولكن فشل إرسال البريد الإلكتروني للتنبيه." : "تم رفض الطلب وإشعار المواطن.",
                    message = emailWarning ?? "La demande a été rejetée et le citoyen a été notifié.",
                    data = detailDto
                });
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(409, new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPost, Route("{id}/changer-arrondissement")]
        public IActionResult ChangerArrondissement(string id, [FromBody] TransferRequestPayload payload)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                if (payload == null || string.IsNullOrWhiteSpace(payload.NouvelArrondissement) || string.IsNullOrWhiteSpace(payload.Motif))
                {
                    return BadRequest(new { message = "Le nouvel arrondissement et le motif sont obligatoires." });
                }

                // Validate against real collection
                var exists = _repository.codePostalArrondissements.Find(a => a.Arrondissement == payload.NouvelArrondissement).Any();
                if (!exists)
                {
                    return BadRequest(new { message = "Arrondissement inconnu." });
                }

                var item = _gestionBranchement.Transfer(id, payload.NouvelArrondissement.Trim(), payload.Motif.Trim(), login);
                if (item == null) return NotFound(new { message = "Demande introuvable." });

                return Ok(MapToDetailDto(item));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPost, Route("{id}/voirie/demander")]
        public async Task<IActionResult> DemanderVoirie(string id, [FromBody] VoirieDemandePayload payload)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var item = await _gestionBranchement.DemanderVoirieAsync(id, payload?.Commentaire, login);
                if (item == null) return NotFound(new { message = "Demande introuvable." });

                var dto = MapToDetailDto(item);
                return Ok(dto);
            }
            catch (BusinessException be)
            {
                return BadRequest(new { code = be.Code, message = be.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la demande d'autorisation de voirie pour la demande {Id}", id);
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPost, Route("{id}/voirie/valider")]
        public async Task<IActionResult> ValiderVoirie(string id, [FromBody] VoirieActionPayload payload)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var item = await _gestionBranchement.ValiderVoirieAsync(id, payload?.Commentaire, login);
                if (item == null) return NotFound(new { message = "Demande introuvable." });

                var dto = MapToDetailDto(item);
                return Ok(dto);
            }
            catch (BusinessException be)
            {
                return BadRequest(new { code = be.Code, message = be.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la validation de l'autorisation de voirie pour la demande {Id}", id);
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpPost, Route("{id}/voirie/refuser")]
        public async Task<IActionResult> RefuserVoirie(string id, [FromBody] VoirieRefusPayload payload)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                if (string.IsNullOrWhiteSpace(payload?.Motif))
                {
                    return BadRequest(new { code = "INVALID_MOTIF", message = "Le motif de refus est obligatoire." });
                }

                var item = await _gestionBranchement.RefuserVoirieAsync(id, payload.Motif, payload.Commentaire, login);
                if (item == null) return NotFound(new { message = "Demande introuvable." });

                var dto = MapToDetailDto(item);
                return Ok(dto);
            }
            catch (BusinessException be)
            {
                return BadRequest(new { code = be.Code, message = be.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du refus de l'autorisation de voirie pour la demande {Id}", id);
                return StatusCode(500, new { message = "Une erreur serveur est survenue." });
            }
        }

        [HttpGet, Route("arrondissements")]
        public IActionResult GetArrondissements()
        {
            try
            {
                if (_repository?.codePostalArrondissements == null)
                {
                    return Ok(new List<object>());
                }

                var list = _repository.codePostalArrondissements.Find(_ => true).ToList();
                if (list == null)
                {
                    return Ok(new List<object>());
                }

                var result = list.Select(a => new
                {
                a.CodePostal,
                    a.Arrondissement,
                    a.DirectionRegionale
                }).ToList();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to retrieve arrondissements: {ex.Message}");
                return Ok(new List<object>());
            }
        }

        [HttpGet, Route("{id}/devis")]
        public async Task<IActionResult> GetDevis(string id)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var admin = _repository.administrateur.Find(a => a.Login == login).FirstOrDefault();
                if (admin == null || admin.Statut != "1") return Unauthorized();

                if (!ObjectId.TryParse(id, out ObjectId objectId))
                {
                    return BadRequest(new { message = "Identifiant de demande invalide." });
                }

                var demand = _repository.branchements.Find(b => b.Id == objectId).FirstOrDefault();
                if (demand == null) return NotFound(new { message = "Demande introuvable." });

                var filter = Builders<Devis>.Filter.Or(
                    Builders<Devis>.Filter.Eq(d => d.BranchementId, objectId),
                    Builders<Devis>.Filter.Eq(d => d.ReferenceDemande, demand.NumeroDemande)
                );
                if (!string.IsNullOrEmpty(demand.NumeroPrestationSic))
                {
                    filter = Builders<Devis>.Filter.Or(
                        filter,
                        Builders<Devis>.Filter.Eq(d => d.NumeroPrestationSic, demand.NumeroPrestationSic)
                    );
                }

                var devisList = _repository.devis.Find(filter).SortByDescending(d => d.DateDevis).ToList();

                var dtos = devisList.Select(d =>
                {
                    bool isExpired = DevisExpirationHelper.IsDevisExpired(d);
                    string statut;
                    if (!d.IsActive)
                    {
                        statut = "REMPLACE";
                    }
                    else if (d.ValidatedByOffice)
                    {
                        statut = "VALIDATED_BY_OFFICE";
                    }
                    else if (isExpired)
                    {
                        statut = "EXPIRED";
                    }
                    else
                    {
                        statut = "VALID";
                    }

                    bool canValidate = d.IsActive && isExpired && !d.ValidatedByOffice;

                    return new AdminDevisDto
                    {
                        Id = d.IdString ?? d.Id.ToString(),
                        SicDevisId = d.SicDevisId,
                        ReferenceDevis = d.ReferenceDevis,
                        TypeDevis = d.TypeDevis,
                        LibelleDevisSic = d.LibelleDevisSic,
                        Montant = d.Montant,
                        Devise = d.Devise ?? "TND",
                        DateDevis = d.DateDevis,
                        DateExpiration = d.DateExpiration,
                        IsExpired = isExpired,
                        ValidatedByOffice = d.ValidatedByOffice,
                        DateValidationOffice = d.DateValidationOffice,
                        IsActive = d.IsActive,
                        CanValidateByOffice = canValidate,
                        Statut = statut,
                        HasPdf = !string.IsNullOrEmpty(d.NuxeoPath)
                    };
                }).ToList();

                return Ok(dtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des devis de la demande {Id}", id);
                return StatusCode(500, new { message = "Erreur interne lors de la récupération des devis." });
            }
        }

        [HttpGet, Route("{id}/devis/{devisId}/document")]
        public async Task<IActionResult> GetDevisDocument(string id, string devisId)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var admin = _repository.administrateur.Find(a => a.Login == login).FirstOrDefault();
                if (admin == null || admin.Statut != "1") return Unauthorized();

                if (!ObjectId.TryParse(id, out ObjectId objectId))
                {
                    return BadRequest(new { message = "Identifiant de demande invalide." });
                }

                var demand = _repository.branchements.Find(b => b.Id == objectId).FirstOrDefault();
                if (demand == null) return NotFound(new { message = "Demande introuvable." });

                FilterDefinition<Devis> quoteFilter;
                if (ObjectId.TryParse(devisId, out ObjectId quoteObjectId))
                {
                    quoteFilter = Builders<Devis>.Filter.Or(
                        Builders<Devis>.Filter.Eq(d => d.Id, quoteObjectId),
                        Builders<Devis>.Filter.Eq(d => d.SicDevisId, devisId)
                    );
                }
                else
                {
                    quoteFilter = Builders<Devis>.Filter.Eq(d => d.SicDevisId, devisId);
                }

                var quote = _repository.devis.Find(quoteFilter).FirstOrDefault();
                if (quote == null) return NotFound(new { message = "Devis introuvable." });

                // Security check: ensure quote belongs to this demand
                bool matchesDemand = (quote.BranchementId.HasValue && quote.BranchementId.Value == objectId)
                                     || (!string.IsNullOrEmpty(quote.ReferenceDemande) && quote.ReferenceDemande == demand.NumeroDemande)
                                     || (!string.IsNullOrEmpty(demand.NumeroPrestationSic) && quote.NumeroPrestationSic == demand.NumeroPrestationSic);

                if (!matchesDemand)
                {
                    return Forbid();
                }

                if (string.IsNullOrEmpty(quote.NuxeoPath))
                {
                    return NotFound(new { message = "Document PDF introuvable pour ce devis." });
                }

                if (_nuxeoClient == null)
                {
                    _logger.LogError("INuxeoDocumentClient non disponible");
                    return StatusCode(503, new { message = "Le service documentaire Nuxeo est indisponible." });
                }

                var pdfBytes = await _nuxeoClient.GetDocumentPdfBytesAsync(quote.NuxeoPath);
                return File(pdfBytes, "application/pdf", $"Devis_{quote.ReferenceDevis}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la consultation du PDF du devis {DevisId}", devisId);
                return StatusCode(500, new { message = "Erreur lors du chargement du document." });
            }
        }

        [HttpPost, Route("{id}/devis/{devisId}/valider-bureau")]
        public async Task<IActionResult> ValiderDevisBureau(string id, string devisId)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var admin = _repository.administrateur.Find(a => a.Login == login).FirstOrDefault();
                if (admin == null || admin.Statut != "1")
                {
                    return Unauthorized(new { message = "Administrateur non autorisé." });
                }

                if (!ObjectId.TryParse(id, out ObjectId objectId))
                {
                    return BadRequest(new { message = "Identifiant de demande invalide." });
                }

                var demand = _repository.branchements.Find(b => b.Id == objectId).FirstOrDefault();
                if (demand == null) return NotFound(new { message = "Demande introuvable." });

                FilterDefinition<Devis> quoteFilter;
                if (ObjectId.TryParse(devisId, out ObjectId quoteObjectId))
                {
                    quoteFilter = Builders<Devis>.Filter.Or(
                        Builders<Devis>.Filter.Eq(d => d.Id, quoteObjectId),
                        Builders<Devis>.Filter.Eq(d => d.SicDevisId, devisId)
                    );
                }
                else
                {
                    quoteFilter = Builders<Devis>.Filter.Eq(d => d.SicDevisId, devisId);
                }

                var quote = _repository.devis.Find(quoteFilter).FirstOrDefault();
                if (quote == null) return NotFound(new { message = "Devis introuvable." });

                // Security check: belongs to demand
                bool matchesDemand = (quote.BranchementId.HasValue && quote.BranchementId.Value == objectId)
                                     || (!string.IsNullOrEmpty(quote.ReferenceDemande) && quote.ReferenceDemande == demand.NumeroDemande)
                                     || (!string.IsNullOrEmpty(demand.NumeroPrestationSic) && quote.NumeroPrestationSic == demand.NumeroPrestationSic);

                if (!matchesDemand)
                {
                    return Forbid();
                }

                // Security check: active
                if (!quote.IsActive)
                {
                    return BadRequest(new { message = "Ce devis est inactif ou a été remplacé par un nouveau calcul." });
                }

                // Security check: SIC identity
                if (string.IsNullOrEmpty(quote.SicDevisId))
                {
                    return BadRequest(new { message = "Identifiant SIC invalide pour ce devis." });
                }

                // Security check: must be expired
                bool isExpired = DevisExpirationHelper.IsDevisExpired(quote);
                if (!isExpired)
                {
                    return BadRequest(new { message = "Seuls les devis expirés (> 90 jours) peuvent faire l'objet d'une validation exceptionnelle." });
                }

                // Ambiguity check: verify no other active quote with the exact same TypeDevis
                var sameTypeQuotes = _repository.devis.Find(d =>
                    (d.BranchementId == objectId || d.NumeroPrestationSic == demand.NumeroPrestationSic)
                    && d.TypeDevis == quote.TypeDevis
                    && d.IsActive == true
                    && d.SicDevisId != quote.SicDevisId
                ).ToList();

                if (sameTypeQuotes.Any())
                {
                    return BadRequest(new { message = "Ambiguïté détectée: plusieurs devis actifs du même type existent pour cette demande." });
                }

                // Idempotency: if already validated by office, return success preserving DateValidationOffice
                if (quote.ValidatedByOffice)
                {
                    return Ok(new
                    {
                        success = true,
                        alreadyValidated = true,
                        message = "Ce devis a déjà été validé par le bureau d'abonné.",
                        devis = new AdminDevisDto
                        {
                            Id = quote.IdString ?? quote.Id.ToString(),
                            SicDevisId = quote.SicDevisId,
                            ReferenceDevis = quote.ReferenceDevis,
                            TypeDevis = quote.TypeDevis,
                            LibelleDevisSic = quote.LibelleDevisSic,
                            Montant = quote.Montant,
                            Devise = quote.Devise ?? "TND",
                            DateDevis = quote.DateDevis,
                            DateExpiration = quote.DateExpiration,
                            IsExpired = true,
                            ValidatedByOffice = true,
                            DateValidationOffice = quote.DateValidationOffice,
                            IsActive = true,
                            CanValidateByOffice = false,
                            Statut = "VALIDATED_BY_OFFICE",
                            HasPdf = !string.IsNullOrEmpty(quote.NuxeoPath)
                        }
                    });
                }

                // Update MongoDB quote ONLY (0 Oracle write)
                var now = DateTime.UtcNow;
                var quoteUpdate = Builders<Devis>.Update
                    .Set(d => d.ValidatedByOffice, true)
                    .Set(d => d.DateValidationOffice, now);

                _repository.devis.UpdateOne(d => d.Id == quote.Id, quoteUpdate);

                // Update demand Historique
                if (demand.Historique == null) demand.Historique = new List<BranchementHistoryEntry>();
                demand.Historique.Add(new BranchementHistoryEntry
                {
                    DateAction = now,
                    StatutPrecedent = demand.Etat,
                    StatutNouveau = demand.Etat,
                    OperatorLogin = admin.Login,
                    OperatorDisplayName = admin.UserName ?? admin.Login,
                    Action = BranchementWorkflowAction.DevisValidatedByOffice,
                    Commentaire = $"Validation exceptionnelle par le bureau ONAS du devis {quote.ReferenceDevis} (Montant: {quote.Montant:F3} {quote.Devise}, SIC ID: {quote.SicDevisId})."
                });

                var trace = new ObjetMetier.AdminTrace
                {
                    DateAction = now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Admin = admin.Login,
                    Domaine = "Branchement",
                    LibelleAction = "ValidationExceptionnelleDevis",
                    Message = $"Validation exceptionnelle devis {quote.ReferenceDevis} pour demande {demand.NumeroDemande} (SIC: {quote.SicDevisId})"
                };
                _repository.adminTraces.InsertOne(trace);

                _repository.branchements.UpdateOne(b => b.Id == demand.Id, Builders<BranchementEntity>.Update.Set(b => b.Historique, demand.Historique));
                return Ok(new
                {
                    success = true,
                    alreadyValidated = false,
                    message = "Le devis a été validé exceptionnellement par le bureau d'abonné. Le citoyen peut maintenant procéder au paiement.",
                    devis = new AdminDevisDto
                    {
                        Id = quote.IdString ?? quote.Id.ToString(),
                        SicDevisId = quote.SicDevisId,
                        ReferenceDevis = quote.ReferenceDevis,
                        TypeDevis = quote.TypeDevis,
                        LibelleDevisSic = quote.LibelleDevisSic,
                        Montant = quote.Montant,
                        Devise = quote.Devise ?? "TND",
                        DateDevis = quote.DateDevis,
                        DateExpiration = quote.DateExpiration,
                        IsExpired = true,
                        ValidatedByOffice = true,
                        DateValidationOffice = now,
                        IsActive = true,
                        CanValidateByOffice = false,
                        Statut = "VALIDATED_BY_OFFICE",
                        HasPdf = !string.IsNullOrEmpty(quote.NuxeoPath)
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la validation exceptionnelle du devis {DevisId}", devisId);
                return StatusCode(500, new { message = "Erreur lors de la validation exceptionnelle du devis." });
            }
        }

        [HttpGet, Route("{id}/facility-payment")]
        public async Task<IActionResult> GetFacilityPayment(string id)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var admin = _repository.administrateur.Find(a => a.Login == login).FirstOrDefault();
                if (admin == null || admin.Statut != "1") return Unauthorized();

                if (string.IsNullOrWhiteSpace(id))
                {
                    return BadRequest(new { message = "Identifiant de demande requis." });
                }

                if (_paymentService == null)
                {
                    return StatusCode(500, new { message = "Service de paiement non configuré." });
                }

                var dto = await _paymentService.GetFacilityPaymentByDemandeIdAsync(id);
                if (dto == null)
                {
                    return NotFound(new { message = "Aucune facilité de paiement associée à cette demande." });
                }

                return Ok(dto);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération de la facilité de paiement pour la demande {Id}", id);
                return StatusCode(500, new { message = "Erreur serveur lors de la récupération de la facilité de paiement." });
            }
        }

        [HttpGet, Route("{id}/facility-payment/commitment")]
        public async Task<IActionResult> GetFacilityCommitmentDocument(string id, [FromQuery] bool download = false)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                var admin = _repository.administrateur.Find(a => a.Login == login).FirstOrDefault();
                if (admin == null || admin.Statut != "1") return Unauthorized();

                if (string.IsNullOrWhiteSpace(id))
                {
                    return BadRequest(new { message = "Identifiant de demande requis." });
                }

                if (_paymentService == null)
                {
                    return StatusCode(500, new { message = "Service de paiement non configuré." });
                }

                var (stream, contentType, fileName) = await _paymentService.GetFacilityCommitmentByDemandeIdAsync(id);

                if (download)
                {
                    return File(stream, contentType ?? "application/pdf", fileName);
                }

                var sanitizedFileName = string.Concat((fileName ?? "Engagement_Paiement.pdf").Select(c => (c < 32 || c > 126) ? '_' : c));
                Response.Headers["Content-Disposition"] = $"inline; filename=\"{sanitizedFileName}\"";
                return File(stream, contentType ?? "application/pdf");
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (FileNotFoundException ex)
            {
                _logger.LogWarning(ex, "Lettre d'engagement introuvable ou fichier physique absent pour la demande {Id}", id);
                return NotFound(new { message = "Lettre d'engagement indisponible." });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'accès à la lettre d'engagement pour la demande {Id}", id);
                return StatusCode(500, new { message = "Erreur serveur lors de l'accès à la lettre d'engagement." });
            }
        }

        // --- MAPPER METHODS ---

        private BranchementAdminListDto MapToListDto(BranchementEntity b)
        {
            string prenom = b.FName?.Trim();
            string nom = b.LName?.Trim();

            string demandeur = !string.IsNullOrWhiteSpace(b.Name)
                ? b.Name.Trim()
                : $"{prenom} {nom}".Trim();

            if (string.IsNullOrWhiteSpace(demandeur) && !string.IsNullOrEmpty(b.Usr))
            {
                try
                {
                    var citizen = _repository?.utilisateurs?.Find(u => u.Login == b.Usr).FirstOrDefault();
                    if (citizen != null)
                    {
                        prenom = citizen.FName?.Trim();
                        nom = citizen.LName?.Trim();
                        demandeur = !string.IsNullOrWhiteSpace(citizen.Name)
                            ? citizen.Name.Trim()
                            : $"{prenom} {nom}".Trim();
                    }
                }
                catch
                {
                    // Ignore DB lookup error in mapper fallback
                }
            }

            if (string.IsNullOrWhiteSpace(demandeur))
            {
                demandeur = "-";
            }
            else
            {
                if (string.IsNullOrWhiteSpace(prenom) && string.IsNullOrWhiteSpace(nom) && demandeur != "-")
                {
                    var parts = demandeur.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length > 1)
                    {
                        prenom = parts[0];
                        nom = string.Join(" ", parts.Skip(1));
                    }
                    else if (parts.Length == 1)
                    {
                        prenom = parts[0];
                        nom = "";
                    }
                }
            }

            return new BranchementAdminListDto
            {
                Id = b.IdString,
                NumeroDemande = b.NumeroDemande,
                Demandeur = demandeur,
                Nom = nom,
                Prenom = prenom,
                TypePieceIdentite = b.TypePieceIdentite,
                NumeroPieceIdentite = b.NumPieceIdentite,
                Nature = b.Nature,
                Categorie = b.Categorie,
                CodeArrondissement = b.CodeArrondissement,
                LibelleArrondissement = b.CodeArrondissement,
                DateDepot = b.DateCreation,
                Statut = MapEtatToStatus(b.Etat),
                Etat = b.Etat,
                StatutPaiement = b.StatutPaiement,
                StatutDocuments = ObjetMetier.Branchement.BranchementDocumentStatuses.Calculate(b),
                ProprietaireSonede = b.Proprietaire?.Trim(),
                StatutVoirie = b.StatutVoirie,
                MotifRejetVoirie = b.MotifRejetVoirie,
                DateDemandeVoirie = b.DateDemandeVoirie,
                DateValidationVoirie = b.DateValidationVoirie
            };
        }

        private string MapEtatToStatus(string etat)
        {
            switch (etat)
            {
                case BranchementEtats.Brouillon: return "Brouillon";
                case BranchementEtats.AttentePiecesInitiales: return "En attente de pièces jointes";
                case BranchementEtats.EnCoursTraitement: return "En cours de traitement";
                case BranchementEtats.Validee: return "Validée";
                case BranchementEtats.Rejetee: return "Rejetée";
                case BranchementEtats.AttenteComplement: return "Complément demandé";
                case BranchementEtats.PaiementConfirme: return "Paiement confirmé";
                default: return "Brouillon";
            }
        }

        private BranchementAdminDetailDto MapToDetailDto(BranchementEntity b)
        {
            var listDto = MapToListDto(b);
            return new BranchementAdminDetailDto
            {
                Id = listDto.Id,
                NumeroDemande = listDto.NumeroDemande,
                Demandeur = listDto.Demandeur,
                Nom = listDto.Nom,
                Prenom = listDto.Prenom,
                TypePieceIdentite = listDto.TypePieceIdentite,
                NumeroPieceIdentite = listDto.NumeroPieceIdentite,
                Nature = listDto.Nature,
                Categorie = listDto.Categorie,
                CodeArrondissement = listDto.CodeArrondissement,
                LibelleArrondissement = listDto.LibelleArrondissement,
                DateDepot = listDto.DateDepot,
                Statut = listDto.Statut,
                Etat = listDto.Etat,
                StatutPaiement = listDto.StatutPaiement,
                StatutDocuments = listDto.StatutDocuments,
                ProprietaireSonede = listDto.ProprietaireSonede,
                StatutVoirie = listDto.StatutVoirie,
                MotifRejetVoirie = listDto.MotifRejetVoirie,
                DateDemandeVoirie = listDto.DateDemandeVoirie,
                DateValidationVoirie = listDto.DateValidationVoirie,

                OptionSonede = b.OptionSonede,
                ReferenceSonede = b.ReferenceSonede ?? b.Contrat,
                ReferenceLotissement = b.NumeroLotissement,
                NombreLots = b.NombreLots,
                Execution = b.Execution,
                Telephone = b.TelMob,
                Email = b.Mail,
                Adresse = b.Adress,
                CodePostal = b.CodePostal,

                PiecesJointes = b.ListDocument?.Select(d => new PieceJointeDto
                {
                    DocumentId = d.Code,
                    Code = d.Code,
                    Name = d.FileName,
                    Size = d.Size,
                    Required = d.IsRequired,
                    Uploaded = d.IsUploaded,
                    FilePath = d.FilePath,
                    Libelle = d.Libelle,
                    LibelleAr = d.LibelleAr,
                    MimeType = d.MimeType,
                    DateCreation = d.DateCreation,
                    Stage = d.Stage
                }).ToList() ?? new List<PieceJointeDto>(),

                NumeroPrestationSic = b.NumeroPrestationSic,
                MotifRejet = b.MotifRejet,
                CommentaireRejet = b.CommentaireRejet,
                CommentaireComplement = b.CommentaireComplement,
                MotifTransfert = b.MotifTransfert,
                DateValidation = b.DateValidation,
                Historique = b.Historique?.Select(h => new BranchementHistoryEntryDto
                {
                    DateAction = h.DateAction,
                    StatutPrecedent = MapEtatToStatus(h.StatutPrecedent),
                    StatutNouveau = MapEtatToStatus(h.StatutNouveau),
                    OperatorId = h.OperatorId,
                    OperatorLogin = h.OperatorLogin,
                    OperatorDisplayName = h.OperatorDisplayName,
                    Action = h.Action == (BranchementWorkflowAction)11 ? "CorrectionPrestationSic" : h.Action.ToString(),
                    Commentaire = h.Commentaire,
                    CommentaireInterne = h.CommentaireInterne
                }).ToList() ?? new List<BranchementHistoryEntryDto>(),
                FacilityPayment = ResolveFacilityPaymentDto(b)
            };
        }

        private FacilityPaymentAdminDto ResolveFacilityPaymentDto(BranchementEntity b)
        {
            if (b == null) return null;
            try
            {
                if (_paymentService != null)
                {
                    return _paymentService.GetFacilityPaymentByDemandeIdAsync(b.IdString ?? b.Id.ToString()).GetAwaiter().GetResult();
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erreur lors de la résolution de la facilité de paiement pour la demande {DemandeId}", b.NumeroDemande);
            }
            return null;
        }

#if DEBUG
        [HttpPost, Route("init-test-data"), AllowAnonymous]
        public IActionResult InitTestData()
        {
            try
            {
                // Delete previous test documents
                _repository.branchements.DeleteMany(b => b.NumeroDemande.StartsWith("BR-TEST-"));

                // Scenario A: Submitted -> Validate
                var demandea = new BranchementEntity
                {
                    Id = new MongoDB.Bson.ObjectId("6a50b5e0497b96434c830f0a"),
                    NumeroDemande = "BR-TEST-000A",
                    Etat = "2", // Instruction
                    DateCreation = "10/07/2026 11:15",
                    Name = "Scenario A Applicant",
                    NumPieceIdentite = "11111111",
                    TypePieceIdentite = "CIN",
                    Nature = "SIMPLE_BRANCHEMENT",
                    Categorie = "PARTICULIER",
                    CodeArrondissement = "1020",
                    Mail = "scenarioa@test.com",
                    TelMob = "55555551",
                    Adress = "Tunis, Tunisia",
                    ListDocument = new List<BranchementDocument>
                    {
                        new BranchementDocument { Code = "CIN", Libelle = "CIN", IsRequired = true, IsUploaded = true, FileName = "cin.jpg", FilePath = "/uploads/test.jpg" },
                        new BranchementDocument { Code = "PLAN_SITUATION", Libelle = "Plan de Situation", IsRequired = true, IsUploaded = true, FileName = "plan.pdf", FilePath = "/uploads/test_pdf.pdf" }
                    }
                };

                // Scenario B: Submitted -> Request Complement -> Citizen Uploads -> Validate
                var demandeb = new BranchementEntity
                {
                    Id = new MongoDB.Bson.ObjectId("6a50b5e0497b96434c830f0b"),
                    NumeroDemande = "BR-TEST-000B",
                    Etat = "2", // Instruction
                    DateCreation = "10/07/2026 11:16",
                    Name = "Scenario B Applicant",
                    NumPieceIdentite = "22222222",
                    TypePieceIdentite = "CIN",
                    Nature = "SIMPLE_BRANCHEMENT",
                    Categorie = "PARTICULIER",
                    CodeArrondissement = "1020",
                    Mail = "scenariob@test.com",
                    TelMob = "55555552",
                    Adress = "Tunis, Tunisia",
                    ListDocument = new List<BranchementDocument>
                    {
                        new BranchementDocument { Code = "CIN", Libelle = "CIN", IsRequired = true, IsUploaded = true, FileName = "cin.jpg", FilePath = "/uploads/test.jpg" }
                    }
                };

                // Scenario C: Submitted -> Reject
                var demandec = new BranchementEntity
                {
                    Id = new MongoDB.Bson.ObjectId("6a50b5e0497b96434c830f0c"),
                    NumeroDemande = "BR-TEST-000C",
                    Etat = "2", // Instruction
                    DateCreation = "10/07/2026 11:17",
                    Name = "Scenario C Applicant",
                    NumPieceIdentite = "33333333",
                    TypePieceIdentite = "CIN",
                    Nature = "SIMPLE_BRANCHEMENT",
                    Categorie = "PARTICULIER",
                    CodeArrondissement = "1020",
                    Mail = "scenarioc@test.com",
                    TelMob = "55555553",
                    Adress = "Tunis, Tunisia",
                    ListDocument = new List<BranchementDocument>
                    {
                        new BranchementDocument { Code = "CIN", Libelle = "CIN", IsRequired = true, IsUploaded = true, FileName = "cin.jpg", FilePath = "/uploads/test.jpg" }
                    }
                };

                _repository.branchements.InsertOne(demandea);
                _repository.branchements.InsertOne(demandeb);
                _repository.branchements.InsertOne(demandec);

                // Insert mock arrondissement if empty
                if (!_repository.codePostalArrondissements.Find(_ => true).Any())
                {
                    _repository.codePostalArrondissements.InsertOne(new CodePostalArrondissement
                    {
                        CodePostal = "2073",
                        Arrondissement = "Ariana",
                        DirectionRegionale = "District Nord"
                    });
                    _repository.codePostalArrondissements.InsertOne(new CodePostalArrondissement
                    {
                        CodePostal = "1020",
                        Arrondissement = "Tunis Ouest",
                        DirectionRegionale = "District Tunis"
                    });
                }

                return Ok(new { message = "Test data initialized successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPost, Route("test-citizen-upload/{id}"), AllowAnonymous]
        public IActionResult TestCitizenUpload(string id)
        {
            try
            {
                if (!MongoDB.Bson.ObjectId.TryParse(id, out MongoDB.Bson.ObjectId objectId))
                {
                    return BadRequest(new { message = "Id invalide." });
                }

                var existing = _repository.branchements.Find(b => b.Id == objectId).FirstOrDefault();
                if (existing == null) return NotFound();

                // Simulate uploading the document
                existing.Etat = "2"; // Back to Instruction / Submitted
                if (existing.ListDocument != null)
                {
                    var doc = existing.ListDocument.FirstOrDefault(d => d.Code == "CIN");
                    if (doc != null)
                    {
                        doc.IsUploaded = true;
                        doc.FileName = "cin_recto_new.jpg";
                        doc.FilePath = "/uploads/test_recto_new.jpg";
                        doc.Size = 250000;
                        doc.MimeType = "image/jpeg";
                        doc.DateCreation = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
                    }
                }

                _repository.branchements.ReplaceOne(b => b.Id == existing.Id, existing);
                return Ok(new { message = "Citizen document upload simulated successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
#endif
    }

    // --- PAYLOAD & DTO DEFINITIONS ---

    public class RechercheCriteria
    {
        public string NumeroDemande { get; set; }
        public string Demandeur { get; set; }
        public string NumeroPieceIdentite { get; set; }
        public string Nature { get; set; }
        public string Categorie { get; set; }
        public string Statut { get; set; }
        public string Arrondissement { get; set; }
        public string DateDu { get; set; }
        public string DateAu { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class PagedResultDto<T>
    {
        public List<T> Items { get; set; }
        public long TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

    public class BranchementAdminListDto
    {
        public string Id { get; set; }
        public string NumeroDemande { get; set; }
        public string Demandeur { get; set; }
        public string Nom { get; set; }
        public string Prenom { get; set; }
        public string TypePieceIdentite { get; set; }
        public string NumeroPieceIdentite { get; set; }
        public string Nature { get; set; }
        public string Categorie { get; set; }
        public string CodeArrondissement { get; set; }
        public string LibelleArrondissement { get; set; }
        public string DateDepot { get; set; }
        public string Statut { get; set; }
        public string Etat { get; set; }
        public string StatutPaiement { get; set; }
        public string StatutDocuments { get; set; }
        public string ProprietaireSonede { get; set; }
        public string StatutVoirie { get; set; }
        public string MotifRejetVoirie { get; set; }
        public string DateDemandeVoirie { get; set; }
        public string DateValidationVoirie { get; set; }
    }

    public class PieceJointeDto
    {
        public string DocumentId { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public long? Size { get; set; }
        public bool Required { get; set; }
        public bool Uploaded { get; set; }
        public string FilePath { get; set; }
        public string Libelle { get; set; }
        public string LibelleAr { get; set; }
        public string MimeType { get; set; }
        public string DateCreation { get; set; }
        public string Stage { get; set; }
    }

    public class BranchementHistoryEntryDto
    {
        public DateTime DateAction { get; set; }
        public string StatutPrecedent { get; set; }
        public string StatutNouveau { get; set; }
        public string OperatorId { get; set; }
        public string OperatorLogin { get; set; }
        public string OperatorDisplayName { get; set; }
        public string Action { get; set; }
        public string Commentaire { get; set; }
        public string CommentaireInterne { get; set; }
    }

    public class BranchementAdminDetailDto : BranchementAdminListDto
    {
        public string OptionSonede { get; set; }
        public string ReferenceSonede { get; set; }
        public string ReferenceLotissement { get; set; }
        public int? NombreLots { get; set; }
        public string Execution { get; set; }
        public string Telephone { get; set; }
        public string Email { get; set; }
        public string Adresse { get; set; }
        public string CodePostal { get; set; }
        public List<PieceJointeDto> PiecesJointes { get; set; }

        // Admin workflow properties
        public string NumeroPrestationSic { get; set; }
        public string MotifRejet { get; set; }
        public string CommentaireRejet { get; set; }
        public string CommentaireComplement { get; set; }
        public string MotifTransfert { get; set; }
        public string DateValidation { get; set; }
        public List<BranchementHistoryEntryDto> Historique { get; set; }
        public FacilityPaymentAdminDto FacilityPayment { get; set; }
    }

    public class ValiderRequestPayload
    {
        public string NumeroPrestationSic { get; set; }
    }

    public class UpdateNumeroPrestationSicDto
    {
        public string NumeroPrestationSic { get; set; }
        public string Motif { get; set; }
    }

    public class ComplementRequestedDocumentDto
    {
        public string Code { get; set; }
        public string Libelle { get; set; }
        public string LibelleAr { get; set; }
        public bool IsRequired { get; set; }
    }

    public class ComplementRequestPayload
    {
        public List<ComplementRequestedDocumentDto> Documents { get; set; }
        public string Commentaire { get; set; }
    }

    public class RejeterRequestPayload
    {
        public string Motif { get; set; }
        public string CommentaireInterne { get; set; }
    }

    public class TransferRequestPayload
    {
        public string NouvelArrondissement { get; set; }
        public string Motif { get; set; }
    }

    public class AdminDevisDto
    {
        public string Id { get; set; }
        public string SicDevisId { get; set; }
        public string ReferenceDevis { get; set; }
        public string TypeDevis { get; set; }
        public string LibelleDevisSic { get; set; }
        public decimal Montant { get; set; }
        public string Devise { get; set; }
        public DateTime DateDevis { get; set; }
        public DateTime? DateExpiration { get; set; }
        public bool IsExpired { get; set; }
        public bool ValidatedByOffice { get; set; }
        public DateTime? DateValidationOffice { get; set; }
        public bool IsActive { get; set; }
        public bool CanValidateByOffice { get; set; }
        public string Statut { get; set; }
        public bool HasPdf { get; set; }
    }

    public class VoirieDemandePayload
    {
        public string Commentaire { get; set; }
    }

    public class VoirieActionPayload
    {
        public string Commentaire { get; set; }
    }

    public class VoirieRefusPayload
    {
        public string Motif { get; set; }
        public string Commentaire { get; set; }
    }
}
