using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Text;

namespace ObjetMetier
{
    public class Engagement: ObjetPersistant
    {
        public string IdAbn { get; set; }
        public string Name { get; set; }
        public string Valeur { get; set; }
        public string DateDebut { get; set; }
        public string DateFin { get; set; }
        public string Usr { get; set; }

        /*
  createdAt:{type:Date, autoValue:function(){return new Date()}}
         * */
    }
}
