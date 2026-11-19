using ObjetMetier.Branchement;
using IGestionMetier.Branchement;
using IGestionMetier.PaiementDevis;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ObjetMetier;

namespace PortailWebApi.Controllers.Branchement
{
    using Branchement = ObjetMetier.Branchement.Branchement;
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class BranchementController : Controller
    {
        private readonly IGestionBranchement _gestionBranchement;
        private readonly IGestionUtilisateur _gestionUtilisateur;
        private readonly IPaiementDevisService _paiementDevisService;
        private readonly ILogger<BranchementController> _logger;

        public BranchementController(IGestionBranchement gestionBranchement, IGestionUtilisateur gestionUtilisateur, IPaiementDevisService paiementDevisService, ILogger<BranchementController> logger)
        {
            _gestionBranchement = gestionBranchement;
            _gestionUtilisateur = gestionUtilisateur;
            _paiementDevisService = paiementDevisService;
            _logger = logger;
        }

        [HttpGet, Route("recherche-sonede/{referenceSonede}")]
        public ActionResult<ProprietaireSonedeInfo> RechercheReferenceSonede([FromRoute] string referenceSonede)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username))
                {
                    return Unauthorized();
                }

                ProprietaireSonedeInfo result = _gestionBranchement.RechercheReferenceSonede(referenceSonede);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new ProprietaireSonedeInfo
                {
                    Success = false,
                    Message = "Service SIC momentanément indisponible."
                });
            }
        }

        [HttpGet, Route("resolve-arrondissement"), AllowAnonymous]
        public async Task<IActionResult> ResolveArrondissement([FromQuery] string codePostal, [FromServices] IGestionCodeArrondissement codeArrondissementService)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(codePostal))
                {
                    return BadRequest(new { success = false, message = "Code postal requis." });
                }

                var result = await codeArrondissementService.ResolveByPostalCodeAsync(codePostal);
                if (!result.Success)
                {
                    return StatusCode(500, new { success = false, message = result.Message });
                }

                if (result.UsedDefault)
                {
                    return Ok(new
                    {
                        success = true,
                        codePostal = result.CodePostal,
                        codeArrondissement = result.CodeArrondissement,
                        libelle = result.LibelleArrondissementFr,
                        usedDefault = true,
                        message = "Aucun arrondissement spécifique trouvé. L'arrondissement par défaut a été appliqué."
                    });
                }

                return Ok(new
                {
                    success = true,
                    codePostal = result.CodePostal,
                    codeArrondissement = result.CodeArrondissement,
                    libelle = result.LibelleArrondissementFr,
                    usedDefault = false
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { success = false, message = "Une erreur s'est produite lors de la résolution de l'arrondissement." });
            }
        }

        [HttpPost, Route("draft")]
        public IActionResult SaveDraft([FromBody] BranchementDto dto)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username))
                {
                    return Unauthorized();
                }

                var model = MapDtoToModel(dto);
                var savedModel = _gestionBranchement.SaveDraft(model, username);
                var resultDto = MapModelToDto(savedModel);

                return Ok(resultDto);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { message = "Erreur système lors de l'enregistrement de la demande." });
            }
        }

        [HttpGet, Route("{id}")]
        public async Task<IActionResult> GetById(string id)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username))
                {
                    return Unauthorized();
                }

                var model = _gestionBranchement.GetById(id, username);
                if (model == null)
                {
                    return NotFound(new { message = "Demande de branchement introuvable." });
                }

                var dto = MapModelToDto(model);
                dto.NumeroPrestationSic = model.NumeroPrestationSic;

                try
                {
                    if (_paiementDevisService != null && !string.IsNullOrEmpty(model.NumeroPrestationSic))
                    {
                        var quoteContext = await _paiementDevisService.GetQuoteContextAsync(model.Id.ToString(), username);
                        if (quoteContext != null)
                        {
                            dto.QuoteAvailable = quoteContext.QuoteStatus == "AVAILABLE" || quoteContext.QuoteStatus == "EXPIRED" || quoteContext.QuoteStatus == "PAID";
                            dto.QuoteExpired = quoteContext.Expired || quoteContext.QuoteStatus == "EXPIRED" || model.Etat == "12" || model.StatutPaiement == "EXPIRED";
                            dto.PaymentAvailable = quoteContext.QuoteStatus == "AVAILABLE" && model.Etat == "3" && model.StatutPaiement != "PROCESSING";
                             
                            string paymentStatus = model.StatutPaiement;
                            if (string.IsNullOrEmpty(paymentStatus))
                            {
                                paymentStatus = model.Etat == "10" ? "PAID" 
                                              : model.Etat == "7" ? "AWAITING_PROOF_VALIDATION" 
                                              : model.Etat == "6" ? "PENDING" 
                                              : model.Etat == "12" ? "EXPIRED" 
                                              : quoteContext.QuoteStatus;
                            }
                            else
                            {
                                if (paymentStatus == "PAID" || model.Etat == "10")
                                {
                                    paymentStatus = "PAID";
                                }
                                else if (paymentStatus == "PROCESSING")
                                {
                                    paymentStatus = quoteContext.AwaitingOfflineProofValidation ? "AWAITING_PROOF_VALIDATION" : "PENDING";
                                }
                                else if (paymentStatus == "EXPIRED")
                                {
                                    paymentStatus = "EXPIRED";
                                }
                                else
                                {
                                    paymentStatus = quoteContext.QuoteStatus;
                                }
                            }
                            dto.PaymentStatus = paymentStatus;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"Failed to retrieve quote context for detail of request {id}");
                }

                return Ok(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { message = "Erreur lors de la récupération du branchement." });
            }
        }

        [HttpGet, Route("{id}/documents")]
        public IActionResult GetDocuments(string id)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username))
                {
                    return Unauthorized();
                }

                var model = _gestionBranchement.GetById(id, username);
                if (model == null)
                {
                    return NotFound(new { message = "Demande de branchement introuvable." });
                }

                var documents = model.ListDocument?.Select(d => (object)new
                {
                    Code = d.Code,
                    Libelle = d.Libelle,
                    LibelleAr = d.LibelleAr,
                    OriginalFileName = d.FileName,
                    MimeType = d.MimeType,
                    Size = d.Size,
                    UploadDate = d.DateCreation,
                    IsUploaded = d.IsUploaded
                }).ToList() ?? new List<object>();

                return Ok(documents);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { message = "Erreur lors de la récupération des documents." });
            }
        }

        [HttpGet, Route("mes-demandes")]
        public IActionResult GetMesDemandes(
            [FromQuery] string numeroDemande = null,
            [FromQuery] string etat = null,
            [FromQuery] string nature = null,
            [FromQuery] string categorie = null,
            [FromQuery] string contrat = null,
            [FromQuery] string dateDebut = null,
            [FromQuery] string dateFin = null)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username))
                {
                    return Unauthorized();
                }

                var list = _gestionBranchement.GetMesDemandes(username, numeroDemande, etat, nature, categorie, contrat, dateDebut, dateFin);
                var dtos = list.Select(b => new
                {
                    Id = b.IdString,
                    NumeroDemande = b.NumeroDemande,
                    DateCreation = b.DateCreation,
                    DateValidation = b.DateValidation,
                    Nature = b.Nature,
                    Categorie = b.Categorie,
                    CodeType = b.CodeType,
                    Etat = b.Etat,
                    Status = MapEtatToStatus(b.Etat),
                    StatutPaiement = b.StatutPaiement,
                    StatutDocuments = ObjetMetier.Branchement.BranchementDocumentStatuses.Calculate(b),
                    Adresse = b.Adress,
                    Contrat = b.Contrat,
                    NombreDocuments = b.ListDocument?.Count ?? 0,
                    NombreDocumentsUploades = b.ListDocument?.Count(d => d.IsUploaded) ?? 0
                }).ToList();

                return Ok(dtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { message = "Erreur lors de la récupération de la liste des demandes." });
            }
        }

        [HttpGet, Route("document/{idBranchement}/{codeDocument}")]
        public IActionResult GetDocument(string idBranchement, string codeDocument, [FromQuery] string stage = null, [FromQuery] bool download = false)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username))
                {
                    return Unauthorized();
                }

                var (fileStream, mimeType, fileName) = _gestionBranchement.GetDocumentFile(idBranchement, codeDocument, username, stage);
                if (fileStream == null)
                {
                    return NotFound(new { message = "Fichier introuvable." });
                }

                if (string.IsNullOrEmpty(mimeType))
                {
                    mimeType = "application/octet-stream";
                }

                var contentDisposition = new System.Net.Mime.ContentDisposition
                {
                    FileName = fileName,
                    Inline = !download
                };

                Response.Headers.Add("Content-Disposition", contentDisposition.ToString());

                return File(fileStream, mimeType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { message = "Erreur lors de la récupération du fichier." });
            }
        }

        [HttpPost, Route("{id}/upload/{documentCode}")]
        [DisableRequestSizeLimit]
        public IActionResult UploadDocument(string id, string documentCode)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username))
                {
                    return Unauthorized();
                }

                if (Request.Form.Files.Count == 0)
                {
                    return BadRequest(new { message = "Aucun fichier n'a été fourni." });
                }

                var file = Request.Form.Files[0];
                if (file.Length == 0)
                {
                    return BadRequest(new { message = "Le fichier fourni est vide." });
                }

                using (var stream = file.OpenReadStream())
                {
                    var updatedModel = _gestionBranchement.UploadDocument(
                        id,
                        documentCode,
                        file.FileName,
                        stream,
                        file.ContentType,
                        file.Length,
                        username
                    );
                    var resultDto = MapModelToDto(updatedModel);
                    return Ok(resultDto);
                }
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(new { message = knf.Message });
            }
            catch (UnauthorizedAccessException uae)
            {
                return StatusCode(403, new { message = uae.Message });
            }
            catch (ArgumentException argEx)
            {
                return BadRequest(new { message = argEx.Message });
            }
            catch (InvalidOperationException invEx)
            {
                return BadRequest(new { message = invEx.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur upload document {DocumentCode} pour la demande {DemandeId}", documentCode, id);
                
                var envName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
                if (string.Equals(envName, "Development", StringComparison.OrdinalIgnoreCase))
                {
                    return StatusCode(500, new 
                    { 
                        message = "Erreur lors du téléchargement du fichier.", 
                        error = ex.Message,
                        exceptionType = ex.GetType().FullName,
                        stackTrace = ex.StackTrace,
                        innerException = ex.InnerException?.Message
                    });
                }
                
                return StatusCode(500, new { message = "Erreur lors du téléchargement du fichier." });
            }
        }

        [HttpGet, Route("voirie/template"), AllowAnonymous]
        public IActionResult DownloadVoirieTemplate()
        {
            try
            {
                var (fileStream, mimeType, fileName) = _gestionBranchement.GetVoirieTemplate();
                if (fileStream == null)
                {
                    return NotFound(new
                    {
                        code = "TEMPLATE_NOT_AVAILABLE",
                        message = "Le modèle officiel d'autorisation de voirie n'est pas encore disponible sur le serveur. Veuillez vous adresser à votre arrondissement ONAS ou municipalité."
                    });
                }

                return File(fileStream, mimeType ?? "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du téléchargement du modèle de voirie.");
                return StatusCode(500, new { message = "Erreur serveur lors du téléchargement du modèle." });
            }
        }

        [HttpPost, Route("{id}/documents-complementaires")]
        [DisableRequestSizeLimit]
        public IActionResult UploadComplementaryDocuments(string id)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username))
                {
                    return Unauthorized();
                }

                if (Request.Form.Files.Count == 0)
                {
                    return BadRequest(new { message = "Aucun fichier n'a été fourni." });
                }

                // Verify request exists and ownership
                var existing = _gestionBranchement.GetById(id, username);
                if (existing == null)
                {
                    return NotFound(new { message = "Demande de branchement introuvable." });
                }

                // Check complement active (i.e. Etat == "5")
                if (existing.Etat != "5")
                {
                    return BadRequest(new { message = "Aucun complément actif pour cette demande." });
                }

                // Iterate and validate all files in form-data
                foreach (var file in Request.Form.Files)
                {
                    var docCode = file.Name; // The key in Form Data should be the document code (e.g. CIN)
                    if (string.IsNullOrEmpty(docCode))
                    {
                        return BadRequest(new { message = "Le code de document (clé form-data) est manquant." });
                    }

                    var targetDoc = existing.ListDocument?.FirstOrDefault(d => d.Code == docCode);
                    if (targetDoc == null || !string.Equals(targetDoc.Stage, "COMPLEMENT", StringComparison.OrdinalIgnoreCase))
                    {
                        return BadRequest(new { message = $"Le document '{docCode}' n'a pas été demandé comme pièce complémentaire." });
                    }

                    // Security & metadata checks on file
                    if (file.Length == 0)
                    {
                        return BadRequest(new { message = $"Le fichier pour '{docCode}' est vide." });
                    }
                    if (file.Length > 5 * 1024 * 1024)
                    {
                        return BadRequest(new { message = $"Le fichier pour '{docCode}' dépasse la limite autorisée (5 Mo)." });
                    }
                    var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                    var allowedExtensions = new[] { ".pdf", ".png", ".jpg", ".jpeg" };
                    if (!allowedExtensions.Contains(extension))
                    {
                        return BadRequest(new { message = $"Extension de fichier '{extension}' non autorisée pour '{docCode}'." });
                    }
                    var allowedMimeTypes = new[] { "application/pdf", "image/png", "image/jpeg", "image/jpg", "image/pjpeg" };
                    if (!allowedMimeTypes.Contains(file.ContentType.ToLowerInvariant()))
                    {
                        return BadRequest(new { message = $"Type MIME '{file.ContentType}' non autorisé pour '{docCode}'." });
                    }
                    if (file.FileName.Contains("..") || file.FileName.Contains("/") || file.FileName.Contains("\\"))
                    {
                        return BadRequest(new { message = $"Nom de fichier '{file.FileName}' invalide." });
                    }
                }

                // Process and save files
                var lastUpdated = existing;
                foreach (var file in Request.Form.Files)
                {
                    var docCode = file.Name;
                    using (var stream = file.OpenReadStream())
                    {
                        lastUpdated = _gestionBranchement.UploadDocument(
                            id,
                            docCode,
                            file.FileName,
                            stream,
                            file.ContentType,
                            file.Length,
                            username
                        );
                    }
                }

                var resultDto = MapModelToDto(lastUpdated);
                return Ok(resultDto);
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(new { message = knf.Message });
            }
            catch (UnauthorizedAccessException uae)
            {
                return StatusCode(403, new { message = uae.Message });
            }
            catch (ArgumentException argEx)
            {
                return BadRequest(new { message = argEx.Message });
            }
            catch (InvalidOperationException invEx)
            {
                return BadRequest(new { message = invEx.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur upload documents complémentaires pour la demande {DemandeId}", id);
                
                var envName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
                if (string.Equals(envName, "Development", StringComparison.OrdinalIgnoreCase))
                {
                    return StatusCode(500, new 
                    { 
                        message = "Erreur lors du téléversement des pièces complémentaires.", 
                        error = ex.Message,
                        exceptionType = ex.GetType().FullName,
                        stackTrace = ex.StackTrace,
                        innerException = ex.InnerException?.Message
                    });
                }
                
                return StatusCode(500, new { message = "Erreur lors du téléversement des pièces complémentaires." });
            }
        }

        [HttpDelete, Route("{id}/upload/{documentCode}")]
        public IActionResult DeleteDocument(string id, string documentCode, [FromQuery] string stage = null)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username))
                {
                    return Unauthorized();
                }

                var updatedModel = _gestionBranchement.DeleteDocument(id, documentCode, username, stage);
                var resultDto = MapModelToDto(updatedModel);
                return Ok(resultDto);
            }
            catch (KeyNotFoundException knf)
            {
                return NotFound(new { message = knf.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression du fichier {DocumentCode} pour {DemandeId}", documentCode, id);
                return StatusCode(500, new { message = "Erreur lors de la suppression du fichier." });
            }
        }

        [HttpPost, Route("{id}/validate")]
        public IActionResult ValidateDemande(string id, [FromBody] ValidationPayload payload)
        {
            try
            {
                var username = Utility.GetUserLoginFromHeader(Request);
                if (string.IsNullOrEmpty(username))
                {
                    return Unauthorized();
                }

                if (payload == null)
                {
                    return BadRequest(new { message = "Données de validation manquantes." });
                }

                string lang = "fr";
                var acceptLang = Request.Headers["Accept-Language"].ToString();
                if (!string.IsNullOrEmpty(acceptLang) && acceptLang.StartsWith("ar", StringComparison.OrdinalIgnoreCase))
                {
                    lang = "ar";
                }

                string errorMsg;
                List<BranchementDocument> missingDocuments;
                bool success = _gestionBranchement.ValidateDemande(id, payload.EstCertifie, username, out errorMsg, out missingDocuments, lang);
                if (!success)
                {
                    var debugDemande = _gestionBranchement.GetById(id, username);
                    if (debugDemande != null)
                    {
                        _logger.LogWarning(
                            "Validation complément refusée pour {DemandeId}. Etat={Etat}. Documents={Documents}",
                            id,
                            debugDemande.Etat,
                            debugDemande.ListDocument != null ? string.Join(", ", debugDemande.ListDocument.Select(d => $"{d.Code}:{d.Stage}:Required={d.IsRequired}:Uploaded={d.IsUploaded}")) : ""
                        );
                    }

                    if (missingDocuments != null && missingDocuments.Count > 0)
                    {
                        bool isComplement = missingDocuments.Any(d => string.Equals(d.Stage?.Trim(), "COMPLEMENT", StringComparison.OrdinalIgnoreCase));
                        if (isComplement)
                        {
                            return BadRequest(new
                            {
                                success = false,
                                code = "COMPLEMENT_DOCUMENTS_MISSING",
                                message = lang == "ar" 
                                    ? "يرجى إرفاق جميع الوثائق الإلزامية المطلوبة." 
                                    : "Toutes les pièces complémentaires obligatoires doivent être déposées.",
                                missingDocuments = missingDocuments.Select(d => d.Code).ToList()
                            });
                        }
                        else
                        {
                            return BadRequest(new
                            {
                                code = "REQUIRED_INITIAL_DOCUMENTS_MISSING",
                                messageFr = "Veuillez déposer toutes les pièces obligatoires de l'étape initiale avant de soumettre la demande.",
                                messageAr = "يرجى إيداع جميع الوثائق الإلزامية الخاصة بالمرحلة الأولية قبل إرسال الطلب.",
                                missingDocuments = missingDocuments.Select(d => new
                                {
                                    code = d.Code,
                                    libelleFr = d.Libelle,
                                    libelleAr = d.LibelleAr
                                }).ToList()
                            });
                        }
                    }
                    return BadRequest(new { message = errorMsg });
                }

                return Ok(new { success = true, message = "Demande validée et soumise avec succès." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return StatusCode(500, new { message = "Erreur lors de la validation finale." });
            }
        }

        // DTO Mapping helpers
        private Branchement MapDtoToModel(BranchementDto dto)
        {
            var model = new Branchement
            {
                Id = string.IsNullOrEmpty(dto.Id) ? MongoDB.Bson.ObjectId.Empty : new MongoDB.Bson.ObjectId(dto.Id),
                Nature = dto.Nature,
                OptionSonede = dto.OptionSonede,
                Contrat = dto.ReferenceSonede,
                NumeroLotissement = dto.ReferenceLotissement,
                NombreLots = dto.NombreLots,
                FName = dto.Prenom,
                LName = dto.Nom,
                TypePieceIdentite = "CIN", 
                NumPieceIdentite = dto.Cin,
                TelMob = dto.Telephone,
                Mail = dto.Email,
                Adress = dto.Adresse,
                CodePostal = dto.CodePostal,
                Categorie = dto.Categorie,
                Execution = dto.Execution,
                ReferenceSonede = dto.ReferenceSonede,
                CodeArrondissement = dto.CodeArrondissement,
                CodeArrondissementResolutionSource = dto.CodeArrondissementResolutionSource,
                CodeArrondissementUsedDefault = dto.CodeArrondissementUsedDefault,
                Proprietaire = dto.ProprietaireSonede ?? dto.Proprietaire
            };
            return model;
        }

        private BranchementDto MapModelToDto(Branchement model)
        {
            var prenom = model.FName?.Trim();
            var nom = model.LName?.Trim();

            var demandeur = !string.IsNullOrWhiteSpace(model.Name)
                ? model.Name.Trim()
                : $"{prenom} {nom}".Trim();

            if (string.IsNullOrWhiteSpace(demandeur) && !string.IsNullOrEmpty(model.Usr))
            {
                var user = _gestionUtilisateur.GetByLoginFromLocalDb(new Utilisateur { Login = model.Usr });
                if (user != null)
                {
                    prenom = user.FName?.Trim();
                    nom = user.LName?.Trim();
                    demandeur = !string.IsNullOrWhiteSpace(user.Name)
                        ? user.Name.Trim()
                        : $"{prenom} {nom}".Trim();
                }
            }

            var dto = new BranchementDto
            {
                Id = model.IdString,
                Nature = model.Nature,
                OptionSonede = model.OptionSonede,
                ReferenceSonede = model.Contrat,
                ReferenceLotissement = model.NumeroLotissement,
                NombreLots = model.NombreLots,
                Prenom = prenom,
                Nom = nom,
                Demandeur = demandeur,
                Cin = model.NumPieceIdentite,
                Telephone = model.TelMob,
                Email = model.Mail,
                Adresse = model.Adress,
                CodePostal = model.CodePostal,
                Categorie = model.Categorie,
                Execution = model.Execution,
                CodeArrondissement = model.CodeArrondissement,
                CodeArrondissementResolutionSource = model.CodeArrondissementResolutionSource,
                CodeArrondissementUsedDefault = model.CodeArrondissementUsedDefault,
                Proprietaire = model.Proprietaire,
                ProprietaireSonede = model.Proprietaire?.Trim(),
                DraftNumber = model.NumeroDemande,
                Status = MapEtatToStatus(model.Etat),
                Etat = model.Etat,
                StatutPaiement = model.StatutPaiement,
                StatutDocuments = ObjetMetier.Branchement.BranchementDocumentStatuses.Calculate(model),
                PiecesJointes = model.ListDocument?.Select(d => new PieceJointeDto
                {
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
                StatutVoirie = model.StatutVoirie,
                MotifRejetVoirie = model.MotifRejetVoirie,
                DateDemandeVoirie = model.DateDemandeVoirie,
                DateValidationVoirie = model.DateValidationVoirie,
                MotifRejet = model.MotifRejet,
                CommentaireRejet = null, // Do not expose internal comment to citizen
                CommentaireComplement = model.CommentaireComplement,
                DateValidation = model.DateValidation,
                Historique = model.Historique?.Select(h => new BranchementHistoryEntryDto
                {
                    DateAction = h.DateAction,
                    StatutPrecedent = MapEtatToStatus(h.StatutPrecedent),
                    StatutNouveau = MapEtatToStatus(h.StatutNouveau),
                    OperatorId = h.OperatorId,
                    OperatorLogin = h.OperatorLogin,
                    OperatorDisplayName = h.OperatorDisplayName,
                    Action = h.Action.ToString(),
                    Commentaire = SanitizeCitizenHistoryMessage(h.Commentaire)
                }).ToList() ?? new List<BranchementHistoryEntryDto>()
            };
            return dto;
        }

        private string SanitizeCitizenHistoryMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return message;

            var markers = new[] { "Commentaire interne", "Internal comment", "تعليق داخلي", "CommentaireInterne" };
            foreach (var marker in markers)
            {
                var index = message.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                if (index >= 0)
                {
                    message = message.Substring(0, index);
                }
            }

            return message.Trim().TrimEnd('.', '-', ':', ' ', '،');
        }

        private string MapEtatToStatus(string etat)
        {
            switch (etat)
            {
                case BranchementEtats.Brouillon: return "En attente de pièces jointes";
                case BranchementEtats.AttentePiecesInitiales: return "En attente de pièces jointes";
                case BranchementEtats.EnCoursTraitement: return "En cours de traitement";
                case BranchementEtats.Validee: return "Validée";
                case BranchementEtats.Rejetee: return "Rejetée";
                case BranchementEtats.AttenteComplement: return "Complément demandé";
                case BranchementEtats.PaiementConfirme: return "Paiement confirmé";
                default: return "En attente de pièces jointes";
            }
        }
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
    }

    public class BranchementDto
    {
        public string Id { get; set; }
        public string Nature { get; set; }
        public string OptionSonede { get; set; }
        public string Nom { get; set; }
        public string Prenom { get; set; }
        public string Demandeur { get; set; }
        public string Cin { get; set; }
        public string Telephone { get; set; }
        public string Email { get; set; }
        public string Adresse { get; set; }
        public string CodePostal { get; set; }
        public string ReferenceSonede { get; set; }
        public string ReferenceLotissement { get; set; }
        public int? NombreLots { get; set; }
        public string Categorie { get; set; }
        public string Execution { get; set; }
        public string CodeArrondissement { get; set; }
        public string CodeArrondissementResolutionSource { get; set; }
        public bool? CodeArrondissementUsedDefault { get; set; }
        public string Proprietaire { get; set; }
        public string ProprietaireSonede { get; set; }
        public string DraftNumber { get; set; }
        public string Status { get; set; }
        public string Etat { get; set; }
        public string StatutPaiement { get; set; }
        public string StatutDocuments { get; set; }
        public List<PieceJointeDto> PiecesJointes { get; set; }

        public string StatutVoirie { get; set; }
        public string MotifRejetVoirie { get; set; }
        public string DateDemandeVoirie { get; set; }
        public string DateValidationVoirie { get; set; }

        public string MotifRejet { get; set; }
        public string CommentaireRejet { get; set; }
        public string CommentaireComplement { get; set; }
        public string DateValidation { get; set; }
        public List<BranchementHistoryEntryDto> Historique { get; set; }

        public string NumeroPrestationSic { get; set; }
        public bool QuoteAvailable { get; set; }
        public bool QuoteExpired { get; set; }
        public bool PaymentAvailable { get; set; }
        public string PaymentStatus { get; set; }
        public string PaymentId { get; set; }
    }

    public class PieceJointeDto
    {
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

    public class ValidationPayload
    {
        public bool EstCertifie { get; set; }
    }
}
