using System;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier.Communication
{
    public class CommunicationAttachment
    {
        [BsonElement("id")]
        public string Id { get; set; }

        [BsonElement("fileName")]
        public string FileName { get; set; }

        [BsonElement("storedFileName")]
        public string StoredFileName { get; set; }

        [BsonElement("mimeType")]
        public string MimeType { get; set; }

        [BsonElement("size")]
        public long Size { get; set; }

        [BsonElement("createdAtUtc")]
        public DateTime CreatedAtUtc { get; set; }
    }
}
