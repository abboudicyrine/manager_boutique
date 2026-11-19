using System;
using MongoDB.Bson.Serialization.Attributes;


namespace ObjetMetier
{
    public class CodePostalArrondissement : ObjetPersistant
    {
        [BsonIgnore]
        public string IdString => Id != null ? Id.ToString() : null;

        public string CodePostal { get; set; }
        public string Arrondissement { get; set; }
        public string DirectionRegionale { get; set; }
    }
}
