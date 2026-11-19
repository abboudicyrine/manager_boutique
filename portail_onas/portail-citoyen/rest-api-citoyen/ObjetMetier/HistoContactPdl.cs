using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Text;

namespace ObjetMetier
{
    public class HistoContactPdl: ObjetPersistant
    {
        public string IdPdl { get; set; }
        public string Name { get; set; }
        public string Role { get; set; }
        public string Datedebut { get; set; }
        public string Datefin { get; set; }
        public string Usr { get; set; }
        /*
  createdAt:{type:Date, autoValue:function(){return new Date()}}*/
    }
}
