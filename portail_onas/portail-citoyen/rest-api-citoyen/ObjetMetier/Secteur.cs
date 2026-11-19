using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Text;

namespace ObjetMetier
{
    public class Secteur : ObjetPersistant
    {
        public string IdPdl { get; set; }
        public string Type { get; set; }
        public string Valeur { get; set; }
        public string Usr { get; set; }

        /*
  createdAt:{type:Date, autoValue:function(){return new Date()}}*/
    }
}
