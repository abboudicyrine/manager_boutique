using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Text;

namespace ObjetMetier
{
    public class TypesPrestation : ObjetPersistant
    {
        public string IdBase { get; set; }
        public string CodeTypPrt { get; set; }
        public string LibTypPrt { get; set; }
    }
}
