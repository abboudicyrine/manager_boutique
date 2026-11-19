using ObjetMetier;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Collections.Generic;

namespace ObjetMetier.Branchement
{
    public class TypeBranchement : ObjetPersistant
    {
        [BsonIgnore]
        public string IdString => Id != null ? Id.ToString() : null;

        public string Nature { get; set; } // "SIMPLE_BRANCHEMENT" or "LOTISSEMENT"
        public string Categorie { get; set; } // "PARTICULIER", "COMMERCIAL", etc.
        public string CodeType { get; set; } // e.g. "SIMPLE_PART", "LOTISSEMENT_GEN"
        public List<RequiredDocConfig> ListDocumentRequis { get; set; }
    }

    public class RequiredDocConfig
    {
        public string Code { get; set; } // e.g., "CIN", "PROPRIETE", "PLAN_SIT", "FAC_SONEDE", etc.
        public string Libelle { get; set; } // French label
        public string LibelleAr { get; set; } // Arabic label
        public bool IsRequired { get; set; }
        public string Stage { get; set; }
    }
}
