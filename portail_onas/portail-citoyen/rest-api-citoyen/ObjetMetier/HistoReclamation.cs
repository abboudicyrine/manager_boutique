using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Text;

namespace ObjetMetier
{
    public class HistoReclamation: ObjetPersistant
    {
        public string IdBase { get; set; }
        public string IdClient { get; set; }
        public string Usr { get; set; }
        public string IdPdl { get; set; }
        public string Contrat { get; set; }
        public string Type { get; set; }
        public string Numero { get; set; }
        public string Objet { get; set; }
        public string Datecreation { get; set; }
        public string Datecloture { get; set; }
        public string Etapeencours { get; set; }
        public string Rendezvous { get; set; }
        public string Commentaire { get; set; }
        public string Etat { get; set; }

        /*
  createdAt:{type:Date, autoValue:function(){return new Date()}}
  */
    }
}
