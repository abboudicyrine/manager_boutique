using ObjetMetier.Notifications;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using ObjetMetier;

namespace IGestionMetier.Notifications
{
    public interface IGestionNotification
    {
        int NbreNotificationByUtilisateur(string login);

        List<Notification> ListNotificationByUser(string login);

        void CreateMany(List<Notification> ListNotification);

        void DeleteAllNotifications();

        void DeleteByUser(string login);

        int CountByUser(string user);

        Task<PagedResult<PortailNotificationDto>> GetPortailNotificationsByUserAsync(string login, int page, int pageSize, bool? isRead);
        Task<List<PortailNotificationDto>> GetRecentPortailNotificationsAsync(string login, int limit);
        Task<int> GetUnreadPortailCountAsync(string login);
        Task<bool> MarkPortailAsReadAsync(string id, string login);
        Task<int> MarkAllPortailAsReadAsync(string login);
        Task<PagedResult<UnifiedNotificationDto>> GetUnifiedNotificationsAsync(string login, int page, int pageSize, bool? isRead);
        Task<List<UnifiedNotificationDto>> GetRecentUnifiedNotificationsAsync(string login, int limit);
        Task<int> GetUnreadUnifiedCountAsync(string login);
        Task<bool> MarkUnifiedAsReadAsync(string id, string login);
        Task<int> MarkAllUnifiedAsReadAsync(string login);
        void DeleteAllSicNotifications();
        void DeleteSicNotificationsByUser(string login);
        Dictionary<string, SicNotificationReadState> GetSicReadStates(string login = null);
    }

    public class SicNotificationReadState
    {
        public bool IsRead { get; set; }
        public DateTime? ReadAt { get; set; }
    }

    public class PagedResult<T>
    {
        public List<T> Items { get; set; }
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }
}
