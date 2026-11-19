using System;
using System.Collections.Generic;
using System.Text;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier
{
    public class Administrateur: ObjetPersistant
    {
        public string IdBase { get; set; }
        public string UserName { get; set; }
        public string Login { get; set; }
        public string Password { get; set; }
        public List<string> Roles { get; set; }

        [BsonIgnore]
        public string NewPassword { get; set; }
        
        public string Statut { get; set; }
    }
}
