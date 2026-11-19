using ObjetMetier;
using System;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier.Synchronisation {
    [BsonIgnoreExtraElements]
    public class HistoSynchronisation: ObjetPersistant
    {
        public string NomObjet { get; set; }
        public string Type { get; set; }
        [BsonDateTimeOptions (Kind = DateTimeKind.Local), BsonElement]
        public DateTime DatePlanif { get; set; }
        [BsonDateTimeOptions (Kind = DateTimeKind.Local), BsonElement]
        public DateTime DateDebut { get; set; }
        [BsonDateTimeOptions (Kind = DateTimeKind.Local), BsonElement]
        public DateTime DateFin { get; set; }
        public string EstDernier { get; set; }
        public string Etat { get; set; }

        [BsonElement("NombreElements")]
        [BsonIgnoreIfNull]
        public int? NombreElements { get; set; }

        [BsonElement("Message")]
        [BsonIgnoreIfNull]
        public string Message { get; set; }

        [BsonElement("Erreur")]
        [BsonIgnoreIfNull]
        public string Erreur { get; set; }

        [BsonElement("Administrateur")]
        [BsonIgnoreIfNull]
        public string Administrateur { get; set; }
    }
}