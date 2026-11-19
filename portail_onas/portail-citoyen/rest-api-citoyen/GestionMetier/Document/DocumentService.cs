using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier.Document;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;
using ObjetMetier.Document;


namespace GestionMetier.Document
{
    public class DocumentService : IDocumentService
    {
        private readonly MongoRepository _repository;
        private readonly IDocumentStorage _storage;
        private readonly DocumentStorageSettings _settings;
        private readonly ILegacyDocumentSource _legacySource;

        private static readonly object _scanLock = new object();
        private static IntegrityScanStatus _scanStatus = IntegrityScanStatus.IDLE;
        private static DateTime? _scanStartedAtUtc;
        private static DateTime? _scanCompletedAtUtc;
        private static int _scanCheckedDocuments;
        private static int _scanActiveCount;
        private static int _scanArchivedCount;
        private static int _scanSoftDeletedCount;
        private static int _scanMissingCount;
        private static int _scanOrphanCount;

        public DocumentService(
            MongoRepository repository,
            IDocumentStorage storage,
            IOptions<DocumentStorageSettings> settings,
            ILegacyDocumentSource legacySource)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
            _legacySource = legacySource ?? throw new ArgumentNullException(nameof(legacySource));
        }

        public async Task<ObjetMetier.Document.Document> UploadAsync(
            Stream fileStream,
            string fileName,
            string contentType,
            long size,
            DocumentModule module,
            string entityType,
            string entityId,
            string numeroDossier,
            string citizenId,
            string documentType,
            string operatorUsername,
            CancellationToken cancellationToken = default)
        {
            if (fileStream == null) throw new ArgumentNullException(nameof(fileStream));
            if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("Nom de fichier requis.", nameof(fileName));

            // 1. Validation de taille
            long maxBytes = _settings.MaxFileSizeMb * 1024L * 1024L;
            if (size > maxBytes)
            {
                throw new ArgumentException($"La taille du fichier dépasse la limite autorisée ({_settings.MaxFileSizeMb} Mo).");
            }

            // 2. Validation d'extension
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            var allowedExtensions = new[] { ".pdf", ".png", ".jpg", ".jpeg" };
            var isAllowed = false;
            foreach (var ext in allowedExtensions)
            {
                if (ext == extension)
                {
                    isAllowed = true;
                    break;
                }
            }
            if (!isAllowed)
            {
                throw new ArgumentException("Format de fichier non autorisé. Seuls les formats PDF, PNG, JPG, JPEG sont acceptés.");
            }

            // 3. Validation anti path-traversal sur le nom de fichier
            if (fileName.Contains("..") || fileName.Contains("/") || fileName.Contains("\\"))
            {
                throw new ArgumentException("Nom de fichier invalide.");
            }

            // 4. Copie du stream en mémoire pour le calcul du hash SHA-256 et la sauvegarde
            using (var ms = new MemoryStream())
            {
                await fileStream.CopyToAsync(ms, cancellationToken);
                ms.Position = 0;

                // Calcul du SHA-256
                string sha256Hash;
                using (var sha256 = SHA256.Create())
                {
                    var hashBytes = sha256.ComputeHash(ms);
                    sha256Hash = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
                }

                ms.Position = 0;

                // Dossier de stockage et nom de fichier GUID
                var folder = $"ONAS_DOCUMENT_V6/{module}/{numeroDossier ?? entityId ?? "SHARED"}";
                var storedFileName = $"{Guid.NewGuid()}{extension}";

                // Sauvegarde physique
                var storagePath = await _storage.SaveAsync(ms, folder, storedFileName, cancellationToken);

                // Enregistrement MongoDB
                var document = new ObjetMetier.Document.Document
                {
                    Id = ObjectId.GenerateNewId(),
                    OriginalFileName = Path.GetFileName(fileName),
                    StoredFileName = storedFileName,
                    Extension = extension,
                    MimeType = contentType,
                    Size = size,
                    StoragePath = storagePath,
                    Module = module,
                    EntityType = entityType,
                    EntityId = entityId,
                    NumeroDossier = numeroDossier,
                    CitizenId = citizenId,
                    DocumentType = documentType,
                    UploadedBy = operatorUsername,
                    UploadedAtUtc = DateTime.UtcNow,
                    Status = DocumentStatus.ACTIVE,
                    ValidationStatus = DocumentValidationStatus.PENDING,
                    Sha256 = sha256Hash,
                    IsDeleted = false
                };

                await _repository.documents.InsertOneAsync(document, null, cancellationToken);

                // Enregistrement Audit
                var audit = new DocumentAudit
                {
                    Id = ObjectId.GenerateNewId(),
                    DocumentId = document.IdString,
                    Action = "UPLOAD",
                    UserId = operatorUsername,
                    DateUtc = DateTime.UtcNow,
                    NewStatus = "ACTIVE",
                    Reason = "Upload initial du document."
                };
                await _repository.documentAudits.InsertOneAsync(audit, null, cancellationToken);

                return document;
            }
        }

        public async Task<(Stream FileStream, ObjetMetier.Document.Document Document)> GetFileAsync(
            string documentId,
            string username,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            if (!ObjectId.TryParse(documentId, out ObjectId objectId))
            {
                return (null, null);
            }

            var doc = await _repository.documents.Find(x => x.Id == objectId).FirstOrDefaultAsync(cancellationToken);
            if (doc == null || doc.IsDeleted)
            {
                return (null, null);
            }

            // Vérification des droits d'accès
            if (!isAdmin && doc.CitizenId != username)
            {
                throw new UnauthorizedAccessException("Accès refusé à ce document.");
            }

            var stream = await _storage.OpenReadAsync(doc.StoragePath, cancellationToken);

            // Audit
            var audit = new DocumentAudit
            {
                Id = ObjectId.GenerateNewId(),
                DocumentId = doc.IdString,
                Action = isAdmin ? "DOWNLOAD" : "VIEW",
                UserId = username,
                DateUtc = DateTime.UtcNow,
                NewStatus = doc.Status.ToString(),
                Reason = "Téléchargement / consultation du fichier."
            };
            await _repository.documentAudits.InsertOneAsync(audit, null, cancellationToken);

            return (stream, doc);
        }

