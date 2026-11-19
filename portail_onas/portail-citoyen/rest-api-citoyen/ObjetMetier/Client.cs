using ObjetMetier.Notifications;
﻿using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace ObjetMetier
{
    public class Client : ObjetPersistant
    {
        public string IdBase { get; set; }
        public string Reference { get; set; }
        public string Mdp { get; set; }
        public string Solde { get; set; }
        public string Name { get; set; }
        public string Adress { get; set; }
        public string Type { get; set; }
        public string TelPers { get; set; }
        public string TelPro { get; set; }
        public string TelMob { get; set; }
        public string Fax { get; set; }
        public string Web { get; set; }
        public string Mail { get; set; }
        public string Usr { get; set; }

        /*
        [NotMapped]
        public IEnumerable<Facture> ListImpayee { get; set; }
        [NotMapped]
        public IEnumerable<Notification> ListNotification { get; set; }
        [NotMapped]
        public IEnumerable<HistoReclamation> ListReclamEnCours { get; set; }
        [NotMapped]
        public IEnumerable<HistoReclamation> ListReclamAnnul { get; set; }*/

        [BsonIgnore]
        public int NbreImpayees { get; set; }
        [BsonIgnore]
        public int NbreNotification { get; set; }
        [BsonIgnore]
        public int NbreReclamEnCours { get; set; }
        [BsonIgnore]
        public int NbreReclamEnAnnul { get; set; }


        /*
  createdAt:{type:Date, autoValue:function(){return new Date()}}
         * */
    }
}
