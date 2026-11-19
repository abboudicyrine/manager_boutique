using ObjetMetier;
using System;

namespace ObjetMetier.Notifications
{
    public class SicNotificationDto
    {
        public string Id { get; set; }
        public string IdClient { get; set; }
        public string Usr { get; set; }
        public string Message { get; set; }
        public string MessageFr { get; set; }
        public string MessageAr { get; set; }
        public string Date { get; set; }
        public string Demande { get; set; }
        public string Doc { get; set; }
        public string Lu { get; set; }
    }
}