        public async Task<DocumentPagedResult> SearchAsync(
            DocumentSearchRequest criteria,
            string adminUsername,
            CancellationToken cancellationToken = default)
        {
            if (criteria == null) criteria = new DocumentSearchRequest();

            // Vérifier que l'admin est actif
            var admin = await _repository.administrateur.Find(a => a.Login == adminUsername).FirstOrDefaultAsync(cancellationToken);
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non autorisé.");
            }

            var builder = Builders<ObjetMetier.Document.Document>.Filter;
            var filter = builder.Eq(x => x.IsDeleted, false);

            if (!string.IsNullOrWhiteSpace(criteria.Module))
            {
                if (Enum.TryParse(criteria.Module, true, out DocumentModule mod))
                {
                    filter &= builder.Eq(x => x.Module, mod);
                }
            }

            if (!string.IsNullOrWhiteSpace(criteria.DocumentType))
            {
                filter &= builder.Eq(x => x.DocumentType, criteria.DocumentType);
            }

            if (!string.IsNullOrWhiteSpace(criteria.Status))
            {
                if (Enum.TryParse(criteria.Status, true, out DocumentStatus stat))
                {
                    filter &= builder.Eq(x => x.Status, stat);
                }
            }

            if (!string.IsNullOrWhiteSpace(criteria.CitizenId))
            {
                filter &= builder.Eq(x => x.CitizenId, criteria.CitizenId);
            }

            if (!string.IsNullOrWhiteSpace(criteria.NumeroDossier))
            {
                filter &= builder.Eq(x => x.NumeroDossier, criteria.NumeroDossier);
            }

            if (!string.IsNullOrWhiteSpace(criteria.Search))
            {
                filter &= builder.Regex(x => x.OriginalFileName, new BsonRegularExpression(criteria.Search, "i"));
            }

            if (criteria.FromDate.HasValue)
            {
                filter &= builder.Gte(x => x.UploadedAtUtc, criteria.FromDate.Value);
            }

            if (criteria.ToDate.HasValue)
            {
                filter &= builder.Lte(x => x.UploadedAtUtc, criteria.ToDate.Value);
            }

            var totalCount = await _repository.documents.CountDocumentsAsync(filter, null, cancellationToken);
            var list = await _repository.documents.Find(filter)
                .SortByDescending(x => x.UploadedAtUtc)
                .Skip((criteria.Page - 1) * criteria.PageSize)
                .Limit(criteria.PageSize)
                .ToListAsync(cancellationToken);

            var itemsDto = new List<DocumentDto>();
            foreach (var doc in list)
            {
                itemsDto.Add(MapToDto(doc));
            }

