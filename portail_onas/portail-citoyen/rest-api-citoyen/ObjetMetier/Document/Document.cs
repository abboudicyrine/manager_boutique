using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace ObjetMetier.Document
{
    public class Document : ObjetPersistant
    {
        [BsonIgnore]
        public string IdString => Id != ObjectId.Empty ? Id.ToString() : null;

        [BsonElement("originalFileName")]
        public string OriginalFileName { get; set; }

        [BsonElement("storedFileName")]
        public string StoredFileName { get; set; }

        [BsonElement("extension")]
        public string Extension { get; set; }

        [BsonElement("mimeType")]
        public string MimeType { get; set; }

        [BsonElement("size")]
        public long Size { get; set; }

        [BsonElement("storagePath")]
        public string StoragePath { get; set; }

        [BsonElement("module")]
        [BsonRepresentation(BsonType.String)]
        public DocumentModule Module { get; set; }

        [BsonElement("entityType")]
        public string EntityType { get; set; }

        [BsonElement("entityId")]
        public string EntityId { get; set; }

        [BsonElement("numeroDossier")]
        public string NumeroDossier { get; set; }

        [BsonElement("citizenId")]
        public string CitizenId { get; set; }

        [BsonElement("documentType")]
        public string DocumentType { get; set; }

        [BsonElement("uploadedBy")]
        public string UploadedBy { get; set; }

        [BsonElement("uploadedAtUtc")]
        public DateTime UploadedAtUtc { get; set; }

        [BsonElement("status")]
        [BsonRepresentation(BsonType.String)]
        public DocumentStatus Status { get; set; }

        [BsonElement("validationStatus")]
        [BsonRepresentation(BsonType.String)]
        public DocumentValidationStatus ValidationStatus { get; set; }

        [BsonElement("sha256")]
        public string Sha256 { get; set; }

        [BsonElement("isDeleted")]
        public bool IsDeleted { get; set; }

        [BsonElement("deletedAtUtc")]
        public DateTime? DeletedAtUtc { get; set; }
    }
}
