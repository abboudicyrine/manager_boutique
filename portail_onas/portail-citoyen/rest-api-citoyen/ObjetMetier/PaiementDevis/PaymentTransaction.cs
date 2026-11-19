using ObjetMetier.Branchement;
using ObjetMetier;
using System;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier.PaiementDevis
{
    public class PaymentTransaction : ObjetPersistant
    {
        [BsonIgnore]
        public string IdString => Id != null ? Id.ToString() : null;

        [BsonElement("demandeId")]
        public string DemandeId { get; set; }

        [BsonElement("numeroDemande")]
        public string NumeroDemande { get; set; }

        [BsonElement("userLogin")]
        public string UserLogin { get; set; }

        [BsonElement("sicPrestationNumber")]
        public string SicPrestationNumber { get; set; }

        [BsonElement("quoteId")]
        public string QuoteId { get; set; }

        [BsonElement("quoteType")]
        [BsonRepresentation(MongoDB.Bson.BsonType.String)]
        public QuoteType QuoteType { get; set; }

        [BsonElement("quoteAmount")]
        public decimal QuoteAmount { get; set; }

        [BsonElement("currency")]
        public string Currency { get; set; }

        [BsonElement("paymentMethod")]
        [BsonRepresentation(MongoDB.Bson.BsonType.String)]
        public PaymentMethod PaymentMethod { get; set; }

        [BsonElement("status")]
        [BsonRepresentation(MongoDB.Bson.BsonType.String)]
        public PaymentStatus Status { get; set; }

        [BsonElement("externalTransactionId")]
        [BsonIgnoreIfNull]
        public string ExternalTransactionId { get; set; }

        [BsonElement("authorizationCode")]
        [BsonIgnoreIfNull]
        public string AuthorizationCode { get; set; }

        [BsonElement("failureCode")]
        [BsonIgnoreIfNull]
        public string FailureCode { get; set; }

        [BsonElement("failureReason")]
        [BsonIgnoreIfNull]
        public string FailureReason { get; set; }

        [BsonElement("cardMask")]
        [BsonIgnoreIfNull]
        public string CardMask { get; set; }

        [BsonElement("paymentDate")]
        [BsonIgnoreIfNull]
        public DateTime? PaymentDate { get; set; }

        [BsonElement("proofDocument")]
        [BsonIgnoreIfNull]
        public BranchementDocument ProofDocument { get; set; }

        [BsonElement("commitmentDocument")]
        [BsonIgnoreIfNull]
        public BranchementDocument CommitmentDocument { get; set; }

        [BsonElement("facilitySimulationSnapshot")]
        [BsonIgnoreIfNull]
        public FacilitySimulationSnapshot FacilitySimulationSnapshot { get; set; }

        [BsonElement("createdAtUtc")]
        public DateTime CreatedAtUtc { get; set; }

        [BsonElement("updatedAtUtc")]
        public DateTime UpdatedAtUtc { get; set; }

        [BsonElement("completedAtUtc")]
        [BsonIgnoreIfNull]
        public DateTime? CompletedAtUtc { get; set; }

        [BsonElement("correlationId")]
        [BsonIgnoreIfNull]
        public string CorrelationId { get; set; }

        [BsonElement("version")]
        public int Version { get; set; }

        [BsonElement("isProcessedByAdmin")]
        public bool IsProcessedByAdmin { get; set; } = false;

        [BsonElement("processedAtUtc")]
        [BsonIgnoreIfNull]
        public DateTime? ProcessedAtUtc { get; set; }

        [BsonElement("processedByAdminLogin")]
        [BsonIgnoreIfNull]
        public string ProcessedByAdminLogin { get; set; }

        [BsonElement("adminProcessingNotes")]
        [BsonIgnoreIfNull]
        public string AdminProcessingNotes { get; set; }
    }

    public class FacilitySimulationSnapshot
    {
        public decimal TotalAmount { get; set; }
        public decimal FirstPaymentAmount { get; set; }
        public int DurationYears { get; set; }
        public decimal CreditAmount { get; set; }
        public decimal CapitalAmount { get; set; }
        public decimal InterestRate { get; set; }
        public decimal InterestAmount { get; set; }
        public int InstallmentCount { get; set; }
        public decimal InstallmentAmount { get; set; }
    }
}