            return new DocumentPagedResult
            {
                Items = itemsDto,
                TotalCount = totalCount,
                Page = criteria.Page,
                PageSize = criteria.PageSize
            };
        }

        public async Task<ObjetMetier.Document.Document> SoftDeleteAsync(
            string documentId,
            string username,
            bool isAdmin,
            string reason,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(documentId))
            {
                throw new ArgumentException("Id du document ne peut être vide.", nameof(documentId));
            }

            if (documentId.StartsWith("LEGACY|", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Cette opération n'est pas disponible pour un document historique.");
            }

            if (!ObjectId.TryParse(documentId, out ObjectId objectId))
            {
                throw new ArgumentException("Id du document invalide.", nameof(documentId));
            }

            var doc = await _repository.documents.Find(x => x.Id == objectId).FirstOrDefaultAsync(cancellationToken);
            if (doc == null)
            {
                throw new KeyNotFoundException("Document introuvable.");
            }

            if (!isAdmin && doc.CitizenId != username)
            {
                throw new UnauthorizedAccessException("Vous n'êtes pas autorisé à supprimer ce document.");
            }

            var oldStatus = doc.Status.ToString();
            doc.IsDeleted = true;
            doc.DeletedAtUtc = DateTime.UtcNow;
            doc.Status = DocumentStatus.SOFT_DELETED;

            await _repository.documents.ReplaceOneAsync(x => x.Id == doc.Id, doc, new ReplaceOptions(), cancellationToken);

            var audit = new DocumentAudit
            {
                Id = ObjectId.GenerateNewId(),
                DocumentId = doc.IdString,
                Action = "SOFT_DELETE",
                UserId = username,
                DateUtc = DateTime.UtcNow,
                OldStatus = oldStatus,
                NewStatus = "SOFT_DELETED",
                Reason = reason
            };
            await _repository.documentAudits.InsertOneAsync(audit, null, cancellationToken);

            return doc;
        }

        public async Task<ObjetMetier.Document.Document> ArchiveAsync(
            string documentId,
            string adminUsername,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(documentId))
            {
                throw new ArgumentException("Id du document ne peut être vide.", nameof(documentId));
            }

            if (documentId.StartsWith("LEGACY|", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Cette opération n'est pas disponible pour un document historique.");
            }

            if (!ObjectId.TryParse(documentId, out ObjectId objectId))
            {
                throw new ArgumentException("Id du document invalide.", nameof(documentId));
            }

            var admin = await _repository.administrateur.Find(a => a.Login == adminUsername).FirstOrDefaultAsync(cancellationToken);
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non autorisé.");
            }

            var doc = await _repository.documents.Find(x => x.Id == objectId).FirstOrDefaultAsync(cancellationToken);
            if (doc == null)
            {
                throw new KeyNotFoundException("Document introuvable.");
            }

            var oldStatus = doc.Status.ToString();
            doc.Status = DocumentStatus.ARCHIVED;

            await _repository.documents.ReplaceOneAsync(x => x.Id == doc.Id, doc, new ReplaceOptions(), cancellationToken);

            var audit = new DocumentAudit
            {
                Id = ObjectId.GenerateNewId(),
                DocumentId = doc.IdString,
                Action = "ARCHIVE",
                UserId = adminUsername,
                DateUtc = DateTime.UtcNow,
                OldStatus = oldStatus,
                NewStatus = "ARCHIVED",
                Reason = "Archivage administratif."
            };
            await _repository.documentAudits.InsertOneAsync(audit, null, cancellationToken);

            return doc;
        }

        public async Task<ObjetMetier.Document.Document> RestoreAsync(
            string documentId,
            string adminUsername,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(documentId))
            {
                throw new ArgumentException("Id du document ne peut être vide.", nameof(documentId));
            }

            if (documentId.StartsWith("LEGACY|", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Cette opération n'est pas disponible pour un document historique.");
            }

            if (!ObjectId.TryParse(documentId, out ObjectId objectId))
            {
                throw new ArgumentException("Id du document invalide.", nameof(documentId));
            }

            var admin = await _repository.administrateur.Find(a => a.Login == adminUsername).FirstOrDefaultAsync(cancellationToken);
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non autorisé.");
            }

            var doc = await _repository.documents.Find(x => x.Id == objectId).FirstOrDefaultAsync(cancellationToken);
            if (doc == null)
            {
                throw new KeyNotFoundException("Document introuvable.");
            }

            var oldStatus = doc.Status.ToString();
            doc.IsDeleted = false;
            doc.DeletedAtUtc = null;
            doc.Status = DocumentStatus.ACTIVE;

            await _repository.documents.ReplaceOneAsync(x => x.Id == doc.Id, doc, new ReplaceOptions(), cancellationToken);

            var audit = new DocumentAudit
            {
                Id = ObjectId.GenerateNewId(),
                DocumentId = doc.IdString,
                Action = "RESTORE",
                UserId = adminUsername,
                DateUtc = DateTime.UtcNow,
                OldStatus = oldStatus,
                NewStatus = "ACTIVE",
                Reason = "Restauration du document."
            };
            await _repository.documentAudits.InsertOneAsync(audit, null, cancellationToken);

            return doc;
        }

        public async Task<bool> CheckIntegrityAsync(
            string documentId,
            CancellationToken cancellationToken = default)
        {
            if (!ObjectId.TryParse(documentId, out ObjectId objectId))
            {
                return false;
            }

            var doc = await _repository.documents.Find(x => x.Id == objectId).FirstOrDefaultAsync(cancellationToken);
            if (doc == null)
            {
                return false;
            }

            try
            {
                if (!await _storage.ExistsAsync(doc.StoragePath, cancellationToken))
                {
                    await UpdateStatusAsync(doc, DocumentStatus.FILE_MISSING, cancellationToken);
                    return false;
                }

                using (var stream = await _storage.OpenReadAsync(doc.StoragePath, cancellationToken))
                {
                    string currentHash;
                    using (var sha256 = SHA256.Create())
                    {
                        var hashBytes = sha256.ComputeHash(stream);
                        currentHash = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
                    }

                    if (currentHash == doc.Sha256)
                    {
                        if (doc.Status == DocumentStatus.FILE_MISSING)
                        {
                            await UpdateStatusAsync(doc, DocumentStatus.ACTIVE, cancellationToken);
                        }
                        return true;
                    }
                    else
                    {
                        // Corruption/modifié manuellement
                        return false;
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        private async Task UpdateStatusAsync(ObjetMetier.Document.Document doc, DocumentStatus newStatus, CancellationToken cancellationToken)
        {
            var oldStatus = doc.Status.ToString();
            doc.Status = newStatus;
            await _repository.documents.ReplaceOneAsync(x => x.Id == doc.Id, doc, new ReplaceOptions(), cancellationToken);

            var audit = new DocumentAudit
            {
                Id = ObjectId.GenerateNewId(),
                DocumentId = doc.IdString,
                Action = "INTEGRITY_CHECK",
                UserId = "SYSTEM",
                DateUtc = DateTime.UtcNow,
                OldStatus = oldStatus,
                NewStatus = newStatus.ToString(),
                Reason = $"Vérification d'intégrité automatique : changement de statut."
            };
            await _repository.documentAudits.InsertOneAsync(audit, null, cancellationToken);
        }

        public async Task<DocumentReadPagedResult> SearchUnifiedAsync(
            DocumentSearchRequest criteria,
            string adminUsername,
            CancellationToken cancellationToken = default)
        {
            if (criteria == null) criteria = new DocumentSearchRequest();

            // 1. Fetch matching central documents from collection
            var builder = Builders<ObjetMetier.Document.Document>.Filter;
            var filter = builder.Eq(x => x.IsDeleted, false);

            if (!string.IsNullOrWhiteSpace(criteria.Module))
            {
                if (Enum.TryParse(criteria.Module, true, out DocumentModule mod))
                {
                    filter &= builder.Eq(x => x.Module, mod);
                }
            }
            if (!string.IsNullOrWhiteSpace(criteria.DocumentType))
            {
                filter &= builder.Eq(x => x.DocumentType, criteria.DocumentType);
            }
            if (!string.IsNullOrWhiteSpace(criteria.Status))
            {
                if (Enum.TryParse(criteria.Status, true, out DocumentStatus stat))
                {
                    filter &= builder.Eq(x => x.Status, stat);
                }
            }
            if (!string.IsNullOrWhiteSpace(criteria.CitizenId))
            {
                filter &= builder.Eq(x => x.CitizenId, criteria.CitizenId);
            }
            if (!string.IsNullOrWhiteSpace(criteria.NumeroDossier))
            {
                filter &= builder.Eq(x => x.NumeroDossier, criteria.NumeroDossier);
            }
            if (!string.IsNullOrWhiteSpace(criteria.Search))
            {
                filter &= builder.Regex(x => x.OriginalFileName, new BsonRegularExpression(criteria.Search, "i"));
            }
            if (criteria.FromDate.HasValue)
            {
                filter &= builder.Gte(x => x.UploadedAtUtc, criteria.FromDate.Value);
            }
            if (criteria.ToDate.HasValue)
            {
                filter &= builder.Lte(x => x.UploadedAtUtc, criteria.ToDate.Value);
            }

            var centralDocs = await _repository.documents.Find(filter).ToListAsync(cancellationToken);
            var mappedCentral = new List<DocumentReadDto>();
            foreach (var doc in centralDocs)
            {
                mappedCentral.Add(new DocumentReadDto
                {
                    Id = doc.IdString,
                    Source = "CENTRAL",
                    Module = doc.Module,
                    EntityType = doc.EntityType,
                    EntityId = doc.EntityId,
                    NumeroDossier = doc.NumeroDossier,
                    CitizenId = doc.CitizenId,
                    DocumentType = doc.DocumentType,
                    OriginalFileName = doc.OriginalFileName,
                    Extension = doc.Extension,
                    MimeType = doc.MimeType,
                    Size = doc.Size,
                    UploadedBy = doc.UploadedBy,
                    UploadedAtUtc = doc.UploadedAtUtc,
                    Status = doc.Status,
                    CanPreview = doc.Extension == ".pdf" || doc.Extension == ".png" || doc.Extension == ".jpg" || doc.Extension == ".jpeg",
                    CanDownload = true
                });
            }

            // 2. Fetch matching legacy documents
            var legacyDocs = await _legacySource.SearchLegacyDocumentsAsync(criteria, cancellationToken);

            // 3. Combine and Deduplicate
            // Deduplication strategy: if a document represents the same metadata key, prioritize CENTRAL.
            // Unique business key: {Module}|{EntityId}|{DocumentType}
            var combined = new List<DocumentReadDto>();
            var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Add CENTRAL documents first so they have priority
            foreach (var doc in mappedCentral)
            {
                var key = $"{doc.Module}|{doc.EntityId}|{doc.DocumentType}";
                if (seenKeys.Add(key))
                {
                    combined.Add(doc);
                }
            }

            // Add LEGACY documents only if they are not already present
            foreach (var doc in legacyDocs)
            {
                var key = $"{doc.Module}|{doc.EntityId}|{doc.DocumentType}";
                if (seenKeys.Add(key))
                {
                    combined.Add(doc);
                }
            }

            // 4. Sort and Paginate the combined list
            // Sorting: Descending by UploadedAtUtc
            var sorted = combined.OrderByDescending(x => x.UploadedAtUtc).ToList();
            var totalCount = sorted.Count;

            var paginated = sorted
                .Skip((criteria.Page - 1) * criteria.PageSize)
                .Take(criteria.PageSize)
                .ToList();

            return new DocumentReadPagedResult
            {
                Items = paginated,
                TotalCount = totalCount,
                Page = criteria.Page,
                PageSize = criteria.PageSize
            };
        }

        public async Task<DocumentReadDto> GetUnifiedByIdAsync(
            string documentId,
            string username,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(documentId))
            {
                throw new ArgumentException("Document ID cannot be null or empty.", nameof(documentId));
            }

            if (documentId.StartsWith("LEGACY|", StringComparison.OrdinalIgnoreCase))
            {
                var parts = documentId.Split('|');
                if (parts.Length < 4)
                {
                    throw new ArgumentException("Invalid legacy document ID format.", nameof(documentId));
                }

                var moduleStr = parts[1];
                var entityId = parts[2];
                var code = parts[3];

                if (!Enum.TryParse(moduleStr, true, out DocumentModule module))
                {
                    throw new ArgumentException("Invalid module in legacy document ID.", nameof(documentId));
                }

                // Retrieve from legacy database
                if (module == DocumentModule.BRANCHEMENT)
                {
                    var bId = ObjectId.Parse(entityId);
                    var b = await _repository.branchements.Find(x => x.Id == bId).FirstOrDefaultAsync(cancellationToken);
                    if (b == null || b.ListDocument == null) return null;

                    var doc = b.ListDocument.FirstOrDefault(d => d.Code == code && d.IsUploaded);
                    if (doc == null) return null;

                    var storagePath = doc.FilePath.Replace("/uploads/", "").TrimStart('/');
                    bool physicalExists = await _storage.ExistsAsync(storagePath, cancellationToken);
                    var status = physicalExists ? DocumentStatus.ACTIVE : DocumentStatus.FILE_MISSING;

                    var ext = Path.GetExtension(doc.FileName ?? "").ToLowerInvariant();

                    return new DocumentReadDto
                    {
                        Id = documentId,
                        Source = "LEGACY",
                        Module = DocumentModule.BRANCHEMENT,
                        EntityType = "Demande",
                        EntityId = b.Id.ToString(),
                        NumeroDossier = b.NumeroDemande,
                        CitizenId = b.Usr,
                        DocumentType = doc.Code,
                        OriginalFileName = doc.FileName,
                        Extension = ext,
                        MimeType = doc.MimeType,
                        Size = doc.Size ?? 0L,
                        UploadedBy = b.Usr,
                        UploadedAtUtc = DateTime.TryParse(doc.DateCreation, out var parsedDate) ? parsedDate.ToUniversalTime() : DateTime.UtcNow,
                        Status = status,
                        CanPreview = ext == ".pdf" || ext == ".png" || ext == ".jpg" || ext == ".jpeg",
                        CanDownload = true
                    };
                }
                else if (module == DocumentModule.COMMUNICATION)
                {
                    var mId = ObjectId.Parse(entityId);
                    var msg = await _repository.communicationMessages.Find(x => x.Id == mId).FirstOrDefaultAsync(cancellationToken);
                    if (msg == null || msg.Attachments == null) return null;

                    var att = msg.Attachments.FirstOrDefault(a => a.Id == code);
                    if (att == null) return null;

                    var thread = await _repository.communicationThreads.Find(x => x.Id == msg.ThreadId).FirstOrDefaultAsync(cancellationToken);
                    if (thread == null) return null;

                    var storagePath = $"ONAS_PORTAIL/COMMUNICATIONS/{thread.Id}/{att.StoredFileName}";
                    bool physicalExists = await _storage.ExistsAsync(storagePath, cancellationToken);
                    var status = physicalExists ? DocumentStatus.ACTIVE : DocumentStatus.FILE_MISSING;

                    var ext = Path.GetExtension(att.FileName ?? "").ToLowerInvariant();

                    return new DocumentReadDto
                    {
                        Id = documentId,
                        Source = "LEGACY",
                        Module = DocumentModule.COMMUNICATION,
                        EntityType = "Message",
                        EntityId = msg.Id.ToString(),
                        NumeroDossier = thread.TargetReference,
                        CitizenId = thread.CitizenLogin,
                        DocumentType = "ATTACHMENT",
                        OriginalFileName = att.FileName,
                        Extension = ext,
                        MimeType = att.MimeType,
                        Size = att.Size,
                        UploadedBy = msg.SenderLogin,
                        UploadedAtUtc = att.CreatedAtUtc,
                        Status = status,
                        CanPreview = ext == ".pdf" || ext == ".png" || ext == ".jpg" || ext == ".jpeg",
                        CanDownload = true
                    };
                }
                else if (module == DocumentModule.PAIEMENT)
                {
                    var pId = ObjectId.Parse(entityId);
                    var pay = await _repository.paymentTransactions.Find(x => x.Id == pId).FirstOrDefaultAsync(cancellationToken);
                    if (pay == null) return null;

                    ObjetMetier.Branchement.BranchementDocument doc = null;
                    if (pay.ProofDocument != null && pay.ProofDocument.Code == code && pay.ProofDocument.IsUploaded)
                    {
                        doc = pay.ProofDocument;
                    }
                    else if (pay.CommitmentDocument != null && pay.CommitmentDocument.Code == code && pay.CommitmentDocument.IsUploaded)
                    {
                        doc = pay.CommitmentDocument;
                    }

                    if (doc == null) return null;

                    var storagePath = doc.FilePath.Replace("/uploads/", "").TrimStart('/');
                    bool physicalExists = await _storage.ExistsAsync(storagePath, cancellationToken);
                    var status = physicalExists ? DocumentStatus.ACTIVE : DocumentStatus.FILE_MISSING;

                    var ext = Path.GetExtension(doc.FileName ?? "").ToLowerInvariant();

                    return new DocumentReadDto
                    {
                        Id = documentId,
                        Source = "LEGACY",
                        Module = DocumentModule.PAIEMENT,
                        EntityType = "Transaction",
                        EntityId = pay.Id.ToString(),
                        NumeroDossier = pay.NumeroDemande,
                        CitizenId = pay.UserLogin,
                        DocumentType = doc.Code,
                        OriginalFileName = doc.FileName,
                        Extension = ext,
                        MimeType = doc.MimeType,
                        Size = doc.Size ?? 0L,
                        UploadedBy = pay.UserLogin,
                        UploadedAtUtc = pay.CreatedAtUtc,
                        Status = status,
                        CanPreview = ext == ".pdf" || ext == ".png" || ext == ".jpg" || ext == ".jpeg",
                        CanDownload = true
                    };
                }

                return null;
            }
            else
            {
                // Central document
                var docId = ObjectId.Parse(documentId);
                var doc = await _repository.documents.Find(x => x.Id == docId && !x.IsDeleted).FirstOrDefaultAsync(cancellationToken);
                if (doc == null) return null;

                bool physicalExists = await _storage.ExistsAsync(doc.StoragePath, cancellationToken);
                var status = physicalExists ? doc.Status : DocumentStatus.FILE_MISSING;

                return new DocumentReadDto
                {
                    Id = doc.IdString,
                    Source = "CENTRAL",
                    Module = doc.Module,
                    EntityType = doc.EntityType,
                    EntityId = doc.EntityId,
                    NumeroDossier = doc.NumeroDossier,
                    CitizenId = doc.CitizenId,
                    DocumentType = doc.DocumentType,
                    OriginalFileName = doc.OriginalFileName,
                    Extension = doc.Extension,
                    MimeType = doc.MimeType,
                    Size = doc.Size,
                    UploadedBy = doc.UploadedBy,
                    UploadedAtUtc = doc.UploadedAtUtc,
                    Status = status,
                    CanPreview = doc.Extension == ".pdf" || doc.Extension == ".png" || doc.Extension == ".jpg" || doc.Extension == ".jpeg",
                    CanDownload = true
                };
            }
        }

        public async Task<(Stream FileStream, string FileName, string MimeType)> GetUnifiedFileAsync(
            string documentId,
            string username,
            bool isAdmin,
            string action = "DOWNLOAD",
            CancellationToken cancellationToken = default)
        {
            var doc = await GetUnifiedByIdAsync(documentId, username, isAdmin, cancellationToken);
            if (doc == null)
            {
                throw new FileNotFoundException("Document metadata not found.");
            }

            if (doc.Status == DocumentStatus.FILE_MISSING)
            {
                throw new FileNotFoundException("Physical file not found on disk.");
            }

            string relativeStoragePath;

            if (doc.Source == "LEGACY")
            {
                var parts = documentId.Split('|');
                var moduleStr = parts[1];
                var entityId = parts[2];
                var code = parts[3];
                Enum.TryParse(moduleStr, true, out DocumentModule module);

                if (module == DocumentModule.BRANCHEMENT)
                {
                    var bId = ObjectId.Parse(entityId);
                    var b = await _repository.branchements.Find(x => x.Id == bId).FirstOrDefaultAsync(cancellationToken);
                    var bdoc = b.ListDocument.First(d => d.Code == code);
                    relativeStoragePath = bdoc.FilePath.Replace("/uploads/", "").TrimStart('/');
                }
                else if (module == DocumentModule.COMMUNICATION)
                {
                    var mId = ObjectId.Parse(entityId);
                    var msg = await _repository.communicationMessages.Find(x => x.Id == mId).FirstOrDefaultAsync(cancellationToken);
                    var att = msg.Attachments.First(a => a.Id == code);
                    relativeStoragePath = $"ONAS_PORTAIL/COMMUNICATIONS/{msg.ThreadId}/{att.StoredFileName}";
                }
                else // PAIEMENT
                {
                    var pId = ObjectId.Parse(entityId);
                    var pay = await _repository.paymentTransactions.Find(x => x.Id == pId).FirstOrDefaultAsync(cancellationToken);
                    ObjetMetier.Branchement.BranchementDocument bdoc = null;
                    if (pay.ProofDocument != null && pay.ProofDocument.Code == code && pay.ProofDocument.IsUploaded) bdoc = pay.ProofDocument;
                    else bdoc = pay.CommitmentDocument;
                    relativeStoragePath = bdoc.FilePath.Replace("/uploads/", "").TrimStart('/');
                }
            }
            else
            {
                var docId = ObjectId.Parse(documentId);
                var cdoc = await _repository.documents.Find(x => x.Id == docId).FirstOrDefaultAsync(cancellationToken);
                relativeStoragePath = cdoc.StoragePath;
            }

            var stream = await _storage.OpenReadAsync(relativeStoragePath, cancellationToken);

            // Audit standard view/download
            var audit = new DocumentAudit
            {
                Id = ObjectId.GenerateNewId(),
                DocumentId = doc.Id,
                Action = action ?? (isAdmin ? "DOWNLOAD" : "DOWNLOAD"),
                UserId = username ?? "UNKNOWN",
                DateUtc = DateTime.UtcNow,
                Reason = action == "VIEW" ? "Visualisation du document." : "Téléchargement du document."
            };
            await _repository.documentAudits.InsertOneAsync(audit, null, cancellationToken);

            return (stream, doc.OriginalFileName, doc.MimeType);
        }

        public async Task<DocumentAuditPagedResult> GetUnifiedAuditsAsync(
            string documentId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;

            var filter = Builders<DocumentAudit>.Filter.Eq(x => x.DocumentId, documentId);
            var totalCount = await _repository.documentAudits.CountDocumentsAsync(filter, null, cancellationToken);

            var items = await _repository.documentAudits.Find(filter)
                .SortByDescending(x => x.DateUtc)
                .Skip((page - 1) * pageSize)
                .Limit(pageSize)
                .ToListAsync(cancellationToken);

            var dtos = items.Select(x => new DocumentAuditDto
            {
                Id = x.IdString,
                DocumentId = x.DocumentId,
                Action = x.Action,
                User = x.UserId,
                DateUtc = x.DateUtc,
                OldStatus = x.OldStatus,
                NewStatus = x.NewStatus,
                Reason = x.Reason
            }).ToList();

            return new DocumentAuditPagedResult
            {
                Items = dtos,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<DocumentIntegrityResultDto> GetUnifiedIntegrityAsync(
            string documentId,
            CancellationToken cancellationToken = default)
        {
            var doc = await GetUnifiedByIdAsync(documentId, "SYSTEM", true, cancellationToken);
            if (doc == null)
            {
                return new DocumentIntegrityResultDto
                {
                    DocumentId = documentId,
                    Exists = false,
                    Status = "NOT_FOUND",
                    CheckedAtUtc = DateTime.UtcNow
                };
            }

            bool fileExists = false;
            long fileSize = 0;
            bool hashMatches = false;
            bool hashAvailable = false;

            string relativePath = null;
            if (doc.Source == "LEGACY")
            {
                var parts = documentId.Split('|');
                var moduleStr = parts[1];
                var entityId = parts[2];
                var code = parts[3];
                Enum.TryParse(moduleStr, true, out DocumentModule module);

                if (module == DocumentModule.BRANCHEMENT)
                {
                    var bId = ObjectId.Parse(entityId);
                    var b = await _repository.branchements.Find(x => x.Id == bId).FirstOrDefaultAsync(cancellationToken);
                    var bdoc = b?.ListDocument?.FirstOrDefault(d => d.Code == code);
                    if (bdoc != null) relativePath = bdoc.FilePath.Replace("/uploads/", "").TrimStart('/');
                }
                else if (module == DocumentModule.COMMUNICATION)
                {
                    var mId = ObjectId.Parse(entityId);
                    var msg = await _repository.communicationMessages.Find(x => x.Id == mId).FirstOrDefaultAsync(cancellationToken);
                    var att = msg?.Attachments?.FirstOrDefault(a => a.Id == code);
                    if (att != null) relativePath = $"ONAS_PORTAIL/COMMUNICATIONS/{msg.ThreadId}/{att.StoredFileName}";
                }
                else
                {
                    var pId = ObjectId.Parse(entityId);
                    var pay = await _repository.paymentTransactions.Find(x => x.Id == pId).FirstOrDefaultAsync(cancellationToken);
                    ObjetMetier.Branchement.BranchementDocument bdoc = null;
                    if (pay != null)
                    {
                        if (pay.ProofDocument != null && pay.ProofDocument.Code == code && pay.ProofDocument.IsUploaded) bdoc = pay.ProofDocument;
                        else bdoc = pay.CommitmentDocument;
                    }
                    if (bdoc != null) relativePath = bdoc.FilePath.Replace("/uploads/", "").TrimStart('/');
                }
            }
            else
            {
                var docId = ObjectId.Parse(documentId);
                var cdoc = await _repository.documents.Find(x => x.Id == docId).FirstOrDefaultAsync(cancellationToken);
                if (cdoc != null) relativePath = cdoc.StoragePath;
            }

            if (!string.IsNullOrEmpty(relativePath))
            {
                fileExists = await _storage.ExistsAsync(relativePath, cancellationToken);
                if (fileExists)
                {
                    try
                    {
                        using (var stream = await _storage.OpenReadAsync(relativePath, cancellationToken))
                        {
                            fileSize = stream.Length;

                            if (doc.Source == "CENTRAL")
                            {
                                var docId = ObjectId.Parse(documentId);
                                var cdoc = await _repository.documents.Find(x => x.Id == docId).FirstOrDefaultAsync(cancellationToken);
                                if (cdoc != null && !string.IsNullOrEmpty(cdoc.Sha256))
                                {
                                    hashAvailable = true;
                                    using (var sha256 = SHA256.Create())
                                    {
                                        var hashBytes = sha256.ComputeHash(stream);
                                        var currentHash = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
                                        hashMatches = currentHash == cdoc.Sha256;
                                    }
                                }
                            }
                        }
                    }
                    catch
                    {
                        fileExists = false;
                    }
                }
            }

            if (doc.Source == "CENTRAL")
            {
                var docId = ObjectId.Parse(documentId);
                var cdoc = await _repository.documents.Find(x => x.Id == docId).FirstOrDefaultAsync(cancellationToken);
                if (cdoc != null)
                {
                    var newStatus = fileExists ? cdoc.Status : DocumentStatus.FILE_MISSING;
                    if (newStatus == DocumentStatus.FILE_MISSING && cdoc.Status != DocumentStatus.FILE_MISSING)
                    {
                        await UpdateStatusAsync(cdoc, DocumentStatus.FILE_MISSING, cancellationToken);
                    }
                }
            }

            // Log audit
            var audit = new DocumentAudit
            {
                Id = ObjectId.GenerateNewId(),
                DocumentId = documentId,
                Action = "INTEGRITY_CHECK",
                UserId = "SYSTEM",
                DateUtc = DateTime.UtcNow,
                OldStatus = doc.Status.ToString(),
                NewStatus = fileExists ? doc.Status.ToString() : "FILE_MISSING",
                Reason = $"Vérification d'intégrité manuelle : Exists={fileExists}, SizeMatches={fileSize == doc.Size}, HashMatches={hashMatches}."
            };
            await _repository.documentAudits.InsertOneAsync(audit, null, cancellationToken);

            return new DocumentIntegrityResultDto
            {
                DocumentId = documentId,
                Exists = fileExists,
                Status = fileExists ? doc.Status.ToString() : "FILE_MISSING",
                SizeMatches = (fileSize == doc.Size),
                HashAvailable = hashAvailable,
                HashMatches = hashMatches,
                CheckedAtUtc = DateTime.UtcNow
            };
        }

        public async Task<DocumentIntegritySummaryDto> GetIntegritySummaryAsync(CancellationToken cancellationToken = default)
        {
            var active = (int)await _repository.documents.CountDocumentsAsync(x => x.Status == DocumentStatus.ACTIVE && !x.IsDeleted, null, cancellationToken);
            var archived = (int)await _repository.documents.CountDocumentsAsync(x => x.Status == DocumentStatus.ARCHIVED && !x.IsDeleted, null, cancellationToken);
            var softDeleted = (int)await _repository.documents.CountDocumentsAsync(x => x.Status == DocumentStatus.SOFT_DELETED || x.IsDeleted, null, cancellationToken);
            var missing = (int)await _repository.documents.CountDocumentsAsync(x => x.Status == DocumentStatus.FILE_MISSING, null, cancellationToken);

            int legacyCount = 0;
            var branchements = await _repository.branchements.Find(x => true).ToListAsync(cancellationToken);
            foreach (var b in branchements)
            {
                if (b.ListDocument != null) legacyCount += b.ListDocument.Count(d => d.IsUploaded);
            }

            var threads = await _repository.communicationThreads.Find(x => true).ToListAsync(cancellationToken);
            foreach (var t in threads)
            {
                var messages = await _repository.communicationMessages.Find(m => m.ThreadId == t.Id).ToListAsync(cancellationToken);
                foreach (var m in messages)
                {
                    if (m.Attachments != null) legacyCount += m.Attachments.Count;
                }
            }

            var payments = await _repository.paymentTransactions.Find(x => true).ToListAsync(cancellationToken);
            foreach (var p in payments)
            {
                if (p.ProofDocument != null && p.ProofDocument.IsUploaded) legacyCount++;
                if (p.CommitmentDocument != null && p.CommitmentDocument.IsUploaded) legacyCount++;
            }

            return new DocumentIntegritySummaryDto
            {
                TotalDocuments = active + archived + softDeleted + missing + legacyCount,
                Active = active,
                Archived = archived,
                SoftDeleted = softDeleted,
                MissingFiles = missing + (_scanStatus == IntegrityScanStatus.COMPLETED ? _scanMissingCount - missing : 0),
                OrphanFiles = _scanOrphanCount,
                LastCheckUtc = _scanCompletedAtUtc
            };
        }

        public Task<bool> StartIntegrityScanAsync(CancellationToken cancellationToken = default)
        {
            lock (_scanLock)
            {
                if (_scanStatus == IntegrityScanStatus.RUNNING)
                {
                    return Task.FromResult(false);
                }
                _scanStatus = IntegrityScanStatus.RUNNING;
                _scanStartedAtUtc = DateTime.UtcNow;
                _scanCheckedDocuments = 0;
                _scanActiveCount = 0;
                _scanArchivedCount = 0;
                _scanSoftDeletedCount = 0;
                _scanMissingCount = 0;
                _scanOrphanCount = 0;
            }

            _ = Task.Run(async () =>
            {
                try
                {
                    var ct = CancellationToken.None;

                    // 1. Scan Central
                    var centralDocs = await _repository.documents.Find(x => true).ToListAsync(ct);
                    var knownPhysicalPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    foreach (var doc in centralDocs)
                    {
                        lock (_scanLock) { _scanCheckedDocuments++; }
                        if (doc.IsDeleted || doc.Status == DocumentStatus.SOFT_DELETED)
                        {
                            lock (_scanLock) { _scanSoftDeletedCount++; }
                        }
                        else if (doc.Status == DocumentStatus.ARCHIVED)
                        {
                            lock (_scanLock) { _scanArchivedCount++; }
                        }
                        else
                        {
                            lock (_scanLock) { _scanActiveCount++; }
                        }

                        bool exists = await _storage.ExistsAsync(doc.StoragePath, ct);
                        if (!exists)
                        {
                            lock (_scanLock) { _scanMissingCount++; }
                            if (doc.Status != DocumentStatus.FILE_MISSING)
                            {
                                await UpdateStatusAsync(doc, DocumentStatus.FILE_MISSING, ct);
                            }
                        }
                        else
                        {
                            knownPhysicalPaths.Add(doc.StoragePath);
                        }
                    }

                    // 2. Scan Legacy
                    var branchements = await _repository.branchements.Find(x => true).ToListAsync(ct);
                    foreach (var b in branchements)
                    {
                        if (b.ListDocument != null)
                        {
                            foreach (var d in b.ListDocument.Where(x => x.IsUploaded))
                            {
                                lock (_scanLock) { _scanCheckedDocuments++; }
                                var path = d.FilePath.Replace("/uploads/", "").TrimStart('/');
                                bool exists = await _storage.ExistsAsync(path, ct);
                                if (!exists) lock (_scanLock) { _scanMissingCount++; }
                                else knownPhysicalPaths.Add(path);
                            }
                        }
                    }

                    var threads = await _repository.communicationThreads.Find(x => true).ToListAsync(ct);
                    foreach (var t in threads)
                    {
                        var messages = await _repository.communicationMessages.Find(m => m.ThreadId == t.Id).ToListAsync(ct);
                        foreach (var m in messages)
                        {
                            if (m.Attachments != null)
                            {
                                foreach (var a in m.Attachments)
                                {
                                    lock (_scanLock) { _scanCheckedDocuments++; }
                                    var path = $"ONAS_PORTAIL/COMMUNICATIONS/{t.Id}/{a.StoredFileName}";
                                    bool exists = await _storage.ExistsAsync(path, ct);
                                    if (!exists) lock (_scanLock) { _scanMissingCount++; }
                                    else knownPhysicalPaths.Add(path);
                                }
                            }
                        }
                    }

                    var payments = await _repository.paymentTransactions.Find(x => true).ToListAsync(ct);
                    foreach (var p in payments)
                    {
                        if (p.ProofDocument != null && p.ProofDocument.IsUploaded)
                        {
                            lock (_scanLock) { _scanCheckedDocuments++; }
                            var path = p.ProofDocument.FilePath.Replace("/uploads/", "").TrimStart('/');
                            bool exists = await _storage.ExistsAsync(path, ct);
                            if (!exists) lock (_scanLock) { _scanMissingCount++; }
                            else knownPhysicalPaths.Add(path);
                        }
                        if (p.CommitmentDocument != null && p.CommitmentDocument.IsUploaded)
                        {
                            lock (_scanLock) { _scanCheckedDocuments++; }
                            var path = p.CommitmentDocument.FilePath.Replace("/uploads/", "").TrimStart('/');
                            bool exists = await _storage.ExistsAsync(path, ct);
                            if (!exists) lock (_scanLock) { _scanMissingCount++; }
                            else knownPhysicalPaths.Add(path);
                        }
                    }

                    // 3. Scan Orphans
                    var rootPath = _settings.RootPath;
                    if (Directory.Exists(rootPath))
                    {
                        var files = Directory.GetFiles(rootPath, "*", SearchOption.AllDirectories);
                        var normalizedRoot = Path.GetFullPath(rootPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                        foreach (var file in files)
                        {
                            var cleanFile = Path.GetFullPath(file);
                            if (cleanFile.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
                            {
                                var relative = cleanFile.Substring(normalizedRoot.Length).Replace('\\', '/');
                                if (!knownPhysicalPaths.Contains(relative))
                                {
                                    lock (_scanLock) { _scanOrphanCount++; }
                                }
                            }
                        }
                    }

                    lock (_scanLock)
                    {
                        _scanStatus = IntegrityScanStatus.COMPLETED;
                        _scanCompletedAtUtc = DateTime.UtcNow;
                    }
                }
                catch
                {
                    lock (_scanLock)
                    {
                        _scanStatus = IntegrityScanStatus.FAILED;
                        _scanCompletedAtUtc = DateTime.UtcNow;
                    }
                }
            });

            return Task.FromResult(true);
        }

        public Task<DocumentIntegrityScanStatusDto> GetIntegrityScanStatusAsync(CancellationToken cancellationToken = default)
        {
            lock (_scanLock)
            {
                return Task.FromResult(new DocumentIntegrityScanStatusDto
                {
                    Status = _scanStatus.ToString(),
                    StartedAtUtc = _scanStartedAtUtc,
                    CompletedAtUtc = _scanCompletedAtUtc,
                    CheckedDocuments = _scanCheckedDocuments
                });
            }
        }

        private DocumentDto MapToDto(ObjetMetier.Document.Document doc)
        {
            if (doc == null) return null;
            return new DocumentDto
            {
                Id = doc.IdString,
                OriginalFileName = doc.OriginalFileName,
                StoredFileName = doc.StoredFileName,
                Extension = doc.Extension,
                MimeType = doc.MimeType,
                Size = doc.Size,
                Module = doc.Module,
                EntityType = doc.EntityType,
                EntityId = doc.EntityId,
                NumeroDossier = doc.NumeroDossier,
                CitizenId = doc.CitizenId,
                DocumentType = doc.DocumentType,
                UploadedBy = doc.UploadedBy,
                UploadedAtUtc = doc.UploadedAtUtc,
                Status = doc.Status,
                ValidationStatus = doc.ValidationStatus,
                Sha256 = doc.Sha256,
                IsDeleted = doc.IsDeleted,
                DeletedAtUtc = doc.DeletedAtUtc
            };
        }
    }

    public enum IntegrityScanStatus
    {
        IDLE,
        RUNNING,
        COMPLETED,
        FAILED
    }
}
