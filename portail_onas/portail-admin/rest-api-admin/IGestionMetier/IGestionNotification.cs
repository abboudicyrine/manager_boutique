using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using ObjetMetier;
using ObjetMetier.Notifications;

namespace IGestionMetier {
    public interface IGestionNotification {
        void DeleteAllNotifications ();
        void CreateMany (List<Notification> ListNotification);
        void DeleteNotificationsByUser (string login);
        void DeleteAllSicNotifications();
        void DeleteSicNotificationsByUser(string login);
        Dictionary<string, SicNotificationReadState> GetSicReadStates(string login = null);
    }

    public class SicNotificationReadState
    {
        public bool IsRead { get; set; }
        public DateTime? ReadAt { get; set; }
    }
}