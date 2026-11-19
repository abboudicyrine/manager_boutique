using System;
using System.Collections.Generic;
using System.Text;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier {
    public class Abonnement : ObjetPersistant
    {
        public string IdBase { get; set; }
        public string IdPdl { get; set; }
        public string Reference { get; set; }
        public string SoldeAbn { get; set; }
        public string NameAbonne { get; set; }
        public string NamePayeur { get; set; }
        public string DateDebut { get; set; }
        public string DateFin { get; set; }
        public string GroupFact { get; set; }
        public string OffreType { get; set; }
        public string DateDerFact { get; set; }
        public string DateProchFact { get; set; }
        public string DateProchRel { get; set; }
        public string ModPaie { get; set; }
        public string EtapRelance { get; set; }
        public string Usr { get; set; }

        [BsonIgnore]
        public string estOnas { get; set; }

        [BsonIgnore]
        public string ContratFerme {
            get {
                if (DateFin.Equals ("--/--/----")) {
                    return "0";
                }
                return "1";
            }
        }
    }
}