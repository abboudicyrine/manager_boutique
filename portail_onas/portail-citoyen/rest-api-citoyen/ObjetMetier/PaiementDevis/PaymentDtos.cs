using ObjetMetier;
using System;
using System.Collections.Generic;

namespace ObjetMetier.PaiementDevis
{
    public class QuoteOptionDto
    {
        public string Id { get; set; }
        public string Reference { get; set; }
        public string Type { get; set; } // Matches QuoteType as string: FULL_WORKS or TECHNICAL_SUPPORT
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "TND";
        public DateTime? GeneratedAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public bool PdfAvailable { get; set; }
        public bool Selectable { get; set; }
        public bool OfficeValidated { get; set; }
        public bool IsPaid { get; set; }
    }

    public class PaymentQuoteContextDto
    {
        public string DemandeId { get; set; }
        public string NumeroDemande { get; set; }
        public string Nature { get; set; }
        public string Categorie { get; set; }
        public string CurrentStatus { get; set; }
        public string QuoteStatus { get; set; }
        public bool Expired { get; set; }
        public bool OfficeValidated { get; set; }
        public string CustomerCategory { get; set; }
        public bool SonedeIndividual { get; set; }
        public bool FacilityEligible { get; set; }
        public bool AwaitingOfflineProofValidation { get; set; }
        public PendingOfflinePaymentDto PendingOfflinePayment { get; set; }
        public PendingOfflinePaymentDto PaidOfflinePayment { get; set; }
        public FacilityCommitmentDto FacilityCommitment { get; set; }
        public List<QuoteOptionDto> Quotes { get; set; } = new List<QuoteOptionDto>();
        public List<string> AllowedPaymentMethods { get; set; } = new List<string>();
        public string PropertyAddress { get; set; }
        public string OwnerName { get; set; }
        public string OwnerFirstName { get; set; }
        public string OwnerLastName { get; set; }
        public string OwnerCin { get; set; }
        public string OwnerAddress { get; set; }
        public string SonedeReference { get; set; }
        public string DateDemande { get; set; }
        public string District { get; set; }
        public string DirectionRegionale { get; set; }
    }

    public class PendingOfflinePaymentDto
    {
        public string TransactionId { get; set; }
        public string PaymentMethod { get; set; }
        public string Reference { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "TND";
        public string QuoteId { get; set; }
        public string QuoteType { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public class FacilitySimulationRequestDto
    {
        public string DemandeId { get; set; }
        public string QuoteId { get; set; }
        public decimal FirstPaymentAmount { get; set; }
        public int DurationYears { get; set; }
    }

    public class FacilitySimulationResultDto
    {
        public decimal TotalAmount { get; set; }
        public decimal FirstPaymentAmount { get; set; }
        public int DurationYears { get; set; }
        public decimal CreditAmount { get; set; }

        /// <summary>
        /// Part CAPITAL composant UNE échéance, retournée directement par la procédure Oracle SIC (p_mnt_capital).
        /// IMPORTANT : Ne représente PAS le capital total restant dû, mais la part en capital amortie dans une échéance.
        /// </summary>
        public decimal CapitalAmount { get; set; }

        public decimal? InterestRate { get; set; }

        /// <summary>
        /// Part INTÉRÊT composant UNE échéance, retournée directement par la procédure Oracle SIC (p_mnt_interet).
        /// IMPORTANT : Ne représente PAS les intérêts totaux globaux, mais la part en intérêt dans une échéance.
        /// </summary>
        public decimal InterestAmount { get; set; }

        /// <summary>
        /// Nombre total d'échéances retourné directement par la procédure Oracle SIC (p_nbr_eche).
        /// </summary>
        public int InstallmentCount { get; set; }

        /// <summary>
        /// Montant d'UNE échéance = CapitalAmount + InterestAmount (composé à partir des deux composantes SIC).
        /// IMPORTANT : Ne PAS diviser par InstallmentCount.
        /// </summary>
        public decimal? InstallmentAmount { get; set; }

        public decimal? MinimumFirstPayment { get; set; }
        public bool Valid { get; set; }
        public List<string> ValidationMessages { get; set; } = new List<string>();
        public List<QuarterlyInstallmentDto> QuarterlyDetails { get; set; } = new List<QuarterlyInstallmentDto>();
    }

    public class QuarterlyInstallmentDto
    {
        public int InstallmentNumber { get; set; }
        public string LabelFr { get; set; }
        public string LabelAr { get; set; }
        public decimal CapitalAmount { get; set; }
        public decimal InterestAmount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class ErrorResponseDto
    {
        public bool Success { get; set; } = false;
        public string Code { get; set; }
        public string Message { get; set; }
        public object Details { get; set; }
    }

    public class InitializePaymentRequestDto
    {
        public string DemandeId { get; set; }
        public string QuoteId { get; set; }
        public string PaymentMethod { get; set; }
    }

    public class InitializePaymentResultDto
    {
        public string PaymentId { get; set; }
        public string RedirectUrl { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    public class FacilityCommitmentDto
    {
        public string Id { get; set; }
        public string DemandeId { get; set; }
        public string QuoteId { get; set; }
        public string FileName { get; set; }
        public string ContentType { get; set; } = "application/pdf";
        public long Size { get; set; }
        public DateTime UploadedAtUtc { get; set; }
        public string Status { get; set; } = "UPLOADED";
        public decimal FirstPaymentAmount { get; set; }
        public int DurationYears { get; set; }
    }

    public class FacilityValidationResultDto
    {
        public bool Success { get; set; } = true;
        public string TransactionId { get; set; }
        public string DemandeId { get; set; }
        public string NumeroDemande { get; set; }
        public string QuoteId { get; set; }
        public string Status { get; set; }
        public string Etat { get; set; }
        public string StatutPaiement { get; set; }
        public DateTime ValidatedAtUtc { get; set; }
        public decimal FirstPaymentAmount { get; set; }
        public int DurationYears { get; set; }
        public bool AlreadyValidated { get; set; }
        public string Message { get; set; }
    }
}

