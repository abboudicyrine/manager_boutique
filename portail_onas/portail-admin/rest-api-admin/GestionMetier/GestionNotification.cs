using ObjetMetier.Notifications;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using ObjetMetier;

namespace GestionMetier
{
    public class GestionNotification : IGestionNotification
    {
        private readonly MongoRepository _repository = null;
        public GestionNotification(MongoRepository repository)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }
        public void CreateMany(List<Notification> ListNotification)
        {
            if (ListNotification.Count > 0)
                _repository.notifications.InsertMany(ListNotification);
        }

        public void DeleteAllNotifications()
        {
            var filter = Builders<Notification>.Filter.Ne(n => n.SourceType, "PORTAIL");
            _repository.notifications.DeleteMany(filter);
        }

        public void DeleteNotificationsByUser(string login)
        {
            var filter = Builders<Notification>.Filter.And(
                Builders<Notification>.Filter.Eq(n => n.Usr, login),
                Builders<Notification>.Filter.Ne(n => n.SourceType, "PORTAIL")
            );
            _repository.notifications.DeleteMany(filter);
        }


        public void DeleteAllSicNotifications()
        {
            var filter = Builders<Notification>.Filter.Eq(n => n.SourceType, "SIC");
            _repository.notifications.DeleteMany(filter);
        }

        public void DeleteSicNotificationsByUser(string login)
        {
            var filter = Builders<Notification>.Filter.And(
                Builders<Notification>.Filter.Eq(n => n.SourceType, "SIC"),
                Builders<Notification>.Filter.Eq(n => n.Usr, login)
            );
            _repository.notifications.DeleteMany(filter);
        }

        public Dictionary<string, SicNotificationReadState> GetSicReadStates(string login = null)
        {
            FilterDefinition<Notification> filter;
            if (string.IsNullOrEmpty(login))
            {
                filter = Builders<Notification>.Filter.Eq(n => n.SourceType, "SIC");
            }
            else
            {
                filter = Builders<Notification>.Filter.And(
                    Builders<Notification>.Filter.Eq(n => n.SourceType, "SIC"),
                    Builders<Notification>.Filter.Eq(n => n.Usr, login)
                );
            }

            var notifications = _repository.notifications.Find(filter).ToList();
            var dict = new Dictionary<string, SicNotificationReadState>();

            foreach (var n in notifications)
            {
                if (!string.IsNullOrEmpty(n.IdNotificationSic) && !dict.ContainsKey(n.IdNotificationSic))
                {
                    dict.Add(n.IdNotificationSic, new SicNotificationReadState
                    {
                        IsRead = n.IsRead,
                        ReadAt = n.ReadAt
                    });
                }
            }

            return dict;
        }
    }
}