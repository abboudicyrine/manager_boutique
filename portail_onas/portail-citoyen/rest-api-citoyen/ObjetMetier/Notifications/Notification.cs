using ObjetMetier;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;
using System.Text;

namespace ObjetMetier.Notifications
{
    public class Notification : ObjetPersistant
    {
        public string IdClient { get; set; }
        public string Usr { get; set; }
        public string Message { get; set; }

        [BsonElement("MessageFr")]
        [BsonIgnoreIfNull]
        public string MessageFr { get; set; }

        [BsonElement("MessageAr")]
        [BsonIgnoreIfNull]
        public string MessageAr { get; set; }

        public string Date { get; set; }
        public string Demande { get; set; }
        public string Doc { get; set; }
        public string Lu { get; set; }

        [BsonElement("SourceType")]
        [BsonIgnoreIfNull]
        public string SourceType { get; set; }

        [BsonElement("DemandeId")]
        [BsonIgnoreIfNull]
        public string DemandeId { get; set; }

        [BsonElement("NumeroDemande")]
        [BsonIgnoreIfNull]
        public string NumeroDemande { get; set; }

        [BsonElement("EventType")]
        [BsonIgnoreIfNull]
        public string EventType { get; set; }

        [BsonElement("Category")]
        [BsonIgnoreIfNull]
        public string Category { get; set; }

        [BsonElement("TitleFr")]
        [BsonIgnoreIfNull]
        public string TitleFr { get; set; }

        [BsonElement("TitleAr")]
        [BsonIgnoreIfNull]
        public string TitleAr { get; set; }

        [BsonElement("ActionType")]
        [BsonIgnoreIfNull]
        public string ActionType { get; set; }

        [BsonElement("ActionTargetId")]
        [BsonIgnoreIfNull]
        public string ActionTargetId { get; set; }

        [BsonElement("IsRead")]
        public bool IsRead { get; set; }

        [BsonElement("ReadAt")]
        public DateTime? ReadAt { get; set; }

        [BsonElement("CreatedAt")]
        [BsonIgnoreIfNull]
        public DateTime? CreatedAt { get; set; }

        [BsonElement("EmailSent")]
        [BsonIgnoreIfDefault]
        public bool EmailSent { get; set; }

        [BsonElement("SmsQueued")]
        [BsonIgnoreIfDefault]
        public bool SmsQueued { get; set; }

        [BsonElement("NumeroPrestationSic")]
        [BsonIgnoreIfNull]
        public string NumeroPrestationSic { get; set; }

        [BsonElement("IdNotificationSic")]
        [BsonIgnoreIfNull]
        public string IdNotificationSic { get; set; }

        [BsonElement("TypeNotificationSic")]
        [BsonIgnoreIfNull]
        public string TypeNotificationSic { get; set; }
    }
}
