using ObjetMetier.Branchement;
using IGestionMetier.Branchement;
using GMF.GestionMetierGmf.Branchement;
using ObjetMetier.Notifications;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using IGestionMetier;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;
using GMF.GestionMetierGmf;

namespace GestionMetier.Branchement
{
    using Branchement = ObjetMetier.Branchement.Branchement;
    public class GestionBranchement : IGestionBranchement
    {
        private readonly MongoRepository _repository = null;
        private readonly Settings _settings = null;
        private readonly IGestionBranchementNotification _notificationService = null;
        private readonly IGestionCodeArrondissement _arrondissementService = null;

        public GestionBranchement(MongoRepository repository, IOptions<Settings> settings, IGestionBranchementNotification notificationService, IGestionCodeArrondissement arrondissementService)
        {
            _repository = repository;
            _notificationService = notificationService;
            _arrondissementService = arrondissementService;
            _settings = settings?.Value;
            SeedReferenceTypesIfNeeded();
        }

        public GestionBranchement(IOptions<Settings> settings, IGestionBranchementNotification notificationService, IGestionCodeArrondissement arrondissementService)
        {
            _repository = new MongoRepository(settings);
            _notificationService = notificationService;
            _arrondissementService = arrondissementService;
            _settings = settings.Value;
            SeedReferenceTypesIfNeeded();
        }

