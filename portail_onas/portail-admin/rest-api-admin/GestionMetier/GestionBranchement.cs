using ObjetMetier;
using System;
using System.IO;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier;
using MongoDB.Driver;
using MongoDB.Bson;
using Microsoft.Extensions.Options;
using System.Linq;
using GMF.GestionMetierGmf;
using GestionMetier.Exceptions;
using GestionMetier.Models;


namespace GestionMetier
{
    using ObjetMetier.Branchement;
    using BranchementEntity = ObjetMetier.Branchement.Branchement;
    public class GestionBranchement : IGestionBranchement
    {
        private readonly MongoRepository _repository = null;
        private readonly IOptions<Settings> _settings;
        private readonly GestionGmfBranchement _gestionGmfBranchement;
        private readonly IGestionNotification _gestionNotification;
        private readonly IGestionBranchementNotification _branchementNotificationService;
        private readonly Microsoft.Extensions.Logging.ILogger<GestionBranchement> _logger;

        public GestionBranchement(
            IOptions<Settings> settings,
            GestionGmfBranchement gestionGmfBranchement,
            IGestionNotification gestionNotification,
            IGestionBranchementNotification branchementNotificationService,
            Microsoft.Extensions.Logging.ILogger<GestionBranchement> logger)
        {
            _repository = new MongoRepository(settings);
            _settings = settings;
            _gestionGmfBranchement = gestionGmfBranchement;
            _gestionNotification = gestionNotification;
            _branchementNotificationService = branchementNotificationService;
            _logger = logger;
        }

        public List<BranchementEntity> Search(
            string numeroDemande,
            string demandeur,
            string numeroPieceIdentite,
            string nature,
            string categorie,
            string statut,
            string arrondissement,
            string dateDu,
            string dateAu,
            out long totalCount,
            int page,
            int pageSize,
            string adminLogin)
        {
            // Verify admin authentication and status
            var admin = _repository.administrateur.Find(a => a.Login == adminLogin).FirstOrDefault();
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non autorisé.");
            }

            var filterBuilder = Builders<BranchementEntity>.Filter;
            var filter = filterBuilder.Ne(b => b.Etat, "0") & filterBuilder.Ne(b => b.Etat, "1");

            if (!string.IsNullOrEmpty(numeroDemande))
            {
                filter &= filterBuilder.Regex(b => b.NumeroDemande, new BsonRegularExpression(numeroDemande, "i"));
            }
            if (!string.IsNullOrEmpty(demandeur))
            {
                filter &= (filterBuilder.Regex(b => b.Name, new BsonRegularExpression(demandeur, "i")) |
                           filterBuilder.Regex(b => b.Proprietaire, new BsonRegularExpression(demandeur, "i")) |
                           filterBuilder.Regex(b => b.FName, new BsonRegularExpression(demandeur, "i")) |
                           filterBuilder.Regex(b => b.LName, new BsonRegularExpression(demandeur, "i")));
            }
            if (!string.IsNullOrEmpty(numeroPieceIdentite))
            {
                filter &= filterBuilder.Eq(b => b.NumPieceIdentite, numeroPieceIdentite);
            }
            if (!string.IsNullOrEmpty(nature))
            {
                filter &= filterBuilder.Eq(b => b.Nature, nature);
            }
            if (!string.IsNullOrEmpty(categorie))
            {
                filter &= filterBuilder.Eq(b => b.Categorie, categorie);
            }
            if (!string.IsNullOrEmpty(statut))
            {
                filter &= filterBuilder.Eq(b => b.Etat, statut);
            }
            if (!string.IsNullOrEmpty(arrondissement))
            {
                filter &= filterBuilder.Eq(b => b.CodeArrondissement, arrondissement);
            }

            var sort = Builders<BranchementEntity>.Sort.Descending(b => b.DateCreation);
            totalCount = _repository.branchements.CountDocuments(filter);
            return _repository.branchements.Find(filter)
                .Sort(sort)
                .Skip((page - 1) * pageSize)
                .Limit(pageSize)
                .ToList();
        }

        public BranchementEntity GetById(string id, string adminLogin)
        {
            if (!ObjectId.TryParse(id, out ObjectId objectId))
            {
                throw new ArgumentException("Id invalide.");
            }

            var admin = _repository.administrateur.Find(a => a.Login == adminLogin).FirstOrDefault();
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non autorisé.");
            }

