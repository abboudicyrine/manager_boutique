using System;
using System.Collections.Generic;
using System.Text;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier
{
    public class HistoRoleClient : ObjetPersistant
    {
        public string IdBase { get; set; }
        public string IdClient { get; set; }
        public string Usr { get; set; }
        public string IdPdl { get; set; }
        public string IdContrat { get; set; }
        public string RefPdl { get; set; }
        public string Contrat { get; set; }
        public string AdressPdl { get; set; }
        public string Prop { get; set; }
        public string Abonne { get; set; }
        public string Payeur { get; set; }
        public string Autres { get; set; }
        [BsonIgnoreIfNull]
        public string NameProp { get; set; }
        public string EstPurementOnas { get; set; }

        [BsonIgnore]
        public string TypeReference { get; set; }

        public string ContratAdresse
        {
            get
            {
                return Contrat + "-" + AdressPdl;
            }
        }

        public override string ToString()
        {
            return Usr + "|" + IdContrat + "|" + IdPdl;
        }
    }
}