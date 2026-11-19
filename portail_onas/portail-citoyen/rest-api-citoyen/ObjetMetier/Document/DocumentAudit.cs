using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace ObjetMetier.Document
{
    public class DocumentAudit : ObjetPersistant
    {
        [BsonIgnore]
        public string IdString => Id != ObjectId.Empty ? Id.ToString() : null;

        [BsonElement("documentId")]
        public string DocumentId { get; set; }

        [BsonElement("action")]
        public string Action { get; set; } // UPLOAD, VIEW, DOWNLOAD, ARCHIVE, RESTORE, SOFT_DELETE, INTEGRITY_CHECK

        [BsonElement("userId")]
        public string UserId { get; set; }

        [BsonElement("dateUtc")]
        public DateTime DateUtc { get; set; }

        [BsonElement("ipAddress")]
        public string IPAddress { get; set; }

        [BsonElement("oldStatus")]
        public string OldStatus { get; set; }

        [BsonElement("newStatus")]
        public string NewStatus { get; set; }

        [BsonElement("reason")]
        public string Reason { get; set; }
    }
}
