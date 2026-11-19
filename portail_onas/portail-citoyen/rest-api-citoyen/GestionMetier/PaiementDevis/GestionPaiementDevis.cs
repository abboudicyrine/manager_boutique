using ObjetMetier.Branchement;
using ObjetMetier.Notifications;
using ObjetMetier.Communication;
using ObjetMetier.PaiementDevis;
using IGestionMetier.PaiementDevis;
using IGestionMetier.Branchement;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;

namespace GestionMetier.PaiementDevis
{
    using Branchement = ObjetMetier.Branchement.Branchement;
    public class GestionPaiementDevis : IPaiementDevisService
    {
        private readonly MongoRepository _repository;
        private readonly ISicQuoteProvider _sicQuoteProvider;
        private readonly IClickToPayGateway _clickToPayGateway;
        private readonly Settings _settings;
        private readonly ILogger<GestionPaiementDevis> _logger;
        private readonly INuxeoDocumentClient _nuxeoDocumentClient;
        private readonly IGestionBranchementNotification _notificationService;
        private readonly IGestionGmfFacilitePaiement _gmfFacilitePaiement;

        public GestionPaiementDevis(
            MongoRepository repository,
            ISicQuoteProvider sicQuoteProvider,
            IClickToPayGateway clickToPayGateway,
            IOptions<Settings> settings,
            ILogger<GestionPaiementDevis> logger,
            INuxeoDocumentClient nuxeoDocumentClient = null,
            IGestionBranchementNotification notificationService = null,
            IGestionGmfFacilitePaiement gmfFacilitePaiement = null)
        {
            _repository = repository;
            _sicQuoteProvider = sicQuoteProvider;
            _clickToPayGateway = clickToPayGateway;
            _settings = settings?.Value;
            _logger = logger;
            _nuxeoDocumentClient = nuxeoDocumentClient;
            _notificationService = notificationService;
            _gmfFacilitePaiement = gmfFacilitePaiement;
            SeedFacilitySettingsIfNeeded();
        }

