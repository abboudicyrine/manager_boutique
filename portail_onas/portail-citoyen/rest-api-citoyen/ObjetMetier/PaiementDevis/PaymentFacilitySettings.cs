using ObjetMetier;
using System;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier.PaiementDevis
{
    public class PaymentFacilitySettings : ObjetPersistant
    {
        [BsonElement("interestRate")]
        public decimal InterestRate { get; set; }

        [BsonElement("minimumFirstPaymentAmount")]
        public decimal MinimumFirstPaymentAmount { get; set; }

        [BsonElement("minimumFirstPaymentPercentage")]
        public decimal MinimumFirstPaymentPercentage { get; set; }

        [BsonElement("minimumDurationYears")]
        public int MinimumDurationYears { get; set; }

        [BsonElement("maximumDurationYears")]
        public int MaximumDurationYears { get; set; }

        [BsonElement("installmentsPerYear")]
        public int InstallmentsPerYear { get; set; } = 4;

        [BsonElement("isEnabled")]
        public bool IsEnabled { get; set; }

        [BsonElement("updatedAtUtc")]
        public DateTime UpdatedAtUtc { get; set; }

        [BsonElement("updatedBy")]
        public string UpdatedBy { get; set; }
    }
}
