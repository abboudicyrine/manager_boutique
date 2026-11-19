using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Text;

namespace ObjetMetier
{
    public class HistoEquipement: ObjetPersistant
    {
        public string IdPdl { get; set; }
        public string Type { get; set; }
        public string Numero { get; set; }
        public string Datepose { get; set; }
        public string Raispose { get; set; }
        public string Agepose { get; set; }
        public string Datedepose { get; set; }
        public string Raisdepose { get; set; }
        public string Agedepose { get; set; }
        public string Usr { get; set; }

        /*,
  createdAt:{type:Date, autoValue:function(){return new Date()}}*/
    }
}
