using ObjetMetier.PaiementDevis;
﻿using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier {
    public class Encaissement : ObjetPersistant
    {
        public string IdBase { get; set; }
        public string IdClient { get; set; }
        public string Usr { get; set; }
        public string Montant { get; set; }
        public string DateEnc { get; set; }
        public string Autorisation { get; set; }
        public string ReponseSps { get; set; }
        public string ResponsePtt { get; set; }
        public string ErreurPtt { get; set; }
        public string ListFacture { get; set; }
        public string ListNetAPayer { get; set; }
        public string Type { get; set; }
        public string Etat { get; set; }
        public string EtatSync { get; set; }
        public string ExternalOrderId { get; set; }
        public string IdForPtt { get; set; }
        public ResponseOrderStatus OrderStatus { get; set; }
        public List<FactureEncaissee> ListFactureEncaissee { get; set; }

        [BsonIgnore]
        public string IdString { get; set; }

        [BsonIgnore]
        public List<Facture> ListFact { get; set; }

        [BsonIgnore]
        public string WithCarteEdinar { get; set; }

        [BsonIgnoreIfNull, BsonDateTimeOptions (Kind = DateTimeKind.Local)]
        public DateTime DateEncDate { get; set; }

        public string IdPaiement{
            get{
                if(string.IsNullOrEmpty(IdForPtt)){
                    return ExternalOrderId;
                }else{
                    return IdForPtt;
                }
            }
        }

        [BsonIgnore]
        public string MessageErreur { get; set; }
    }
}