            var item = _repository.branchements.Find(b => b.Id == objectId).FirstOrDefault();
            if (item != null)
            {
                var calculated = BranchementDocumentStatuses.Calculate(item);
                if (item.StatutDocuments != calculated)
                {
                    item.StatutDocuments = calculated;
                    _repository.branchements.UpdateOne(
                        b => b.Id == item.Id,
                        Builders<BranchementEntity>.Update.Set(b => b.StatutDocuments, calculated)
                    );
                }
            }
            return item;
        }

        public async Task<BranchementEntity> Validate(string id, string numeroPrestationSic, string adminLogin)
        {
            // A. Load the demande from MongoDB.
            if (!ObjectId.TryParse(id, out ObjectId objectId))
            {
                throw new ArgumentException("Id invalide.");
            }

            var existing = _repository.branchements.Find(b => b.Id == objectId).FirstOrDefault();
            if (existing == null) return null;

            // B. Verify administrator authorization.
            var admin = _repository.administrateur.Find(a => a.Login == adminLogin).FirstOrDefault();
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non autorisé.");
            }

            // PENDING: Real arrondissement authorization logic.
            // Currently, the Administrateur database model does not store Arrondissement assignments.
            // JWT verification and global status checks are preserved. Real Arrondissement checks will be added
            // in a future step when the DB schema is updated to support linking admin accounts to specific arrondissements.

            // C. Verify current workflow transition.
            var trimmedPrestation = numeroPrestationSic?.Trim();
            if (existing.Etat == "3")
            {
                throw new IdempotentValidationException("Cette demande est déjà validée.");
            }
            if (existing.Etat != "2")
            {
                throw new BusinessException("INVALID_WORKFLOW_TRANSITION", 409);
            }

            // D. Validate input.
            if (string.IsNullOrEmpty(trimmedPrestation))
            {
                throw new BusinessException("INVALID_SIC_PRESTATION", 400);
            }

            if (trimmedPrestation.Length > 50)
            {
                throw new BusinessException("INVALID_SIC_PRESTATION", 400);
            }

            if (!long.TryParse(trimmedPrestation, out long numeroPrestation) || numeroPrestation <= 0)
            {
                throw new BusinessException("INVALID_SIC_PRESTATION", 400);
            }

            // E. Read demande.CodeArrondissement.
            string codeArrondissement = existing.CodeArrondissement;
            if (string.IsNullOrEmpty(codeArrondissement))
            {
                throw new BusinessException("MISSING_ARRONDISSEMENT", 400);
            }

            // F. Call VERIFIER_PRESTATION(numero, CodeArrondissement).
            var verificationResult = await _gestionGmfBranchement.VerifierPrestationAsync(numeroPrestation, codeArrondissement);

            // G. Only if result = 1, persist validation.
            if (!verificationResult.IsValid)
            {
                throw new BusinessException("SIC_PRESTATION_MISMATCH", 409);
            }

            string oldState = existing.Etat;

            // H. Perform ATOMIC update in MongoDB.
            var newEvent = CreateHistoryEvent(oldState, "3", admin, BranchementWorkflowAction.Validation, "Attribution du numéro de prestation SIC: " + trimmedPrestation);
            var updatedHistorique = existing.Historique ?? new List<BranchementHistoryEntry>();
            updatedHistorique.Add(newEvent);

            var filter = Builders<BranchementEntity>.Filter.And(
                Builders<BranchementEntity>.Filter.Eq(b => b.Id, objectId),
                Builders<BranchementEntity>.Filter.Eq(b => b.Etat, "2")
            );

            existing.Etat = "3";
            string calculatedStatus = ObjetMetier.Branchement.BranchementDocumentStatuses.Calculate(existing);

            var update = Builders<BranchementEntity>.Update
                .Set(b => b.Etat, "3")
                .Set(b => b.NumeroPrestationSic, trimmedPrestation)
                .Set(b => b.DateValidation, DateTime.Now.ToString("dd/MM/yyyy HH:mm"))
                .Set(b => b.StatutDocuments, calculatedStatus)
                .Set(b => b.Historique, updatedHistorique);

            var updateResult = _repository.branchements.UpdateOne(filter, update);

            if (updateResult.ModifiedCount == 0)
            {
                // Reload to see if it was processed concurrently
                var reloaded = _repository.branchements.Find(b => b.Id == objectId).FirstOrDefault();
                if (reloaded != null && reloaded.Etat == "3")
                {
                    throw new IdempotentValidationException("Cette demande est déjà validée.");
                }
                throw new BusinessException("CONCURRENT_UPDATE_OR_INVALID_STATE", 409);
            }

            // Reload the updated document
            existing = _repository.branchements.Find(b => b.Id == objectId).FirstOrDefault();
 
            return existing;
        }

        public async Task<BranchementEntity> UpdateNumeroPrestationSicAsync(
            string id,
            string numeroPrestationSic,
            string motif,
            string adminLogin)
        {
            // 1. Load the demande from MongoDB.
            if (!ObjectId.TryParse(id, out ObjectId objectId))
            {
                throw new ArgumentException("Id invalide.");
            }

            var existing = _repository.branchements.Find(b => b.Id == objectId).FirstOrDefault();
            if (existing == null) return null;

            // 2. Verify administrator authorization.
            var admin = _repository.administrateur.Find(a => a.Login == adminLogin).FirstOrDefault();
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non autorisé.");
            }

            // 3. Verify current state is authorized for correction.
            if (existing.Etat != "3")
            {
                throw new BusinessException("INVALID_WORKFLOW_STATE", 400);
            }

            // 4. Check if a payment is already confirmed or in progress.
            bool hasPaidTransaction = _repository.paymentTransactions
                .Find(t => t.DemandeId == existing.Id.ToString() && t.Status == ObjetMetier.PaiementDevis.PaymentStatus.Succeeded)
                .Any();

            if (existing.StatutPaiement == "PAID" || existing.Etat == "10" || hasPaidTransaction)
            {
                throw new BusinessException("PAID_PRESTATION_CANNOT_BE_MODIFIED", 400);
            }

            // 5. Validate input.
            var trimmedPrestation = numeroPrestationSic?.Trim();
            if (string.IsNullOrEmpty(trimmedPrestation))
            {
                throw new BusinessException("INVALID_SIC_PRESTATION", 400);
            }

            if (trimmedPrestation.Length > 50)
            {
                throw new BusinessException("INVALID_SIC_PRESTATION", 400);
            }

            if (!long.TryParse(trimmedPrestation, out long numeroPrestation) || numeroPrestation <= 0)
            {
                throw new BusinessException("INVALID_SIC_PRESTATION", 400);
            }

            // 6. Refuse if new number == old number.
            if (trimmedPrestation == existing.NumeroPrestationSic)
            {
                throw new BusinessException("SAME_SIC_PRESTATION", 400);
            }

            // 7. Validate motif.
            var trimmedMotif = motif?.Trim();
            if (string.IsNullOrEmpty(trimmedMotif) || trimmedMotif.Length < 5)
            {
                throw new BusinessException("INVALID_MOTIF", 400);
            }

            // 8. Read demande.CodeArrondissement.
            string codeArrondissement = existing.CodeArrondissement;
            if (string.IsNullOrWhiteSpace(codeArrondissement))
            {
                throw new BusinessException("MISSING_ARRONDISSEMENT", 400);
            }

            var arrCode = codeArrondissement.Trim();
            if (arrCode.Length < 4 || arrCode.Length > 10 || !arrCode.All(char.IsDigit))
            {
                throw new BusinessException("INVALID_ARRONDISSEMENT_FORMAT", 400);
            }

            // 9. Log temporary backend info before GMF call
            _logger.LogInformation(
                "Vérification correction prestation SIC. Demande={NumeroDemande}, NumeroPrestation={NumeroPrestation}, CodeArrondissement={CodeArrondissement}",
                existing.NumeroDemande,
                trimmedPrestation,
                arrCode
            );

            // 10. Call VERIFIER_PRESTATION(numero, CodeArrondissement).
            var verificationResult = await _gestionGmfBranchement.VerifierPrestationAsync(numeroPrestation, arrCode);

            _logger.LogInformation(
                "SIC verification mapped result Success={Success}",
                verificationResult.IsValid
            );

            // 11. Only if result = 1, persist validation.
            if (!verificationResult.IsValid)
            {
                throw new BusinessException("SIC_PRESTATION_MISMATCH", 409);
            }

            // 11. Create History event.
            var newEvent = new BranchementHistoryEntry
            {
                DateAction = DateTime.UtcNow,
                StatutPrecedent = existing.Etat,
                StatutNouveau = existing.Etat,
                OperatorId = admin?.Id.ToString(),
                OperatorLogin = admin?.Login,
                OperatorDisplayName = admin?.UserName,
                Action = (BranchementWorkflowAction)11, // CorrectionPrestationSic
                Commentaire = "Le numéro de prestation SIC a été corrigé.",
                CommentaireInterne = $"Ancien numéro : {existing.NumeroPrestationSic} | Nouveau numéro : {trimmedPrestation} | Motif : {trimmedMotif}"
            };

            var updatedHistorique = existing.Historique ?? new List<BranchementHistoryEntry>();
            updatedHistorique.Add(newEvent);

            // 12. Perform ATOMIC update in MongoDB.
            var filter = Builders<BranchementEntity>.Filter.And(
                Builders<BranchementEntity>.Filter.Eq(b => b.Id, objectId),
                Builders<BranchementEntity>.Filter.Eq(b => b.Etat, "3")
            );

            var update = Builders<BranchementEntity>.Update
                .Set(b => b.NumeroPrestationSic, trimmedPrestation)
                .Set(b => b.Historique, updatedHistorique);

            var updateResult = _repository.branchements.UpdateOne(filter, update);

            if (updateResult.ModifiedCount == 0)
            {
                throw new BusinessException("CONCURRENT_UPDATE_OR_INVALID_STATE", 409);
            }

            // Reload and return the updated document.
            existing = _repository.branchements.Find(b => b.Id == objectId).FirstOrDefault();
            return existing;
        }

        public BranchementEntity RequestComplement(string id, List<BranchementDocument> documents, string commentaire, string adminLogin)
        {
            var admin = _repository.administrateur.Find(a => a.Login == adminLogin).FirstOrDefault();
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non autorisé.");
            }

            if (!ObjectId.TryParse(id, out ObjectId objectId))
            {
                throw new ArgumentException("Id invalide.");
            }

            var existing = _repository.branchements.Find(b => b.Id == objectId).FirstOrDefault();
            if (existing == null) return null;

            if (existing.Etat != "2" && existing.Etat != "5")
            {
                throw new InvalidOperationException("Transition de statut invalide. La demande doit être en cours d'instruction.");
            }

            string oldState = existing.Etat;
            existing.Etat = "5"; // En attente de complément
            existing.CommentaireComplement = commentaire;

            if (existing.ListDocument == null)
            {
                existing.ListDocument = new List<BranchementDocument>();
            }

            foreach (var reqDoc in documents)
            {
                var doc = existing.ListDocument.FirstOrDefault(d => d.Code == reqDoc.Code && d.Stage == "COMPLEMENT");
                if (doc != null)
                {
                    doc.IsRequired = reqDoc.IsRequired;
                    doc.IsUploaded = false;
                    doc.FileName = null;
                    doc.FilePath = null;
                    doc.Stage = "COMPLEMENT";
                    if (!string.IsNullOrEmpty(reqDoc.Libelle)) doc.Libelle = reqDoc.Libelle;
                    if (!string.IsNullOrEmpty(reqDoc.LibelleAr)) doc.LibelleAr = reqDoc.LibelleAr;
                }
                else
                {
                    existing.ListDocument.Add(new BranchementDocument
                    {
                        Code = reqDoc.Code,
                        Libelle = string.IsNullOrEmpty(reqDoc.Libelle) ? reqDoc.Code : reqDoc.Libelle,
                        LibelleAr = string.IsNullOrEmpty(reqDoc.LibelleAr) ? reqDoc.Code : reqDoc.LibelleAr,
                        IsRequired = reqDoc.IsRequired,
                        IsUploaded = false,
                        Stage = "COMPLEMENT"
                    });
                }
            }

            string docCodes = string.Join(", ", documents.Select(d => d.Code));
            AppendHistory(existing, oldState, "5", admin, BranchementWorkflowAction.Complement, "Demande de documents complémentaires: " + docCodes + ". Commentaire: " + commentaire);

            existing.StatutDocuments = ObjetMetier.Branchement.BranchementDocumentStatuses.Calculate(existing);

            _repository.branchements.ReplaceOne(b => b.Id == existing.Id, existing);
            return existing;
        }

        public BranchementEntity Reject(string id, string motif, string commentaireInterne, string adminLogin)
        {
            var admin = _repository.administrateur.Find(a => a.Login == adminLogin).FirstOrDefault();
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non autorisé.");
            }

            if (!ObjectId.TryParse(id, out ObjectId objectId))
            {
                throw new ArgumentException("Id invalide.");
            }

            var existing = _repository.branchements.Find(b => b.Id == objectId).FirstOrDefault();
            if (existing == null) return null;

            if (existing.Etat != "2" && existing.Etat != "5")
            {
                throw new InvalidOperationException("Transition de statut invalide. La demande doit être en cours d'instruction.");
            }

            string oldState = existing.Etat;
            existing.Etat = "4"; // Rejetée
            existing.MotifRejet = motif;
            existing.CommentaireRejet = commentaireInterne;

            AppendHistory(existing, oldState, "4", admin, BranchementWorkflowAction.Rejet, "Motif: " + motif, commentaireInterne);

            _repository.branchements.ReplaceOne(b => b.Id == existing.Id, existing);
            return existing;
        }

        public BranchementEntity Transfer(string id, string nouvelArrondissement, string motif, string adminLogin)
        {
            var admin = _repository.administrateur.Find(a => a.Login == adminLogin).FirstOrDefault();
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non autorisé.");
            }

            if (!ObjectId.TryParse(id, out ObjectId objectId))
            {
                throw new ArgumentException("Id invalide.");
            }

            var existing = _repository.branchements.Find(b => b.Id == objectId).FirstOrDefault();
            if (existing == null) return null;

            if (existing.CodeArrondissement == nouvelArrondissement)
            {
                throw new ArgumentException("Le nouvel arrondissement doit être différent de l'arrondissement actuel.");
            }

            string oldState = existing.Etat;
            string oldArrondissement = existing.CodeArrondissement;
            existing.CodeArrondissement = nouvelArrondissement;
            existing.MotifTransfert = motif;

            AppendHistory(existing, oldState, oldState, admin, BranchementWorkflowAction.Transfert, "Arrondissement changé de " + oldArrondissement + " à " + nouvelArrondissement + ". Motif: " + motif);

            _repository.branchements.ReplaceOne(b => b.Id == existing.Id, existing);
            return existing;
        }

        private void AppendHistory(BranchementEntity existing, string previousState, string newState, Administrateur admin, BranchementWorkflowAction action, string comment, string commentaireInterne = null)
        {
            if (existing.Historique == null)
            {
                existing.Historique = new List<BranchementHistoryEntry>();
            }

            existing.Historique.Add(new BranchementHistoryEntry
            {
                DateAction = DateTime.UtcNow,
                StatutPrecedent = previousState,
                StatutNouveau = newState,
                OperatorId = admin?.Id.ToString(),
                OperatorLogin = admin?.Login,
                OperatorDisplayName = admin?.UserName,
                Action = action,
                Commentaire = comment,
                CommentaireInterne = commentaireInterne
            });
        }

        private BranchementHistoryEntry CreateHistoryEvent(string previousState, string newState, Administrateur admin, BranchementWorkflowAction action, string comment)
        {
            return new BranchementHistoryEntry
            {
                DateAction = DateTime.UtcNow,
                StatutPrecedent = previousState,
                StatutNouveau = newState,
                OperatorId = admin?.Id.ToString(),
                OperatorLogin = admin?.Login,
                OperatorDisplayName = admin?.UserName,
                Action = action,
                Commentaire = comment
            };
        }

        private string ResolveStoredDocumentPath(string storedPath)
        {
            if (string.IsNullOrWhiteSpace(storedPath))
            {
                throw new ArgumentException(
                    "Stored document path cannot be empty.",
                    nameof(storedPath));
            }

            var uploadRootPath = _settings?.Value?.UploadRootPath;
            if (string.IsNullOrWhiteSpace(uploadRootPath))
            {
                throw new InvalidOperationException("UploadRootPath configuration is missing.");
            }

            var relativePath = storedPath
                .Replace('\\', '/')
                .TrimStart('/');

            const string uploadsPrefix = "uploads/";

            if (relativePath.StartsWith(
                uploadsPrefix,
                StringComparison.OrdinalIgnoreCase))
            {
                relativePath = relativePath.Substring(uploadsPrefix.Length);
            }

            var fullPath = Path.GetFullPath(Path.Combine(uploadRootPath, relativePath));

            var normalizedRoot = Path.GetFullPath(uploadRootPath)
                .TrimEnd(Path.DirectorySeparatorChar)
                + Path.DirectorySeparatorChar;

            var comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            if (!fullPath.StartsWith(normalizedRoot, comparison))
            {
                throw new UnauthorizedAccessException("Accès au chemin interdit.");
            }

            return fullPath;
        }

        public (Stream FileStream, string MimeType, string FileName) GetDocumentFile(string id, string docCode, string adminLogin)
        {
            var admin = _repository.administrateur.Find(a => a.Login == adminLogin).FirstOrDefault();
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non autorisé.");
            }

            var existing = GetById(id, adminLogin);
            if (existing == null)
            {
                return (null, null, null);
            }

            var docEntry = existing.ListDocument?.FirstOrDefault(d => d.Code == docCode);
            if (docEntry == null || !docEntry.IsUploaded || string.IsNullOrEmpty(docEntry.FilePath))
            {
                return (null, null, null);
            }

            var physicalPath = ResolveStoredDocumentPath(docEntry.FilePath);
            if (!File.Exists(physicalPath))
            {
                return (null, null, null);
            }

            var fileStream = File.OpenRead(physicalPath);
            return (fileStream, docEntry.MimeType, docEntry.FileName);
        }

        public async Task<BranchementEntity> DemanderVoirieAsync(string id, string commentaire, string adminLogin)
        {
            var admin = _repository.administrateur.Find(a => a.Login == adminLogin).FirstOrDefault();
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non autorisé.");
            }

            var existing = GetById(id, adminLogin);
            if (existing == null)
            {
                return null;
            }

            // Verify payment eligibility: payment must be confirmed (or validated state 3)
            bool isPaid = existing.StatutPaiement == BranchementPaymentStatuses.Paye 
                || existing.Etat == BranchementEtats.PaiementConfirme 
                || existing.Etat == "10";

            if (!isPaid && existing.Etat != BranchementEtats.Validee)
            {
                throw new BusinessException("PAYMENT_NOT_CONFIRMED", 400, "Le paiement du devis doit être confirmé avant d'initier la phase d'autorisation de voirie.");
            }

            // Idempotency check: if already requested, return existing without duplicating history or notification
            if (existing.StatutVoirie == VoirieStatuses.Requise)
            {
                return existing;
            }

            if (existing.StatutVoirie == VoirieStatuses.Validee)
            {
                throw new BusinessException("VOIRIE_ALREADY_VALIDATED", 400, "L'autorisation de voirie a déjà été validée pour cette demande.");
            }

            if (existing.StatutVoirie == VoirieStatuses.Soumise)
            {
                throw new BusinessException("VOIRIE_ALREADY_SUBMITTED", 400, "L'autorisation de voirie a déjà été déposée par l'usager et est en cours d'examen.");
            }

            if (existing.StatutVoirie == VoirieStatuses.Refusee)
            {
                throw new BusinessException("VOIRIE_ALREADY_REQUESTED", 400, "L'autorisation de voirie a déjà été demandée et est actuellement en attente d'un nouveau dépôt suite au refus.");
            }

            var now = DateTime.UtcNow;
            existing.StatutVoirie = VoirieStatuses.Requise;
            existing.DateDemandeVoirie = now.ToString("dd/MM/yyyy HH:mm");

            // Ensure DEMANDE_VOIRIE is present in ListDocument
            if (existing.ListDocument == null)
            {
                existing.ListDocument = new List<BranchementDocument>();
            }

            var voirieDoc = existing.ListDocument.FirstOrDefault(d => d.Code == "DEMANDE_VOIRIE");
            if (voirieDoc == null)
            {
                existing.ListDocument.Add(new BranchementDocument
                {
                    Code = "DEMANDE_VOIRIE",
                    Libelle = "Demande d'autorisation de voirie",
                    LibelleAr = "مطلب ترخيص في إشغال الطريق العام",
                    Stage = "AFTER_SURVEY",
                    IsRequired = true,
                    IsUploaded = false
                });
            }
            else
            {
                voirieDoc.Stage = "AFTER_SURVEY";
                voirieDoc.IsRequired = true;
            }

            // Recalculate StatutDocuments
            existing.StatutDocuments = BranchementDocumentStatuses.Calculate(existing);

            // Add history entry
            if (existing.Historique == null) existing.Historique = new List<BranchementHistoryEntry>();
            existing.Historique.Add(new BranchementHistoryEntry
            {
                DateAction = now,
                StatutPrecedent = existing.Etat,
                StatutNouveau = existing.Etat,
                OperatorId = admin.Id.ToString(),
                OperatorLogin = admin.Login,
                OperatorDisplayName = admin.UserName ?? admin.Login,
                Action = BranchementWorkflowAction.VoirieRequested,
                Commentaire = "Autorisation de voirie requise par l'administration.",
                CommentaireInterne = commentaire
            });

            // Save in MongoDB
            _repository.branchements.ReplaceOne(b => b.Id == existing.Id, existing);

            // Send notification
            try
            {
                _branchementNotificationService.SendVoirieNotification(existing, "VOIRIE_REQUISE", null, "fr");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send voirie notification for demand {Id}", existing.Id);
            }

            return existing;
        }

        public async Task<BranchementEntity> ValiderVoirieAsync(string id, string commentaire, string adminLogin)
        {
            var admin = _repository.administrateur.Find(a => a.Login == adminLogin).FirstOrDefault();
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non autorisé.");
            }

            var existing = GetById(id, adminLogin);
            if (existing == null)
            {
                return null;
            }

            var voirieDoc = existing.ListDocument?.FirstOrDefault(d => d.Code == "DEMANDE_VOIRIE");
            if (voirieDoc == null || !voirieDoc.IsUploaded)
            {
                throw new BusinessException("VOIRIE_DOCUMENT_NOT_UPLOADED", 400, "Le document d'autorisation de voirie doit être déposé par le citoyen avant validation.");
            }

            var now = DateTime.UtcNow;
            existing.StatutVoirie = VoirieStatuses.Validee;
            existing.DateValidationVoirie = now.ToString("dd/MM/yyyy HH:mm");
            existing.MotifRejetVoirie = null;

            // Recalculate StatutDocuments
            existing.StatutDocuments = BranchementDocumentStatuses.Calculate(existing);

            // Add history entry
            if (existing.Historique == null) existing.Historique = new List<BranchementHistoryEntry>();
            existing.Historique.Add(new BranchementHistoryEntry
            {
                DateAction = now,
                StatutPrecedent = existing.Etat,
                StatutNouveau = existing.Etat,
                OperatorId = admin.Id.ToString(),
                OperatorLogin = admin.Login,
                OperatorDisplayName = admin.UserName ?? admin.Login,
                Action = BranchementWorkflowAction.VoirieValidated,
                Commentaire = "Autorisation de voirie validée par l'administration.",
                CommentaireInterne = commentaire
            });

            // Save in MongoDB
            _repository.branchements.ReplaceOne(b => b.Id == existing.Id, existing);

            return existing;
        }

        public async Task<BranchementEntity> RefuserVoirieAsync(string id, string motif, string commentaire, string adminLogin)
        {
            var admin = _repository.administrateur.Find(a => a.Login == adminLogin).FirstOrDefault();
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non autorisé.");
            }

            if (string.IsNullOrWhiteSpace(motif))
            {
                throw new BusinessException("INVALID_MOTIF", 400, "Le motif de refus est obligatoire.");
            }

            var existing = GetById(id, adminLogin);
            if (existing == null)
            {
                return null;
            }

            var now = DateTime.UtcNow;
            existing.StatutVoirie = VoirieStatuses.Refusee;
            existing.MotifRejetVoirie = motif.Trim();

            // Recalculate StatutDocuments
            existing.StatutDocuments = BranchementDocumentStatuses.Calculate(existing);

            // Add history entry
            if (existing.Historique == null) existing.Historique = new List<BranchementHistoryEntry>();
            existing.Historique.Add(new BranchementHistoryEntry
            {
                DateAction = now,
                StatutPrecedent = existing.Etat,
                StatutNouveau = existing.Etat,
                OperatorId = admin.Id.ToString(),
                OperatorLogin = admin.Login,
                OperatorDisplayName = admin.UserName ?? admin.Login,
                Action = BranchementWorkflowAction.VoirieRejected,
                Commentaire = $"Autorisation de voirie refusée. Motif : {motif.Trim()}",
                CommentaireInterne = commentaire
            });

            // Save in MongoDB
            _repository.branchements.ReplaceOne(b => b.Id == existing.Id, existing);

            // Send notification
            try
            {
                _branchementNotificationService.SendVoirieNotification(existing, "VOIRIE_REFUSEE", motif.Trim(), "fr");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send voirie rejection notification for demand {Id}", existing.Id);
            }

            return existing;
        }
    }

    public class IdempotentValidationException : Exception
    {
        public IdempotentValidationException(string message) : base(message) { }
    }
}
