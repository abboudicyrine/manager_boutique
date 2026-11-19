using System;
using System.Collections.Generic;

namespace ObjetMetier.PaiementDevis
{
    public class AdminPaymentSearchRequestDto
    {
        public string ReferenceDemande { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string PaymentMethod { get; set; }
        public string Status { get; set; }
        public bool? IsProcessedByAdmin { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class AdminPaymentSummaryDto
    {
        public string Id { get; set; }
        public string DemandeId { get; set; }
        public string NumeroDemande { get; set; }
        public string CitizenLogin { get; set; }
        public string SicPrestationNumber { get; set; }
        public string QuoteId { get; set; }
        public string QuoteType { get; set; }
        public decimal QuoteAmount { get; set; }
        public string Currency { get; set; }
        public string PaymentMethod { get; set; }
        public string Status { get; set; }
        public bool IsProcessedByAdmin { get; set; }
        public DateTime? ProcessedAtUtc { get; set; }
        public string ProcessedByAdminLogin { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? PaymentDate { get; set; }
        public string AuthorizationCode { get; set; }
        public string ExternalTransactionId { get; set; }
        public bool HasProofDocument { get; set; }
        public bool HasCommitmentDocument { get; set; }
    }

    public class AdminPaymentSearchResultDto
    {
        public List<AdminPaymentSummaryDto> Items { get; set; } = new List<AdminPaymentSummaryDto>();
        public long TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    }

    public class AdminPaymentDetailDto
    {
        public string Id { get; set; }
        public string DemandeId { get; set; }
        public string NumeroDemande { get; set; }
        public string CitizenLogin { get; set; }
        public string CitizenName { get; set; }
        public string SicPrestationNumber { get; set; }
        public string QuoteId { get; set; }
        public string QuoteType { get; set; }
        public decimal QuoteAmount { get; set; }
        public string Currency { get; set; }
        public string PaymentMethod { get; set; }
        public string Status { get; set; }
        public string ExternalTransactionId { get; set; }
        public string AuthorizationCode { get; set; }
        public string CardMask { get; set; }
        public DateTime? PaymentDate { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
        public bool IsProcessedByAdmin { get; set; }
        public DateTime? ProcessedAtUtc { get; set; }
        public string ProcessedByAdminLogin { get; set; }
        public string AdminProcessingNotes { get; set; }
        public bool HasProofDocument { get; set; }
        public string ProofDocumentFileName { get; set; }
        public long? ProofDocumentSizeBytes { get; set; }
        public string ProofDocumentMimeType { get; set; }
        public string ProofDocumentDateCreation { get; set; }
        public bool HasCommitmentDocument { get; set; }
        public string CommitmentDocumentFileName { get; set; }
        public long? CommitmentDocumentSizeBytes { get; set; }
        public FacilitySimulationSnapshot FacilitySimulation { get; set; }
    }

    public class MarkPaymentProcessedRequestDto
    {
        public string Notes { get; set; }
    }

    public class MarkPaymentProcessedResultDto
    {
        public bool Success { get; set; }
        public bool AlreadyProcessed { get; set; }
        public string Message { get; set; }
        public string TransactionId { get; set; }
        public bool IsProcessedByAdmin { get; set; }
        public DateTime? ProcessedAtUtc { get; set; }
        public string ProcessedByAdminLogin { get; set; }
    }

    public class FacilityCommitmentDocumentAdminDto
    {
        public string Id { get; set; }
        public string FileName { get; set; }
        public string ContentType { get; set; }
        public long? Size { get; set; }
        public DateTime? UploadedAt { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class FacilityPaymentAdminDto
    {
        public string PaymentMethod { get; set; } = "Facility";
        public string Status { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal FirstPaymentAmount { get; set; }
        public decimal CreditAmount { get; set; }
        public decimal CapitalAmount { get; set; }
        public decimal InterestAmount { get; set; }
        public decimal? InterestRate { get; set; }
        public int DurationYears { get; set; }
        public int InstallmentCount { get; set; }
        public decimal InstallmentAmount { get; set; }
        public DateTime? ValidatedAt { get; set; }
        public FacilityCommitmentDocumentAdminDto CommitmentDocument { get; set; }
    }
}
