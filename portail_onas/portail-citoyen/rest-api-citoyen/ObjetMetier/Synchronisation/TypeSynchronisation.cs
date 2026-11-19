using ObjetMetier;
using MongoDB.Bson;

namespace ObjetMetier.Synchronisation {
    public class TypeSynchronisation : ObjetPersistant
    {
        public string NomObjet { get; set; }
        public string Libelle { get; set; }
        public string Frequence { get; set; }
        public string Heure { get; set; }
        public string Force { get; set; }
    }
}