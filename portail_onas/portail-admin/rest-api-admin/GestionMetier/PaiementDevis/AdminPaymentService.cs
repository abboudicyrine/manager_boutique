using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier.PaiementDevis;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;
using ObjetMetier.Branchement;
using ObjetMetier.PaiementDevis;
using BranchementEntity = ObjetMetier.Branchement.Branchement;

namespace GestionMetier.PaiementDevis
{
    public class AdminPaymentService : IAdminPaymentService
    {
        private readonly MongoRepository _repository;
        private readonly ILogger<AdminPaymentService> _logger;
        private readonly string _uploadRootPath;

        public AdminPaymentService(
            MongoRepository repository,
            IOptions<Settings> settings,
            ILogger<AdminPaymentService> logger)
        {
            _repository = repository;
            _logger = logger;
            _uploadRootPath = settings?.Value?.UploadRootPath;

            if (string.IsNullOrWhiteSpace(_uploadRootPath))
            {
                throw new InvalidOperationException("UploadRootPath configuration is missing.");
            }
        }

        public async Task<AdminPaymentSearchResultDto> SearchPaymentsAsync(
            AdminPaymentSearchRequestDto criteria,
            CancellationToken cancellationToken = default)
        {
            var filterBuilder = Builders<PaymentTransaction>.Filter;
            var filter = filterBuilder.Empty;

            if (criteria != null)
            {
                if (!string.IsNullOrWhiteSpace(criteria.ReferenceDemande))
                {
                    var refClean = criteria.ReferenceDemande.Trim();
                    filter &= filterBuilder.Regex(x => x.NumeroDemande, new BsonRegularExpression(refClean, "i"));
                }

                if (criteria.DateFrom.HasValue)
                {
                    filter &= filterBuilder.Gte(x => x.CreatedAtUtc, criteria.DateFrom.Value.ToUniversalTime());
                }

                if (criteria.DateTo.HasValue)
                {
                    // Include up to end of the selected day
                    var endOfDay = criteria.DateTo.Value.Date.AddDays(1).AddTicks(-1).ToUniversalTime();
                    filter &= filterBuilder.Lte(x => x.CreatedAtUtc, endOfDay);
                }

                if (!string.IsNullOrWhiteSpace(criteria.PaymentMethod))
                {
                    if (Enum.TryParse<PaymentMethod>(criteria.PaymentMethod.Trim(), true, out var method))
                    {
                        filter &= filterBuilder.Eq(x => x.PaymentMethod, method);
                    }
                }

                if (!string.IsNullOrWhiteSpace(criteria.Status))
                {
                    if (Enum.TryParse<PaymentStatus>(criteria.Status.Trim(), true, out var status))
                    {
                        filter &= filterBuilder.Eq(x => x.Status, status);
                    }
                }

                if (criteria.IsProcessedByAdmin.HasValue)
                {
                    filter &= filterBuilder.Eq(x => x.IsProcessedByAdmin, criteria.IsProcessedByAdmin.Value);
                }
            }

            int page = criteria?.Page > 0 ? criteria.Page : 1;
            int pageSize = criteria?.PageSize > 0 ? Math.Min(criteria.PageSize, 100) : 10;

            long totalCount = await _repository.paymentTransactions.CountDocumentsAsync(filter, null, cancellationToken);

            var transactions = await _repository.paymentTransactions
                .Find(filter)
                .SortByDescending(x => x.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Limit(pageSize)
                .ToListAsync(cancellationToken);

            var items = transactions.Select(t => new AdminPaymentSummaryDto
            {
                Id = t.IdString ?? t.Id.ToString(),
                DemandeId = t.DemandeId,
                NumeroDemande = t.NumeroDemande,
                CitizenLogin = t.UserLogin,
                SicPrestationNumber = t.SicPrestationNumber,
                QuoteId = t.QuoteId,
                QuoteType = t.QuoteType.ToString(),
                QuoteAmount = t.QuoteAmount,
                Currency = t.Currency ?? "TND",
                PaymentMethod = t.PaymentMethod.ToString(),
                Status = t.Status.ToString(),
                IsProcessedByAdmin = t.IsProcessedByAdmin,
                ProcessedAtUtc = t.ProcessedAtUtc,
                ProcessedByAdminLogin = t.ProcessedByAdminLogin,
                CreatedAtUtc = t.CreatedAtUtc,
                PaymentDate = t.PaymentDate,
                AuthorizationCode = t.AuthorizationCode,
                ExternalTransactionId = t.ExternalTransactionId,
                HasProofDocument = t.ProofDocument != null && !string.IsNullOrEmpty(t.ProofDocument.FilePath),
                HasCommitmentDocument = t.CommitmentDocument != null && !string.IsNullOrEmpty(t.CommitmentDocument.FilePath)
            }).ToList();

            return new AdminPaymentSearchResultDto
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<AdminPaymentDetailDto> GetPaymentDetailAsync(
            string id,
            CancellationToken cancellationToken = default)
        {
            if (!ObjectId.TryParse(id, out ObjectId objectId))
            {
                throw new ArgumentException("Identifiant de transaction invalide.");
            }

            var tx = await _repository.paymentTransactions
                .Find(x => x.Id == objectId)
                .FirstOrDefaultAsync(cancellationToken);

            if (tx == null)
            {
                throw new KeyNotFoundException("Transaction de paiement introuvable.");
            }

            string citizenName = null;
            if (ObjectId.TryParse(tx.DemandeId, out ObjectId demandeObjectId))
            {
                var demand = await _repository.branchements
                    .Find(b => b.Id == demandeObjectId)
                    .FirstOrDefaultAsync(cancellationToken);
                citizenName = demand?.Name;
            }

            return new AdminPaymentDetailDto
            {
                Id = tx.IdString ?? tx.Id.ToString(),
                DemandeId = tx.DemandeId,
                NumeroDemande = tx.NumeroDemande,
                CitizenLogin = tx.UserLogin,
                CitizenName = citizenName,
                SicPrestationNumber = tx.SicPrestationNumber,
                QuoteId = tx.QuoteId,
                QuoteType = tx.QuoteType.ToString(),
                QuoteAmount = tx.QuoteAmount,
                Currency = tx.Currency ?? "TND",
                PaymentMethod = tx.PaymentMethod.ToString(),
                Status = tx.Status.ToString(),
                ExternalTransactionId = tx.ExternalTransactionId,
                AuthorizationCode = tx.AuthorizationCode,
                CardMask = tx.CardMask,
                PaymentDate = tx.PaymentDate,
                CreatedAtUtc = tx.CreatedAtUtc,
                CompletedAtUtc = tx.CompletedAtUtc,
                IsProcessedByAdmin = tx.IsProcessedByAdmin,
                ProcessedAtUtc = tx.ProcessedAtUtc,
                ProcessedByAdminLogin = tx.ProcessedByAdminLogin,
                AdminProcessingNotes = tx.AdminProcessingNotes,
                HasProofDocument = tx.ProofDocument != null && !string.IsNullOrEmpty(tx.ProofDocument.FilePath),
                ProofDocumentFileName = tx.ProofDocument?.FileName,
                ProofDocumentSizeBytes = tx.ProofDocument?.Size,
                ProofDocumentMimeType = tx.ProofDocument?.MimeType,
                ProofDocumentDateCreation = tx.ProofDocument?.DateCreation,
                HasCommitmentDocument = tx.CommitmentDocument != null && !string.IsNullOrEmpty(tx.CommitmentDocument.FilePath),
                CommitmentDocumentFileName = tx.CommitmentDocument?.FileName,
                CommitmentDocumentSizeBytes = tx.CommitmentDocument?.Size,
                FacilitySimulation = tx.FacilitySimulationSnapshot
            };
        }

        public async Task<(Stream FileStream, string ContentType, string FileName)> GetPaymentProofDocumentAsync(
            string id,
            CancellationToken cancellationToken = default)
        {
            if (!ObjectId.TryParse(id, out ObjectId objectId))
            {
                throw new ArgumentException("Identifiant de transaction invalide.");
            }

            var tx = await _repository.paymentTransactions
                .Find(x => x.Id == objectId)
                .FirstOrDefaultAsync(cancellationToken);

            if (tx == null)
            {
                throw new KeyNotFoundException("Transaction introuvable.");
            }

            if (tx.ProofDocument == null || string.IsNullOrWhiteSpace(tx.ProofDocument.FilePath))
            {
                throw new FileNotFoundException("Aucun justificatif de paiement rattaché à cette transaction.");
            }

            var (fullPath, fileName) = ResolveSecurePath(tx.ProofDocument.FilePath, tx.ProofDocument.FileName);
            var mimeType = tx.ProofDocument.MimeType ?? ResolveMimeType(fileName);

            var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return (stream, mimeType, fileName);
        }

        public async Task<(Stream FileStream, string ContentType, string FileName)> GetPaymentCommitmentDocumentAsync(
            string id,
            CancellationToken cancellationToken = default)
        {
            if (!ObjectId.TryParse(id, out ObjectId objectId))
            {
                throw new ArgumentException("Identifiant de transaction invalide.");
            }

            var tx = await _repository.paymentTransactions
                .Find(x => x.Id == objectId)
                .FirstOrDefaultAsync(cancellationToken);

            if (tx == null)
            {
                throw new KeyNotFoundException("Transaction introuvable.");
            }

            if (tx.CommitmentDocument == null || string.IsNullOrWhiteSpace(tx.CommitmentDocument.FilePath))
            {
                throw new FileNotFoundException("Aucune lettre d'engagement rattachée à cette transaction.");
            }

            var (fullPath, fileName) = ResolveSecurePath(tx.CommitmentDocument.FilePath, tx.CommitmentDocument.FileName);
            var mimeType = tx.CommitmentDocument.MimeType ?? ResolveMimeType(fileName);

            var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return (stream, mimeType, fileName);
        }

        public async Task<(byte[] FileBytes, string ContentType, string FileName)> GenerateWebPaymentSlipPdfAsync(
            string id,
            CancellationToken cancellationToken = default)
        {
            if (!ObjectId.TryParse(id, out ObjectId objectId))
            {
                throw new ArgumentException("Identifiant de transaction invalide.");
            }

            var tx = await _repository.paymentTransactions
                .Find(x => x.Id == objectId)
                .FirstOrDefaultAsync(cancellationToken);

            if (tx == null)
            {
                throw new KeyNotFoundException("Transaction introuvable.");
            }

            string citizenName = null;
            if (ObjectId.TryParse(tx.DemandeId, out ObjectId demandeObjectId))
            {
                var demand = await _repository.branchements
                    .Find(b => b.Id == demandeObjectId)
                    .FirstOrDefaultAsync(cancellationToken);
                citizenName = demand?.Name;
            }

            var bytes = WebPaymentPdfGenerator.GenerateSlip(tx, citizenName);
            var fileName = $"Fiche_Paiement_{tx.NumeroDemande ?? "ONAS"}_{tx.ExternalTransactionId ?? tx.IdString}.pdf";

            return (bytes, "application/pdf", fileName);
        }

        public async Task<MarkPaymentProcessedResultDto> MarkProcessedAsync(
            string id,
            string adminLogin,
            string notes,
            CancellationToken cancellationToken = default)
        {
            if (!ObjectId.TryParse(id, out ObjectId objectId))
            {
                throw new ArgumentException("Identifiant de transaction invalide.");
            }

            var tx = await _repository.paymentTransactions
                .Find(x => x.Id == objectId)
                .FirstOrDefaultAsync(cancellationToken);

            if (tx == null)
            {
                throw new KeyNotFoundException("Transaction introuvable.");
            }

            // Idempotency: if already processed, return success without duplicate update
            if (tx.IsProcessedByAdmin)
            {
                return new MarkPaymentProcessedResultDto
                {
                    Success = true,
                    AlreadyProcessed = true,
                    Message = "Cette transaction a déjà été marquée comme traitée dans le SIC.",
                    TransactionId = tx.IdString ?? tx.Id.ToString(),
                    IsProcessedByAdmin = true,
                    ProcessedAtUtc = tx.ProcessedAtUtc,
                    ProcessedByAdminLogin = tx.ProcessedByAdminLogin
                };
            }

            // Preconditions for offline payment methods (CcpTransfer, BankTransfer)
            if (tx.PaymentMethod == PaymentMethod.CcpTransfer || tx.PaymentMethod == PaymentMethod.BankTransfer)
            {
                if (tx.Status != PaymentStatus.Succeeded)
                {
                    throw new InvalidOperationException($"Impossible de marquer cette transaction comme traitée : le statut financier actuel ({tx.Status}) ne permet pas cette opération.");
                }

                if (tx.ProofDocument == null || string.IsNullOrWhiteSpace(tx.ProofDocument.FilePath))
                {
                    throw new InvalidOperationException("Impossible de marquer cette transaction comme traitée : aucun justificatif de paiement valide n'est rattaché.");
                }
            }

            var now = DateTime.UtcNow;
            tx.IsProcessedByAdmin = true;
            tx.ProcessedAtUtc = now;
            tx.ProcessedByAdminLogin = adminLogin;
            if (!string.IsNullOrWhiteSpace(notes))
            {
                tx.AdminProcessingNotes = notes.Trim();
            }
            tx.UpdatedAtUtc = now;

            // Update MongoDB ONLY (0 Oracle writes, 0 SIC calls, 0 gateway calls)
            await _repository.paymentTransactions.ReplaceOneAsync(
                Builders<PaymentTransaction>.Filter.Eq(x => x.Id, tx.Id),
                tx,
                new ReplaceOptions(),
                cancellationToken);

            // Audit Trace
            try
            {
                var trace = new AdminTrace
                {
                    DateAction = now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Admin = adminLogin,
                    Domaine = "Paiement",
                    LibelleAction = "MarquerTraite",
                    Message = $"Transaction devis {tx.IdString} (Demande: {tx.NumeroDemande}, Montant: {tx.QuoteAmount:F3} {tx.Currency}, Mode: {tx.PaymentMethod}) déclarée traitée manuellement dans le SIC par l'agent {adminLogin}."
                };
                _repository.adminTraces.InsertOne(trace);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not insert AdminTrace for MarkProcessed");
            }

            // Demand history logging
            try
            {
                if (ObjectId.TryParse(tx.DemandeId, out ObjectId demandObjId))
                {
                    var demand = await _repository.branchements
                        .Find(b => b.Id == demandObjId)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (demand != null)
                    {
                        if (demand.Historique == null) demand.Historique = new List<BranchementHistoryEntry>();
                        demand.Historique.Add(new BranchementHistoryEntry
                        {
                            DateAction = now,
                            StatutPrecedent = demand.Etat,
                            StatutNouveau = demand.Etat,
                            OperatorLogin = adminLogin,
                            Action = BranchementWorkflowAction.PaymentCompleted,
                            Commentaire = $"Traitement administratif manuel dans le SIC déclaré par l'agent {adminLogin}."
                        });

                        await _repository.branchements.ReplaceOneAsync(
                            Builders<BranchementEntity>.Filter.Eq(b => b.Id, demand.Id),
                            demand,
                            new ReplaceOptions(),
                            cancellationToken);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not update demand Historique for MarkProcessed");
            }

            return new MarkPaymentProcessedResultDto
            {
                Success = true,
                AlreadyProcessed = false,
                Message = "La transaction a été marquée comme traitée dans le SIC avec succès.",
                TransactionId = tx.IdString ?? tx.Id.ToString(),
                IsProcessedByAdmin = true,
                ProcessedAtUtc = now,
                ProcessedByAdminLogin = adminLogin
            };
        }

        public async Task<FacilityPaymentAdminDto> GetFacilityPaymentByDemandeIdAsync(
            string demandeId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(demandeId))
            {
                throw new ArgumentException("Identifiant de demande requis.", nameof(demandeId));
            }

            var cleanId = demandeId.Trim();

            var filterBuilder = Builders<PaymentTransaction>.Filter;
            var filter = filterBuilder.And(
                filterBuilder.Or(
                    filterBuilder.Eq(x => x.DemandeId, cleanId),
                    filterBuilder.Eq(x => x.NumeroDemande, cleanId)
                ),
                filterBuilder.Eq(x => x.PaymentMethod, PaymentMethod.Facility)
            );

            var tx = await _repository.paymentTransactions
                .Find(filter)
                .SortByDescending(x => x.UpdatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            if (tx == null)
            {
                return null;
            }

            var snapshot = tx.FacilitySimulationSnapshot;
            if (snapshot == null)
            {
                _logger.LogWarning("Transaction de facilité {Id} pour la demande {DemandeId} trouvée sans FacilitySimulationSnapshot.", tx.IdString, cleanId);
                return null;
            }

            FacilityCommitmentDocumentAdminDto commitmentDocDto = null;
            if (tx.CommitmentDocument != null)
            {
                bool isAvailable = false;
                if (!string.IsNullOrWhiteSpace(tx.CommitmentDocument.FilePath))
                {
                    try
                    {
                        var (fullPath, _) = ResolveSecurePath(tx.CommitmentDocument.FilePath, tx.CommitmentDocument.FileName);
                        isAvailable = File.Exists(fullPath);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Fichier physique de la lettre d'engagement absent ou inaccessible pour la transaction {Id}, chemin: {Path}", tx.IdString, tx.CommitmentDocument.FilePath);
                        isAvailable = false;
                    }
                }

                DateTime? uploadedAt = null;
                if (!string.IsNullOrEmpty(tx.CommitmentDocument.DateCreation) &&
                    DateTime.TryParse(tx.CommitmentDocument.DateCreation, out var parsedDate))
                {
                    uploadedAt = parsedDate;
                }
                else
                {
                    uploadedAt = tx.UpdatedAtUtc;
                }

                commitmentDocDto = new FacilityCommitmentDocumentAdminDto
                {
                    Id = tx.CommitmentDocument.Code ?? "FACILITY_COMMITMENT_SIGNED",
                    FileName = tx.CommitmentDocument.FileName,
                    ContentType = tx.CommitmentDocument.MimeType ?? "application/pdf",
                    Size = tx.CommitmentDocument.Size,
                    UploadedAt = uploadedAt,
                    IsAvailable = isAvailable
                };
            }

            return new FacilityPaymentAdminDto
            {
                PaymentMethod = tx.PaymentMethod.ToString(),
                Status = tx.Status.ToString(),
                TotalAmount = snapshot.TotalAmount,
                FirstPaymentAmount = snapshot.FirstPaymentAmount,
                CreditAmount = snapshot.CreditAmount,
                CapitalAmount = snapshot.CapitalAmount,
                InterestAmount = snapshot.InterestAmount,
                InterestRate = snapshot.InterestRate,
                DurationYears = snapshot.DurationYears,
                InstallmentCount = snapshot.InstallmentCount,
                InstallmentAmount = snapshot.InstallmentAmount,
                ValidatedAt = tx.CompletedAtUtc ?? tx.UpdatedAtUtc,
                CommitmentDocument = commitmentDocDto
            };
        }

        public async Task<(Stream FileStream, string ContentType, string FileName)> GetFacilityCommitmentByDemandeIdAsync(
            string demandeId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(demandeId))
            {
                throw new ArgumentException("Identifiant de demande requis.", nameof(demandeId));
            }

            var cleanId = demandeId.Trim();

            BranchementEntity demand = null;
            if (ObjectId.TryParse(cleanId, out ObjectId objectId))
            {
                demand = await _repository.branchements.Find(b => b.Id == objectId).FirstOrDefaultAsync(cancellationToken);
            }
            if (demand == null)
            {
                demand = await _repository.branchements.Find(b => b.NumeroDemande == cleanId).FirstOrDefaultAsync(cancellationToken);
            }

            if (demand == null)
            {
                throw new KeyNotFoundException("Demande de branchement introuvable.");
            }

            var filterBuilder = Builders<PaymentTransaction>.Filter;
            var filter = filterBuilder.And(
                filterBuilder.Or(
                    filterBuilder.Eq(x => x.DemandeId, demand.IdString ?? demand.Id.ToString()),
                    filterBuilder.Eq(x => x.NumeroDemande, demand.NumeroDemande)
                ),
                filterBuilder.Eq(x => x.PaymentMethod, PaymentMethod.Facility)
            );

            var tx = await _repository.paymentTransactions
                .Find(filter)
                .SortByDescending(x => x.UpdatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            if (tx == null)
            {
                throw new KeyNotFoundException("Aucune transaction de facilité de paiement trouvée pour cette demande.");
            }

            if (tx.CommitmentDocument == null || string.IsNullOrWhiteSpace(tx.CommitmentDocument.FilePath))
            {
                throw new FileNotFoundException("Aucune lettre d'engagement rattachée à cette transaction.");
            }

            if (tx.CommitmentDocument.Code != "FACILITY_COMMITMENT_SIGNED")
            {
                throw new InvalidOperationException("Le document rattaché n'est pas une lettre d'engagement signée valide.");
            }

            try
            {
                var (fullPath, _) = ResolveSecurePath(tx.CommitmentDocument.FilePath, tx.CommitmentDocument.FileName);
                var mimeType = tx.CommitmentDocument.MimeType ?? ResolveMimeType(tx.CommitmentDocument.FileName);
                var safeFileName = !string.IsNullOrWhiteSpace(tx.CommitmentDocument.FileName)
                    ? Path.GetFileName(tx.CommitmentDocument.FileName)
                    : $"Engagement_Paiement_{demand.NumeroDemande}.pdf";

                var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                return (stream, mimeType, safeFileName);
            }
            catch (FileNotFoundException fnf)
            {
                _logger.LogWarning(fnf, "Fichier physique de la lettre d'engagement introuvable pour la demande {DemandeId}, chemin: {Path}", demand.NumeroDemande, tx.CommitmentDocument.FilePath);
                throw;
            }
        }

        private (string FullPath, string SafeFileName) ResolveSecurePath(string relativePath, string originalFileName)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                throw new ArgumentException("Chemin relatif non spécifié.");
            }

            // Reject directory traversal attempts
            if (relativePath.Contains("..") || relativePath.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                throw new UnauthorizedAccessException("Tentative d'accès non autorisée.");
            }

            var cleanRelative = relativePath.Trim().Replace('\\', '/');
            if (cleanRelative.StartsWith("/")) cleanRelative = cleanRelative.Substring(1);

            if (cleanRelative.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase))
            {
                cleanRelative = cleanRelative.Substring("uploads/".Length);
            }

            var fullPath = Path.GetFullPath(Path.Combine(_uploadRootPath, cleanRelative));
            var rootFullPath = Path.GetFullPath(_uploadRootPath);

            if (!fullPath.StartsWith(rootFullPath, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Tentative d'évasion du répertoire de stockage.");
            }

            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException("Le fichier physique est introuvable sur le serveur.");
            }

            var safeName = !string.IsNullOrWhiteSpace(originalFileName)
                ? Path.GetFileName(originalFileName)
                : Path.GetFileName(fullPath);

            return (fullPath, safeName);
        }

        private static string ResolveMimeType(string fileName)
        {
            var ext = Path.GetExtension(fileName)?.ToLowerInvariant();
            return ext switch
            {
                ".pdf" => "application/pdf",
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                _ => "application/octet-stream"
            };
        }
    }
}
