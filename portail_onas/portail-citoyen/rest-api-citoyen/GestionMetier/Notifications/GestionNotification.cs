using ObjetMetier.Notifications;
using IGestionMetier.Notifications;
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

namespace GestionMetier.Notifications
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

        public List<Notification> ListNotificationByUser(string login)
        {
            var filter = Builders<Notification>.Filter.And(
                Builders<Notification>.Filter.Eq(n => n.Usr, login),
                Builders<Notification>.Filter.Ne(n => n.SourceType, "PORTAIL")
            );
            return _repository.notifications.Find(filter).SortBy(n => n.Date).SortBy(n => n.Usr).ToList();
        }

        public int NbreNotificationByUtilisateur(string login)
        {
            var filter = Builders<Notification>.Filter.And(
                Builders<Notification>.Filter.Eq(n => n.Usr, login),
                Builders<Notification>.Filter.Ne(n => n.SourceType, "PORTAIL")
            );
            return _repository.notifications.Find(filter).ToList().Count;
        }

        public int CountByUser(string user)
        {
            var filter = Builders<Notification>.Filter.And(
                Builders<Notification>.Filter.Eq(n => n.Usr, user),
                Builders<Notification>.Filter.Ne(n => n.SourceType, "PORTAIL")
            );
            return _repository.notifications.Find(filter).ToList().Count;
        }

        public void DeleteByUser(string login)
        {
            var filter = Builders<Notification>.Filter.And(
                Builders<Notification>.Filter.Eq(n => n.Usr, login),
                Builders<Notification>.Filter.Ne(n => n.SourceType, "PORTAIL")
            );
            _repository.notifications.DeleteMany(filter);
        }

        private static DateTime ParseDateFallback(string dateStr, DateTime? createdAt)
        {
            if (createdAt.HasValue) return createdAt.Value;
            if (string.IsNullOrEmpty(dateStr)) return DateTime.MinValue;
            if (DateTime.TryParseExact(dateStr, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dt))
            {
                return dt;
            }
            if (DateTime.TryParse(dateStr, out dt))
            {
                return dt;
            }
            return DateTime.MinValue;
        }

        private static PortailNotificationDto MapToDto(Notification n)
        {
            var titleFr = !string.IsNullOrEmpty(n.TitleFr) ? n.TitleFr 
                        : (!string.IsNullOrEmpty(n.MessageFr) ? n.MessageFr 
                        : (!string.IsNullOrEmpty(n.Message) ? n.Message 
                        : "Notification"));

            var titleAr = !string.IsNullOrEmpty(n.TitleAr) ? n.TitleAr 
                        : (!string.IsNullOrEmpty(n.MessageAr) ? n.MessageAr 
                        : (!string.IsNullOrEmpty(n.Message) ? n.Message 
                        : "Notification"));

            var msgFr = !string.IsNullOrEmpty(n.MessageFr) ? n.MessageFr 
                      : (!string.IsNullOrEmpty(n.Message) ? n.Message 
                      : n.MessageAr);

            var msgAr = !string.IsNullOrEmpty(n.MessageAr) ? n.MessageAr 
                      : (!string.IsNullOrEmpty(n.Message) ? n.Message 
                      : n.MessageFr);

            return new PortailNotificationDto
            {
                Id = n.Id.ToString(),
                UserLogin = n.Usr,
                DemandeId = n.DemandeId,
                NumeroDemande = n.NumeroDemande,
                EventType = n.EventType,
                Category = n.Category,
                TitleFr = titleFr,
                TitleAr = titleAr,
                MessageFr = msgFr,
                MessageAr = msgAr,
                ActionType = n.ActionType,
                ActionTargetId = n.ActionTargetId,
                IsRead = n.IsRead,
                ReadAt = n.ReadAt,
                CreatedAt = n.CreatedAt,
                EmailSent = n.EmailSent,
                SmsQueued = n.SmsQueued
            };
        }

        public async Task<PagedResult<PortailNotificationDto>> GetPortailNotificationsByUserAsync(string login, int page, int pageSize, bool? isRead)
        {
            var filter = Builders<Notification>.Filter.And(
                Builders<Notification>.Filter.Eq(n => n.Usr, login.ToLower()),
                Builders<Notification>.Filter.Eq(n => n.SourceType, "PORTAIL")
            );

            if (isRead.HasValue)
            {
                filter = Builders<Notification>.Filter.And(filter, Builders<Notification>.Filter.Eq(n => n.IsRead, isRead.Value));
            }

            var total = await _repository.notifications.CountDocumentsAsync(filter);
            var items = await _repository.notifications.Find(filter).ToListAsync();

            var sortedItems = items
                .OrderByDescending(n => n.CreatedAt ?? ParseDateFallback(n.Date, n.CreatedAt))
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var dtos = sortedItems.Select(MapToDto).ToList();

            return new PagedResult<PortailNotificationDto>
            {
                Items = dtos,
                TotalCount = (int)total,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<List<PortailNotificationDto>> GetRecentPortailNotificationsAsync(string login, int limit)
        {
            var filter = Builders<Notification>.Filter.And(
                Builders<Notification>.Filter.Eq(n => n.Usr, login.ToLower()),
                Builders<Notification>.Filter.Eq(n => n.SourceType, "PORTAIL")
            );

            var items = await _repository.notifications.Find(filter).ToListAsync();

            var sortedItems = items
                .OrderByDescending(n => n.CreatedAt ?? ParseDateFallback(n.Date, n.CreatedAt))
                .Take(limit)
                .ToList();

            return sortedItems.Select(MapToDto).ToList();
        }

        public async Task<int> GetUnreadPortailCountAsync(string login)
        {
            var filter = Builders<Notification>.Filter.And(
                Builders<Notification>.Filter.Eq(n => n.Usr, login.ToLower()),
                Builders<Notification>.Filter.Eq(n => n.SourceType, "PORTAIL"),
                Builders<Notification>.Filter.Eq(n => n.IsRead, false)
            );
            var count = await _repository.notifications.CountDocumentsAsync(filter);
            return (int)count;
        }

        public async Task<bool> MarkPortailAsReadAsync(string id, string login)
        {
            if (!MongoDB.Bson.ObjectId.TryParse(id, out var objectId))
            {
                return false;
            }
            var filter = Builders<Notification>.Filter.And(
                Builders<Notification>.Filter.Eq(n => n.Id, objectId),
                Builders<Notification>.Filter.Eq(n => n.Usr, login.ToLower()),
                Builders<Notification>.Filter.Eq(n => n.SourceType, "PORTAIL")
            );

            var existing = await _repository.notifications.Find(filter).FirstOrDefaultAsync();
            if (existing == null)
            {
                return false;
            }
            if (existing.IsRead)
            {
                return true; // Idempotent
            }

            var update = Builders<Notification>.Update
                .Set(n => n.IsRead, true)
                .Set(n => n.ReadAt, DateTime.UtcNow);

            var res = await _repository.notifications.UpdateOneAsync(filter, update);
            return res.ModifiedCount > 0;
        }

        public async Task<int> MarkAllPortailAsReadAsync(string login)
        {
            var filter = Builders<Notification>.Filter.And(
                Builders<Notification>.Filter.Eq(n => n.Usr, login.ToLower()),
                Builders<Notification>.Filter.Eq(n => n.SourceType, "PORTAIL"),
                Builders<Notification>.Filter.Eq(n => n.IsRead, false)
            );

            var update = Builders<Notification>.Update
                .Set(n => n.IsRead, true)
                .Set(n => n.ReadAt, DateTime.UtcNow);

            var res = await _repository.notifications.UpdateManyAsync(filter, update);
            return (int)res.ModifiedCount;
        }

        private UnifiedNotificationDto MapToUnifiedDto(Notification n)
        {
            bool isPortail = !string.IsNullOrEmpty(n.SourceType) && n.SourceType.Equals("PORTAIL", StringComparison.OrdinalIgnoreCase);
            bool isSicQuote = !string.IsNullOrEmpty(n.SourceType) && n.SourceType.Equals("SIC", StringComparison.OrdinalIgnoreCase) && n.EventType == "QUOTE_READY";

            string titleFr, titleAr, msgFr, msgAr, demande, doc, actionType, actionTargetId, eventType, demandeId;
            bool isRead;
            DateTime? readAt = n.ReadAt;

            if (isPortail || isSicQuote)
            {
                titleFr = !string.IsNullOrEmpty(n.TitleFr) ? n.TitleFr 
                        : (!string.IsNullOrEmpty(n.MessageFr) ? n.MessageFr 
                        : (!string.IsNullOrEmpty(n.Message) ? n.Message 
                        : "Notification"));

                titleAr = !string.IsNullOrEmpty(n.TitleAr) ? n.TitleAr 
                        : (!string.IsNullOrEmpty(n.MessageAr) ? n.MessageAr 
                        : (!string.IsNullOrEmpty(n.Message) ? n.Message 
                        : "إشعار"));

                msgFr = !string.IsNullOrEmpty(n.MessageFr) ? n.MessageFr 
                      : (!string.IsNullOrEmpty(n.Message) ? n.Message 
                      : n.MessageAr);

                msgAr = !string.IsNullOrEmpty(n.MessageAr) ? n.MessageAr 
                      : (!string.IsNullOrEmpty(n.Message) ? n.Message 
                      : n.MessageFr);

                demande = n.NumeroDemande;
                doc = null;
                actionType = n.ActionType;
                actionTargetId = n.ActionTargetId;
                eventType = n.EventType;
                demandeId = n.DemandeId;
                isRead = n.IsRead;
            }
            else
            {
                titleFr = "Notification SIC";
                titleAr = "إشعار SIC";

                msgFr = !string.IsNullOrEmpty(n.MessageFr) ? n.MessageFr 
                      : (!string.IsNullOrEmpty(n.Message) ? n.Message 
                      : n.MessageAr);

                msgAr = !string.IsNullOrEmpty(n.MessageAr) ? n.MessageAr 
                      : (!string.IsNullOrEmpty(n.Message) ? n.Message 
                      : n.MessageFr);

                demande = n.Demande;
                doc = n.Doc;
                actionType = null;
                actionTargetId = null;
                eventType = null;
                demandeId = null;

                isRead = n.IsRead || (n.Lu == "1" || (n.Lu != null && n.Lu.Equals("OUI", StringComparison.OrdinalIgnoreCase)));
            }

            return new UnifiedNotificationDto
            {
                Id = n.Id.ToString(),
                SourceType = !string.IsNullOrEmpty(n.SourceType) ? n.SourceType : "SIC",
                TitleFr = titleFr,
                TitleAr = titleAr,
                MessageFr = msgFr,
                MessageAr = msgAr,
                CreatedAt = n.CreatedAt,
                LegacyDate = n.Date,
                DemandeId = demandeId,
                NumeroDemande = demande,
                EventType = eventType,
                ActionType = actionType,
                ActionTargetId = actionTargetId,
                IsRead = isRead,
                ReadAt = readAt,
                LegacyLu = n.Lu,
                Document = doc,
                EmailSent = n.EmailSent,
                ComplementSubmitted = GetComplementSubmitted(actionType, actionTargetId, eventType)
            };
        }

        public async Task<PagedResult<UnifiedNotificationDto>> GetUnifiedNotificationsAsync(string login, int page, int pageSize, bool? isRead)
        {
            var baseFilter = Builders<Notification>.Filter.Or(
                Builders<Notification>.Filter.Eq(n => n.Usr, login),
                Builders<Notification>.Filter.Eq(n => n.Usr, login.ToLower()),
                Builders<Notification>.Filter.Eq(n => n.Usr, login.ToUpper())
            );

            var items = await _repository.notifications.Find(baseFilter).ToListAsync();
            var dtos = items.Select(MapToUnifiedDto).ToList();

            if (isRead.HasValue)
            {
                dtos = dtos.Where(d => d.IsRead == isRead.Value).ToList();
            }

            var sorted = dtos
                .OrderByDescending(d => d.CreatedAt ?? ParseDateFallback(d.LegacyDate, d.CreatedAt))
                .ToList();

            var totalCount = sorted.Count;

            var paged = sorted
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return new PagedResult<UnifiedNotificationDto>
            {
                Items = paged,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<List<UnifiedNotificationDto>> GetRecentUnifiedNotificationsAsync(string login, int limit)
        {
            var baseFilter = Builders<Notification>.Filter.Or(
                Builders<Notification>.Filter.Eq(n => n.Usr, login),
                Builders<Notification>.Filter.Eq(n => n.Usr, login.ToLower()),
                Builders<Notification>.Filter.Eq(n => n.Usr, login.ToUpper())
            );

            var items = await _repository.notifications.Find(baseFilter).ToListAsync();
            var dtos = items.Select(MapToUnifiedDto).ToList();

            var sorted = dtos
                .OrderByDescending(d => d.CreatedAt ?? ParseDateFallback(d.LegacyDate, d.CreatedAt))
                .Take(limit)
                .ToList();

            return sorted;
        }

        public async Task<int> GetUnreadUnifiedCountAsync(string login)
        {
            var baseFilter = Builders<Notification>.Filter.Or(
                Builders<Notification>.Filter.Eq(n => n.Usr, login),
                Builders<Notification>.Filter.Eq(n => n.Usr, login.ToLower()),
                Builders<Notification>.Filter.Eq(n => n.Usr, login.ToUpper())
            );

            var items = await _repository.notifications.Find(baseFilter).ToListAsync();
            var dtos = items.Select(MapToUnifiedDto);
            
            return dtos.Count(d => !d.IsRead);
        }

        public async Task<bool> MarkUnifiedAsReadAsync(string id, string login)
        {
            if (!MongoDB.Bson.ObjectId.TryParse(id, out var objectId))
            {
                return false;
            }

            var filter = Builders<Notification>.Filter.And(
                Builders<Notification>.Filter.Eq(n => n.Id, objectId),
                Builders<Notification>.Filter.Or(
                    Builders<Notification>.Filter.Eq(n => n.Usr, login),
                    Builders<Notification>.Filter.Eq(n => n.Usr, login.ToLower()),
                    Builders<Notification>.Filter.Eq(n => n.Usr, login.ToUpper())
                )
            );

            var existing = await _repository.notifications.Find(filter).FirstOrDefaultAsync();
            if (existing == null)
            {
                return false;
            }

            bool isPortail = !string.IsNullOrEmpty(existing.SourceType) && existing.SourceType.Equals("PORTAIL", StringComparison.OrdinalIgnoreCase);

            UpdateDefinition<Notification> update;
            if (isPortail)
            {
                update = Builders<Notification>.Update
                    .Set(n => n.IsRead, true)
                    .Set(n => n.ReadAt, DateTime.UtcNow);
            }
            else
            {
                update = Builders<Notification>.Update
                    .Set(n => n.Lu, "1")
                    .Set(n => n.IsRead, true)
                    .Set(n => n.ReadAt, DateTime.UtcNow);
            }

            var res = await _repository.notifications.UpdateOneAsync(filter, update);
            return res.ModifiedCount > 0;
        }

        public async Task<int> MarkAllUnifiedAsReadAsync(string login)
        {
            var filter = Builders<Notification>.Filter.Or(
                Builders<Notification>.Filter.Eq(n => n.Usr, login),
                Builders<Notification>.Filter.Eq(n => n.Usr, login.ToLower()),
                Builders<Notification>.Filter.Eq(n => n.Usr, login.ToUpper())
            );

            var items = await _repository.notifications.Find(filter).ToListAsync();
            int modifiedCount = 0;

            foreach (var item in items)
            {
                bool isPortail = !string.IsNullOrEmpty(item.SourceType) && item.SourceType.Equals("PORTAIL", StringComparison.OrdinalIgnoreCase);
                bool isRead = isPortail ? item.IsRead : (item.Lu == "1" || item.Lu == "OUI");

                if (!isRead)
                {
                    var itemFilter = Builders<Notification>.Filter.Eq(n => n.Id, item.Id);
                    UpdateDefinition<Notification> update;

                    if (isPortail)
                    {
                        update = Builders<Notification>.Update
                            .Set(n => n.IsRead, true)
                            .Set(n => n.ReadAt, DateTime.UtcNow);
                    }
                    else
                    {
                        update = Builders<Notification>.Update
                            .Set(n => n.Lu, "1")
                            .Set(n => n.IsRead, true)
                            .Set(n => n.ReadAt, DateTime.UtcNow);
                    }

                    var res = await _repository.notifications.UpdateOneAsync(itemFilter, update);
                    if (res.ModifiedCount > 0)
                    {
                        modifiedCount++;
                    }
                }
            }

            return modifiedCount;
        }

        private bool? GetComplementSubmitted(string actionType, string actionTargetId, string eventType)
        {
            if (actionType == "UPLOAD_COMPLEMENTARY_DOCUMENTS" || eventType == "COMPLEMENT_DEMANDE")
            {
                var targetId = actionTargetId;
                if (string.IsNullOrEmpty(targetId)) return null;

                if (MongoDB.Bson.ObjectId.TryParse(targetId, out var targetObjId))
                {
                    var b = _repository.branchements.Find(x => x.Id == targetObjId).FirstOrDefault();
                    if (b != null)
                    {
                        // Complement is submitted if the request is not in state "5" (Complément demandé)
                        return b.Etat != "5";
                    }
                }
            }
            return null;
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