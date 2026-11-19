using ObjetMetier;
using System;

namespace ObjetMetier.Notifications
{
    public class UnifiedNotificationDto
    {
        public string Id { get; set; }
        public string SourceType { get; set; }
        public string TitleFr { get; set; }
        public string TitleAr { get; set; }
        public string MessageFr { get; set; }
        public string MessageAr { get; set; }
        public DateTime? CreatedAt { get; set; }
        public string LegacyDate { get; set; }
        public string DemandeId { get; set; }
        public string NumeroDemande { get; set; }
        public string EventType { get; set; }
        public string ActionType { get; set; }
        public string ActionTargetId { get; set; }
        public bool IsRead { get; set; }
        public DateTime? ReadAt { get; set; }
        public string LegacyLu { get; set; }
        public string Document { get; set; }
        public bool EmailSent { get; set; }
        public bool? ComplementSubmitted { get; set; }
    }
}
