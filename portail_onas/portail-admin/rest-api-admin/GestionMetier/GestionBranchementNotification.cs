using ObjetMetier.Notifications;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Text;
using IGestionMetier;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using ObjetMetier;

namespace GestionMetier
{
    using ObjetMetier.Branchement;
    using BranchementEntity = ObjetMetier.Branchement.Branchement;
    public class GestionBranchementNotification : IGestionBranchementNotification
    {
        private readonly IConfiguration _configuration;
        private readonly MongoRepository _repository;

        public GestionBranchementNotification(IConfiguration configuration, MongoRepository repository)
        {
            _configuration = configuration;
            _repository = repository;
        }

        public bool SendStatusNotification(BranchementEntity branchement, string targetEtat, string lang = "fr")
        {
            if (branchement == null)
            {
                throw new ArgumentNullException(nameof(branchement));
            }

            if (string.IsNullOrEmpty(targetEtat))
            {
                throw new ArgumentException("Target state cannot be null or empty.", nameof(targetEtat));
            }

            // Normalise the language code, fallback to "fr" if unknown
            if (string.IsNullOrEmpty(lang))
            {
                lang = "fr";
            }
            lang = lang.Trim().ToLower();

            if (lang.StartsWith("ar"))
            {
                lang = "ar";
            }
            else
            {
                lang = "fr";
            }

            string etatUpper = targetEtat.ToUpperInvariant();
            if (etatUpper == "3") etatUpper = "VALIDEE";
            else if (etatUpper == "4") etatUpper = "REJETEE";
            else if (etatUpper == "5") etatUpper = "COMPLEMENT_DEMANDE";

            // Create Portal Notification first
            Notification portalNotif = null;
            try
            {
                portalNotif = CreatePortalNotificationInternal(branchement, etatUpper);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Portal Notification Error] Failed to create portal notification: {ex.Message}");
            }

            bool emailSent = false;
            if (etatUpper == "SOUMISE" || etatUpper == "VALIDEE" || etatUpper == "REJETEE" || etatUpper == "COMPLEMENT_DEMANDE")
            {
                emailSent = SendNotificationWithTemplate(branchement, etatUpper, lang);
            }
            else if (etatUpper == "EN_COURS_TRAITEMENT" || etatUpper == "2")
            {
                emailSent = false;
                return true; // Silence
            }
            else
            {
                Console.WriteLine($"[Email Notification] WARNING: Unsupported notification type '{targetEtat}' requested.");
                return false;
            }

            // Update portal notification with email status
            if (portalNotif != null)
            {
                try
                {
                    portalNotif.EmailSent = emailSent;
                    _repository.notifications.ReplaceOne(x => x.Id == portalNotif.Id, portalNotif);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Portal Notification Error] Failed to update emailSent status: {ex.Message}");
                }
            }

