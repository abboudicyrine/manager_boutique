using MongoDB.Bson;

namespace ObjetMetier {
    public class AdminTrace: ObjetPersistant
    {
        public string Domaine { get; set; }
        public string IdAction { get; set; }
        public string LibelleAction { get; set; }
        public BsonDocument ObjectBeforeAction { get; set; }
        public BsonDocument ObjectAfterAction { get; set; }
        public string DateAction { get; set; }
        public string Admin { get; set; }
        public string Message { get; set; }
    }
}