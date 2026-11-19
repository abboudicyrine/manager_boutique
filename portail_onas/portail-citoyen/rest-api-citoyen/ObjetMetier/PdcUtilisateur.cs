using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Text;

namespace ObjetMetier
{
    public class PdcUtilisateur : ObjetPersistant
    {
        public string Usr { get; set; }
        public string IdPdl { get; set; }
        public string IdAbn { get; set; }
        public string RefPdl { get; set; }
        public string RefAbn { get; set; }
        public string AdressPdl { get; set; }
    }
}
