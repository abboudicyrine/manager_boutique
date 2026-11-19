using ObjetMetier.Notifications;
using IGestionMetier.Notifications;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ObjetMetier;

namespace PortailWebApi.Controllers.Notifications
{
    [Produces("application/json")]
    [Route("api/notifications"), Authorize]
    public class NotificationController : Controller
    {
        private readonly IGestionNotification _gestionNotification;
        private readonly ILogger<NotificationController> _logger;

        public NotificationController(IGestionNotification gestionNotification, ILogger<NotificationController> logger)
        {
            _gestionNotification = gestionNotification ?? throw new ArgumentNullException(nameof(gestionNotification));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        #region SIC Notifications

        [HttpGet]
        [Route("listnotifbyiduser")]
        [Route("~/api/notification/listnotifbyiduser")]
        public IActionResult ListNotificationByUser()
        {
            try
            {
                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                List<Notification> list = _gestionNotification.ListNotificationByUser(login);
                
                string currentLang = CultureContext.CurrentLanguage;
                var dtos = new List<SicNotificationDto>();
                if (list != null)
                {
                    foreach (var notif in list)
                    {
                        string msg = notif.Message;
                        if (currentLang == "ar" && !string.IsNullOrEmpty(notif.MessageAr))
                        {
                            msg = notif.MessageAr;
                        }
                        else if (currentLang == "fr" && !string.IsNullOrEmpty(notif.MessageFr))
                        {
                            msg = notif.MessageFr;
                        }
                        dtos.Add(new SicNotificationDto
                        {
                            Id = notif.Id.ToString(),
                            IdClient = notif.IdClient,
                            Usr = notif.Usr,
                            Message = msg,
                            MessageFr = notif.MessageFr,
                            MessageAr = notif.MessageAr,
                            Date = notif.Date,
                            Demande = notif.Demande,
                            Doc = notif.Doc,
                            Lu = notif.Lu
                        });
                    }
                }
                return Ok(dtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpGet]
        [Route("nbrenotifbyiduser")]
        [Route("~/api/notification/nbrenotifbyiduser")]
        public IActionResult NbreNotificationByUser()
        {
            try
            {
                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                return Ok(_gestionNotification.NbreNotificationByUtilisateur(login));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpGet, Route("sic")]
        public IActionResult GetSicNotifications()
        {
            return ListNotificationByUser();
        }

        [HttpGet, Route("sic/count")]
        public IActionResult GetSicNotificationsCount()
        {
            return NbreNotificationByUser();
        }

        #endregion

        #region Portail Notifications

        [HttpGet, Route("portail/unread-count")]
        public async Task<IActionResult> GetPortailUnreadCount()
        {
            try
            {
                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                int count = await _gestionNotification.GetUnreadPortailCountAsync(login);
                return Ok(new { count = count });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Portail notifications unread count");
                return Problem(ex.Message);
            }
        }

        [HttpGet, Route("portail")]
        public async Task<IActionResult> GetPortailNotifications(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] bool? isRead = null)
        {
            try
            {
                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 20;

                var result = await _gestionNotification.GetPortailNotificationsByUserAsync(login, page, pageSize, isRead);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Portail notifications");
                return Problem(ex.Message);
            }
        }

        [HttpGet, Route("portail/recent")]
        public async Task<IActionResult> GetRecentPortailNotifications([FromQuery] int limit = 10)
        {
            try
            {
                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                if (limit < 1) limit = 10;

                var result = await _gestionNotification.GetRecentPortailNotificationsAsync(login, limit);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting recent Portail notifications");
                return Problem(ex.Message);
            }
        }

        [HttpPut, Route("portail/{id}/mark-as-read")]
        public async Task<IActionResult> MarkPortailAsRead(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id))
                {
                    return BadRequest("Notification ID is required.");
                }

                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                bool success = await _gestionNotification.MarkPortailAsReadAsync(id, login);
                if (!success)
                {
                    return NotFound(new { message = "Notification not found or access denied." });
                }

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error marking Portail notification {id} as read");
                return Problem(ex.Message);
            }
        }

        [HttpPut, Route("portail/mark-all-as-read")]
        public async Task<IActionResult> MarkAllPortailAsRead()
        {
            try
            {
                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                int count = await _gestionNotification.MarkAllPortailAsReadAsync(login);
                return Ok(new { success = true, count = count });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking all Portail notifications as read");
                return Problem(ex.Message);
            }
        }

        [HttpGet, Route("all")]
        public async Task<IActionResult> GetUnifiedNotifications(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] bool? isRead = null)
        {
            try
            {
                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 20;

                var result = await _gestionNotification.GetUnifiedNotificationsAsync(login, page, pageSize, isRead);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting unified notifications");
                return Problem(ex.Message);
            }
        }

        [HttpGet, Route("all/recent")]
        public async Task<IActionResult> GetRecentUnifiedNotifications([FromQuery] int limit = 10)
        {
            try
            {
                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                if (limit < 1) limit = 10;

                var result = await _gestionNotification.GetRecentUnifiedNotificationsAsync(login, limit);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting recent unified notifications");
                return Problem(ex.Message);
            }
        }

        [HttpGet, Route("all/unread-count")]
        public async Task<IActionResult> GetUnifiedUnreadCount()
        {
            try
            {
                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                int count = await _gestionNotification.GetUnreadUnifiedCountAsync(login);
                return Ok(new { count = count });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting unified notifications unread count");
                return Problem(ex.Message);
            }
        }

        [HttpPut, Route("all/{id}/mark-as-read")]
        public async Task<IActionResult> MarkUnifiedAsRead(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id))
                {
                    return BadRequest("Notification ID is required.");
                }

                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                bool success = await _gestionNotification.MarkUnifiedAsReadAsync(id, login);
                if (!success)
                {
                    return NotFound(new { message = "Notification not found or access denied." });
                }

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error marking unified notification {id} as read");
                return Problem(ex.Message);
            }
        }

        [HttpPut, Route("all/mark-all-as-read")]
        public async Task<IActionResult> MarkAllUnifiedAsRead()
        {
            try
            {
                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                int count = await _gestionNotification.MarkAllUnifiedAsReadAsync(login);
                return Ok(new { success = true, count = count });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking all unified notifications as read");
                return Problem(ex.Message);
            }
        }

        #endregion
    }
}