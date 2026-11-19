using System;
using System.Collections.Generic;
using System.Text;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier {
    public class Releve : ObjetPersistant
    {
        public string IdBase { get; set; }
        public string IdPdl { get; set; }
        public string IdFacture { get; set; }
        public string Date { get; set; }
        public string NbreJours { get; set; }
        public string AncienIdx { get; set; }
        public string NvlIdx { get; set; }
        public string Conso { get; set; }
        public string Correction { get; set; }
        public string Anomalie { get; set; }
        public string Facture { get; set; }
        public string Usr { get; set; }
        public string Periode { get; set; }
        public string Annee { get; set; }

        [BsonIgnore]
        public string AnneePeriode {
            get {
                return Annee + "-" + Periode;
            }
        }

        [BsonIgnore]
        public string CorrectionAff {
            get {
                return (-1*Convert.ToInt32(Correction)).ToString();
            }
        }

        [BsonIgnore]
        public int AnneePeriodeForSort {
            get {
                return Convert.ToInt32(Annee + Periode);
            }
        }
    }
}