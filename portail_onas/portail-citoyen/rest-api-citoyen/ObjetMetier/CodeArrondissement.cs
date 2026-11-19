using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace ObjetMetier
{
    public class CodeArrondissement : ObjetPersistant
    {
        [BsonIgnore]
        public string IdString => Id != null ? Id.ToString() : null;

        public string CodePostal { get; set; }

        [BsonElement("CodeArrondissement")]
        public string CodeArrondissementValue { get; set; }

        public string LibelleArrondissementFr { get; set; }
        public string LibelleArrondissementAr { get; set; }
        public string Gouvernorat { get; set; }
        public string Delegation { get; set; }
        public bool IsActive { get; set; }
        public bool IsDefault { get; set; }
        public string Source { get; set; }
        public DateTime? DateCreation { get; set; }
        public DateTime? DateModification { get; set; }
    }
}
