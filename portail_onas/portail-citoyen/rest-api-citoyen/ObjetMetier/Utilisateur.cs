using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier
{
    public class Utilisateur : ObjetPersistant
    {
        public string IdBase { get; set; }
        public string Reference { get; set; }
        public string Login { get; set; }
        public string Mdp { get; set; }
        public string Solde { get; set; }
        public string FName { get; set; }
        public string LName { get; set; }
        public string Name { get; set; }
        public string Adress { get; set; }
        public string Type { get; set; }
        public string CodeOnas { get; set; }
        public string TelPers { get; set; }
        public string TelPro { get; set; }
        public string TelMob { get; set; }
        public string Fax { get; set; }
        public string Web { get; set; }
        public string Mail { get; set; }
        public string Statut { get; set; }
        public string DateValidation { get; set; }
        public string Cle { get; set; }
        public string TypePieceIdentite { get; set; }
        public string NumPieceIdentite { get; set; }
        public string DateCreation { get; set; }
        [BsonIgnore]
        public string IdString { get; set; }

        [BsonIgnore]
        public int NbreImpayees { get; set; }

        [BsonIgnore]
        public int NbreNotification { get; set; }

        [BsonIgnore]
        public int NbreReclamEnCours { get; set; }

        [BsonIgnore]
        public int NbreReclamEnAnnul { get; set; }

        [BsonIgnore]
        public string HostValue { get; set; }

        [BsonIgnore]
        public List<HistoRoleClient> ListRole { get; set; }

        [BsonIgnore]
        public string MdpNotHash { get; set; }
        
        [BsonIgnore]
        public string CurrentMdp { get; set; }

        [BsonIgnoreIfNull, BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? DateCreateDate { get; set; }

        [BsonIgnoreIfNull, BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? DateValidateDate { get; set; }

        [BsonIgnoreIfNull, BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? DateCreteDate { get; set; }

        [BsonIgnoreIfNull, BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? DateVAlideDate { get; set; }

        [BsonIgnore]
        public string CreatedAt => Id != null ? Id.CreationTime.ToShortDateString() + " " + Id.CreationTime.ToShortTimeString() : null;
    }
}