            return emailSent;
        }

        private bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email.Trim();
            }
            catch
            {
                return false;
            }
        }

        private (string Email, string Source) ResolveRecipientEmail(BranchementEntity branchement)
        {
            if (IsValidEmail(branchement.Usr))
            {
                return (branchement.Usr.Trim(), "Usr");
            }
            if (IsValidEmail(branchement.Mail))
            {
                return (branchement.Mail.Trim(), "Mail");
            }
            return (null, "None");
        }

        private string MaskEmail(string email)
        {
            if (string.IsNullOrEmpty(email) || !email.Contains("@")) return email;
            var parts = email.Split('@');
            var name = parts[0];
            var domain = parts[1];
            if (name.Length <= 1)
            {
                return name + "***@" + domain;
            }
            return name.Substring(0, 1) + "***@" + domain;
        }

        private bool SendNotificationWithTemplate(BranchementEntity branchement, string targetEtat, string lang)
        {
            var (emailAddress, recipientSource) = ResolveRecipientEmail(branchement);
            if (string.IsNullOrEmpty(emailAddress))
            {
                Console.WriteLine($"[Email Notification] FAILURE: Invalid or missing recipient email address. Usr: '{branchement.Usr}', Mail: '{branchement.Mail}' for NumeroDemande: '{branchement.NumeroDemande}'.");
                return false;
            }

            string supportEmail = WebUtility.HtmlEncode(_configuration["Email:SupportEmail"] ?? "boc@onas.nat.tn");
            string portalUrl = _configuration["AppBaseUrl"] ?? "http://localhost:4200";
            if (string.IsNullOrEmpty(_configuration["AppBaseUrl"]))
            {
                Console.WriteLine("[Email Notification] CONFIGURATION ERROR: AppBaseUrl is not configured in appsettings.");
            }

            string logoUrl = $"{portalUrl.TrimEnd('/')}/assets/images/onas-logo.png";
            string currentYear = DateTime.Now.Year.ToString();

            string citizenName = WebUtility.HtmlEncode(branchement.Name);
            if (string.IsNullOrEmpty(citizenName))
            {
                string fullName = $"{branchement.FName} {branchement.LName}".Trim();
                citizenName = WebUtility.HtmlEncode(fullName);
            }
            if (string.IsNullOrEmpty(citizenName))
            {
                citizenName = WebUtility.HtmlEncode(branchement.Usr);
            }

            string numeroDemande = WebUtility.HtmlEncode(branchement.NumeroDemande ?? string.Empty);
            
            // Format submission date nicely (using validation date or current date if validation date is empty)
            string submissionDate = branchement.DateValidation;
            if (string.IsNullOrEmpty(submissionDate))
            {
                submissionDate = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            }
            submissionDate = WebUtility.HtmlEncode(submissionDate);
            string statusDate = WebUtility.HtmlEncode(DateTime.Now.ToString("dd/MM/yyyy HH:mm"));

            var placeholders = new Dictionary<string, string>
            {
                { "{{CITIZEN_NAME}}", citizenName },
                { "{{NUMERO_DEMANDE}}", numeroDemande },
                { "{{DATE_SOUMISSION}}", submissionDate },
                { "{{STATUS_DATE}}", statusDate },
                { "{{SUPPORT_EMAIL}}", supportEmail },
                { "{{PORTAL_URL}}", portalUrl },
                { "{{CURRENT_YEAR}}", currentYear },
                { "{{LOGO_URL}}", logoUrl }
            };

            string subject = MailSubjectResolver.GetSubject(targetEtat, lang, branchement.NumeroDemande);
            if (string.IsNullOrEmpty(subject))
            {
                Console.WriteLine($"[Email Notification] WARNING: Could not resolve subject for Type: '{targetEtat}', Lang: '{lang}'");
                subject = "Notification ONAS";
            }

            string baseTemplateName = $"branchement-notification-{targetEtat}";
            string templateFileName = $"{baseTemplateName}-{lang}.html";
            string maskedEmail = MaskEmail(emailAddress);

            Console.WriteLine($@"[BranchementEmail]
Request={branchement.NumeroDemande}
Type={targetEtat}
RecipientSource={recipientSource}
Recipient={maskedEmail}
Template={templateFileName}");

            string htmlContent = RenderMailTemplate(baseTemplateName, lang, placeholders);

            if (string.IsNullOrEmpty(htmlContent))
            {
                Console.WriteLine($"[Email Notification] ERROR: Template file '{templateFileName}' was not found or is empty. Email will NOT be sent.");
                return false;
            }

            Message message = new Message
            {
                MailFor = emailAddress,
                Objet = subject,
                Corps = htmlContent
            };

            try
            {
                bool success = SendMail(message);
                if (success)
                {
                    Console.WriteLine($"[Email Notification] SUCCESS: Email successfully sent. Recipient: '{maskedEmail}', Type: '{targetEtat}', NumeroDemande: '{branchement.NumeroDemande}'");
                    return true;
                }
                else
                {
                    Console.WriteLine($"[Email Notification] FAILURE: SMTP delivery failed. Recipient: '{maskedEmail}', Type: '{targetEtat}', NumeroDemande: '{branchement.NumeroDemande}'");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Email Notification] FAILURE: Exception thrown while sending email: {ex.Message}. Recipient: '{maskedEmail}', Type: '{targetEtat}', NumeroDemande: '{branchement.NumeroDemande}'");
                return false;
            }
        }

        private string RenderMailTemplate(string baseTemplateName, string lang, Dictionary<string, string> placeholders)
        {
            string templateFileName = $"{baseTemplateName}-{lang}.html";
            string htmlContent = LoadTemplateFile(templateFileName);

            if (!string.IsNullOrEmpty(htmlContent))
            {
                foreach (var kvp in placeholders)
                {
                    htmlContent = htmlContent.Replace(kvp.Key, kvp.Value);
                }
                return htmlContent;
            }

            return null;
        }

        private string LoadTemplateFile(string fileName)
        {
            try
            {
                string[] searchPaths = new string[]
                {
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "MailTemplates", fileName),
                    Path.Combine(Environment.CurrentDirectory, "MailTemplates", fileName),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "MailTemplates", fileName),
                    Path.Combine(Environment.CurrentDirectory, "AdminWebApi", "MailTemplates", fileName),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "MailTemplates", fileName),
                    Path.Combine(Environment.CurrentDirectory, "..", "AdminWebApi", "MailTemplates", fileName)
                };

                foreach (var path in searchPaths)
                {
                    try
                    {
                        if (File.Exists(path))
                        {
                            return File.ReadAllText(path);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[Email Notification] ERROR: Found template file at '{path}' but failed to read it. Exception: {ex.Message}");
                    }
                }
                Console.WriteLine($"[Email Notification] ERROR: Template file '{fileName}' was not found in search paths.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Email Notification] ERROR: Exception occurred during template resolution: {ex.Message}");
            }

            return null;
        }

        private bool SendMail(Message message)
        {
            using (var client = new SmtpClient())
            {
                var credential = new NetworkCredential
                {
                    UserName = _configuration["Email:User"],
                    Password = _configuration["Email:Password"],
                };
                
                if (!string.IsNullOrEmpty(credential.UserName))
                {
                    client.Credentials = credential;
                }
                
                if (!string.IsNullOrEmpty(_configuration["Email:WithSSL"]))
                {
                    client.EnableSsl = true;
                }
                
                client.Host = _configuration["Email:Host"];
                client.Port = int.Parse(_configuration["Email:Port"]);

                using (var emailMessage = new MailMessage())
                {
                    emailMessage.To.Add(new MailAddress(message.MailFor));
                    emailMessage.From = new MailAddress(_configuration["Email:Email"]);
                    emailMessage.Subject = message.Objet;
                    emailMessage.IsBodyHtml = true;
                    emailMessage.Body = message.Corps;
                    client.Send(emailMessage);
                }
            }
            return true;
        }

        private Notification CreatePortalNotificationInternal(BranchementEntity branchement, string targetEtat)
        {
            string etatUpper = targetEtat.ToUpperInvariant();
            string mappedEtat = etatUpper;
            if (mappedEtat == "3") mappedEtat = "VALIDEE";
            else if (mappedEtat == "4") mappedEtat = "REJETEE";
            else if (mappedEtat == "5") mappedEtat = "COMPLEMENT_DEMANDE";
            else if (mappedEtat == "2") mappedEtat = "EN_COURS_TRAITEMENT";

            if (mappedEtat == "EN_COURS_TRAITEMENT")
            {
                return null; // Silence for EN_COURS_TRAITEMENT as per existing logic
            }

            string titleFr = "";
            string titleAr = "";
            string msgFr = "";
            string msgAr = "";
            string actionType = "VIEW_REQUEST";

            if (mappedEtat == "SOUMISE")
            {
                titleFr = "Demande de branchement soumise";
                titleAr = "تم تقديم طلب الربط";
                msgFr = $"Votre demande de branchement numéro {branchement.NumeroDemande} a été soumise avec succès.";
                msgAr = $"تم تقديم طلب الربط الخاص بكم رقم {branchement.NumeroDemande} بنجاح.";
                actionType = "VIEW_REQUEST";
            }
            else if (mappedEtat == "VALIDEE")
            {
                titleFr = "Demande de branchement validée";
                titleAr = "تمت المصادقة على طلب الربط";
                msgFr = $"Votre demande de branchement numéro {branchement.NumeroDemande} a été validée avec succès.";
                msgAr = $"تمت المصادقة بنجاح على طلب الربط رقم {branchement.NumeroDemande}.";
                actionType = "VIEW_REQUEST";
            }
            else if (mappedEtat == "COMPLEMENT_DEMANDE")
            {
                titleFr = "Documents complémentaires demandés";
                titleAr = "وثائق إضافية مطلوبة";
                msgFr = $"L'administration a demandé des pièces complémentaires pour votre demande numéro {branchement.NumeroDemande}.";
                msgAr = $"طلبت الإدارة وثائق إضافية لطلبكم رقم {branchement.NumeroDemande}.";
                actionType = "UPLOAD_COMPLEMENTARY_DOCUMENTS";
            }
            else if (mappedEtat == "REJETEE")
            {
                titleFr = "Demande de branchement rejetée";
                titleAr = "تم رفض طلب الربط";
                msgFr = $"Votre demande de branchement numéro {branchement.NumeroDemande} a été rejetée.";
                msgAr = $"تم رفض طلب الربط الخاص بكم رقم {branchement.NumeroDemande}.";
                actionType = "VIEW_REQUEST";
            }
            else
            {
                return null; // Unsupported status
            }

            string eventToCheck = mappedEtat == "VALIDEE" ? "BRANCHEMENT_VALIDATED" : mappedEtat;

            // Check for duplicate portal notification
            var existingNotif = _repository.notifications.Find(n => 
                n.SourceType == "PORTAIL" &&
                n.Usr == (branchement.Usr ?? "").ToLower() &&
                n.DemandeId == branchement.Id.ToString() &&
                n.EventType == eventToCheck
            ).FirstOrDefault();

            if (existingNotif != null)
            {
                Console.WriteLine($"[Portal Notification] Duplicate prevented in admin backend for EventType: {eventToCheck}, DemandeId: {branchement.Id}");
                return existingNotif;
            }

            var notif = new Notification
            {
                SourceType = "PORTAIL",
                Usr = (branchement.Usr ?? "").ToLower(),
                DemandeId = branchement.Id.ToString(),
                NumeroDemande = branchement.NumeroDemande,
                EventType = eventToCheck,
                TitleFr = titleFr,
                TitleAr = titleAr,
                MessageFr = msgFr,
                MessageAr = msgAr,
                ActionType = actionType,
                ActionTargetId = branchement.Id.ToString(),
                IsRead = false,
                ReadAt = null,
                CreatedAt = DateTime.UtcNow,
                EmailSent = false,
                SmsQueued = false
            };

            _repository.notifications.InsertOne(notif);
            return notif;
        }

        public bool SendVoirieNotification(BranchementEntity branchement, string eventType, string motif = null, string lang = "fr")
        {
            if (branchement == null)
            {
                throw new ArgumentNullException(nameof(branchement));
            }

            if (string.IsNullOrEmpty(eventType))
            {
                throw new ArgumentException("Event type cannot be null or empty.", nameof(eventType));
            }

            if (string.IsNullOrEmpty(lang))
            {
                lang = "fr";
            }
            lang = lang.Trim().ToLower().StartsWith("ar") ? "ar" : "fr";

            string eventUpper = eventType.ToUpperInvariant();
            string titleFr = "";
            string titleAr = "";
            string msgFr = "";
            string msgAr = "";
            string actionType = "VOIRIE_UPLOAD";

            if (eventUpper == "VOIRIE_REQUISE")
            {
                titleFr = "Autorisation de voirie requise";
                titleAr = "ترخيص إشغال الطريق مطلوب";
                msgFr = $"Une autorisation d'ouverture de voirie est requise pour le traitement de votre demande de branchement N° {branchement.NumeroDemande}. Veuillez télécharger le modèle et déposer le document visé.";
                msgAr = $"مطلوب ترخيص فتح الطريق لمعالجة طلب الربط الخاص بكم رقم {branchement.NumeroDemande}. يرجى تنزيل النموذج وإيداع الوثيقة المعتمدة.";
            }
            else if (eventUpper == "VOIRIE_REFUSEE")
            {
                titleFr = "Autorisation de voirie refusée";
                titleAr = "تم رفض ترخيص إشغال الطريق";
                msgFr = string.IsNullOrWhiteSpace(motif)
                    ? $"Votre autorisation de voirie a été refusée pour la demande N° {branchement.NumeroDemande}. Veuillez soumettre une version conforme."
                    : $"Votre autorisation de voirie a été refusée pour la demande N° {branchement.NumeroDemande}. Motif: {motif}. Veuillez soumettre une version conforme.";
                msgAr = string.IsNullOrWhiteSpace(motif)
                    ? $"تم رفض ترخيص إشغال الطريق لطلبكم رقم {branchement.NumeroDemande}. يرجى إيداع وثيقة مطابقة."
                    : $"تم رفض ترخيص إشغال الطريق لطلبكم رقم {branchement.NumeroDemande}. السبب: {motif}. يرجى إيداع وثيقة مطابقة.";
            }
            else
            {
                return false;
            }

            var notif = new Notification
            {
                SourceType = "PORTAIL",
                Usr = (branchement.Usr ?? "").ToLower(),
                DemandeId = branchement.Id.ToString(),
                NumeroDemande = branchement.NumeroDemande,
                EventType = eventUpper,
                Category = eventUpper == "VOIRIE_REQUISE" ? "ACTION_REQUIRED" : "ERROR",
                TitleFr = titleFr,
                TitleAr = titleAr,
                MessageFr = msgFr,
                MessageAr = msgAr,
                ActionType = actionType,
                ActionTargetId = branchement.Id.ToString(),
                IsRead = false,
                ReadAt = null,
                CreatedAt = DateTime.UtcNow,
                EmailSent = false,
                SmsQueued = false
            };

            try
            {
                _repository.notifications.InsertOne(notif);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Portal Notification Error] Failed to create voirie notification: {ex.Message}");
            }

            return true;
        }
    }
}
