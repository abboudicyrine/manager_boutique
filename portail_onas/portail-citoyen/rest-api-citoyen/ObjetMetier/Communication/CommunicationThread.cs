using System;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier.Communication
{
    public class PaymentContext
    {
        [BsonElement("demandeId")]
        public string DemandeId { get; set; }

        [BsonElement("quoteId")]
        public string QuoteId { get; set; }

        [BsonElement("paymentState")]
        public string PaymentState { get; set; } // WAITING_PAYMENT | PAID | FAILED
    }

    public class CreatedByInfo
    {
        [BsonElement("id")]
        public string Id { get; set; }

        [BsonElement("login")]
        public string Login { get; set; }

        [BsonElement("displayName")]
        public string DisplayName { get; set; }
    }

    public class CommunicationThread : ObjetPersistant
    {
        [BsonElement("type")]
        [BsonRepresentation(BsonType.String)]
        public CommunicationType Type { get; set; }

        [BsonElement("subject")]
        public string Subject { get; set; }

        [BsonElement("targetType")]
        public string TargetType { get; set; } // BRANCHEMENT | CONTRACT | RECLAMATION | IDENTITY

        [BsonElement("targetId")]
        public string TargetId { get; set; }

        [BsonElement("targetReference")]
        public string TargetReference { get; set; }

        [BsonElement("citizenLogin")]
        public string CitizenLogin { get; set; }

        [BsonElement("status")]
        [BsonRepresentation(BsonType.String)]
        public CommunicationStatus Status { get; set; }

        [BsonElement("createdBy")]
        public CreatedByInfo CreatedBy { get; set; }

        [BsonElement("createdAtUtc")]
        public DateTime CreatedAtUtc { get; set; }

        [BsonElement("updatedAtUtc")]
        public DateTime UpdatedAtUtc { get; set; }

        [BsonElement("readAtUtc")]
        public DateTime? ReadAtUtc { get; set; }

        [BsonElement("closedAtUtc")]
        public DateTime? ClosedAtUtc { get; set; }

        [BsonElement("closedBy")]
        public string ClosedBy { get; set; }

        [BsonElement("paymentContext")]
        public PaymentContext PaymentContext { get; set; }
    }
}
