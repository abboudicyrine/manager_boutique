using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace ObjetMetier
{
    public class PointsDeComptage : ObjetPersistant
    {
        public string IdBase { get; set; }
        public string IdContrat { get; set; }
        public string Reference { get; set; }
        public string NameProp { get; set; }
        public string Adresse { get; set; }
        public string Etat { get; set; }
        public string Compteur { get; set; }
        public string EtatCpt { get; set; }
        public string Tournee { get; set; }
        public string Ordre { get; set; }
        public string DiffReleve { get; set; }
        public string DateProchReleve { get; set; }
        public string Usr { get; set; }

        [BsonIgnore]
        public Abonnement Abonnement { get; set; }
        [BsonIgnore]
        public List<Releve> ListReleve { get; set; }
        [BsonIgnore]
        public List<Facture> ListFacture { get; set; }
        [BsonIgnore]
        public List<HistoReclamation> ListHistoReclamation { get; set; }
        /*
         * 
  listSecteur:{type:[SecteursSchema]},
  createdAt:{type:Date, autoValue:function(){return new Date()}}*/
    }
}
