using System;
using System.Collections.Generic;
using System.Text;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier {
    public class LigneFacture : ObjetPersistant
    {
        public string IdFacture { get; set; }
        public string Numero { get; set; }
        public string CodeArticle { get; set; }
        public string LibelleArticle { get; set; }
        public string LibelleArticleA { get; set; }
        public string QteFact { get; set; }
        public string PrixUnt { get; set; }
        public string MntHT { get; set; }
        public string MntTVA { get; set; }
        public string MntTTC { get; set; }
        public string Usr { get; set; }

        [BsonIgnore]
        public string PrixUntFormated {
            get {
                return double.Parse (PrixUnt).ToString ("0.000");
            }
        }

        [BsonIgnore]
        public string MntHTFormated {
            get {
                return double.Parse (MntHT).ToString ("0.000");
            }
        }

        [BsonIgnore]
        public string MntTVAFormated {
            get {
                return double.Parse (MntTVA).ToString ("0.000");
            }
        }

        [BsonIgnore]
        public string MntTTCFormated {
            get {
                return double.Parse (MntTTC).ToString ("0.000");
            }
        }

    }
}