        private void SeedFacilitySettingsIfNeeded()
        {
            try
            {
                var count = _repository.paymentFacilitySettings.CountDocuments(new BsonDocument());
                if (count == 0)
                {
                    var defaultSettings = new PaymentFacilitySettings
                    {
                        InterestRate = 0.05m, // 5% linear interest rate
                        MinimumFirstPaymentAmount = 400.000m,
                        MinimumFirstPaymentPercentage = 10.0m, // 10% minimum
                        MinimumDurationYears = 2,
                        MaximumDurationYears = 5,
                        InstallmentsPerYear = 4, // Quarterly
                        IsEnabled = true,
                        UpdatedAtUtc = DateTime.UtcNow,
                        UpdatedBy = "SYSTEM"
                    };
                    _repository.paymentFacilitySettings.InsertOne(defaultSettings);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to seed default payment facility settings.");
            }
        }

        public async Task<PaymentQuoteContextDto> GetQuoteContextAsync(
            string demandeId,
            string username,
            CancellationToken cancellationToken = default)
        {
            if (!ObjectId.TryParse(demandeId, out ObjectId objectId))
            {
                throw new ArgumentException("Identifiant de demande invalide.", nameof(demandeId));
            }

            var demand = await _repository.branchements.Find(x => x.Id == objectId && x.Usr == username).FirstOrDefaultAsync(cancellationToken);
            if (demand == null)
            {
                throw new KeyNotFoundException("Demande de branchement introuvable ou non autorisée.");
            }

            // Precondition (Section 2): Devis page is only functionally available when demand status corresponds to "Devis généré"
            // Real status mapping: Etat == "3" (Validee) or "10" (PaiementConfirme)
            bool isEligibleStatus = demand.Etat == BranchementEtats.Validee || demand.Etat == BranchementEtats.PaiementConfirme;

            var prestationNumber = demand.NumeroPrestationSic;

            string districtLabel = demand.CodeArrondissement;
            string directionRegionaleLabel = null;

            if (!string.IsNullOrEmpty(demand.CodeArrondissement))
            {
                try
                {
                    var arr = await _repository.codeArrondissements
                        .Find(x => x.CodeArrondissementValue == demand.CodeArrondissement && x.IsActive)
                        .FirstOrDefaultAsync(cancellationToken);
                    if (arr != null)
                    {
                        districtLabel = !string.IsNullOrEmpty(arr.LibelleArrondissementAr) 
                            ? arr.LibelleArrondissementAr 
                            : (!string.IsNullOrEmpty(arr.LibelleArrondissementFr) ? arr.LibelleArrondissementFr : demand.CodeArrondissement);
                        directionRegionaleLabel = !string.IsNullOrEmpty(arr.Gouvernorat) ? $"الإدارة الجهوية بـ{arr.Gouvernorat}" : null;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to resolve CodeArrondissement details for {Code}", demand.CodeArrondissement);
                }
            }

            string ownerFullName = !string.IsNullOrWhiteSpace(demand.Proprietaire)
                ? demand.Proprietaire.Trim()
                : (!string.IsNullOrWhiteSpace(demand.Name) 
                    ? demand.Name.Trim() 
                    : $"{demand.FName} {demand.LName}".Trim());

            string fullPropertyAddress = demand.Adress;
            if (!string.IsNullOrWhiteSpace(demand.CodePostal) && !string.IsNullOrWhiteSpace(fullPropertyAddress) && !fullPropertyAddress.Contains(demand.CodePostal))
            {
                fullPropertyAddress = $"{fullPropertyAddress} {demand.CodePostal}".Trim();
            }

            var context = new PaymentQuoteContextDto
            {
                DemandeId = demand.IdString,
                NumeroDemande = demand.NumeroDemande,
                Nature = demand.Nature,
                Categorie = demand.Categorie,
                CurrentStatus = demand.Etat,
                CustomerCategory = demand.Categorie,
                SonedeIndividual = false,
                FacilityEligible = false,
                OfficeValidated = false,
                Expired = false,
                OwnerName = ownerFullName,
                OwnerFirstName = demand.FName,
                OwnerLastName = demand.LName,
                OwnerCin = demand.NumPieceIdentite,
                PropertyAddress = fullPropertyAddress,
                OwnerAddress = fullPropertyAddress,
                SonedeReference = !string.IsNullOrEmpty(demand.ReferenceSonede) ? demand.ReferenceSonede : demand.Contrat,
                DateDemande = demand.DateCreation,
                District = districtLabel,
                DirectionRegionale = directionRegionaleLabel
            };

            if (!isEligibleStatus)
            {
                context.QuoteStatus = "NOT_ELIGIBLE";
                return context;
            }

            bool isLegacyPaid = demand.Etat == BranchementEtats.PaiementConfirme || demand.StatutPaiement == BranchementPaymentStatuses.Paye;
            bool isVoirieBlocking = !isLegacyPaid && !string.IsNullOrEmpty(demand.StatutVoirie)
                && demand.StatutVoirie != VoirieStatuses.NonRequise
                && demand.StatutVoirie != VoirieStatuses.Validee;

            if (isVoirieBlocking)
            {
                context.QuoteStatus = "AWAITING_ROAD_AUTHORIZATION";
                return context;
            }

            if (string.IsNullOrEmpty(prestationNumber))
            {
                // No quotes generated yet by admin / SIC
                context.QuoteStatus = "AWAITING_ADMIN_VALIDATION";
                return context;
            }

            List<SicQuoteContextResult> sicQuotes = null;
            try
            {
                sicQuotes = await _sicQuoteProvider.GetQuotesByBranchementAsync(demand.Id, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to retrieve quotes by BranchementId {DemandId}", demand.Id);
            }

            if ((sicQuotes == null || sicQuotes.Count == 0) && !string.IsNullOrEmpty(prestationNumber))
            {
                sicQuotes = await _sicQuoteProvider.GetQuotesAsync(prestationNumber, cancellationToken);
            }

            if (sicQuotes == null || sicQuotes.Count == 0)
            {
                context.QuoteStatus = "NO_QUOTE_FOUND";
                return context;
            }

            // Check if demand already has a succeeded payment transaction
            var successfulTx = await _repository.paymentTransactions
                .Find(t => t.DemandeId == demand.IdString && t.Status == PaymentStatus.Succeeded)
                .FirstOrDefaultAsync(cancellationToken);

            // Fill quotes options
            bool anyExpired = false;
            bool allNonPayable = true;

            foreach (var sq in sicQuotes)
            {
                // Check expiry and payability via centralized helper (Section 12)
                bool isExpired = DevisExpirationHelper.IsExpired(sq.DateExpiration, sq.DateGeneration);
                bool isPayable = DevisExpirationHelper.IsPayable(sq.DateExpiration, sq.DateGeneration, sq.ValidatedByOffice)
                                && sq.StatutDevis != "AMBIGUOUS";

                if (isExpired)
                {
                    anyExpired = true;
                }
                if (isPayable)
                {
                    allNonPayable = false;
                }

                bool isQuotePaid = (successfulTx != null && successfulTx.QuoteId == sq.IdDevis);

                context.Quotes.Add(new QuoteOptionDto
                {
                    Id = sq.IdDevis,
                    Reference = sq.ReferenceDevis,
                    Type = sq.TypeDevis,
                    Amount = sq.MontantTtc,
                    Currency = sq.Devise ?? "TND",
                    GeneratedAt = sq.DateGeneration,
                    ExpiresAt = sq.DateExpiration,
                    PdfAvailable = !string.IsNullOrEmpty(sq.PdfReference),
                    Selectable = isPayable && (successfulTx == null) && !isQuotePaid,
                    OfficeValidated = sq.ValidatedByOffice,
                    IsPaid = isQuotePaid
                });

                // Set metadata from the first quote (or full works quote)
                if (sq.TypeDevis == "FULL_WORKS" || context.Quotes.Count == 1)
                {
                    context.SonedeIndividual = sq.ClientSonede;
                    context.FacilityEligible = sq.EligibleFacilite;
                    context.OfficeValidated = sq.ValidatedByOffice;
                    context.CustomerCategory = sq.CategorieClient ?? demand.Categorie;
                }
            }

            context.Expired = anyExpired;
            context.QuoteStatus = allNonPayable ? "EXPIRED" : "AVAILABLE";

            // If the quote is already paid, change context status
            if (successfulTx != null)
            {
                context.QuoteStatus = "PAID";
                if (successfulTx.PaymentMethod == PaymentMethod.BankTransfer || successfulTx.PaymentMethod == PaymentMethod.CcpTransfer)
                {
                    context.PaidOfflinePayment = new PendingOfflinePaymentDto
                    {
                        TransactionId = successfulTx.IdString ?? successfulTx.Id.ToString(),
                        PaymentMethod = successfulTx.PaymentMethod.ToString(),
                        Reference = successfulTx.ExternalTransactionId,
                        Amount = successfulTx.QuoteAmount,
                        Currency = successfulTx.Currency ?? "TND",
                        QuoteId = successfulTx.QuoteId,
                        QuoteType = successfulTx.QuoteType.ToString(),
                        CreatedAtUtc = successfulTx.CreatedAtUtc
                    };
                }
                else if (successfulTx.PaymentMethod == PaymentMethod.Facility)
                {
                    context.PaidOfflinePayment = new PendingOfflinePaymentDto
                    {
                        TransactionId = successfulTx.IdString ?? successfulTx.Id.ToString(),
                        PaymentMethod = "FACILITY",
                        Reference = successfulTx.CommitmentDocument?.FileName ?? "Engagement signé",
                        Amount = successfulTx.QuoteAmount,
                        Currency = successfulTx.Currency ?? "TND",
                        QuoteId = successfulTx.QuoteId,
                        QuoteType = successfulTx.QuoteType.ToString(),
                        CreatedAtUtc = successfulTx.CreatedAtUtc
                    };
                }
            }

            var awaitingProofTx = await _repository.paymentTransactions
                .Find(t => t.DemandeId == demand.IdString && t.Status == PaymentStatus.AwaitingProofValidation)
                .FirstOrDefaultAsync(cancellationToken);

            if (awaitingProofTx != null && successfulTx == null)
            {
                context.AwaitingOfflineProofValidation = true;
                context.PendingOfflinePayment = new PendingOfflinePaymentDto
                {
                    TransactionId = awaitingProofTx.IdString ?? awaitingProofTx.Id.ToString(),
                    PaymentMethod = awaitingProofTx.PaymentMethod.ToString(),
                    Reference = awaitingProofTx.ExternalTransactionId,
                    Amount = awaitingProofTx.QuoteAmount,
                    Currency = awaitingProofTx.Currency ?? "TND",
                    QuoteId = awaitingProofTx.QuoteId,
                    QuoteType = awaitingProofTx.QuoteType.ToString(),
                    CreatedAtUtc = awaitingProofTx.CreatedAtUtc
                };
            }

            // Retrieve any active signed facility commitment document for this demand and citizen
            var facilityTx = await _repository.paymentTransactions
                .Find(t => t.DemandeId == demand.IdString
                        && t.UserLogin == username
                        && t.PaymentMethod == PaymentMethod.Facility
                        && t.CommitmentDocument != null)
                .SortByDescending(t => t.UpdatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            if (facilityTx != null && facilityTx.CommitmentDocument != null)
            {
                context.FacilityCommitment = new FacilityCommitmentDto
                {
                    Id = facilityTx.IdString ?? facilityTx.Id.ToString(),
                    DemandeId = facilityTx.DemandeId,
                    QuoteId = facilityTx.QuoteId,
                    FileName = facilityTx.CommitmentDocument.FileName,
                    ContentType = facilityTx.CommitmentDocument.MimeType ?? "application/pdf",
                    Size = facilityTx.CommitmentDocument.Size ?? 0,
                    UploadedAtUtc = facilityTx.UpdatedAtUtc,
                    Status = "UPLOADED",
                    FirstPaymentAmount = facilityTx.FacilitySimulationSnapshot?.FirstPaymentAmount ?? 0m,
                    DurationYears = facilityTx.FacilitySimulationSnapshot?.DurationYears ?? 0
                };
            }

            // Compute allowed payment methods
            var settings = await GetFacilitySettingsAsync(cancellationToken);
            if (context.QuoteStatus == "AVAILABLE")
            {
                context.AllowedPaymentMethods.Add("WEB_CLICK_TO_PAY");
                context.AllowedPaymentMethods.Add("BANK_TRANSFER");
                context.AllowedPaymentMethods.Add("CCP_TRANSFER");

                if (settings.IsEnabled && context.FacilityEligible && context.SonedeIndividual && context.CustomerCategory == "PARTICULIER")
                {
                    context.AllowedPaymentMethods.Add("FACILITY");
                }
            }

            return context;
        }

        public async Task<FacilitySimulationResultDto> SimulateFacilityAsync(
            FacilitySimulationRequestDto request,
            string username,
            CancellationToken cancellationToken = default)
        {
            if (!ObjectId.TryParse(request.DemandeId, out ObjectId objectId))
            {
                throw new ArgumentException("Identifiant de demande invalide.");
            }

            var demand = await _repository.branchements.Find(x => x.Id == objectId && x.Usr == username).FirstOrDefaultAsync(cancellationToken);
            if (demand == null)
            {
                throw new KeyNotFoundException("Demande introuvable.");
            }

            if (demand.Etat == BranchementEtats.PaiementConfirme || demand.StatutPaiement == BranchementPaymentStatuses.Paye)
            {
                throw new InvalidOperationException("La demande a déjà été validée. La simulation n'est plus modifiable.");
            }

            if (demand.Etat != BranchementEtats.Validee)
            {
                throw new InvalidOperationException("Cette demande n'est pas au statut permettant la simulation de facilité.");
            }

            List<SicQuoteContextResult> sicQuotes = null;
            try
            {
                sicQuotes = await _sicQuoteProvider.GetQuotesByBranchementAsync(demand.Id, cancellationToken);
            }
            catch { }

            if ((sicQuotes == null || sicQuotes.Count == 0) && !string.IsNullOrEmpty(demand.NumeroPrestationSic))
            {
                sicQuotes = await _sicQuoteProvider.GetQuotesAsync(demand.NumeroPrestationSic, cancellationToken);
            }

            var quote = sicQuotes?.FirstOrDefault(q => q.IdDevis == request.QuoteId);
            if (quote == null || quote.StatutDevis == "INACTIF")
            {
                throw new KeyNotFoundException("Le devis sélectionné est introuvable ou n'est plus actif.");
            }

            if (!DevisExpirationHelper.IsPayable(quote.DateExpiration, quote.DateGeneration, quote.ValidatedByOffice) || quote.StatutDevis == "AMBIGUOUS")
            {
                throw new InvalidOperationException("Impossible de simuler une facilité sur un devis expiré non validé par le bureau d'abonné.");
            }

            var totalQuoteAmount = quote.MontantTtc;

            var result = new FacilitySimulationResultDto
            {
                TotalAmount = totalQuoteAmount,
                FirstPaymentAmount = request.FirstPaymentAmount,
                DurationYears = request.DurationYears,
                Valid = true
            };

            // 1. Validation Montant Devis (> 0)
            if (totalQuoteAmount <= 0)
            {
                result.Valid = false;
                result.ValidationMessages.Add("Le montant du devis doit être supérieur à zéro.");
            }

            // 2. Validation Premier Versement (>= 0, 0 DT autorisé, <= montant TTC devis)
            if (request.FirstPaymentAmount < 0)
            {
                result.Valid = false;
                result.ValidationMessages.Add("Le montant du premier versement ne peut pas être négatif.");
            }
            else if (request.FirstPaymentAmount > totalQuoteAmount)
            {
                result.Valid = false;
                result.ValidationMessages.Add($"Le montant du premier versement ({request.FirstPaymentAmount:F3} DT) ne peut pas être supérieur au montant total du devis ({totalQuoteAmount:F3} DT).");
            }

            // 3. Validation Durée (entier uniquement, minimum 1, maximum 8)
            if (request.DurationYears < 1 || request.DurationYears > 8)
            {
                result.Valid = false;
                result.ValidationMessages.Add("La durée de la facilité doit être comprise entre 1 et 8 ans.");
            }

            // Si validation métier échoue, retourner immédiatement sans appel SIC
            if (!result.Valid)
            {
                return result;
            }

            // 4. Appel officiel au SIC Oracle : PK_FACILITE_PAIEMENT.proc_calcul_amortissement
            if (_gmfFacilitePaiement == null)
            {
                _logger?.LogError("Le service d'accès SIC de facilité de paiement (IGestionGmfFacilitePaiement) n'est pas injecté.");
                result.Valid = false;
                result.ValidationMessages.Add("Le calcul de la facilité de paiement est temporairement indisponible.");
                return result;
            }

            try
            {
                var sicResult = await _gmfFacilitePaiement.CalculerAmortissementAsync(
                    totalQuoteAmount,
                    request.FirstPaymentAmount,
                    request.DurationYears,
                    cancellationToken);

                // Mapping exclusif depuis le résultat SIC officiel
                result.TotalAmount = sicResult.MontantFacture;
                result.FirstPaymentAmount = sicResult.MontantPremierVersement;
                result.DurationYears = sicResult.NombreAnnees;
                result.CreditAmount = sicResult.MontantCredit;

                // CapitalAmount = part capital composant UNE échéance retournée par le SIC (p_mnt_capital)
                result.CapitalAmount = sicResult.MontantCapital;

                // InterestAmount = part intérêt composant UNE échéance retournée par le SIC (p_mnt_interet)
                result.InterestAmount = sicResult.MontantInteret;

                // InstallmentCount = nombre d'échéances retourné par le SIC (p_nbr_eche)
                result.InstallmentCount = sicResult.NombreEcheances;

                // 5. Validation du résultat SIC : CapitalAmount >= 0, InterestAmount >= 0, InstallmentCount >= 0
                if (result.CapitalAmount < 0 || result.InterestAmount < 0 || result.InstallmentCount < 0)
                {
                    _logger?.LogWarning("Résultat SIC invalide reçu pour la demande {DemandeId}: Capital={Capital}, Interet={Interet}, Echeances={Echeances}",
                        demand.NumeroDemande, result.CapitalAmount, result.InterestAmount, result.InstallmentCount);
                    result.Valid = false;
                    result.ValidationMessages.Add("Les données de simulation retournées par le système de facturation sont invalides.");
                    return result;
                }

                // InstallmentAmount = Montant d'UNE échéance = CapitalAmount + InterestAmount
                // Composé uniquement à partir des deux composantes SIC (capital échéance + intérêt échéance).
                // IMPORTANT : NE PAS diviser par InstallmentCount.
                result.InstallmentAmount = result.CapitalAmount + result.InterestAmount;

                _logger?.LogInformation(
                    "[SIC SIMULATION RESULT] Demande={DemandeId}, Facture={Facture:F3}, 1erVers={PremVers:F3}, Annees={Annees}, Credit={Credit:F3}, CapitalEcheance={Capital:F3}, InteretEcheance={Interet:F3}, Echeances={Echeances}, MontantEcheance={Echeance:F3}",
                    demand.NumeroDemande, result.TotalAmount, result.FirstPaymentAmount, result.DurationYears, result.CreditAmount, result.CapitalAmount, result.InterestAmount, result.InstallmentCount, result.InstallmentAmount);

                result.Valid = true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur lors de l'appel SIC de calcul d'amortissement pour la demande {DemandeId}", demand.NumeroDemande);
                result.Valid = false;
                result.ValidationMessages.Add("Le calcul de la facilité de paiement est temporairement indisponible.");
                return result;
            }

            return result;
        }

        public async Task<InitializePaymentResultDto> InitializeWebPaymentAsync(
            InitializePaymentRequestDto request,
            string username,
            string baseUrl,
            CancellationToken cancellationToken = default)
        {
            if (!ObjectId.TryParse(request.DemandeId, out ObjectId objectId))
            {
                throw new ArgumentException("Identifiant de demande invalide.");
            }

            var demand = await _repository.branchements.Find(x => x.Id == objectId && x.Usr == username).FirstOrDefaultAsync(cancellationToken);
            if (demand == null)
            {
                throw new KeyNotFoundException("Demande introuvable.");
            }

            if (demand.Etat != BranchementEtats.Validee)
            {
                throw new InvalidOperationException("Cette demande n'est pas au statut permettant le paiement de devis.");
            }

            bool isLegacyPaid = demand.Etat == BranchementEtats.PaiementConfirme || demand.StatutPaiement == BranchementPaymentStatuses.Paye;
            bool isVoirieBlocking = !isLegacyPaid && !string.IsNullOrEmpty(demand.StatutVoirie)
                && demand.StatutVoirie != VoirieStatuses.NonRequise
                && demand.StatutVoirie != VoirieStatuses.Validee;

            if (isVoirieBlocking)
            {
                throw new InvalidOperationException("VOIRIE_NOT_VALIDATED: L'autorisation de voirie doit être validée avant de procéder au paiement.");
            }

            List<SicQuoteContextResult> sicQuotes = null;
            try
            {
                sicQuotes = await _sicQuoteProvider.GetQuotesByBranchementAsync(demand.Id, cancellationToken);
            }
            catch { }

            if ((sicQuotes == null || sicQuotes.Count == 0) && !string.IsNullOrEmpty(demand.NumeroPrestationSic))
            {
                sicQuotes = await _sicQuoteProvider.GetQuotesAsync(demand.NumeroPrestationSic, cancellationToken);
            }

            var quote = sicQuotes?.FirstOrDefault(q => q.IdDevis == request.QuoteId);
            if (quote == null || quote.StatutDevis == "INACTIF")
            {
                throw new KeyNotFoundException("Le devis sélectionné est introuvable ou n'est plus actif.");
            }

            // Expiry and payability checks via centralized helper (Section 12)
            if (!DevisExpirationHelper.IsPayable(quote.DateExpiration, quote.DateGeneration, quote.ValidatedByOffice) || quote.StatutDevis == "AMBIGUOUS")
            {
                throw new InvalidOperationException("Ce devis a expiré et ne peut pas être payé sans validation par le bureau d'abonné.");
            }

            // Check if already paid
            var successfulTx = await _repository.paymentTransactions
                .Find(t => t.DemandeId == demand.IdString && t.Status == PaymentStatus.Succeeded)
                .FirstOrDefaultAsync(cancellationToken);
            if (successfulTx != null)
            {
                throw new InvalidOperationException("Ce devis a déjà été payé.");
            }

            // Determine direct payment amount or first installment of facility
            decimal amountToPay = quote.MontantTtc;

            // Check if there is a pending facility first payment
            FacilitySimulationSnapshot simulationSnapshot = null;
            var facilityTx = await _repository.paymentTransactions
                .Find(t => t.DemandeId == demand.IdString && t.PaymentMethod == PaymentMethod.Facility && t.Status == PaymentStatus.AwaitingFirstInstallment)
                .SortByDescending(t => t.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            if (request.PaymentMethod == "FACILITY" || (facilityTx != null && request.PaymentMethod == "WEB_CLICK_TO_PAY"))
            {
                if (facilityTx != null)
                {
                    amountToPay = facilityTx.FacilitySimulationSnapshot.FirstPaymentAmount;
                    simulationSnapshot = facilityTx.FacilitySimulationSnapshot;
                }
            }

            // Generate an internal transaction GUID
            var paymentId = Guid.NewGuid().ToString("N");
            var internalTxId = $"TX-{demand.NumeroDemande}-{DateTime.UtcNow:yyyyMMddHHmmss}-{paymentId.Substring(0, 6)}";

            var callbackUrl = $"{baseUrl}/api/paiement/callback";
            var returnUrl = $"{baseUrl}/api/paiement/return";

            var sReq = new InitializePaymentRequest
            {
                InternalTransactionId = internalTxId,
                NumeroDemande = demand.NumeroDemande,
                Amount = amountToPay,
                Currency = "TND",
                CallbackUrl = callbackUrl,
                ReturnUrl = returnUrl
            };

            var sResult = await _clickToPayGateway.InitializeAsync(sReq, cancellationToken);
            if (!sResult.Success)
            {
                throw new InvalidOperationException($"Échec de l'initialisation du paiement SMT: {sResult.ErrorMessage}");
            }

            // Create PaymentTransaction
            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demand.IdString,
                NumeroDemande = demand.NumeroDemande,
                UserLogin = username,
                SicPrestationNumber = demand.NumeroPrestationSic,
                QuoteId = quote.IdDevis,
                QuoteType = quote.TypeDevis == "TECHNICAL_SUPPORT" ? QuoteType.TechnicalSupport : QuoteType.FullWorks,
                QuoteAmount = quote.MontantTtc,
                Currency = "TND",
                PaymentMethod = PaymentMethod.WebClickToPay,
                Status = PaymentStatus.Redirected,
                ExternalTransactionId = sResult.ExternalTransactionId,
                FacilitySimulationSnapshot = simulationSnapshot,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow,
                Version = 1,
                CorrelationId = Guid.NewGuid().ToString()
            };

            await _repository.paymentTransactions.InsertOneAsync(tx, null, cancellationToken);

            // Update demand StatutPaiement to "PROCESSING"
            demand.StatutPaiement = BranchementPaymentStatuses.EnCours;
            if (demand.Historique == null) demand.Historique = new List<BranchementHistoryEntry>();
            demand.Historique.Add(new BranchementHistoryEntry
            {
                DateAction = DateTime.UtcNow,
                StatutPrecedent = demand.Etat,
                StatutNouveau = demand.Etat,
                OperatorLogin = username,
                Action = BranchementWorkflowAction.PaymentInitiated,
                Commentaire = "Paiement en ligne initié par le citoyen via ClickToPay. Redirection vers la passerelle sécurisée."
            });

            var filter = Builders<Branchement>.Filter.Eq(x => x.Id, demand.Id);
            await _repository.branchements.ReplaceOneAsync(filter, demand, new ReplaceOptions(), cancellationToken);

            return new InitializePaymentResultDto
            {
                PaymentId = tx.IdString,
                RedirectUrl = sResult.RedirectUrl,
                ExpiresAt = sResult.ExpiresAt
            };
        }

        public async Task<PaymentTransaction> UploadPaymentProofAsync(
            string paymentId,
            string paymentMethod,
            string reference,
            string fileName,
            Stream fileStream,
            string contentType,
            long size,
            string username,
            string quoteId = null,
            CancellationToken cancellationToken = default)
        {
            if (!TryParseOfflinePaymentMethod(paymentMethod, out PaymentMethod method))
            {
                _logger?.LogWarning("Invalid offline payment method received: '{PaymentMethod}' for demand/payment '{PaymentId}'", paymentMethod, paymentId);
                throw new ArgumentException("Méthode de paiement hors ligne invalide.", nameof(paymentMethod));
            }

            // If paymentId is actually a demandId
            string demandId = paymentId;
            Branchement demand = null;

            if (ObjectId.TryParse(paymentId, out ObjectId testId))
            {
                demand = await _repository.branchements.Find(x => x.Id == testId && x.Usr == username).FirstOrDefaultAsync(cancellationToken);
            }

            if (demand == null)
            {
                throw new KeyNotFoundException("Demande de branchement introuvable.");
            }

            bool isLegacyPaid = demand.Etat == BranchementEtats.PaiementConfirme || demand.StatutPaiement == BranchementPaymentStatuses.Paye;
            bool isVoirieBlocking = !isLegacyPaid && !string.IsNullOrEmpty(demand.StatutVoirie)
                && demand.StatutVoirie != VoirieStatuses.NonRequise
                && demand.StatutVoirie != VoirieStatuses.Validee;

            if (isVoirieBlocking)
            {
                throw new InvalidOperationException("VOIRIE_NOT_VALIDATED: L'autorisation de voirie doit être validée avant de transmettre un justificatif de paiement.");
            }

            // Expiry and state verification
            List<SicQuoteContextResult> quotes = null;
            try
            {
                quotes = await _sicQuoteProvider.GetQuotesByBranchementAsync(demand.Id, cancellationToken);
            }
            catch { }

            if ((quotes == null || quotes.Count == 0) && !string.IsNullOrEmpty(demand.NumeroPrestationSic))
            {
                quotes = await _sicQuoteProvider.GetQuotesAsync(demand.NumeroPrestationSic, cancellationToken);
            }

            if (quotes == null || quotes.Count == 0)
            {
                throw new KeyNotFoundException("Aucun devis disponible pour cette prestation.");
            }

            SicQuoteContextResult targetQuote = null;
            if (!string.IsNullOrWhiteSpace(quoteId))
            {
                targetQuote = quotes.FirstOrDefault(q => q.IdDevis == quoteId.Trim());
                if (targetQuote == null)
                {
                    throw new KeyNotFoundException("Le devis sélectionné est introuvable pour cette prestation.");
                }
            }
            else
            {
                targetQuote = quotes.FirstOrDefault(q => q.TypeDevis == "FULL_WORKS") ?? quotes.First();
            }

            // Idempotency check 1: if already successfully paid for this quote and method, return immediately without saving file or mutating state
            var existingSucceeded = await _repository.paymentTransactions
                .Find(x => x.DemandeId == demand.IdString
                        && x.UserLogin == username
                        && x.QuoteId == targetQuote.IdDevis
                        && x.PaymentMethod == method
                        && x.Status == PaymentStatus.Succeeded)
                .FirstOrDefaultAsync(cancellationToken);

            if (existingSucceeded != null)
            {
                return existingSucceeded;
            }

            if (demand.Etat != BranchementEtats.Validee)
            {
                throw new InvalidOperationException("Cette demande n'est pas au statut permettant le paiement de devis.");
            }

            if (!DevisExpirationHelper.IsPayable(targetQuote.DateExpiration, targetQuote.DateGeneration, targetQuote.ValidatedByOffice) || targetQuote.StatutDevis == "AMBIGUOUS")
            {
                throw new InvalidOperationException("Ce devis a expiré et ne peut pas faire l'objet d'un paiement sans validation par le bureau d'abonné.");
            }

            // Document checks
            if (fileStream == null || size == 0) throw new ArgumentException("Le fichier transmis est vide.");
            if (size > 5 * 1024 * 1024) throw new ArgumentException("Le fichier dépasse la limite autorisée (5 Mo).");

            var extension = Path.GetExtension(fileName)?.ToLowerInvariant() ?? "";
            var allowedExtensions = new[] { ".pdf", ".png", ".jpg", ".jpeg" };
            if (!allowedExtensions.Contains(extension))
            {
                throw new ArgumentException("Fichier non autorisé. Seuls les formats PDF, PNG, JPG, JPEG sont acceptés.");
            }

            var allowedMimeTypes = new[] { "application/pdf", "image/png", "image/jpeg", "image/jpg" };
            if (string.IsNullOrWhiteSpace(contentType) || !allowedMimeTypes.Contains(contentType.ToLowerInvariant()))
            {
                throw new ArgumentException("Type MIME du fichier non supporté.");
            }

            // Save file
            var uploadRootPath = _settings?.UploadRootPath;
            if (string.IsNullOrWhiteSpace(uploadRootPath))
            {
                throw new InvalidOperationException("Configuration UploadRootPath manquante.");
            }

            var uploadDir = Path.Combine(uploadRootPath, "ONAS_PORTAIL", "PAYMENT", demand.NumeroDemande);
            if (!Directory.Exists(uploadDir))
            {
                Directory.CreateDirectory(uploadDir);
            }

            var storedFileName = $"{Guid.NewGuid()}{extension}";
            var physicalPath = Path.Combine(uploadDir, storedFileName);

            using (var fileDest = File.Create(physicalPath))
            {
                await fileStream.CopyToAsync(fileDest, cancellationToken);
            }

            var relativePath = $"/uploads/ONAS_PORTAIL/PAYMENT/{demand.NumeroDemande}/{storedFileName}";

            var doc = new BranchementDocument
            {
                Code = method == PaymentMethod.BankTransfer ? "PROOF_BANK" : "PROOF_CCP",
                Libelle = method == PaymentMethod.BankTransfer ? "Justificatif de Virement Bancaire" : "Justificatif de Virement CCP",
                LibelleAr = method == PaymentMethod.BankTransfer ? "وصول تحويل بنكي" : "وصول تحويل بريدي",
                FileName = fileName,
                FilePath = relativePath,
                MimeType = contentType,
                Size = size,
                DateCreation = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm:ss"),
                IsRequired = true,
                IsUploaded = true,
                Stage = "PAYMENT"
            };

            // Idempotency check 2: look for active pending transaction for same demand, citizen, quote and method
            var existingTx = await _repository.paymentTransactions
                .Find(x => x.DemandeId == demand.IdString
                        && x.UserLogin == username
                        && x.QuoteId == targetQuote.IdDevis
                        && x.PaymentMethod == method
                        && x.Status == PaymentStatus.AwaitingProofValidation)
                .FirstOrDefaultAsync(cancellationToken);
            PaymentTransaction tx;

            if (existingTx != null)
            {
                var oldRelativePath = existingTx.ProofDocument?.FilePath;

                existingTx.ExternalTransactionId = reference;
                existingTx.ProofDocument = doc;
                existingTx.Status = PaymentStatus.Succeeded;
                existingTx.CompletedAtUtc = DateTime.UtcNow;
                existingTx.PaymentDate = DateTime.UtcNow;
                existingTx.UpdatedAtUtc = DateTime.UtcNow;

                await _repository.paymentTransactions.ReplaceOneAsync(
                    Builders<PaymentTransaction>.Filter.Eq(x => x.Id, existingTx.Id),
                    existingTx,
                    new ReplaceOptions(),
                    cancellationToken);

                // Safe file cleanup of replaced proof
                if (!string.IsNullOrWhiteSpace(oldRelativePath) && oldRelativePath != relativePath)
                {
                    try
                    {
                        var oldClean = oldRelativePath.Trim().Replace('\\', '/');
                        if (oldClean.StartsWith("/")) oldClean = oldClean.Substring(1);
                        if (oldClean.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase)) oldClean = oldClean.Substring("uploads/".Length);
                        var oldFullPath = Path.GetFullPath(Path.Combine(uploadRootPath, oldClean));
                        if (File.Exists(oldFullPath)) File.Delete(oldFullPath);
                    }
                    catch { /* ignore cleanup error */ }
                }

                tx = existingTx;
            }
            else
            {
                tx = new PaymentTransaction
                {
                    Id = ObjectId.GenerateNewId(),
                    DemandeId = demand.IdString,
                    NumeroDemande = demand.NumeroDemande,
                    UserLogin = username,
                    SicPrestationNumber = demand.NumeroPrestationSic,
                    QuoteId = targetQuote.IdDevis,
                    QuoteType = targetQuote.TypeDevis == "TECHNICAL_SUPPORT" ? QuoteType.TechnicalSupport : QuoteType.FullWorks,
                    QuoteAmount = targetQuote.MontantTtc,
                    Currency = targetQuote.Devise ?? "TND",
                    PaymentMethod = method,
                    Status = PaymentStatus.Succeeded,
                    ExternalTransactionId = reference,
                    ProofDocument = doc,
                    PaymentDate = DateTime.UtcNow,
                    CompletedAtUtc = DateTime.UtcNow,
                    CreatedAtUtc = DateTime.UtcNow,
                    UpdatedAtUtc = DateTime.UtcNow,
                    Version = 1,
                    IsProcessedByAdmin = false
                };

                await _repository.paymentTransactions.InsertOneAsync(tx, null, cancellationToken);
            }

            // Mark the selected Devis in MongoDB as paid (ONLY this quote, never other quotes)
            try
            {
                var devisFilter = Builders<Devis>.Filter.And(
                    Builders<Devis>.Filter.Or(
                        Builders<Devis>.Filter.Eq(d => d.BranchementId, demand.Id),
                        Builders<Devis>.Filter.Eq(d => d.NumeroPrestationSic, demand.NumeroPrestationSic),
                        Builders<Devis>.Filter.Eq(d => d.ReferenceDemande, demand.NumeroDemande)
                    ),
                    Builders<Devis>.Filter.Or(
                        Builders<Devis>.Filter.Eq(d => d.SicDevisId, targetQuote.IdDevis),
                        Builders<Devis>.Filter.Eq("_id", ObjectId.TryParse(targetQuote.IdDevis, out var parsedDevisId) ? parsedDevisId : ObjectId.Empty)
                    )
                );

                var devisUpdate = Builders<Devis>.Update
                    .Set(d => d.IsPaid, true)
                    .Set(d => d.PaidAtUtc, DateTime.UtcNow)
                    .Set(d => d.PaymentTransactionId, tx.IdString ?? tx.Id.ToString());

                await _repository.devis.UpdateOneAsync(devisFilter, devisUpdate, cancellationToken: cancellationToken);
            }
            catch (Exception devisEx)
            {
                _logger?.LogError(devisEx, "Erreur lors du marquage du devis comme payé pour SicDevisId={QuoteId}", targetQuote.IdDevis);
            }

            // Update demand state to "PaiementConfirme" (State "10") and StatutPaiement to "PAID"
            demand.Etat = BranchementEtats.PaiementConfirme;
            demand.StatutPaiement = BranchementPaymentStatuses.Paye;
            demand.StatutDocuments = BranchementDocumentStatuses.Calculate(demand);

            if (demand.Historique == null) demand.Historique = new List<BranchementHistoryEntry>();
            string historyComment = method == PaymentMethod.BankTransfer
                ? $"Paiement par virement bancaire enregistré. Le justificatif de paiement a été déposé et le devis a été marqué comme payé sur le portail."
                : $"Paiement CCP enregistré. Le justificatif de paiement a été déposé et le devis a été marqué comme payé sur le portail.";

            demand.Historique.Add(new BranchementHistoryEntry
            {
                DateAction = DateTime.UtcNow,
                StatutPrecedent = "3",
                StatutNouveau = BranchementEtats.PaiementConfirme,
                OperatorLogin = username,
                Action = BranchementWorkflowAction.PaymentCompleted,
                Commentaire = historyComment
            });

            var filterNew = Builders<Branchement>.Filter.Eq(x => x.Id, demand.Id);
            await _repository.branchements.ReplaceOneAsync(filterNew, demand, new ReplaceOptions(), cancellationToken);

            // Synchronize payment state inside the corresponding CommunicationThread
            try
            {
                var paymentThread = await _repository.communicationThreads
                    .Find(t => t.Type == CommunicationType.PAYMENT && t.PaymentContext != null && t.PaymentContext.QuoteId == tx.QuoteId)
                    .FirstOrDefaultAsync(cancellationToken);
                
                if (paymentThread != null)
                {
                    paymentThread.PaymentContext.PaymentState = "PAID";
                    paymentThread.Status = CommunicationStatus.CLOSED;
                    paymentThread.UpdatedAtUtc = DateTime.UtcNow;
                    paymentThread.ClosedAtUtc = DateTime.UtcNow;
                    paymentThread.ClosedBy = username;
                    
                    await _repository.communicationThreads.ReplaceOneAsync(t => t.Id == paymentThread.Id, paymentThread, new ReplaceOptions(), cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur lors de la synchronisation de la clôture du fil de paiement");
            }

            // Create User notification
            string quoteRef = !string.IsNullOrWhiteSpace(targetQuote.ReferenceDevis) ? targetQuote.ReferenceDevis : targetQuote.IdDevis;
            var portalNotification = await CreateNotificationAsync(
                demand,
                "PAYMENT_SUCCEEDED",
                "Paiement enregistré",
                "تم تسجيل الدفع",
                $"Votre paiement pour le devis {quoteRef} (demande {demand.NumeroDemande}) a été enregistré.",
                $"تم تسجيل عملية الدفع لعرض السعر {quoteRef} (طلب {demand.NumeroDemande}) بنجاح.",
                "VIEW_DEMAND",
                demand.IdString
            );

            // Attempt payment confirmation email if notification service is available
            if (_notificationService != null && portalNotification != null)
            {
                try
                {
                    string lang = CultureContext.CurrentLanguage;
                    await _notificationService.SendPaymentConfirmationEmailAsync(demand, tx, portalNotification, lang);
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Erreur inattendue lors de l'envoi de l'email de confirmation de paiement (demande {NumeroDemande})", demand.NumeroDemande);
                }
            }

            return tx;
        }

        public async Task<PaymentTransaction> GenerateFacilityCommitmentAsync(
            string demandeId,
            string quoteId,
            decimal firstPaymentAmount,
            int durationYears,
            string username,
            CancellationToken cancellationToken = default)
        {
            // Simulate to verify first
            var simResult = await SimulateFacilityAsync(new FacilitySimulationRequestDto
            {
                DemandeId = demandeId,
                QuoteId = quoteId,
                FirstPaymentAmount = firstPaymentAmount,
                DurationYears = durationYears
            }, username, cancellationToken);

            if (!simResult.Valid)
            {
                throw new InvalidOperationException($"La simulation de facilité est invalide: {string.Join(", ", simResult.ValidationMessages)}");
            }

            var demand = await _repository.branchements.Find(x => x.Id == ObjectId.Parse(demandeId)).FirstOrDefaultAsync(cancellationToken);

            // Create local commitment text file simulating PDF content
            var uploadRootPath = _settings?.UploadRootPath;
            if (string.IsNullOrWhiteSpace(uploadRootPath))
            {
                throw new InvalidOperationException("UploadRootPath manquante.");
            }

            var uploadDir = Path.Combine(uploadRootPath, "ONAS_PORTAIL", "PAYMENT", demand.NumeroDemande);
            if (!Directory.Exists(uploadDir))
            {
                Directory.CreateDirectory(uploadDir);
            }

            var storedFileName = $"engagement_draft_{Guid.NewGuid().ToString().Substring(0, 6)}.pdf";
            var physicalPath = Path.Combine(uploadDir, storedFileName);

            // In local development, write a structured text content in the file representing PDF layout
            using (var writer = new StreamWriter(File.Create(physicalPath)))
            {
                writer.WriteLine("%PDF-1.4");
                writer.WriteLine("% MOCK PDF ENGAGEMENT DE FACILITÉ ONAS");
                writer.WriteLine($"Dossier de Branchement: {demand.NumeroDemande}");
                writer.WriteLine($"Citoyen Authentifié: {username}");
                writer.WriteLine($"Bénéficiaire: {demand.Name} (CIN: {demand.NumPieceIdentite})");
                writer.WriteLine($"Montant Total Devis: {simResult.TotalAmount:F3} DT");
                writer.WriteLine($"Premier Versement: {simResult.FirstPaymentAmount:F3} DT");
                writer.WriteLine($"Montant Crédit: {simResult.CreditAmount:F3} DT");
                writer.WriteLine($"Nombre d'échéances trimestrielles: {simResult.InstallmentCount}");
                writer.WriteLine($"Montant d'une échéance: {(simResult.InstallmentAmount.HasValue ? simResult.InstallmentAmount.Value.ToString("F3") : "-")} DT");
                writer.WriteLine($"Taux d'intérêt annuel appliqué: {(simResult.InterestRate.HasValue ? (simResult.InterestRate.Value * 100).ToString("F1") + "%" : "-")}");
                writer.WriteLine($"Intérêts globaux: {simResult.InterestAmount:F3} DT");
                writer.WriteLine($"Date de génération: {DateTime.UtcNow:dd/MM/yyyy HH:mm} UTC");
                writer.WriteLine("Engagement: Je m'engage soussigné à honorer les règlements des échéances trimestrielles susmentionnées.");
                writer.WriteLine("Zone de signature citoyen:");
                writer.WriteLine("EOF");
            }

            var relativePath = $"/uploads/ONAS_PORTAIL/PAYMENT/{demand.NumeroDemande}/{storedFileName}";

            var doc = new BranchementDocument
            {
                Code = "FACILITY_COMMITMENT_TEMPLATE",
                Libelle = "Lettre d'engagement de facilité de paiement générée",
                LibelleAr = "التزام تقسيط المبالغ المتولدة",
                FileName = "engagement_de_facilite.pdf",
                FilePath = relativePath,
                MimeType = "application/pdf",
                Size = new FileInfo(physicalPath).Length,
                DateCreation = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm:ss"),
                IsRequired = true,
                IsUploaded = true,
                Stage = "PAYMENT_TEMPLATE"
            };

            var tx = new PaymentTransaction
            {
                Id = ObjectId.GenerateNewId(),
                DemandeId = demand.IdString,
                NumeroDemande = demand.NumeroDemande,
                UserLogin = username,
                SicPrestationNumber = demand.NumeroPrestationSic,
                QuoteId = quoteId,
                QuoteType = QuoteType.FullWorks,
                QuoteAmount = simResult.TotalAmount,
                Currency = "TND",
                PaymentMethod = PaymentMethod.Facility,
                Status = PaymentStatus.AwaitingCommitment,
                CommitmentDocument = doc,
                FacilitySimulationSnapshot = new FacilitySimulationSnapshot
                {
                    TotalAmount = simResult.TotalAmount,
                    FirstPaymentAmount = simResult.FirstPaymentAmount,
                    DurationYears = simResult.DurationYears,
                    CreditAmount = simResult.CreditAmount,
                    CapitalAmount = simResult.CapitalAmount,
                    InterestRate = simResult.InterestRate ?? 0m,
                    InterestAmount = simResult.InterestAmount,
                    InstallmentCount = simResult.InstallmentCount,
                    InstallmentAmount = simResult.InstallmentAmount ?? 0m
                },
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow,
                Version = 1
            };

            await _repository.paymentTransactions.InsertOneAsync(tx, null, cancellationToken);

            // Update demand StatutPaiement to "PROCESSING"
            demand.StatutPaiement = BranchementPaymentStatuses.EnCours;
            if (demand.Historique == null) demand.Historique = new List<BranchementHistoryEntry>();
            demand.Historique.Add(new BranchementHistoryEntry
            {
                DateAction = DateTime.UtcNow,
                StatutPrecedent = demand.Etat,
                StatutNouveau = demand.Etat,
                OperatorLogin = username,
                Action = BranchementWorkflowAction.PaymentFacilityValidated,
                Commentaire = $"Simulation de facilité générée et validée par le citoyen (durée: {durationYears} ans, premier versement: {firstPaymentAmount:F3} DT). Modèle d'engagement mis à disposition."
            });

            var filter = Builders<Branchement>.Filter.Eq(x => x.Id, demand.Id);
            await _repository.branchements.ReplaceOneAsync(filter, demand, new ReplaceOptions(), cancellationToken);

            return tx;
        }

        public async Task<PaymentTransaction> UploadFacilityCommitmentAsync(
            string paymentId,
            string fileName,
            Stream fileStream,
            string contentType,
            long size,
            string username,
            CancellationToken cancellationToken = default)
        {
            if (!ObjectId.TryParse(paymentId, out ObjectId objectId))
            {
                throw new ArgumentException("Identifiant de transaction invalide.");
            }

            var tx = await _repository.paymentTransactions.Find(x => x.Id == objectId && x.UserLogin == username).FirstOrDefaultAsync(cancellationToken);
            if (tx == null)
            {
                throw new KeyNotFoundException("Dossier de paiement introuvable.");
            }

            if (tx.Status != PaymentStatus.AwaitingCommitment)
            {
                throw new InvalidOperationException("Action non autorisée dans l'état actuel du dossier.");
            }

            // Checks
            if (size == 0) throw new ArgumentException("Le fichier est vide.");
            if (size > 5 * 1024 * 1024) throw new ArgumentException("Fichier trop volumineux (5 Mo max).");

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            if (extension != ".pdf")
            {
                throw new ArgumentException("Le fichier d'engagement doit impérativement être au format PDF.");
            }

            var uploadRootPath = _settings?.UploadRootPath;
            var uploadDir = Path.Combine(uploadRootPath, "ONAS_PORTAIL", "PAYMENT", tx.NumeroDemande);
            if (!Directory.Exists(uploadDir))
            {
                Directory.CreateDirectory(uploadDir);
            }

            var storedFileName = $"engagement_signed_{Guid.NewGuid().ToString().Substring(0, 6)}.pdf";
            var physicalPath = Path.Combine(uploadDir, storedFileName);

            using (var fileDest = File.Create(physicalPath))
            {
                await fileStream.CopyToAsync(fileDest, cancellationToken);
            }

            var relativePath = $"/uploads/ONAS_PORTAIL/PAYMENT/{tx.NumeroDemande}/{storedFileName}";

            var doc = new BranchementDocument
            {
                Code = "FACILITY_COMMITMENT_SIGNED",
                Libelle = "Lettre d'engagement signée",
                LibelleAr = "خطاب الالتزام الموقع",
                FileName = fileName,
                FilePath = relativePath,
                MimeType = "application/pdf",
                Size = size,
                DateCreation = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm:ss"),
                IsRequired = true,
                IsUploaded = true,
                Stage = "PAYMENT"
            };

            tx.CommitmentDocument = doc;
            tx.Status = PaymentStatus.AwaitingFirstInstallment;
            tx.UpdatedAtUtc = DateTime.UtcNow;

            await _repository.paymentTransactions.ReplaceOneAsync(Builders<PaymentTransaction>.Filter.Eq(x => x.Id, tx.Id), tx, new ReplaceOptions(), cancellationToken);

            // Update demand StatutPaiement to "PROCESSING" and calculate StatutDocuments
            var demand = await _repository.branchements.Find(x => x.Id == ObjectId.Parse(tx.DemandeId)).FirstOrDefaultAsync(cancellationToken);
            demand.StatutPaiement = BranchementPaymentStatuses.EnCours;
            demand.StatutDocuments = BranchementDocumentStatuses.Calculate(demand);
            if (demand.Historique == null) demand.Historique = new List<BranchementHistoryEntry>();
            demand.Historique.Add(new BranchementHistoryEntry
            {
                DateAction = DateTime.UtcNow,
                StatutPrecedent = demand.Etat,
                StatutNouveau = demand.Etat,
                OperatorLogin = username,
                Action = BranchementWorkflowAction.PaymentProofUploaded,
                Commentaire = "Lettre d'engagement de facilité signée et transmise par le citoyen. En attente du paiement en ligne du premier versement."
            });

            await _repository.branchements.ReplaceOneAsync(Builders<Branchement>.Filter.Eq(x => x.Id, demand.Id), demand, new ReplaceOptions(), cancellationToken);

            return tx;
        }

        public async Task<(Stream FileStream, string MimeType, string FileName)> GetFacilityCommitmentDocumentAsync(
            string paymentId,
            string username,
            CancellationToken cancellationToken = default)
        {
            if (!ObjectId.TryParse(paymentId, out ObjectId objectId))
            {
                throw new ArgumentException("Identifiant de transaction invalide.");
            }

            var tx = await _repository.paymentTransactions.Find(x => x.Id == objectId && x.UserLogin == username).FirstOrDefaultAsync(cancellationToken);
            if (tx == null || tx.CommitmentDocument == null)
            {
                throw new KeyNotFoundException("Document d'engagement introuvable.");
            }

            var physicalPath = ResolveStoredDocumentPath(tx.CommitmentDocument.FilePath);
            if (!File.Exists(physicalPath))
            {
                throw new FileNotFoundException("Le fichier d'engagement physique est introuvable sur le serveur.");
            }

            var stream = File.OpenRead(physicalPath);
            return (stream, tx.CommitmentDocument.MimeType, tx.CommitmentDocument.FileName);
        }

        public async Task<FacilityCommitmentDto> UploadFacilityCommitmentByQuoteAsync(
            string quoteId,
            string demandeId,
            decimal firstPaymentAmount,
            int durationYears,
            string fileName,
            Stream fileStream,
            string contentType,
            long size,
            string username,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(quoteId)) throw new ArgumentException("Identifiant de devis requis.", nameof(quoteId));
            if (string.IsNullOrWhiteSpace(demandeId)) throw new ArgumentException("Identifiant de demande requis.", nameof(demandeId));
            if (!ObjectId.TryParse(demandeId, out ObjectId objectId))
            {
                throw new ArgumentException("Identifiant de demande invalide.", nameof(demandeId));
            }

            var demand = await _repository.branchements.Find(x => x.Id == objectId && x.Usr == username).FirstOrDefaultAsync(cancellationToken);
            if (demand == null)
            {
                throw new KeyNotFoundException("Demande de branchement introuvable ou non autorisée pour cet utilisateur.");
            }

            if (demand.Etat == BranchementEtats.PaiementConfirme || demand.StatutPaiement == BranchementPaymentStatuses.Paye)
            {
                throw new InvalidOperationException("La demande a déjà été validée. Le remplacement de l'engagement n'est plus autorisé.");
            }

            var alreadyValidatedTx = await _repository.paymentTransactions
                .Find(x => x.DemandeId == demand.IdString
                        && x.UserLogin == username
                        && x.QuoteId == quoteId.Trim()
                        && x.PaymentMethod == PaymentMethod.Facility
                        && x.Status == PaymentStatus.Succeeded)
                .FirstOrDefaultAsync(cancellationToken);
            if (alreadyValidatedTx != null)
            {
                throw new InvalidOperationException("La facilité de paiement pour ce devis a déjà été validée définitivement. Le remplacement de l'engagement n'est plus autorisé.");
            }

            // Expiry and state verification
            List<SicQuoteContextResult> quotes = null;
            try
            {
                quotes = await _sicQuoteProvider.GetQuotesByBranchementAsync(demand.Id, cancellationToken);
            }
            catch { }

            if ((quotes == null || quotes.Count == 0) && !string.IsNullOrEmpty(demand.NumeroPrestationSic))
            {
                quotes = await _sicQuoteProvider.GetQuotesAsync(demand.NumeroPrestationSic, cancellationToken);
            }

            var targetQuote = quotes?.FirstOrDefault(q => q.IdDevis == quoteId.Trim());
            if (targetQuote == null)
            {
                throw new KeyNotFoundException("Le devis sélectionné est introuvable pour cette prestation.");
            }

            // Document checks
            if (fileStream == null || size == 0) throw new ArgumentException("Le fichier transmis est vide.");
            if (size > 5 * 1024 * 1024) throw new ArgumentException("Le fichier dépasse la limite autorisée (5 Mo).");

            var extension = Path.GetExtension(fileName)?.ToLowerInvariant() ?? "";
            if (extension != ".pdf")
            {
                throw new ArgumentException("Le fichier d'engagement doit impérativement être au format PDF.");
            }

            if (string.IsNullOrWhiteSpace(contentType) || !contentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Type MIME du fichier non supporté. Seul le format application/pdf est accepté.");
            }

            var cleanFileName = Path.GetFileName(fileName);
            if (string.IsNullOrWhiteSpace(cleanFileName) || cleanFileName.Contains("..") || cleanFileName.Contains("/") || cleanFileName.Contains("\\"))
            {
                throw new ArgumentException("Nom de fichier invalide.");
            }

            if (!HasPdfMagicBytes(fileStream))
            {
                throw new ArgumentException("Le contenu du fichier n'est pas un document PDF valide.");
            }

            if (firstPaymentAmount < 0)
            {
                throw new ArgumentException("Le premier versement ne peut pas être négatif.");
            }
            if (firstPaymentAmount > targetQuote.MontantTtc)
            {
                throw new ArgumentException("Le premier versement ne peut pas dépasser le montant du devis.");
            }
            if (durationYears < 1 || durationYears > 8)
            {
                throw new ArgumentException("La durée de la facilité doit être comprise entre 1 et 8 ans.");
            }

            var uploadRootPath = _settings?.UploadRootPath;
            if (string.IsNullOrWhiteSpace(uploadRootPath))
            {
                throw new InvalidOperationException("Configuration UploadRootPath manquante.");
            }

            var uploadDir = Path.Combine(uploadRootPath, "ONAS_PORTAIL", "PAYMENT", demand.NumeroDemande);
            if (!Directory.Exists(uploadDir))
            {
                Directory.CreateDirectory(uploadDir);
            }

            var storedFileName = $"engagement_signed_{Guid.NewGuid():N}.pdf";
            var physicalPath = Path.Combine(uploadDir, storedFileName);

            using (var fileDest = File.Create(physicalPath))
            {
                if (fileStream.CanSeek) fileStream.Position = 0;
                await fileStream.CopyToAsync(fileDest, cancellationToken);
            }

            var relativePath = $"/uploads/ONAS_PORTAIL/PAYMENT/{demand.NumeroDemande}/{storedFileName}";

            var doc = new BranchementDocument
            {
                Code = "FACILITY_COMMITMENT_SIGNED",
                Libelle = "Lettre d'engagement signée",
                LibelleAr = "خطاب الالتزام الموقع",
                FileName = cleanFileName,
                FilePath = relativePath,
                MimeType = "application/pdf",
                Size = size,
                DateCreation = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm:ss"),
                IsRequired = true,
                IsUploaded = true,
                Stage = "PAYMENT"
            };

            var existingTx = await _repository.paymentTransactions
                .Find(x => x.DemandeId == demand.IdString
                        && x.UserLogin == username
                        && x.QuoteId == targetQuote.IdDevis
                        && x.PaymentMethod == PaymentMethod.Facility)
                .SortByDescending(x => x.UpdatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            // Récupération ou préservation du snapshot de simulation officiel SIC
            FacilitySimulationSnapshot snapshotToUse = null;

            if (existingTx?.FacilitySimulationSnapshot != null
                && existingTx.FacilitySimulationSnapshot.InstallmentAmount > 0
                && existingTx.FacilitySimulationSnapshot.FirstPaymentAmount == firstPaymentAmount
                && existingTx.FacilitySimulationSnapshot.DurationYears == durationYears)
            {
                // Conserver strictement le snapshot SIC officiel existant
                snapshotToUse = existingTx.FacilitySimulationSnapshot;
            }
            else
            {
                // Obtenir la simulation officielle auprès du SIC Oracle (PK_FACILITE_PAIEMENT.proc_calcul_amortissement)
                var simResult = await SimulateFacilityAsync(new FacilitySimulationRequestDto
                {
                    DemandeId = demand.IdString,
                    QuoteId = targetQuote.IdDevis,
                    FirstPaymentAmount = firstPaymentAmount,
                    DurationYears = durationYears
                }, username, cancellationToken);

                if (!simResult.Valid)
                {
                    throw new InvalidOperationException($"La simulation de facilité est invalide: {string.Join(", ", simResult.ValidationMessages)}");
                }

                snapshotToUse = new FacilitySimulationSnapshot
                {
                    TotalAmount = simResult.TotalAmount,
                    FirstPaymentAmount = simResult.FirstPaymentAmount,
                    DurationYears = simResult.DurationYears,
                    CreditAmount = simResult.CreditAmount,
                    CapitalAmount = simResult.CapitalAmount,
                    InterestRate = simResult.InterestRate ?? 0m,
                    InterestAmount = simResult.InterestAmount,
                    InstallmentCount = simResult.InstallmentCount,
                    InstallmentAmount = simResult.InstallmentAmount ?? 0m
                };
            }

            PaymentTransaction tx;
            if (existingTx != null)
            {
                tx = existingTx;
                if (tx.CommitmentDocument != null && !string.IsNullOrWhiteSpace(tx.CommitmentDocument.FilePath))
                {
                    try
                    {
                        var oldPhysicalPath = ResolveStoredDocumentPath(tx.CommitmentDocument.FilePath);
                        if (File.Exists(oldPhysicalPath) && oldPhysicalPath != physicalPath)
                        {
                            File.Delete(oldPhysicalPath);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogWarning(ex, "Impossible de supprimer l'ancien document physique: {FilePath}", tx.CommitmentDocument.FilePath);
                    }
                }

                tx.CommitmentDocument = doc;
                tx.FacilitySimulationSnapshot = snapshotToUse;
                tx.Status = PaymentStatus.AwaitingFirstInstallment;
                tx.UpdatedAtUtc = DateTime.UtcNow;

                await _repository.paymentTransactions.ReplaceOneAsync(
                    Builders<PaymentTransaction>.Filter.Eq(x => x.Id, tx.Id),
                    tx,
                    new ReplaceOptions(),
                    cancellationToken);
            }
            else
            {
                tx = new PaymentTransaction
                {
                    Id = ObjectId.GenerateNewId(),
                    DemandeId = demand.IdString,
                    NumeroDemande = demand.NumeroDemande,
                    UserLogin = username,
                    SicPrestationNumber = demand.NumeroPrestationSic,
                    QuoteId = targetQuote.IdDevis,
                    QuoteType = QuoteType.FullWorks,
                    QuoteAmount = targetQuote.MontantTtc,
                    Currency = "TND",
                    PaymentMethod = PaymentMethod.Facility,
                    Status = PaymentStatus.AwaitingFirstInstallment,
                    CommitmentDocument = doc,
                    FacilitySimulationSnapshot = snapshotToUse,
                    CreatedAtUtc = DateTime.UtcNow,
                    UpdatedAtUtc = DateTime.UtcNow,
                    Version = 1
                };

                await _repository.paymentTransactions.InsertOneAsync(tx, null, cancellationToken);
            }

            demand.StatutPaiement = BranchementPaymentStatuses.EnCours;
            demand.StatutDocuments = BranchementDocumentStatuses.Calculate(demand);
            if (demand.Historique == null) demand.Historique = new List<BranchementHistoryEntry>();
            demand.Historique.Add(new BranchementHistoryEntry
            {
                DateAction = DateTime.UtcNow,
                StatutPrecedent = demand.Etat,
                StatutNouveau = demand.Etat,
                OperatorLogin = username,
                Action = BranchementWorkflowAction.PaymentProofUploaded,
                Commentaire = $"Lettre d'engagement signée et déposée par le citoyen (devis: {targetQuote.IdDevis}, durée: {durationYears} ans, 1er versement: {firstPaymentAmount:F3} DT)."
            });

            await _repository.branchements.ReplaceOneAsync(
                Builders<Branchement>.Filter.Eq(x => x.Id, demand.Id),
                demand,
                new ReplaceOptions(),
                cancellationToken);

            return new FacilityCommitmentDto
            {
                Id = tx.IdString ?? tx.Id.ToString(),
                DemandeId = demand.IdString,
                QuoteId = targetQuote.IdDevis,
                FileName = cleanFileName,
                ContentType = "application/pdf",
                Size = size,
                UploadedAtUtc = tx.UpdatedAtUtc,
                Status = "UPLOADED",
                FirstPaymentAmount = firstPaymentAmount,
                DurationYears = durationYears
            };
        }

        public async Task<(Stream FileStream, string MimeType, string FileName)> GetFacilityCommitmentDocumentByQuoteAsync(
            string quoteId,
            string username,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(quoteId)) throw new ArgumentException("Identifiant de devis requis.", nameof(quoteId));

            var tx = await _repository.paymentTransactions
                .Find(x => x.QuoteId == quoteId.Trim() && x.UserLogin == username && x.PaymentMethod == PaymentMethod.Facility && x.CommitmentDocument != null)
                .SortByDescending(x => x.UpdatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            if (tx == null || tx.CommitmentDocument == null)
            {
                throw new KeyNotFoundException("Document d'engagement signé introuvable pour ce devis.");
            }

            var physicalPath = ResolveStoredDocumentPath(tx.CommitmentDocument.FilePath);
            if (!File.Exists(physicalPath))
            {
                throw new FileNotFoundException("Le fichier d'engagement physique est introuvable sur le serveur.");
            }

            var stream = File.OpenRead(physicalPath);
            return (stream, tx.CommitmentDocument.MimeType ?? "application/pdf", tx.CommitmentDocument.FileName);
        }

        public async Task<FacilityCommitmentDto> GetFacilityCommitmentStatusByQuoteAsync(
            string quoteId,
            string username,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(quoteId)) throw new ArgumentException("Identifiant de devis requis.", nameof(quoteId));

            var tx = await _repository.paymentTransactions
                .Find(x => x.QuoteId == quoteId.Trim() && x.UserLogin == username && x.PaymentMethod == PaymentMethod.Facility && x.CommitmentDocument != null)
                .SortByDescending(x => x.UpdatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            if (tx == null || tx.CommitmentDocument == null)
            {
                return null;
            }

            return new FacilityCommitmentDto
            {
                Id = tx.IdString ?? tx.Id.ToString(),
                DemandeId = tx.DemandeId,
                QuoteId = tx.QuoteId,
                FileName = tx.CommitmentDocument.FileName,
                ContentType = tx.CommitmentDocument.MimeType ?? "application/pdf",
                Size = tx.CommitmentDocument.Size ?? 0,
                UploadedAtUtc = tx.UpdatedAtUtc,
                Status = "UPLOADED",
                FirstPaymentAmount = tx.FacilitySimulationSnapshot?.FirstPaymentAmount ?? 0m,
                DurationYears = tx.FacilitySimulationSnapshot?.DurationYears ?? 0
            };
        }

        public async Task<FacilityValidationResultDto> ValidateFacilityByQuoteAsync(
            string quoteId,
            string username,
            string demandeId = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                throw new UnauthorizedAccessException("Utilisateur non authentifié.");
            }

            if (string.IsNullOrWhiteSpace(quoteId))
            {
                throw new ArgumentException("Identifiant de devis requis.", nameof(quoteId));
            }

            // 1. Retrieve transaction for this quote, citizen and method
            var tx = await _repository.paymentTransactions
                .Find(x => x.QuoteId == quoteId.Trim()
                        && x.UserLogin == username
                        && x.PaymentMethod == PaymentMethod.Facility)
                .SortByDescending(x => x.UpdatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            if (tx == null)
            {
                throw new KeyNotFoundException("Aucun dossier de facilité de paiement trouvé pour ce devis.");
            }

            // 2. Validate DemandeId correlation if supplied
            if (!string.IsNullOrWhiteSpace(demandeId) && !string.Equals(tx.DemandeId, demandeId.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("La demande spécifiée ne correspond pas au dossier de facilité.");
            }

            if (!ObjectId.TryParse(tx.DemandeId, out var demandObjectId))
            {
                throw new InvalidOperationException("Identifiant de demande invalide dans la transaction.");
            }

            // 3. Retrieve demand and verify citizen ownership
            var demand = await _repository.branchements.Find(x => x.Id == demandObjectId && x.Usr == username).FirstOrDefaultAsync(cancellationToken);
            if (demand == null)
            {
                throw new UnauthorizedAccessException("Demande de branchement introuvable ou non autorisée pour cet utilisateur.");
            }

            // 4. Idempotency check: if transaction is already Succeeded and demand is PaiementConfirme
            if (tx.Status == PaymentStatus.Succeeded && demand.Etat == BranchementEtats.PaiementConfirme && demand.StatutPaiement == BranchementPaymentStatuses.Paye)
            {
                return new FacilityValidationResultDto
                {
                    Success = true,
                    AlreadyValidated = true,
                    TransactionId = tx.IdString ?? tx.Id.ToString(),
                    DemandeId = demand.IdString,
                    NumeroDemande = demand.NumeroDemande,
                    QuoteId = tx.QuoteId,
                    Status = tx.Status.ToString(),
                    Etat = demand.Etat,
                    StatutPaiement = demand.StatutPaiement,
                    ValidatedAtUtc = tx.CompletedAtUtc ?? tx.UpdatedAtUtc,
                    FirstPaymentAmount = tx.FacilitySimulationSnapshot?.FirstPaymentAmount ?? 0m,
                    DurationYears = tx.FacilitySimulationSnapshot?.DurationYears ?? 0,
                    Message = "La facilité de paiement a déjà été validée avec succès."
                };
            }

            // 5. Verify demand state allows this operation
            bool isEligibleStatus = demand.Etat == BranchementEtats.Validee || demand.Etat == BranchementEtats.PaiementConfirme;
            if (!isEligibleStatus)
            {
                throw new InvalidOperationException("La demande n'est pas dans un état permettant la validation du devis.");
            }

            // 6. Verify quote existence and validity
            List<SicQuoteContextResult> quotes = null;
            try
            {
                quotes = await _sicQuoteProvider.GetQuotesByBranchementAsync(demand.Id, cancellationToken);
            }
            catch { }

            if ((quotes == null || quotes.Count == 0) && !string.IsNullOrEmpty(demand.NumeroPrestationSic))
            {
                quotes = await _sicQuoteProvider.GetQuotesAsync(demand.NumeroPrestationSic, cancellationToken);
            }

            var targetQuote = quotes?.FirstOrDefault(q => q.IdDevis == quoteId.Trim());
            if (targetQuote == null)
            {
                throw new KeyNotFoundException("Le devis sélectionné est introuvable pour cette prestation.");
            }

            // 7. Verify payment method = Facility
            if (tx.PaymentMethod != PaymentMethod.Facility)
            {
                throw new InvalidOperationException("Le mode de paiement de cette transaction n'est pas une facilité de paiement.");
            }

            // 8. Verify simulation snapshot presence and consistency
            if (tx.FacilitySimulationSnapshot == null)
            {
                throw new InvalidOperationException("Aucune simulation de facilité de paiement n'est associée à ce devis.");
            }

            var sim = tx.FacilitySimulationSnapshot;
            if (sim.FirstPaymentAmount < 0 || sim.FirstPaymentAmount > targetQuote.MontantTtc)
            {
                throw new InvalidOperationException("Le montant du premier versement de la simulation est invalide.");
            }

            if (sim.DurationYears < 1 || sim.DurationYears > 8)
            {
                throw new InvalidOperationException("La durée de la facilité de paiement doit être comprise entre 1 et 8 ans.");
            }

            // 9. Verify signed commitment document presence, status and physical file existence
            if (tx.CommitmentDocument == null || string.IsNullOrWhiteSpace(tx.CommitmentDocument.FilePath) || !tx.CommitmentDocument.IsUploaded)
            {
                throw new InvalidOperationException("La lettre d'engagement signée est obligatoire pour valider définitivement la facilité.");
            }

            var physicalPath = ResolveStoredDocumentPath(tx.CommitmentDocument.FilePath);
            if (!File.Exists(physicalPath))
            {
                throw new FileNotFoundException("Le fichier physique de la lettre d'engagement signée est introuvable sur le serveur.");
            }

            // 10. Atomic-like sequence of updates
            var nowUtc = DateTime.UtcNow;

            // A. Update PaymentTransaction
            tx.Status = PaymentStatus.Succeeded;
            tx.CompletedAtUtc = nowUtc;
            tx.PaymentDate = nowUtc;
            tx.UpdatedAtUtc = nowUtc;

            await _repository.paymentTransactions.ReplaceOneAsync(
                Builders<PaymentTransaction>.Filter.Eq(x => x.Id, tx.Id),
                tx,
                new ReplaceOptions(),
                cancellationToken);

            // B. Mark Devis in MongoDB as paid
            try
            {
                var devisFilter = Builders<Devis>.Filter.And(
                    Builders<Devis>.Filter.Or(
                        Builders<Devis>.Filter.Eq(d => d.BranchementId, demand.Id),
                        Builders<Devis>.Filter.Eq(d => d.NumeroPrestationSic, demand.NumeroPrestationSic),
                        Builders<Devis>.Filter.Eq(d => d.ReferenceDemande, demand.NumeroDemande)
                    ),
                    Builders<Devis>.Filter.Or(
                        Builders<Devis>.Filter.Eq(d => d.SicDevisId, targetQuote.IdDevis),
                        Builders<Devis>.Filter.Eq("_id", ObjectId.TryParse(targetQuote.IdDevis, out var parsedDevisId) ? parsedDevisId : ObjectId.Empty)
                    )
                );

                var devisUpdate = Builders<Devis>.Update
                    .Set(d => d.IsPaid, true)
                    .Set(d => d.PaidAtUtc, nowUtc)
                    .Set(d => d.PaymentTransactionId, tx.IdString ?? tx.Id.ToString());

                await _repository.devis.UpdateOneAsync(devisFilter, devisUpdate, cancellationToken: cancellationToken);
            }
            catch (Exception devisEx)
            {
                _logger?.LogError(devisEx, "Erreur lors du marquage du devis comme payé pour SicDevisId={QuoteId}", targetQuote.IdDevis);
            }

            // C. Update Branchement demand state to "PaiementConfirme" ("10") and StatutPaiement to "PAID"
            string previousEtat = demand.Etat;
            demand.Etat = BranchementEtats.PaiementConfirme;
            demand.StatutPaiement = BranchementPaymentStatuses.Paye;
            demand.StatutDocuments = BranchementDocumentStatuses.Calculate(demand);

            if (demand.Historique == null) demand.Historique = new List<BranchementHistoryEntry>();
            demand.Historique.Add(new BranchementHistoryEntry
            {
                DateAction = nowUtc,
                StatutPrecedent = previousEtat,
                StatutNouveau = BranchementEtats.PaiementConfirme,
                OperatorLogin = username,
                Action = BranchementWorkflowAction.PaymentCompleted,
                Commentaire = $"Facilité de paiement validée définitivement par le citoyen (Devis: {targetQuote.IdDevis}, 1er versement: {sim.FirstPaymentAmount:F3} DT, durée: {sim.DurationYears} an(s)). Dossier transmis pour traitement."
            });

            await _repository.branchements.ReplaceOneAsync(
                Builders<Branchement>.Filter.Eq(x => x.Id, demand.Id),
                demand,
                new ReplaceOptions(),
                cancellationToken);

            // D. Close communication thread if exists
            try
            {
                var paymentThread = await _repository.communicationThreads
                    .Find(t => t.Type == CommunicationType.PAYMENT && t.PaymentContext != null && t.PaymentContext.QuoteId == tx.QuoteId)
                    .FirstOrDefaultAsync(cancellationToken);

                if (paymentThread != null)
                {
                    paymentThread.PaymentContext.PaymentState = "PAID";
                    paymentThread.Status = CommunicationStatus.CLOSED;
                    paymentThread.UpdatedAtUtc = nowUtc;
                    paymentThread.ClosedAtUtc = nowUtc;
                    paymentThread.ClosedBy = username;

                    await _repository.communicationThreads.ReplaceOneAsync(t => t.Id == paymentThread.Id, paymentThread, new ReplaceOptions(), cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur lors de la synchronisation de la clôture du fil de paiement pour facilité");
            }

            // E. Create User Notification
            string quoteRef = !string.IsNullOrWhiteSpace(targetQuote.ReferenceDevis) ? targetQuote.ReferenceDevis : targetQuote.IdDevis;
            await CreateNotificationAsync(
                demand,
                "PAYMENT_SUCCEEDED",
                "Facilité de paiement validée",
                "تم تأكيد وتفعيل تسهيلات الدفع",
                $"Votre facilité de paiement pour le devis {quoteRef} (demande {demand.NumeroDemande}) a été validée avec succès. Votre dossier a été transmis pour traitement.",
                $"تم تأكيد وتفعيل تسهيلات الدفع لعرض السعر {quoteRef} (طلب {demand.NumeroDemande}) بنجاح. تم تحويل ملفكم للمعالجة.",
                "VIEW_DEMAND",
                demand.IdString
            );

            return new FacilityValidationResultDto
            {
                Success = true,
                AlreadyValidated = false,
                TransactionId = tx.IdString ?? tx.Id.ToString(),
                DemandeId = demand.IdString,
                NumeroDemande = demand.NumeroDemande,
                QuoteId = tx.QuoteId,
                Status = tx.Status.ToString(),
                Etat = demand.Etat,
                StatutPaiement = demand.StatutPaiement,
                ValidatedAtUtc = nowUtc,
                FirstPaymentAmount = sim.FirstPaymentAmount,
                DurationYears = sim.DurationYears,
                Message = "Votre facilité de paiement a été validée avec succès."
            };
        }

        public async Task<(Stream FileStream, string MimeType, string FileName)> GetQuotePdfAsync(
            string demandeId,
            string quoteId,
            string username,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                throw new UnauthorizedAccessException("Utilisateur non authentifié.");
            }

            if (!ObjectId.TryParse(demandeId, out ObjectId objectId))
            {
                throw new ArgumentException("Identifiant de demande invalide.");
            }

            var demand = await _repository.branchements.Find(x => x.Id == objectId).FirstOrDefaultAsync(cancellationToken);
            if (demand == null)
            {
                throw new KeyNotFoundException("Demande introuvable.");
            }
            if (!string.Equals(demand.Usr?.Trim(), username.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Vous n'êtes pas autorisé à consulter ce devis.");
            }

            // Check if quote corresponds to a synchronized Mongo Devis with a NuxeoPath
            if (_nuxeoDocumentClient != null)
            {
                var devisFilter = Builders<Devis>.Filter.And(
                    Builders<Devis>.Filter.Eq(d => d.BranchementId, demand.Id),
                    Builders<Devis>.Filter.Or(
                        Builders<Devis>.Filter.Eq(d => d.SicDevisId, quoteId),
                        Builders<Devis>.Filter.Eq("_id", ObjectId.TryParse(quoteId, out var devisObjId) ? devisObjId : ObjectId.Empty)
                    )
                );

                var mongoDevis = await _repository.devis.Find(devisFilter).FirstOrDefaultAsync(cancellationToken);
                if (mongoDevis != null && !string.IsNullOrWhiteSpace(mongoDevis.NuxeoPath))
                {
                    _logger?.LogInformation("Récupération du PDF de devis réel depuis Nuxeo pour SicDevisId={SicDevisId}, Branchement={NumeroDemande}",
                        mongoDevis.SicDevisId, demand.NumeroDemande);

                    var pdfBytes = await _nuxeoDocumentClient.GetDocumentPdfBytesAsync(mongoDevis.NuxeoPath, cancellationToken);
                    var pdfStream = new MemoryStream(pdfBytes);
                    var refName = !string.IsNullOrWhiteSpace(mongoDevis.ReferenceDevis) ? mongoDevis.ReferenceDevis : mongoDevis.SicDevisId;
                    var fileName = $"Devis_ONAS_{refName}.pdf";
                    return (pdfStream, "application/pdf", fileName);
                }
            }

            var quotes = await _sicQuoteProvider.GetQuotesAsync(demand.NumeroPrestationSic, cancellationToken);
            var quote = quotes?.FirstOrDefault(q => q.IdDevis == quoteId);
            if (quote == null)
            {
                throw new KeyNotFoundException("Devis introuvable.");
            }

            // In local development/mock, we generate a mock pdf devis file on the fly if it doesn't exist
            var uploadRootPath = _settings?.UploadRootPath;
            if (string.IsNullOrWhiteSpace(uploadRootPath))
            {
                throw new InvalidOperationException("UploadRootPath manquante.");
            }

            var uploadDir = Path.Combine(uploadRootPath, "ONAS_PORTAIL", "PAYMENT", demand.NumeroDemande);
            if (!Directory.Exists(uploadDir))
            {
                Directory.CreateDirectory(uploadDir);
            }

            var storedFileName = $"devis_{quoteId}.pdf";
            var physicalPath = Path.Combine(uploadDir, storedFileName);

            if (!File.Exists(physicalPath))
            {
                using (var writer = new StreamWriter(File.Create(physicalPath)))
                {
                    writer.WriteLine("%PDF-1.4");
                    writer.WriteLine($"% DEVIS DE BRANCHEMENT ONAS - {quote.TypeDevis}");
                    writer.WriteLine($"Référence Prestation SIC: {quote.NumeroPrestation}");
                    writer.WriteLine($"Référence Demande: {demand.NumeroDemande}");
                    writer.WriteLine($"Citoyen: {demand.Name}");
                    writer.WriteLine($"Date Génération: {quote.DateGeneration:dd/MM/yyyy}");
                    writer.WriteLine($"Date Expiration: {quote.DateExpiration:dd/MM/yyyy}");
                    writer.WriteLine($"Montant HT: {quote.MontantTtc / 1.19m:F3} DT");
                    writer.WriteLine($"Montant TVA (19%): {quote.MontantTtc - (quote.MontantTtc / 1.19m):F3} DT");
                    writer.WriteLine($"Montant TTC: {quote.MontantTtc:F3} DT");
                    writer.WriteLine("EOF");
                }
            }

            var stream = File.OpenRead(physicalPath);
            return (stream, "application/pdf", $"Devis_{demand.NumeroDemande}.pdf");
        }

        public async Task<bool> ProcessSmtCallbackAsync(
            string paymentId,
            string externalTransactionId,
            string responseCode,
            string authCode,
            string failureReason,
            CancellationToken cancellationToken = default)
        {
            // Resolve payment transaction by either internal paymentId or externalTransactionId
            PaymentTransaction tx = null;
            if (ObjectId.TryParse(paymentId, out ObjectId objId))
            {
                tx = await _repository.paymentTransactions.Find(t => t.Id == objId).FirstOrDefaultAsync(cancellationToken);
            }
            else
            {
                tx = await _repository.paymentTransactions.Find(t => t.ExternalTransactionId == externalTransactionId).FirstOrDefaultAsync(cancellationToken);
            }

            if (tx == null)
            {
                _logger.LogError($"SMT callback transaction not found: PaymentId={paymentId}, ExtTxId={externalTransactionId}");
                return false;
            }

            // Idempotency check: if transaction is already in finished state
            if (tx.Status == PaymentStatus.Succeeded || tx.Status == PaymentStatus.Failed || tx.Status == PaymentStatus.Rejected)
            {
                _logger.LogInformation($"SMT Callback already processed (idempotent). TxId={tx.IdString}, CurrentStatus={tx.Status}");
                return true;
            }

            var demand = await _repository.branchements.Find(x => x.Id == ObjectId.Parse(tx.DemandeId)).FirstOrDefaultAsync(cancellationToken);
            if (demand == null)
            {
                _logger.LogError($"SMT callback demand not found: DemandeId={tx.DemandeId}");
                return false;
            }

            tx.UpdatedAtUtc = DateTime.UtcNow;
            tx.ExternalTransactionId = externalTransactionId;
            tx.AuthorizationCode = authCode;

            if (responseCode == "SUCCESS" || responseCode == "APPROVED")
            {
                tx.Status = PaymentStatus.Succeeded;
                tx.CompletedAtUtc = DateTime.UtcNow;
                tx.PaymentDate = DateTime.UtcNow;

                // Update demand state to "PaiementConfirme" (State "10") and StatutPaiement to "PAID"
                demand.Etat = BranchementEtats.PaiementConfirme;
                demand.StatutPaiement = BranchementPaymentStatuses.Paye;
                demand.StatutDocuments = BranchementDocumentStatuses.Calculate(demand);
                if (demand.Historique == null) demand.Historique = new List<BranchementHistoryEntry>();
                demand.Historique.Add(new BranchementHistoryEntry
                {
                    DateAction = DateTime.UtcNow,
                    StatutPrecedent = "3",
                    StatutNouveau = BranchementEtats.PaiementConfirme,
                    OperatorLogin = "SYSTEM_SMT",
                    Action = BranchementWorkflowAction.PaymentCompleted,
                    Commentaire = $"Paiement en ligne confirmé via ClickToPay. Montant débité: {tx.QuoteAmount:F3} DT. Code d'autorisation: {authCode}."
                });

                await _repository.branchements.ReplaceOneAsync(Builders<Branchement>.Filter.Eq(x => x.Id, demand.Id), demand, new ReplaceOptions(), cancellationToken);

                // Synchronize payment state inside the corresponding CommunicationThread
                try
                {
                    var paymentThread = await _repository.communicationThreads
                        .Find(t => t.Type == CommunicationType.PAYMENT && t.PaymentContext != null && t.PaymentContext.QuoteId == tx.QuoteId)
                        .FirstOrDefaultAsync(cancellationToken);
                    
                    if (paymentThread != null)
                    {
                        paymentThread.PaymentContext.PaymentState = "PAID";
                        paymentThread.Status = CommunicationStatus.CLOSED;
                        paymentThread.UpdatedAtUtc = DateTime.UtcNow;
                        paymentThread.ClosedAtUtc = DateTime.UtcNow;
                        paymentThread.ClosedBy = "SYSTEM";
                        
                        await _repository.communicationThreads.ReplaceOneAsync(t => t.Id == paymentThread.Id, paymentThread, new ReplaceOptions(), cancellationToken);
                        
                        // Add a system message indicating payment completion
                        var systemMessage = new CommunicationMessage
                        {
                            ThreadId = paymentThread.Id,
                            SenderType = "AGENT",
                            SenderLogin = "system",
                            SenderDisplayName = "Système de Paiement",
                            Body = "Le paiement du devis a été confirmé avec succès. L'échange est maintenant clôturé.",
                            CreatedAtUtc = DateTime.UtcNow,
                            Attachments = new List<CommunicationAttachment>()
                        };
                        await _repository.communicationMessages.InsertOneAsync(systemMessage, new InsertOneOptions(), cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de la synchronisation du statut de paiement dans le fil de discussion");
                }

                // Mark the selected Devis in MongoDB as paid
                try
                {
                    var devisFilter = Builders<Devis>.Filter.And(
                        Builders<Devis>.Filter.Or(
                            Builders<Devis>.Filter.Eq(d => d.BranchementId, demand.Id),
                            Builders<Devis>.Filter.Eq(d => d.NumeroPrestationSic, demand.NumeroPrestationSic),
                            Builders<Devis>.Filter.Eq(d => d.ReferenceDemande, demand.NumeroDemande)
                        ),
                        Builders<Devis>.Filter.Or(
                            Builders<Devis>.Filter.Eq(d => d.SicDevisId, tx.QuoteId),
                            Builders<Devis>.Filter.Eq("_id", ObjectId.TryParse(tx.QuoteId, out var parsedDevisId) ? parsedDevisId : ObjectId.Empty)
                        )
                    );

                    var devisUpdate = Builders<Devis>.Update
                        .Set(d => d.IsPaid, true)
                        .Set(d => d.PaidAtUtc, DateTime.UtcNow)
                        .Set(d => d.PaymentTransactionId, tx.IdString ?? tx.Id.ToString());

                    await _repository.devis.UpdateOneAsync(devisFilter, devisUpdate, cancellationToken: cancellationToken);
                }
                catch (Exception devisEx)
                {
                    _logger?.LogError(devisEx, "Erreur lors du marquage du devis comme payé pour SicDevisId={QuoteId}", tx.QuoteId);
                }

                // Persist payment transaction before notification / email
                await _repository.paymentTransactions.ReplaceOneAsync(Builders<PaymentTransaction>.Filter.Eq(x => x.Id, tx.Id), tx, new ReplaceOptions(), cancellationToken);

                // Send success notification
                var portalNotification = await CreateNotificationAsync(
                    demand,
                    "PAYMENT_SUCCEEDED",
                    "Paiement confirmé",
                    "تأكيد عملية الدفع",
                    $"Le paiement de votre devis de branchement pour la demande {demand.NumeroDemande} a été validé avec succès.",
                    $"تم قبول عملية دفع التسعيرة للطلب رقم {demand.NumeroDemande} بنجاح.",
                    "VIEW_DEMAND",
                    demand.IdString
                );

                // Attempt payment confirmation email if notification service is available
                // IMPORTANT: As per specification Section 6, facility confirmation email is DEFERRED
                bool isFacilityPayment = tx.PaymentMethod == PaymentMethod.Facility || tx.FacilitySimulationSnapshot != null;
                if (!isFacilityPayment && _notificationService != null && portalNotification != null)
                {
                    try
                    {
                        // SMT callbacks do not reliably contain Citizen Accept-Language header; fallback to "fr"
                        string lang = "fr";
                        await _notificationService.SendPaymentConfirmationEmailAsync(demand, tx, portalNotification, lang);
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogError(ex, "Erreur inattendue lors de l'envoi de l'email de confirmation de paiement (demande {NumeroDemande})", demand.NumeroDemande);
                    }
                }
            }
            else
            {
                tx.Status = PaymentStatus.Failed;
                tx.FailureCode = responseCode;
                tx.FailureReason = failureReason;

                demand.StatutPaiement = tx.FacilitySimulationSnapshot != null ? BranchementPaymentStatuses.EnCours : BranchementPaymentStatuses.DevisDisponible;
                demand.StatutDocuments = BranchementDocumentStatuses.Calculate(demand);

                if (demand.Historique == null) demand.Historique = new List<BranchementHistoryEntry>();
                demand.Historique.Add(new BranchementHistoryEntry
                {
                    DateAction = DateTime.UtcNow,
                    StatutPrecedent = demand.Etat,
                    StatutNouveau = demand.Etat,
                    OperatorLogin = "SYSTEM_SMT",
                    Action = BranchementWorkflowAction.Rejet,
                    Commentaire = $"Le paiement en ligne a échoué. Code SMT: {responseCode}. Motif: {failureReason}. Retour à l'état de paiement en attente."
                });

                await _repository.branchements.ReplaceOneAsync(Builders<Branchement>.Filter.Eq(x => x.Id, demand.Id), demand, new ReplaceOptions(), cancellationToken);

                // Update payment state to FAILED in the communication thread
                try
                {
                    var paymentThread = await _repository.communicationThreads
                        .Find(t => t.Type == CommunicationType.PAYMENT && t.PaymentContext != null && t.PaymentContext.QuoteId == tx.QuoteId)
                        .FirstOrDefaultAsync(cancellationToken);
                    
                    if (paymentThread != null)
                    {
                        paymentThread.PaymentContext.PaymentState = "FAILED";
                        paymentThread.UpdatedAtUtc = DateTime.UtcNow;
                        
                        await _repository.communicationThreads.ReplaceOneAsync(t => t.Id == paymentThread.Id, paymentThread, new ReplaceOptions(), cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de la synchronisation de l'échec de paiement dans le fil de discussion");
                }

                // Send failure notification
                await CreateNotificationAsync(
                    demand,
                    "PAYMENT_FAILED",
                    "Paiement rejeté",
                    "فشل عملية الدفع",
                    $"Le paiement en ligne de votre devis pour la demande {demand.NumeroDemande} a été rejeté par la banque.",
                    $"تم رفض عملية الدفع الإلكتروني لعرض الأسعار للطلب رقم {demand.NumeroDemande} من قبل البنك.",
                    "VIEW_DEMAND",
                    demand.IdString
                );
            }

            await _repository.paymentTransactions.ReplaceOneAsync(Builders<PaymentTransaction>.Filter.Eq(x => x.Id, tx.Id), tx, new ReplaceOptions(), cancellationToken);
            return true;
        }

        public async Task<PaymentTransaction> GetPaymentTransactionAsync(
            string paymentId,
            string username,
            CancellationToken cancellationToken = default)
        {
            if (!ObjectId.TryParse(paymentId, out ObjectId objectId))
            {
                throw new ArgumentException("Identifiant de paiement invalide.");
            }

            return await _repository.paymentTransactions.Find(x => x.Id == objectId && x.UserLogin == username).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<PaymentFacilitySettings> GetFacilitySettingsAsync(CancellationToken cancellationToken = default)
        {
            var settings = await _repository.paymentFacilitySettings.Find(new BsonDocument()).FirstOrDefaultAsync(cancellationToken);
            if (settings == null)
            {
                // Fallback to in-memory default if seed failed or collection dropped
                return new PaymentFacilitySettings
                {
                    InterestRate = 0.05m,
                    MinimumFirstPaymentAmount = 400.000m,
                    MinimumFirstPaymentPercentage = 10.0m,
                    MinimumDurationYears = 2,
                    MaximumDurationYears = 5,
                    InstallmentsPerYear = 4,
                    IsEnabled = true
                };
            }
            return settings;
        }

        public async Task UpdateFacilitySettingsAsync(
            PaymentFacilitySettings settings,
            string updatedBy,
            CancellationToken cancellationToken = default)
        {
            var existing = await GetFacilitySettingsAsync(cancellationToken);
            settings.Id = existing.Id;
            settings.UpdatedAtUtc = DateTime.UtcNow;
            settings.UpdatedBy = updatedBy;

            await _repository.paymentFacilitySettings.ReplaceOneAsync(
                Builders<PaymentFacilitySettings>.Filter.Eq(x => x.Id, existing.Id),
                settings,
                new ReplaceOptions { IsUpsert = true },
                cancellationToken);
        }

        private string contextPreviousState(string state)
        {
            // Simple helper to guess previous state
            return state == "9" ? "9" : "3";
        }

        private async Task<Notification> CreateNotificationAsync(
            Branchement demand,
            string eventType,
            string titleFr,
            string titleAr,
            string messageFr,
            string messageAr,
            string actionType = null,
            string actionTargetId = null)
        {
            try
            {
                var notification = new Notification
                {
                    Id = ObjectId.GenerateNewId(),
                    IdClient = demand.Usr,
                    Usr = demand.Usr,
                    Lu = "N",
                    IsRead = false,
                    SourceType = "PORTAIL",
                    DemandeId = demand.IdString,
                    NumeroDemande = demand.NumeroDemande,
                    EventType = eventType,
                    Category = "PAYMENT",
                    TitleFr = titleFr,
                    TitleAr = titleAr,
                    MessageFr = messageFr,
                    MessageAr = messageAr,
                    ActionType = actionType,
                    ActionTargetId = actionTargetId,
                    CreatedAt = DateTime.UtcNow,
                    Date = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
                    EmailSent = false
                };

                await _repository.notifications.InsertOneAsync(notification);
                return notification;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create portal notification for event {EventType}", eventType);
                return null;
            }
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

            return Path.Combine(uploadRootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
        }

        /// <summary>
        /// Robust normalization and validation helper for offline payment methods (Bank Transfer, CCP Transfer).
        /// Accepts canonical values and known aliases (e.g., BANK_TRANSFER, BankTransfer, CCP_TRANSFER, CcpTransfer).
        /// Rejects online methods (WebClickToPay, Facility) and unknown/null values.
        /// </summary>
        public static bool TryParseOfflinePaymentMethod(string rawMethod, out PaymentMethod method)
        {
            method = default;
            if (string.IsNullOrWhiteSpace(rawMethod))
            {
                return false;
            }

            var clean = rawMethod.Trim().Replace("-", "").Replace("_", "");

            if (string.Equals(clean, "BANKTRANSFER", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(clean, "VIREMENTBANCAIRE", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(clean, "BANK", StringComparison.OrdinalIgnoreCase))
            {
                method = PaymentMethod.BankTransfer;
                return true;
            }

            if (string.Equals(clean, "CCPTRANSFER", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(clean, "VIREMENTCCP", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(clean, "CCP", StringComparison.OrdinalIgnoreCase))
            {
                method = PaymentMethod.CcpTransfer;
                return true;
            }

            return false;
        }

        private static bool HasPdfMagicBytes(Stream stream)
        {
            if (stream == null || !stream.CanRead) return false;
            long originalPos = stream.CanSeek ? stream.Position : 0;
            try
            {
                if (stream.CanSeek) stream.Position = 0;
                byte[] header = new byte[5];
                int read = stream.Read(header, 0, 5);
                if (read < 5) return false;
                // Check %PDF- in ASCII: 0x25, 0x50, 0x44, 0x46, 0x2D
                return header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46 && header[4] == 0x2D;
            }
            finally
            {
                if (stream.CanSeek) stream.Position = originalPos;
            }
        }
    }
}
