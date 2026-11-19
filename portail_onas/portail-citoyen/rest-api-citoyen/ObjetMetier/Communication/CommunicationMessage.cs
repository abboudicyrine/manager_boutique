using System;
using System.Collections.Generic;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier.Communication
{
    public class CommunicationMessage : ObjetPersistant
    {
        [BsonElement("threadId")]
        public ObjectId ThreadId { get; set; }

        [BsonElement("senderType")]
        public string SenderType { get; set; } // AGENT | CITIZEN

        [BsonElement("senderLogin")]
        public string SenderLogin { get; set; }

        [BsonElement("senderDisplayName")]
        public string SenderDisplayName { get; set; }

        [BsonElement("body")]
        public string Body { get; set; }

        [BsonElement("createdAtUtc")]
        public DateTime CreatedAtUtc { get; set; }

        [BsonElement("attachments")]
        public List<CommunicationAttachment> Attachments { get; set; } = new List<CommunicationAttachment>();

        [BsonElement("isEdited")]
        [BsonIgnoreIfDefault]
        public bool IsEdited { get; set; }

        [BsonElement("editedAtUtc")]
        [BsonIgnoreIfNull]
        public DateTime? EditedAtUtc { get; set; }

        [BsonElement("editedBy")]
        [BsonIgnoreIfNull]
        public string EditedBy { get; set; }

        [BsonElement("editHistory")]
        [BsonIgnoreIfNull]
        public List<CommunicationMessageEditHistory> EditHistory { get; set; } = new List<CommunicationMessageEditHistory>();

        [BsonElement("isReadByCitizen")]
        [BsonIgnoreIfNull]
        public bool? IsReadByCitizen { get; set; }

        [BsonElement("readByCitizenAtUtc")]
        [BsonIgnoreIfNull]
        public DateTime? ReadByCitizenAtUtc { get; set; }
    }

    public class CommunicationMessageEditHistory
    {
        [BsonElement("oldContent")]
        public string OldContent { get; set; }

        [BsonElement("newContent")]
        public string NewContent { get; set; }

        [BsonElement("editedBy")]
        public string EditedBy { get; set; }

        [BsonElement("editedAtUtc")]
        public DateTime EditedAtUtc { get; set; }
    }
}