        private void SeedReferenceTypesIfNeeded()
        {
            try
            {
                bool enableUpsert = _settings != null && _settings.EnableStartupUpsert;
                if (enableUpsert)
                {
                    var types = TypeBranchementConfiguration.GetTypes();
                    if (types != null && types.Count > 0)
                    {
                        foreach (var type in types)
                        {
                            var filter = Builders<TypeBranchement>.Filter.Eq(t => t.CodeType, type.CodeType);
                            var existing = _repository.typeBranchements.Find(filter).FirstOrDefault();
                            if (existing == null)
                            {
                                _repository.typeBranchements.InsertOne(type);
                            }
                            else
                            {
                                // Overwrite existing configurations with seed configurations for V2 compliance
                                existing.Nature = type.Nature;
                                existing.Categorie = type.Categorie;
                                existing.ListDocumentRequis = type.ListDocumentRequis;
                                _repository.typeBranchements.ReplaceOne(filter, existing);
                            }
                        }
                    }
                }
                else
                {
                    // Fallback to legacy behavior: seed only if collection is empty
                    var count = _repository.typeBranchements.CountDocuments(new BsonDocument());
                    if (count == 0)
                    {
                        var types = TypeBranchementConfiguration.GetTypes();
                        if (types != null && types.Count > 0)
                        {
                            _repository.typeBranchements.InsertMany(types);
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Silence seeding errors (e.g. database read-only/offline)
            }
        }

        public List<TypeBranchement> GetTypes()
        {
            return _repository.typeBranchements.Find(new BsonDocument()).ToList();
        }

        public TypeBranchement GetTypeByNatureAndCategory(string nature, string category, string optionSonede = null)
        {
            if (nature == "LOTISSEMENT")
            {
                return _repository.typeBranchements.Find(t => t.CodeType == "LOTISSEMENT_GEN").FirstOrDefault()
                       ?? _repository.typeBranchements.Find(t => t.Nature == "LOTISSEMENT").FirstOrDefault();
            }

            if (nature == "SIMPLE_BRANCHEMENT")
            {
                if (category == "PARTICULIER")
                {
                    if (optionSonede == "EXISTANT")
                    {
                        return _repository.typeBranchements.Find(t => t.CodeType == "INDIVIDUEL_SONEDE").FirstOrDefault()
                               ?? _repository.typeBranchements.Find(t => t.Nature == nature && t.Categorie == category).FirstOrDefault();
                    }
                    else
                    {
                        return _repository.typeBranchements.Find(t => t.CodeType == "INDIVIDUEL_ONAS").FirstOrDefault()
                               ?? _repository.typeBranchements.Find(t => t.Nature == nature && t.Categorie == category).FirstOrDefault();
                    }
                }
                else if (category == "INDUSTRIEL_TOURISTIQUE")
                {
                    return _repository.typeBranchements.Find(t => t.CodeType == "INDUSTRIEL_TOURISTIQUE").FirstOrDefault();
                }
                else if (category == "BON_COMMANDE")
                {
                    return _repository.typeBranchements.Find(t => t.CodeType == "BON_COMMANDE").FirstOrDefault();
                }
            }

            // Fallback for legacy requests or old drafts
            var type = _repository.typeBranchements.Find(t => t.Nature == nature && t.Categorie == category).FirstOrDefault();
            if (type == null)
            {
                if (category != "PARTICULIER" && !string.IsNullOrEmpty(category))
                {
                    type = _repository.typeBranchements.Find(t => t.Nature == nature && t.Categorie == "COMMERCIAL").FirstOrDefault();
                }
                
                if (type == null)
                {
                    type = _repository.typeBranchements.Find(t => t.Nature == nature).FirstOrDefault();
                }
            }

            return type;
        }

        public Branchement GetById(string id, string username)
        {
            if (!ObjectId.TryParse(id, out ObjectId objectId))
                return null;

            var existing = _repository.branchements.Find(b => b.Id == objectId && b.Usr == username).FirstOrDefault();
            if (existing != null)
            {
                SyncDocumentStages(existing);
                var calculated = ObjetMetier.Branchement.BranchementDocumentStatuses.Calculate(existing);
                if (existing.StatutDocuments != calculated)
                {
                    existing.StatutDocuments = calculated;
                    _repository.branchements.UpdateOne(
                        b => b.Id == existing.Id,
                        Builders<Branchement>.Update.Set(b => b.StatutDocuments, calculated)
                    );
                }
            }
            return existing;
        }

        public Branchement SaveDraft(Branchement draft, string username)
        {
            if (draft.Id != ObjectId.Empty)
            {
                // Existing document, update it
                var existing = _repository.branchements.Find(b => b.Id == draft.Id && b.Usr == username).FirstOrDefault();
                if (existing == null)
                {
                    throw new UnauthorizedAccessException("Ce raccordement ne vous appartient pas.");
                }

                // Update info fields
                existing.Nature = draft.Nature;
                existing.OptionSonede = draft.OptionSonede;
                existing.Contrat = draft.Contrat;
                existing.NumeroLotissement = draft.NumeroLotissement;
                existing.NombreLots = draft.NombreLots;
                existing.FName = draft.FName;
                existing.LName = draft.LName;
                existing.Name = $"{draft.FName} {draft.LName}".Trim();
                existing.TypePieceIdentite = draft.TypePieceIdentite;
                existing.NumPieceIdentite = draft.NumPieceIdentite;
                existing.TelMob = draft.TelMob;
                existing.Mail = draft.Mail;
                existing.Adress = draft.Adress;
                existing.CodePostal = draft.CodePostal;
                existing.Categorie = draft.Categorie;
                existing.Execution = draft.Execution;

                // Re-evaluate Connection Type and checklist documents ONLY for drafts (Etat 0 or 1)
                if (existing.Etat == "0" || existing.Etat == "1")
                {
                    var typeConfig = GetTypeByNatureAndCategory(draft.Nature, draft.Categorie, draft.OptionSonede);
                    if (typeConfig != null)
                    {
                        existing.CodeType = typeConfig.CodeType;
                        
                        // Initialize or Merge ListDocument
                        if (existing.ListDocument == null)
                        {
                            existing.ListDocument = new List<BranchementDocument>();
                        }

                        var mergedDocs = new List<BranchementDocument>();
                        foreach (var reqDoc in typeConfig.ListDocumentRequis)
                        {
                            var existingDoc = existing.ListDocument.FirstOrDefault(d => d.Code == reqDoc.Code);
                            if (existingDoc != null)
                            {
                                existingDoc.IsRequired = reqDoc.IsRequired;
                                existingDoc.Libelle = reqDoc.Libelle;
                                existingDoc.LibelleAr = reqDoc.LibelleAr;
                                existingDoc.Stage = reqDoc.Stage;
                                mergedDocs.Add(existingDoc);
                            }
                            else
                            {
                                mergedDocs.Add(new BranchementDocument
                                {
                                    Code = reqDoc.Code,
                                    Libelle = reqDoc.Libelle,
                                    LibelleAr = reqDoc.LibelleAr,
                                    IsRequired = reqDoc.IsRequired,
                                    IsUploaded = false,
                                    Stage = reqDoc.Stage
                                });
                            }
                        }
                        existing.ListDocument = mergedDocs;
                    }
                }

                ResolveAndSetArrondissement(existing);
                _repository.branchements.ReplaceOne(b => b.Id == existing.Id, existing);
                return existing;
            }
            else
            {
                // Create immediate Branchement document
                draft.Id = ObjectId.GenerateNewId();
                draft.Usr = username;
                draft.Etat = "1"; // En attente de pièces jointes
                draft.DateCreation = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
                draft.Name = $"{draft.FName} {draft.LName}".Trim();

                // Generate Sequential NumeroDemande
                var currentYearMonth = DateTime.Now.ToString("yyyyMM");
                var prefix = $"BR-{currentYearMonth}-";
                var count = _repository.branchements.CountDocuments(b => b.NumeroDemande.StartsWith(prefix));
                draft.NumeroDemande = $"{prefix}{(count + 1):D4}";

                // Resolve type and dynamic required files list
                var typeConfig = GetTypeByNatureAndCategory(draft.Nature, draft.Categorie, draft.OptionSonede);
                if (typeConfig != null)
                {
                    draft.CodeType = typeConfig.CodeType;
                    draft.ListDocument = typeConfig.ListDocumentRequis.Select(reqDoc => new BranchementDocument
                    {
                        Code = reqDoc.Code,
                        Libelle = reqDoc.Libelle,
                        LibelleAr = reqDoc.LibelleAr,
                        IsRequired = reqDoc.IsRequired,
                        IsUploaded = false,
                        Stage = reqDoc.Stage
                    }).ToList();
                }
                else
                {
                    draft.ListDocument = new List<BranchementDocument>();
                }

                ResolveAndSetArrondissement(draft);
                _repository.branchements.InsertOne(draft);
                return draft;
            }
        }

        public Branchement UploadDocument(string id, string docCode, string fileName, Stream fileStream, string contentType, long size, string username)
        {
            var existing = GetById(id, username);
            if (existing == null)
            {
                throw new KeyNotFoundException("Demande de branchement introuvable.");
            }

            // Validation de l'état de la demande
            if (existing.Etat != "0" && existing.Etat != "1" && existing.Etat != "5")
            {
                throw new InvalidOperationException("Modification non autorisée dans l'état actuel de la demande.");
            }

            // Si l'état est 5 (Complément demandé), valider que la pièce fait bien partie du complément demandé
            if (existing.Etat == "5")
            {
                var targetDoc = existing.ListDocument?.FirstOrDefault(d => 
                    string.Equals(d.Code, docCode, StringComparison.OrdinalIgnoreCase) 
                    && string.Equals(d.Stage?.Trim(), "COMPLEMENT", StringComparison.OrdinalIgnoreCase));
                if (targetDoc == null || !string.Equals(targetDoc.Stage, "COMPLEMENT", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Ce document n'a pas été demandé comme pièce complémentaire.");
                }
            }

            // Validation des fichiers (sécurité, extension, taille, MIME type)
            if (size == 0)
            {
                throw new ArgumentException("Le fichier est vide.");
            }

            if (size > 5 * 1024 * 1024)
            {
                throw new ArgumentException("La taille du fichier dépasse la limite autorisée (5 Mo).");
            }

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            var allowedExtensions = new[] { ".pdf", ".png", ".jpg", ".jpeg" };
            if (!allowedExtensions.Contains(extension))
            {
                throw new ArgumentException("Extension de fichier non autorisée. Seuls les fichiers PDF, PNG, JPG, JPEG sont acceptés.");
            }

            var allowedMimeTypes = new[] { "application/pdf", "image/png", "image/jpeg", "image/jpg", "image/pjpeg" };
            if (!allowedMimeTypes.Contains(contentType.ToLowerInvariant()))
            {
                throw new ArgumentException("Type MIME du fichier non autorisé.");
            }

            if (fileName.Contains("..") || fileName.Contains("/") || fileName.Contains("\\"))
            {
                throw new ArgumentException("Nom de fichier invalide.");
            }

            // Create uploads folder dynamically using NumeroDemande
            var uploadRootPath = _settings?.UploadRootPath;
            if (string.IsNullOrWhiteSpace(uploadRootPath))
            {
                throw new InvalidOperationException("UploadRootPath configuration is missing.");
            }
            var numeroDemande = existing.NumeroDemande;
            if (string.IsNullOrEmpty(numeroDemande))
            {
                numeroDemande = id; // Safe fallback
            }

            var uploadDir = Path.Combine(uploadRootPath, "ONAS_PORTAIL", "DEMANDE_BRANCHEMENT", numeroDemande);
            if (!Directory.Exists(uploadDir))
            {
                Directory.CreateDirectory(uploadDir);
            }

            // Generate GUID-based StoredFileName to avoid collisions
            var originalFileName = Path.GetFileName(fileName);
            extension = Path.GetExtension(originalFileName);
            var storedFileName = $"{Guid.NewGuid()}{extension}";
            var physicalPath = Path.Combine(uploadRootPath, "ONAS_PORTAIL", "DEMANDE_BRANCHEMENT", numeroDemande, storedFileName);

            // Save file physically to disk
            using (var fileDest = File.Create(physicalPath))
            {
                fileStream.CopyTo(fileDest);
            }

            // Store relative path in database
            var relativePath = $"/uploads/ONAS_PORTAIL/DEMANDE_BRANCHEMENT/{numeroDemande}/{storedFileName}";

            // Update ListDocument entry
            if (existing.ListDocument == null)
            {
                existing.ListDocument = new List<BranchementDocument>();
            }

            var docEntry = existing.ListDocument.FirstOrDefault(d => d.Code == docCode && d.Stage == "COMPLEMENT");
            if (docEntry == null)
            {
                docEntry = existing.ListDocument.FirstOrDefault(d => d.Code == docCode);
            }
            if (docEntry != null)
            {
                if (docEntry.IsUploaded && !string.IsNullOrEmpty(docEntry.FilePath))
                {
                    try
                    {
                        var oldPhysicalPath = ResolveStoredDocumentPath(docEntry.FilePath);
                        if (File.Exists(oldPhysicalPath))
                        {
                            File.Delete(oldPhysicalPath);
                        }
                    }
                    catch (Exception) { /* Log or ignore */ }
                }

                docEntry.FileName = originalFileName;
                docEntry.FilePath = relativePath;
                docEntry.MimeType = contentType;
                docEntry.Size = size;
                docEntry.DateCreation = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
                docEntry.IsUploaded = true;
            }
            else
            {
                // fallback if docCode wasn't in original checklist
                existing.ListDocument.Add(new BranchementDocument
                {
                    Code = docCode,
                    FileName = originalFileName,
                    FilePath = relativePath,
                    MimeType = contentType,
                    Size = size,
                    DateCreation = DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
                    IsRequired = false,
                    IsUploaded = true
                });
            }

            // Check if there are missing required documents
            bool isAfterSurveyDoc = (docEntry != null && string.Equals(docEntry.Stage, "AFTER_SURVEY", StringComparison.OrdinalIgnoreCase))
                || string.Equals(docCode, "DEMANDE_VOIRIE", StringComparison.OrdinalIgnoreCase);

            if (isAfterSurveyDoc)
            {
                // NEVER regress main workflow state when uploading an AFTER_SURVEY document!
                if (existing.StatutVoirie == VoirieStatuses.Requise || existing.StatutVoirie == VoirieStatuses.Refusee)
                {
                    existing.StatutVoirie = VoirieStatuses.Soumise;
                }

                if (existing.Historique == null) existing.Historique = new List<BranchementHistoryEntry>();
                existing.Historique.Add(new BranchementHistoryEntry
                {
                    DateAction = DateTime.UtcNow,
                    StatutPrecedent = existing.Etat,
                    StatutNouveau = existing.Etat,
                    OperatorLogin = username,
                    Action = BranchementWorkflowAction.VoirieUploaded,
                    Commentaire = "Dépôt de l'autorisation d'ouverture de la chaussée (voirie) par l'usager."
                });
            }
            else
            {
                if (existing.Etat == BranchementEtats.Brouillon || existing.Etat == BranchementEtats.AttentePiecesInitiales)
                {
                    existing.Etat = BranchementEtats.AttentePiecesInitiales;
                }
            }

            existing.StatutDocuments = ObjetMetier.Branchement.BranchementDocumentStatuses.Calculate(existing);

            _repository.branchements.ReplaceOne(b => b.Id == existing.Id, existing);
            return existing;
        }

        public Branchement DeleteDocument(string id, string docCode, string username, string stage = null)
        {
            var existing = GetById(id, username);
            if (existing == null)
            {
                throw new KeyNotFoundException("Demande de branchement introuvable.");
            }

            BranchementDocument docEntry = null;
            var normalizedStage = stage?.Trim();

            if (!string.IsNullOrEmpty(normalizedStage))
            {
                docEntry = existing.ListDocument?.FirstOrDefault(d => 
                    string.Equals(d.Code, docCode, StringComparison.OrdinalIgnoreCase) 
                    && string.Equals(d.Stage?.Trim(), normalizedStage, StringComparison.OrdinalIgnoreCase));
            }
            else
            {
                docEntry = existing.ListDocument?.FirstOrDefault(d => d.Code == docCode && d.Stage == "COMPLEMENT");
                if (docEntry == null)
                {
                    docEntry = existing.ListDocument?.FirstOrDefault(d => d.Code == docCode);
                }
            }

            if (docEntry != null && docEntry.IsUploaded)
            {
                try
                {
                    var relativePath = docEntry.FilePath;
                    if (!string.IsNullOrEmpty(relativePath))
                    {
                        var physicalPath = ResolveStoredDocumentPath(relativePath);
                        if (File.Exists(physicalPath))
                        {
                            File.Delete(physicalPath);
                        }
                    }
                }
                catch (Exception)
                {
                    // Log or ignore physical file deletion errors to prevent database blockages
                }

                // Reset metadata
                docEntry.FileName = null;
                docEntry.FilePath = null;
                docEntry.MimeType = null;
                docEntry.Size = null;
                docEntry.DateCreation = null;
                docEntry.IsUploaded = false;
            }

            // Check if there are missing required documents
            if (existing.Etat != "5")
            {
                existing.Etat = "1"; // En attente de pièces jointes
            }

            existing.StatutDocuments = ObjetMetier.Branchement.BranchementDocumentStatuses.Calculate(existing);

            _repository.branchements.ReplaceOne(b => b.Id == existing.Id, existing);
            return existing;
        }

        private static bool IsInitialStageDocument(BranchementDocument document)
        {
            return string.IsNullOrWhiteSpace(document.Stage)
                || string.Equals(
                    document.Stage,
                    "INITIAL",
                    StringComparison.OrdinalIgnoreCase);
        }

        private void SyncDocumentStages(Branchement branchement)
        {
            if (branchement == null || branchement.ListDocument == null) return;

            var typeConfig = GetTypeByNatureAndCategory(branchement.Nature, branchement.Categorie, branchement.OptionSonede);
            if (typeConfig != null && typeConfig.ListDocumentRequis != null)
            {
                bool modified = false;
                foreach (var doc in branchement.ListDocument)
                {
                    if (doc.Stage == "COMPLEMENT")
                    {
                        continue;
                    }

                    var reqDoc = typeConfig.ListDocumentRequis.FirstOrDefault(r => r.Code == doc.Code);
                    if (reqDoc != null)
                    {
                        if (doc.Stage != reqDoc.Stage)
                        {
                            doc.Stage = reqDoc.Stage;
                            modified = true;
                        }
                    }
                    else if (string.IsNullOrEmpty(doc.Stage))
                    {
                        doc.Stage = "INITIAL";
                        modified = true;
                    }
                }
                if (modified && branchement.Id != MongoDB.Bson.ObjectId.Empty)
                {
                    _repository.branchements.ReplaceOne(b => b.Id == branchement.Id, branchement);
                }
            }
        }

        public bool ValidateDemande(string id, bool isCertified, string username, out string errorMsg, out List<BranchementDocument> missingDocuments, string lang = "fr")
        {
            errorMsg = "";
            missingDocuments = new List<BranchementDocument>();
            var existing = GetById(id, username);
            if (existing == null)
            {
                errorMsg = lang == "ar" ? "الطلب غير موجود." : "Demande introuvable.";
                return false;
            }

            if (existing.Etat == "2")
            {
                errorMsg = lang == "ar" ? "لقد تم تقديم هذا الطلب بالفعل." : "Cette demande a déjà été soumise.";
                return false;
            }

            List<BranchementDocument> missing = new List<BranchementDocument>();
            if (existing.Etat == "5")
            {
                // B. Dépôt de complément : contrôler uniquement les documents COMPLEMENT obligatoires
                var complementaryDocuments = existing.ListDocument?
                    .Where(d => string.Equals(d.Stage?.Trim(), "COMPLEMENT", StringComparison.OrdinalIgnoreCase))
                    .ToList() ?? new List<BranchementDocument>();

                if (!complementaryDocuments.Any())
                {
                    errorMsg = lang == "ar" ? "لم يتم طلب أي وثائق إضافية." : "Aucun document complémentaire n'a été demandé.";
                    return false;
                }

                missing = complementaryDocuments
                    .Where(d => d.IsRequired && (!d.IsUploaded || string.IsNullOrWhiteSpace(d.FilePath)))
                    .ToList();
            }
            else if (existing.Etat == "0" || existing.Etat == "1")
            {
                // A. Validation initiale citoyen : contrôler les documents INITIAL obligatoires
                missing = existing.ListDocument?
                    .Where(d => d.IsRequired && IsInitialStageDocument(d) && !d.IsUploaded)
                    .ToList() ?? new List<BranchementDocument>();
            }
            else
            {
                errorMsg = lang == "ar" ? "حالة الطلب غير صالحة للتحقق." : "Statut de la demande invalide pour la validation.";
                return false;
            }

            if (!isCertified)
            {
                errorMsg = lang == "ar" ? "يجب عليك تأكيد صحة المعلومات." : "Vous devez certifier l'exactitude des informations.";
                return false;
            }

            if (missing.Count > 0)
            {
                missingDocuments = missing;
                var missingNames = missing.Select(d => lang == "ar" ? d.LibelleAr : d.Libelle).ToList();
                errorMsg = lang == "ar" 
                    ? $"الوثائق المطلوبة المفقودة: {string.Join(", ", missingNames)}" 
                    : $"Pièces obligatoires manquantes : {string.Join(", ", missingNames)}";
                return false;
            }

            try
            {
                ResolveAndSetArrondissement(existing);
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return false;
            }

            string oldState = existing.Etat;
            existing.EstCertifie = true;
            existing.Etat = "2"; // "2" = En cours de traitement (Locked workflow)
            existing.DateValidation = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            existing.StatutDocuments = ObjetMetier.Branchement.BranchementDocumentStatuses.Calculate(existing);

            // Write to history
            var citizen = _repository.utilisateurs.Find(u => u.Login == username).FirstOrDefault();
            string citizenDisplayName = citizen != null ? citizen.Name : username;
            if (existing.Historique == null)
            {
                existing.Historique = new List<BranchementHistoryEntry>();
            }
            existing.Historique.Add(new BranchementHistoryEntry
            {
                DateAction = DateTime.UtcNow,
                StatutPrecedent = oldState,
                StatutNouveau = "2",
                OperatorId = citizen?.Id.ToString(),
                OperatorLogin = username,
                OperatorDisplayName = citizenDisplayName,
                Action = oldState == "5" ? BranchementWorkflowAction.ComplementSubmitted : BranchementWorkflowAction.Creation,
                Commentaire = oldState == "5" 
                    ? (lang == "ar" ? "قام المواطن بإرسال الوثائق الإضافية المطلوبة." : "Le citoyen a transmis les documents complémentaires demandés.") 
                    : (lang == "ar" ? "تقديم الطلب الأولي" : "Soumission initiale de la demande")
            });

            _repository.branchements.ReplaceOne(b => b.Id == existing.Id, existing);

            // Send acknowledgment notification (SOUMISE status)
            try
            {
                _notificationService?.SendStatusNotification(existing, "SOUMISE", lang);
            }
            catch (Exception ex)
            {
                // Log notification failure but do not block successful validation/submission
                Console.WriteLine($"[Notification Error] Failed to send SOUMISE notification: {ex.Message}");
            }

            return true;
        }

        public List<Branchement> GetMesDemandes(string username, string numeroDemande = null, string etat = null, string nature = null, string categorie = null, string contrat = null, string dateDebut = null, string dateFin = null)
        {
            var list = _repository.branchements.Find(b => b.Usr == username).ToList();

            if (!string.IsNullOrEmpty(numeroDemande))
            {
                list = list.Where(b => b.NumeroDemande != null && b.NumeroDemande.IndexOf(numeroDemande, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            }

            if (!string.IsNullOrEmpty(etat))
            {
                if (etat == "1")
                {
                    list = list.Where(b => b.Etat == "1" || b.Etat == "0").ToList();
                }
                else
                {
                    list = list.Where(b => b.Etat == etat).ToList();
                }
            }

            if (!string.IsNullOrEmpty(nature))
            {
                list = list.Where(b => b.Nature == nature).ToList();
            }

            if (!string.IsNullOrEmpty(categorie))
            {
                list = list.Where(b => b.Categorie == categorie).ToList();
            }

            if (!string.IsNullOrEmpty(contrat))
            {
                list = list.Where(b => b.Contrat != null && b.Contrat.IndexOf(contrat, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            }

            if (!string.IsNullOrEmpty(dateDebut))
            {
                if (DateTime.TryParse(dateDebut, out DateTime start))
                {
                    list = list.Where(b => 
                    {
                        if (string.IsNullOrEmpty(b.DateCreation)) return false;
                        if (DateTime.TryParseExact(b.DateCreation.Split(' ')[0], "dd/MM/yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime dt))
                        {
                            return dt.Date >= start.Date;
                        }
                        if (DateTime.TryParse(b.DateCreation, out DateTime dt2))
                        {
                            return dt2.Date >= start.Date;
                        }
                        return false;
                    }).ToList();
                }
            }

            if (!string.IsNullOrEmpty(dateFin))
            {
                if (DateTime.TryParse(dateFin, out DateTime end))
                {
                    list = list.Where(b => 
                    {
                        if (string.IsNullOrEmpty(b.DateCreation)) return false;
                        if (DateTime.TryParseExact(b.DateCreation.Split(' ')[0], "dd/MM/yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime dt))
                        {
                            return dt.Date <= end.Date;
                        }
                        if (DateTime.TryParse(b.DateCreation, out DateTime dt2))
                        {
                            return dt2.Date <= end.Date;
                        }
                        return false;
                    }).ToList();
                }
            }

            return list.OrderByDescending(b => 
            {
                if (string.IsNullOrEmpty(b.DateCreation)) return DateTime.MinValue;
                if (DateTime.TryParseExact(b.DateCreation, "dd/MM/yyyy HH:mm", null, System.Globalization.DateTimeStyles.None, out DateTime dt))
                {
                    return dt;
                }
                if (DateTime.TryParse(b.DateCreation, out DateTime dt2))
                {
                    return dt2;
                }
                return DateTime.MinValue;
            }).ToList();
        }

        private string ResolveStoredDocumentPath(string storedPath)
        {
            if (string.IsNullOrWhiteSpace(storedPath))
            {
                throw new ArgumentException("Stored path cannot be null or empty.", nameof(storedPath));
            }

            var uploadRootPath = _settings?.UploadRootPath;
            if (string.IsNullOrWhiteSpace(uploadRootPath))
            {
                throw new InvalidOperationException("UploadRootPath configuration is missing.");
            }

            var relativePath = storedPath
                .Replace('\\', '/')
                .TrimStart('/');

            const string uploadsPrefix = "uploads/";

            if (relativePath.StartsWith(uploadsPrefix, StringComparison.OrdinalIgnoreCase))
            {
                relativePath = relativePath.Substring(uploadsPrefix.Length);
            }

            var fullPath = Path.GetFullPath(Path.Combine(uploadRootPath, relativePath));

            var normalizedRoot = Path.GetFullPath(uploadRootPath)
                .TrimEnd(Path.DirectorySeparatorChar)
                + Path.DirectorySeparatorChar;

            if (!fullPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Invalid document path.");
            }

            return fullPath;
        }

        public (Stream FileStream, string MimeType, string FileName) GetDocumentFile(string id, string docCode, string username, string stage = null)
        {
            var existing = GetById(id, username);
            if (existing == null)
            {
                return (null, null, null);
            }

            BranchementDocument docEntry = null;
            var normalizedCode = docCode?.Trim();
            var normalizedStage = stage?.Trim();

            if (!string.IsNullOrEmpty(normalizedStage))
            {
                docEntry = existing.ListDocument?.FirstOrDefault(d =>
                    string.Equals(d.Code?.Trim(), normalizedCode, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(d.Stage?.Trim(), normalizedStage, StringComparison.OrdinalIgnoreCase));
            }
            else
            {
                var candidates = existing.ListDocument?.Where(d => 
                    string.Equals(d.Code?.Trim(), normalizedCode, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (candidates != null && candidates.Count > 0)
                {
                    docEntry = candidates.FirstOrDefault(d => d.IsUploaded && !string.IsNullOrWhiteSpace(d.FilePath))
                        ?? candidates.FirstOrDefault();
                }
            }

            if (docEntry == null || !docEntry.IsUploaded || string.IsNullOrEmpty(docEntry.FilePath))
            {
                return (null, null, null);
            }

            try
            {
                var physicalPath = ResolveStoredDocumentPath(docEntry.FilePath);
                if (!File.Exists(physicalPath))
                {
                    return (null, null, null);
                }

                var fileStream = File.OpenRead(physicalPath);
                return (fileStream, docEntry.MimeType, docEntry.FileName);
            }
            catch (Exception)
            {
                return (null, null, null);
            }
        }

        public ProprietaireSonedeInfo RechercheReferenceSonede(string referenceSonede)
        {
            if (string.IsNullOrWhiteSpace(referenceSonede))
            {
                return new ProprietaireSonedeInfo
                {
                    Success = false,
                    Message = "Référence SONEDE vide ou invalide."
                };
            }

            // Business validation: verify reference contains only digits and has correct length
            var cleanedRef = referenceSonede.Trim();
            if (cleanedRef.Length != 8 || !System.Text.RegularExpressions.Regex.IsMatch(cleanedRef, "^[0-9]+$"))
            {
                return new ProprietaireSonedeInfo
                {
                    Success = false,
                    Message = "Référence SONEDE incorrecte (doit comporter 8 chiffres)."
                };
            }

            try
            {
                GestionGmfBranchement gmfService = new GestionGmfBranchement();
                return gmfService.GetSonedeData(cleanedRef);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine($"[GestionBranchement Error] Gmf search failed: {ex.Message}");
                return new ProprietaireSonedeInfo
                {
                    Success = false,
                    Message = "Service SIC momentanément indisponible."
                };
            }
        }

        private void ResolveAndSetArrondissement(Branchement branchement)
        {
            if (branchement.Nature == "SIMPLE_BRANCHEMENT" && branchement.OptionSonede == "EXISTANT")
            {
                var refSonede = branchement.Contrat ?? branchement.ReferenceSonede;
                if (!string.IsNullOrWhiteSpace(refSonede))
                {
                    var sicData = RechercheReferenceSonede(refSonede);
                    if (sicData != null && sicData.Success)
                    {
                        branchement.CodePostal = sicData.CodePostal;
                        branchement.CodeArrondissementResolutionSource = "SIC";
                        branchement.CodeArrondissementUsedDefault = false;

                        if (!string.IsNullOrWhiteSpace(sicData.CodeArrondissement))
                        {
                            branchement.CodeArrondissement = sicData.CodeArrondissement;
                        }
                        else
                        {
                            if (!string.IsNullOrWhiteSpace(sicData.CodePostal) && _arrondissementService != null)
                            {
                                var res = _arrondissementService.ResolveByPostalCodeAsync(sicData.CodePostal).GetAwaiter().GetResult();
                                if (res.Success)
                                {
                                    branchement.CodeArrondissement = res.CodeArrondissement;
                                    branchement.CodeArrondissementResolutionSource = res.Source;
                                    branchement.CodeArrondissementUsedDefault = res.UsedDefault;
                                }
                            }
                        }
                    }
                    else
                    {
                        throw new InvalidOperationException("La référence SONEDE fournie est introuvable ou le service SIC est indisponible.");
                    }
                }
                else
                {
                    throw new InvalidOperationException("La référence SONEDE est obligatoire pour le scénario EXISTANT.");
                }
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(branchement.CodePostal) && _arrondissementService != null)
                {
                    var res = _arrondissementService.ResolveByPostalCodeAsync(branchement.CodePostal).GetAwaiter().GetResult();
                    if (res.Success)
                    {
                        branchement.CodeArrondissement = res.CodeArrondissement;
                        branchement.CodeArrondissementResolutionSource = res.Source;
                        branchement.CodeArrondissementUsedDefault = res.UsedDefault;
                    }
                    else
                    {
                        throw new InvalidOperationException($"La résolution de l'arrondissement a échoué : {res.Message}");
                    }
                }
                else
                {
                    throw new InvalidOperationException("Le code postal est obligatoire pour résoudre l'arrondissement.");
                }
            }

            if (string.IsNullOrWhiteSpace(branchement.CodeArrondissement) || !Regex.IsMatch(branchement.CodeArrondissement, @"^[0-9]{4,10}$"))
            {
                throw new InvalidOperationException($"Le CodeArrondissement '{branchement.CodeArrondissement}' est invalide. Il doit être numérique (entre 4 et 10 chiffres).");
            }
        }

        public (Stream FileStream, string MimeType, string FileName) GetVoirieTemplate()
        {
            string fileName = "Modele_Demande_Autorisation_Voirie.pdf";
            var uploadRootPath = _settings?.UploadRootPath;
            var candidatePaths = new List<string>
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "docs", fileName),
                Path.Combine(Environment.CurrentDirectory, "assets", "docs", fileName)
            };

            if (!string.IsNullOrWhiteSpace(uploadRootPath))
            {
                candidatePaths.Add(Path.Combine(uploadRootPath, "templates", fileName));
                candidatePaths.Add(Path.Combine(uploadRootPath, "ONAS_PORTAIL", "templates", fileName));
            }

            foreach (var path in candidatePaths)
            {
                if (File.Exists(path))
                {
                    return (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read), "application/pdf", fileName);
                }
            }

            return (null, null, null);
        }
    }
}
