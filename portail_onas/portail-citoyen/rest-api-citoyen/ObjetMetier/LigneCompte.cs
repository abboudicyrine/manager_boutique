using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Text;

namespace ObjetMetier
{
    public class LigneCompte : ObjetPersistant
    {
        public string IdCompte { get; set; }
        public string IdClient { get; set; }
        public string IdFacture { get; set; }
        public string DateOpr { get; set; }
        public string Reference { get; set; }
        public string Type { get; set; }
        public string Debit { get; set; }
        public string Credit { get; set; }
        public string Cumul { get; set; }
        public string Usr { get; set; }

        /*
         * 
  createdAt:{type:Date, autoValue:function(){return new Date()}}*/
    }
}
