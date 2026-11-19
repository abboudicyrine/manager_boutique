using System;
using System.Collections.Generic;
using System.Text;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier
{
    [BsonIgnoreExtraElements]
    public class Reclamation : ObjetPersistant
    {
        public string IdBase { get; set; }
        public string IdClient { get; set; }
        public string Usr { get; set; }
        public string IdPdl { get; set; }
        public string IdAbn { get; set; }
        public string IdFact { get; set; }
        public string IdTypPrt { get; set; }
        public string Type { get; set; }
        public string Datecreation { get; set; }
        public string Etat { get; set; } //0:créer, 1:A synchroniser, 2:Annuler, 3:Synchroniser, 4:Problème synchro
        public string Commentaire { get; set; }
        public string NomPrenom { get; set; }
        public string Ville { get; set; }
        public string RueCodePostal { get; set; }
        public string LieuReclamation { get; set; }
        public string TelFixe { get; set; }
        public string TelMobile { get; set; }
        public string ReferenceSonede { get; set; }

        [BsonIgnoreIfNull]
        public string RefAbn { get; set; }

        [BsonIgnoreIfNull]
        public string MessageSynchro { get; set; }

        [BsonIgnoreIfNull]
        public string IdHistoSynchro { get; set; }

        [BsonIgnore]
        public string IdString { get; set; }
        
        [BsonIgnore]
        public string IdDistrict { get; set; }

    }
}