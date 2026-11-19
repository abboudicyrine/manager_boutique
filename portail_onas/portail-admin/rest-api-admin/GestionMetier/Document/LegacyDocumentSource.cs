using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier.Document;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;
using ObjetMetier.Document;

namespace GestionMetier.Document
{
    public class LegacyDocumentSource : ILegacyDocumentSource
    {
        private readonly MongoRepository _repository;
        private readonly IDocumentStorage _storage;

        public LegacyDocumentSource(MongoRepository repository, IDocumentStorage storage)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        public async Task<List<DocumentReadDto>> SearchLegacyDocumentsAsync(DocumentSearchRequest criteria, CancellationToken cancellationToken = default)
        {
            if (criteria == null) criteria = new DocumentSearchRequest();

            var list = new List<DocumentReadDto>();

            var selectedModule = string.IsNullOrWhiteSpace(criteria.Module) ? "ALL" : criteria.Module.ToUpperInvariant();

            // 1. Module BRANCHEMENT
            if (selectedModule == "ALL" || selectedModule == "BRANCHEMENT")
            {
                var builder = Builders<ObjetMetier.Branchement.Branchement>.Filter;
                var filter = builder.Empty;

                if (!string.IsNullOrWhiteSpace(criteria.CitizenId))
                {
                    filter &= builder.Eq(x => x.Usr, criteria.CitizenId);
                }
                if (!string.IsNullOrWhiteSpace(criteria.NumeroDossier))
                {
                    filter &= builder.Eq(x => x.NumeroDemande, criteria.NumeroDossier);
                }

                var branchements = await _repository.branchements.Find(filter).ToListAsync(cancellationToken);

                foreach (var b in branchements)
                {
                    if (b.ListDocument == null) continue;

                    foreach (var doc in b.ListDocument)
                    {
                        if (!doc.IsUploaded) continue;

                        // Appliquer les filtres
                        if (!string.IsNullOrWhiteSpace(criteria.DocumentType) && doc.Code != criteria.DocumentType) continue;

                        if (!string.IsNullOrWhiteSpace(criteria.Search))
                        {
                            var search = criteria.Search.ToLowerInvariant();
                            var match = (doc.FileName != null && doc.FileName.ToLowerInvariant().Contains(search)) ||
                                        (b.NumeroDemande != null && b.NumeroDemande.ToLowerInvariant().Contains(search)) ||
                                        (b.Usr != null && b.Usr.ToLowerInvariant().Contains(search)) ||
                                        (doc.Code != null && doc.Code.ToLowerInvariant().Contains(search));
                            if (!match) continue;
                        }

                        DateTime uploadedAt = ParseDate(doc.DateCreation, DateTime.UtcNow);
                        if (criteria.FromDate.HasValue && uploadedAt < criteria.FromDate.Value) continue;
                        if (criteria.ToDate.HasValue && uploadedAt > criteria.ToDate.Value) continue;

                        // Vérifier existence physique
                        var storagePath = NormalizePath(doc.FilePath);
                        bool physicalExists = !string.IsNullOrEmpty(storagePath) && await _storage.ExistsAsync(storagePath, cancellationToken);
                        var status = physicalExists ? DocumentStatus.ACTIVE : DocumentStatus.FILE_MISSING;

                        if (!string.IsNullOrWhiteSpace(criteria.Status) && status.ToString() != criteria.Status.ToUpperInvariant()) continue;

                        var ext = Path.GetExtension(doc.FileName ?? "").ToLowerInvariant();

                        list.Add(new DocumentReadDto
                        {
                            Id = $"LEGACY|BRANCHEMENT|{b.Id.ToString()}|{doc.Code}",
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
                            UploadedAtUtc = uploadedAt,
                            Status = status,
                            CanPreview = ext == ".pdf" || ext == ".png" || ext == ".jpg" || ext == ".jpeg",
                            CanDownload = true
                        });
                    }
                }
            }

            // 2. Module COMMUNICATION
            if (selectedModule == "ALL" || selectedModule == "COMMUNICATION")
            {
                // Trouver les threads correspondants pour filtrer par dossier ou citoyen
                var threadBuilder = Builders<ObjetMetier.Communication.CommunicationThread>.Filter;
                var threadFilter = threadBuilder.Empty;

                if (!string.IsNullOrWhiteSpace(criteria.CitizenId))
                {
                    threadFilter &= threadBuilder.Eq(x => x.CitizenLogin, criteria.CitizenId);
                }
                if (!string.IsNullOrWhiteSpace(criteria.NumeroDossier))
                {
                    threadFilter &= threadBuilder.Eq(x => x.TargetReference, criteria.NumeroDossier);
                }

                var threads = await _repository.communicationThreads.Find(threadFilter).ToListAsync(cancellationToken);
                var threadsMap = threads.ToDictionary(t => t.Id, t => t);
                var threadIds = threads.Select(t => t.Id).ToList();

                var msgBuilder = Builders<ObjetMetier.Communication.CommunicationMessage>.Filter;
                var msgFilter = msgBuilder.In(x => x.ThreadId, threadIds);
                var messages = await _repository.communicationMessages.Find(msgFilter).ToListAsync(cancellationToken);

                foreach (var msg in messages)
                {
                    if (msg.Attachments == null || msg.Attachments.Count == 0) continue;
                    if (!threadsMap.TryGetValue(msg.ThreadId, out var thread)) continue;

                    foreach (var att in msg.Attachments)
                    {
                        // Appliquer les filtres
                        if (!string.IsNullOrWhiteSpace(criteria.DocumentType) && criteria.DocumentType != "ATTACHMENT") continue;

                        if (!string.IsNullOrWhiteSpace(criteria.Search))
                        {
                            var search = criteria.Search.ToLowerInvariant();
                            var match = (att.FileName != null && att.FileName.ToLowerInvariant().Contains(search)) ||
                                        (thread.TargetReference != null && thread.TargetReference.ToLowerInvariant().Contains(search)) ||
                                        (thread.CitizenLogin != null && thread.CitizenLogin.ToLowerInvariant().Contains(search));
                            if (!match) continue;
                        }

                        DateTime uploadedAt = att.CreatedAtUtc;
                        if (criteria.FromDate.HasValue && uploadedAt < criteria.FromDate.Value) continue;
                        if (criteria.ToDate.HasValue && uploadedAt > criteria.ToDate.Value) continue;

                        // Vérifier existence physique
                        var storagePath = $"ONAS_PORTAIL/COMMUNICATIONS/{thread.Id}/{att.StoredFileName}";
                        bool physicalExists = await _storage.ExistsAsync(storagePath, cancellationToken);
                        var status = physicalExists ? DocumentStatus.ACTIVE : DocumentStatus.FILE_MISSING;

                        if (!string.IsNullOrWhiteSpace(criteria.Status) && status.ToString() != criteria.Status.ToUpperInvariant()) continue;

                        var ext = Path.GetExtension(att.FileName ?? "").ToLowerInvariant();

                        list.Add(new DocumentReadDto
                        {
                            Id = $"LEGACY|COMMUNICATION|{msg.Id.ToString()}|{att.Id}",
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
                            UploadedAtUtc = uploadedAt,
                            Status = status,
                            CanPreview = ext == ".pdf" || ext == ".png" || ext == ".jpg" || ext == ".jpeg",
                            CanDownload = true
                        });
                    }
                }
            }

            // 3. Module PAIEMENT
            if (selectedModule == "ALL" || selectedModule == "PAIEMENT")
            {
                var payBuilder = Builders<ObjetMetier.PaiementDevis.PaymentTransaction>.Filter;
                var payFilter = payBuilder.Empty;

                if (!string.IsNullOrWhiteSpace(criteria.CitizenId))
                {
                    payFilter &= payBuilder.Eq(x => x.UserLogin, criteria.CitizenId);
                }
                if (!string.IsNullOrWhiteSpace(criteria.NumeroDossier))
                {
                    payFilter &= payBuilder.Eq(x => x.NumeroDemande, criteria.NumeroDossier);
                }

                var payments = await _repository.paymentTransactions.Find(payFilter).ToListAsync(cancellationToken);

                foreach (var pay in payments)
                {
                    var docs = new List<ObjetMetier.Branchement.BranchementDocument>();
                    if (pay.ProofDocument != null && pay.ProofDocument.IsUploaded) docs.Add(pay.ProofDocument);
                    if (pay.CommitmentDocument != null && pay.CommitmentDocument.IsUploaded) docs.Add(pay.CommitmentDocument);

                    foreach (var doc in docs)
                    {
                        // Appliquer les filtres
                        if (!string.IsNullOrWhiteSpace(criteria.DocumentType) && doc.Code != criteria.DocumentType) continue;

                        if (!string.IsNullOrWhiteSpace(criteria.Search))
                        {
                            var search = criteria.Search.ToLowerInvariant();
                            var match = (doc.FileName != null && doc.FileName.ToLowerInvariant().Contains(search)) ||
                                        (pay.NumeroDemande != null && pay.NumeroDemande.ToLowerInvariant().Contains(search)) ||
                                        (pay.UserLogin != null && pay.UserLogin.ToLowerInvariant().Contains(search)) ||
                                        (doc.Code != null && doc.Code.ToLowerInvariant().Contains(search));
                            if (!match) continue;
                        }

                        DateTime uploadedAt = pay.CreatedAtUtc;
                        if (criteria.FromDate.HasValue && uploadedAt < criteria.FromDate.Value) continue;
                        if (criteria.ToDate.HasValue && uploadedAt > criteria.ToDate.Value) continue;

                        // Vérifier existence physique
                        var storagePath = NormalizePath(doc.FilePath);
                        bool physicalExists = !string.IsNullOrEmpty(storagePath) && await _storage.ExistsAsync(storagePath, cancellationToken);
                        var status = physicalExists ? DocumentStatus.ACTIVE : DocumentStatus.FILE_MISSING;

                        if (!string.IsNullOrWhiteSpace(criteria.Status) && status.ToString() != criteria.Status.ToUpperInvariant()) continue;

                        var ext = Path.GetExtension(doc.FileName ?? "").ToLowerInvariant();

                        list.Add(new DocumentReadDto
                        {
                            Id = $"LEGACY|PAIEMENT|{pay.Id.ToString()}|{doc.Code}",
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
                            UploadedAtUtc = uploadedAt,
                            Status = status,
                            CanPreview = ext == ".pdf" || ext == ".png" || ext == ".jpg" || ext == ".jpeg",
                            CanDownload = true
                        });
                    }
                }
            }

            return list;
        }

        private string NormalizePath(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath)) return null;
            return filePath.Replace("/uploads/", "").TrimStart('/');
        }

        private DateTime ParseDate(string dateStr, DateTime defaultDate)
        {
            if (string.IsNullOrWhiteSpace(dateStr)) return defaultDate;
            if (DateTime.TryParseExact(dateStr, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out DateTime parsed))
            {
                return parsed.ToUniversalTime();
            }
            if (DateTime.TryParse(dateStr, out DateTime parsed2))
            {
                return parsed2.ToUniversalTime();
            }
            return defaultDate;
        }
    }
}
