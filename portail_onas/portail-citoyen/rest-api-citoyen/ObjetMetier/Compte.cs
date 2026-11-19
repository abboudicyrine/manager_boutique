using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Text;

namespace ObjetMetier
{
    public class Compte: ObjetPersistant
    {
        public string IdClient { get; set; }
        public string IdAbn { get; set; }
        public string RefAbn { get; set; }
        public string Solde { get; set; }
        public string Usr { get; set; }
        /*
  createdAt:{type:Date, autoValue:function(){return new Date()}}
         */
    }
}
