using ObjetMetier.Branchement;
using IGestionMetier.Branchement;
using GMF.GestionMetierGmf.Branchement;
using ObjetMetier.Notifications;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using ObjetMetier;

namespace GestionMetier.Branchement
{
    using Branchement = ObjetMetier.Branchement.Branchement;
    public class GestionBranchementNotification : IGestionBranchementNotification
    {
        private readonly IConfiguration _configuration;
        private readonly MongoRepository _repository;

        public GestionBranchementNotification(IConfiguration configuration, MongoRepository repository)
        {
            _configuration = configuration;
            _repository = repository;
        }

        public bool SendStatusNotification(Branchement branchement, string targetEtat, string lang = "fr")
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

            // Create Portal Notification first
            Notification portalNotif = null;
            try
            {
                portalNotif = CreatePortalNotificationInternal(branchement, targetEtat);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Portal Notification Error] Failed to create portal notification: {ex.Message}");
            }

            bool emailSent = false;
            string etatUpper = targetEtat.ToUpperInvariant();
            if (etatUpper == "SOUMISE")
            {
                emailSent = SendSoumiseNotification(branchement, lang);
            }
            else if (etatUpper == "VALIDEE" || etatUpper == "REJETEE" || etatUpper == "COMPLEMENT_DEMANDE" || etatUpper == "5" || etatUpper == "3" || etatUpper == "4")
            {
                string mappedEtat = etatUpper;
                if (mappedEtat == "3") mappedEtat = "VALIDEE";
                else if (mappedEtat == "4") mappedEtat = "REJETEE";
                else if (mappedEtat == "5") mappedEtat = "COMPLEMENT_DEMANDE";

                emailSent = SendGenericNotification(branchement, mappedEtat, lang);
            }
            else if (etatUpper == "EN_COURS_TRAITEMENT" || etatUpper == "2")
            {
                emailSent = false; // No email sent for EN_COURS_TRAITEMENT
                return true; // Silence
            }
            else
            {
                throw new ArgumentException($"Unsupported status value for notification: {targetEtat}", nameof(targetEtat));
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

        private bool SendSoumiseNotification(Branchement branchement, string lang)
        {
            // Recipient must be Branchement.Usr, which represents the user's email login in this system
            string emailAddress = branchement.Usr;

            if (string.IsNullOrEmpty(emailAddress) || !emailAddress.Contains("@"))
            {
                Console.WriteLine($"[Email Notification] FAILURE: Invalid or missing recipient email address '{emailAddress}' for NumeroDemande: '{branchement.NumeroDemande}'.");
                return false;
            }

            string supportEmail = _configuration["Email:SupportEmail"] ?? "boc@onas.nat.tn";
            string portalUrl = _configuration["AppBaseUrl"] ?? "http://localhost:4200";
            
            // Format submission date nicely (using validation date or current date if validation date is empty)
            string submissionDate = branchement.DateValidation;
            if (string.IsNullOrEmpty(submissionDate))
            {
                submissionDate = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            }

            // Citizen full name
            string citizenName = branchement.Name;
            if (string.IsNullOrEmpty(citizenName))
            {
                citizenName = $"{branchement.FName} {branchement.LName}".Trim();
            }
            if (string.IsNullOrEmpty(citizenName))
            {
                citizenName = branchement.Usr;
            }

            // Construct placeholders
            var placeholders = new Dictionary<string, string>
            {
                { "{{CITIZEN_NAME}}", citizenName },
                { "{{NUMERO_DEMANDE}}", branchement.NumeroDemande ?? string.Empty },
                { "{{DATE_SOUMISSION}}", submissionDate },
                { "{{SUPPORT_EMAIL}}", supportEmail },
                { "{{PORTAL_URL}}", portalUrl },
                { "{{CURRENT_YEAR}}", DateTime.Now.Year.ToString() }
            };

            // Select subject based on language using centralized subject resolver
            string subject = MailSubjectResolver.GetSubject("BRANCHEMENT", lang, branchement.NumeroDemande);

            // Render email content using localized templates
            string baseTemplateName = "branchement-notification-SOUMISE";
            string templateName = $"{baseTemplateName}-{lang}.html";

            Console.WriteLine($"[Email Notification] Preparing to send email. Recipient: '{emailAddress}', Template: '{templateName}', NumeroDemande: '{branchement.NumeroDemande}'");

            string htmlContent = RenderMailTemplate(baseTemplateName, lang, placeholders);

            if (string.IsNullOrEmpty(htmlContent))
            {
                Console.WriteLine($"[Email Notification] Warning: Template file '{templateName}' not found. Falling back to in-code template.");
                // Fallback in-code email content in case template files are not found
                htmlContent = GenerateFallbackBody(branchement, citizenName, submissionDate, supportEmail, portalUrl, lang);
            }

            // Send email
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
                    Console.WriteLine($"[Email Notification] SUCCESS: Email successfully sent. Recipient: '{emailAddress}', Template: '{templateName}', NumeroDemande: '{branchement.NumeroDemande}'");
                    return true;
                }
                else
                {
                    Console.WriteLine($"[Email Notification] FAILURE: SMTP returned success status as false. Recipient: '{emailAddress}', Template: '{templateName}', NumeroDemande: '{branchement.NumeroDemande}'");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Email Notification] FAILURE: Exception thrown while sending email: {ex.Message}. Recipient: '{emailAddress}', Template: '{templateName}', NumeroDemande: '{branchement.NumeroDemande}'");
                return false;
            }
        }

        private string GenerateFallbackBody(Branchement branchement, string citizenName, string submissionDate, string supportEmail, string portalUrl, string lang)
        {
            StringBuilder mailBody = new StringBuilder();
            if (lang == "ar")
            {
                mailBody.Append($"<div dir='rtl' style='font-family: Arial, sans-serif;'>");
                mailBody.Append($"<h2>وصل استلام الطلب</h2>");
                mailBody.Append($"<p>مرحباً {citizenName}،</p>");
                mailBody.Append($"<p>يسعدنا إعلامكم بأنه قد تم إرسال طلبكم للربط بشبكة التطهير بنجاح.</p>");
                mailBody.Append($"<p><strong>رقم الطلب:</strong> {branchement.NumeroDemande}</p>");
                mailBody.Append($"<p><strong>تاريخ التقديم:</strong> {submissionDate}</p>");
                mailBody.Append($"<p>تمت إحالة الطلب إلى المصالح المختصة للديوان الوطني للتطهير وهو حالياً قيد الدراسة.</p>");
                mailBody.Append($"<p>سيتم إعلامكم تلقائيًا عبر البريد الإلكتروني عند حدوث أي تغيير في حالة طلبكم.</p>");
                mailBody.Append($"<p><a href='{portalUrl}'>متابعة الطلب عبر البوابة</a></p>");
                mailBody.Append($"<hr/>");
                mailBody.Append($"<p style='font-size: 12px; color: #666;'>الديوان الوطني للتطهير (ONAS)<br/>العنوان : 32، نهج الهادي نويرة، تونس | البريد الإلكتروني : {supportEmail}</p>");
                mailBody.Append($"</div>");
            }
            else
            {
                mailBody.Append($"<div style='font-family: Arial, sans-serif;'>");
                mailBody.Append($"<h2>Accusé de réception</h2>");
                mailBody.Append($"<p>Bonjour {citizenName},</p>");
                mailBody.Append($"<p>Nous vous confirmons que votre demande de branchement au réseau d'assainissement a été soumise avec succès.</p>");
                mailBody.Append($"<p><strong>Numéro de demande :</strong> {branchement.NumeroDemande}</p>");
                mailBody.Append($"<p><strong>Date de soumission :</strong> {submissionDate}</p>");
                mailBody.Append($"<p>Elle a été transmise aux services compétents de l'ONAS et est actuellement en attente de traitement.</p>");
                mailBody.Append($"<p>Vous serez informé par e-mail de toute évolution du statut de votre demande.</p>");
                mailBody.Append($"<p><a href='{portalUrl}'>Suivre mon dossier sur le portail</a></p>");
                mailBody.Append($"<hr/>");
                mailBody.Append($"<p style='font-size: 12px; color: #666;'>Office National de l'Assainissement (ONAS)<br/>Adresse : 32, Rue Hédi Nouira, Tunis | Support : {supportEmail}</p>");
                mailBody.Append($"</div>");
            }
            return mailBody.ToString();
        }

        private string RenderMailTemplate(string baseTemplateName, string lang, Dictionary<string, string> placeholders)
        {
            string templateName = $"{baseTemplateName}-{lang}.html";
            string htmlContent = LoadTemplateFile(templateName);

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
                    Path.Combine(Environment.CurrentDirectory, "PortailWebApi", "MailTemplates", fileName),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "MailTemplates", fileName),
                    Path.Combine(Environment.CurrentDirectory, "..", "PortailWebApi", "MailTemplates", fileName)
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
                    catch { }
                }
            }
            catch { }

            return null;
        }

        protected virtual bool SendMail(Message message)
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

        private bool SendGenericNotification(Branchement branchement, string targetEtat, string lang)
        {
            string emailAddress = branchement.Mail ?? branchement.Usr;
            if (string.IsNullOrEmpty(emailAddress) || !emailAddress.Contains("@"))
            {
                Console.WriteLine($"[Email Notification] FAILURE: Invalid or missing recipient email address '{emailAddress}' for NumeroDemande: '{branchement.NumeroDemande}'.");
                return false;
            }

            string supportEmail = _configuration["Email:SupportEmail"] ?? "boc@onas.nat.tn";
            string portalUrl = _configuration["AppBaseUrl"] ?? "http://localhost:4200";

            string statusDate = DateTime.Now.ToString("dd/MM/yyyy HH:mm");

            // Citizen full name
            string citizenName = branchement.Name;
            if (string.IsNullOrEmpty(citizenName))
            {
                citizenName = $"{branchement.FName} {branchement.LName}".Trim();
            }
            if (string.IsNullOrEmpty(citizenName))
            {
                citizenName = branchement.Usr;
            }

            // Decide texts based on target state and language
            string title = "";
            string description = "";
            string badgeLabel = "";
            string badgeStyle = "";

            if (targetEtat == "VALIDEE")
            {
                title = lang == "ar" ? "تم قبول الطلب" : "Demande Validée";
                description = lang == "ar" 
                    ? $"يسعدنا إعلامكم بأنه قد تم قبول طلبكم للربط بشبكة التطهير بنجاح رقم {branchement.NumeroDemande}. ندعوكم لزيارة بوابة المواطن لمتابعة المراحل القادمة لملفكم. نشكركم على ثقتكم." 
                    : $"Nous vous informons que votre demande de branchement au réseau d'assainissement numéro {branchement.NumeroDemande} a été validée avec succès. Nous vous invitons à consulter le portail citoyen pour suivre les prochaines étapes de votre dossier. Merci pour votre confiance.";
                badgeLabel = lang == "ar" ? "مقبول" : "Validée";
                badgeStyle = "background-color: #E6F7ED; color: #1E854A;";
            }
            else if (targetEtat == "COMPLEMENT_DEMANDE")
            {
                title = lang == "ar" ? "مستندات إضافية مطلوبة" : "Documents complémentaires demandés";
                description = lang == "ar" 
                    ? $"يسعدنا إعلامكم أن الإدارة قد طلبت وثائق إضافية لمعالجة طلبكم للربط بشبكة التطهير رقم {branchement.NumeroDemande}. ندعوكم لتسجيل الدخول إلى بوابة المواطن للاطلاع على الوثائق المطلوبة وإيداعها." 
                    : $"Nous vous informons que l'administration a demandé des pièces justificatives complémentaires pour traiter votre demande de branchement numéro {branchement.NumeroDemande}. Nous vous invitons à vous connecter sur le portail citoyen afin de consulter et d'importer les documents demandés.";
                badgeLabel = lang == "ar" ? "مستندات إضافية مطلوبة" : "Complément demandé";
                badgeStyle = "background-color: #FEF3C7; color: #D97706;";
            }
            else if (targetEtat == "REJETEE")
            {
                title = lang == "ar" ? "قرار إداري" : "Décision administrative";
                description = lang == "ar" 
                    ? $"علمًا بدراسة ملفكم، نأسف لإبلاغكم بأنه تعذر قبول طلبكم للربط بشبكة التطهير رقم {branchement.NumeroDemande}. ندعوكم لتسجيل الدخول إلى بوابة المواطن للاطلاع على أسباب الرفض بالتفصيل." 
                    : $"Nous vous informons que suite à l'étude de votre dossier, votre demande de branchement au réseau d'assainissement numéro {branchement.NumeroDemande} n'a pas pu être acceptée. Nous vous invitons à vous connecter sur le portail citoyen pour consulter les motifs détaillés de ce refus.";
                badgeLabel = lang == "ar" ? "مرفوض" : "Rejetée";
                badgeStyle = "background-color: #FEE2E2; color: #DC2626;";
            }

            var placeholders = new Dictionary<string, string>
            {
                { "{{CITIZEN_NAME}}", citizenName },
                { "{{NUMERO_DEMANDE}}", branchement.NumeroDemande ?? string.Empty },
                { "{{DATE_SOUMISSION}}", statusDate },
                { "{{SUPPORT_EMAIL}}", supportEmail },
                { "{{PORTAL_URL}}", portalUrl },
                { "{{CURRENT_YEAR}}", DateTime.Now.Year.ToString() },
                { "{{TITLE}}", title },
                { "{{DESCRIPTION}}", description },
                { "{{STATUS_BADGE}}", badgeLabel },
                { "{{BADGE_STYLE}}", badgeStyle }
            };

            string subject = MailSubjectResolver.GetSubject(targetEtat, lang, branchement.NumeroDemande);
            string baseTemplateName = "branchement-notification-GENERIC";
            string templateName = $"{baseTemplateName}-{lang}.html";

            Console.WriteLine($"[Email Notification] Preparing to send email. Recipient: '{emailAddress}', Type: '{targetEtat}', NumeroDemande: '{branchement.NumeroDemande}'");

            string htmlContent = RenderMailTemplate(baseTemplateName, lang, placeholders);

            if (string.IsNullOrEmpty(htmlContent))
            {
                htmlContent = GenerateGenericFallbackBody(branchement, citizenName, title, description, badgeLabel, badgeStyle, supportEmail, portalUrl, lang);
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
                    Console.WriteLine($"[Email Notification] SUCCESS: Email successfully sent. Recipient: '{emailAddress}', Type: '{targetEtat}', NumeroDemande: '{branchement.NumeroDemande}'");
                    return true;
                }
                else
                {
                    Console.WriteLine($"[Email Notification] FAILURE: SMTP returned success status as false. Recipient: '{emailAddress}', Type: '{targetEtat}', NumeroDemande: '{branchement.NumeroDemande}'");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Email Notification] FAILURE: Exception thrown while sending email: {ex.Message}. Recipient: '{emailAddress}', Type: '{targetEtat}', NumeroDemande: '{branchement.NumeroDemande}'");
                return false;
            }
        }

        private string GenerateGenericFallbackBody(Branchement b, string citizenName, string title, string description, string badgeLabel, string badgeStyle, string supportEmail, string portalUrl, string lang)
        {
            bool isRtl = lang == "ar";
            string direction = isRtl ? "rtl" : "ltr";
            string textAlign = isRtl ? "right" : "left";

            return $@"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>{title}</title>
</head>
<body style=""margin: 0; padding: 0; background-color: #F5F7FA; font-family: 'Segoe UI', Arial, sans-serif; -webkit-font-smoothing: antialiased;"">
    <table border=""0"" cellpadding=""0"" cellspacing=""0"" width=""100%"" bgcolor=""#F5F7FA"" style=""background-color: #F5F7FA; padding: 40px 0;"">
        <tr>
            <td align=""center"">
                <table border=""0"" cellpadding=""0"" cellspacing=""0"" width=""100%"" style=""max-width: 600px; background-color: #ffffff; border-radius: 24px; overflow: hidden; border: 1px solid #DDE7F0; box-shadow: 0 10px 15px -3px rgba(9, 84, 158, 0.05);"">
                    <!-- Header Banner -->
                    <tr>
                        <td align=""center"" style=""padding: 20px 40px 40px 40px; background: linear-gradient(135deg, #09549E 0%, #226A7B 100% ); color: #ffffff;"">
                            <table border=""0"" cellpadding=""0"" cellspacing=""0"" width=""100%"">
                                <tr>
                                    <td align=""center"" style=""padding-top: 32px; padding-bottom: 20px;"">
                                        <img src=""{portalUrl}/assets/images/onas-logo.png"" alt=""ONAS"" width=""270"" style=""display:block;margin:0 auto 24px auto;border:0;outline:none;"" />
                                    </td>
                                </tr>
                                <tr>
                                    <td align=""center"" style=""font-size: 24px; font-weight: 700; letter-spacing: 1px; text-transform: uppercase; line-height: 1.2;"">
                                        PORTAIL CITOYEN ONAS
                                    </td>
                                </tr>
                                <tr>
                                    <td align=""center"" style=""font-size: 13px; font-weight: 400; opacity: 0.9; padding-top: 8px; text-transform: uppercase; letter-spacing: 1px;"">
                                        OFFICE NATIONAL DE L'ASSAINISSEMENT
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>

                    <!-- Body Card Content -->
                    <tr>
                        <td style=""padding: 40px 45px; color: #334155; text-align: {textAlign};"" dir=""{direction}"">
                            <table border=""0"" cellpadding=""0"" cellspacing=""0"" width=""100%"">
                                <tr>
                                    <td style=""font-size: 22px; font-weight: 800; color: #09549E; padding-bottom: 25px; text-align: center; letter-spacing: -0.5px;"">
                                        {title}
                                    </td>
                                </tr>
                                <tr>
                                    <td style=""font-size: 16px; line-height: 1.6; padding-bottom: 15px; font-weight: 600; color: #09549E; text-align: {textAlign};"">
                                        {(isRtl ? "مرحباً" : "Bonjour")} {citizenName},
                                    </td>
                                </tr>
                                <tr>
                                    <td style=""font-size: 15px; line-height: 1.6; padding-bottom: 25px; color: #475569; text-align: {textAlign};"">
                                        {description}
                                    </td>
                                </tr>
                                <tr>
                                    <td style=""padding-bottom: 25px;"">
                                        <table border=""0"" cellpadding=""0"" cellspacing=""0"" width=""100%"" style=""background-color: #F8FAFC; border-radius: 12px; border: 1px solid #E2E8F0; padding: 20px;"">
                                            <tr>
                                                <td style=""font-size: 14px; color: #475569; padding-bottom: 8px; text-align: {textAlign};"">
                                                    <strong>{(isRtl ? "رقم الطلب :" : "Numéro de demande :")}</strong> {b.NumeroDemande}
                                                </td>
                                            </tr>
                                            <tr>
                                                <td style=""font-size: 14px; color: #475569; padding-bottom: 8px; text-align: {textAlign};"">
                                                    <strong>{(isRtl ? "تاريخ التحديث :" : "Date de mise à jour :")}</strong> {DateTime.Now.ToString("dd/MM/yyyy HH:mm")}
                                                </td>
                                            </tr>
                                            <tr>
                                                <td style=""font-size: 14px; color: #475569; text-align: {textAlign};"">
                                                    <strong>{(isRtl ? "الحالة :" : "Statut :")}</strong> <span style=""display: inline-block; padding: 3px 8px; border-radius: 6px; font-weight: 700; font-size: 12px; text-transform: uppercase; {badgeStyle}"">{badgeLabel}</span>
                                                </td>
                                            </tr>
                                        </table>
                                    </td>
                                </tr>
                                <tr>
                                    <td align=""center"" style=""padding-bottom: 10px;"">
                                        <table border=""0"" cellpadding=""0"" cellspacing=""0"" style=""margin: 0 auto;"">
                                            <tr>
                                                <td align=""center"" bgcolor=""#09549E"" style=""border-radius: 12px;"">
                                                    <a href=""{portalUrl}"" target=""_blank"" style=""font-size: 15px; font-family: 'Segoe UI', Arial, sans-serif; color: #ffffff; text-decoration: none; border-radius: 12px; padding: 12px 30px; border: 1px solid #09549E; display: inline-block; font-weight: bold;"">
                                                        {(isRtl ? "الدخول إلى البوابة" : "Accéder au portail")}
                                                    </a>
                                                </td>
                                            </tr>
                                        </table>
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>

                    <!-- Footer Section -->
                    <tr>
                        <td style=""padding: 35px 45px; background-color: #F8FAFC; border-top: 1px solid #DDE7F0; color: #64748b; font-size: 13px; line-height: 1.6; border-bottom-left-radius: 24px; border-bottom-right-radius: 24px;"">
                            <table border=""0"" cellpadding=""0"" cellspacing=""0"" width=""100%"" style=""text-align: {textAlign};"" dir=""{direction}"">
                                <tr>
                                    <td style=""font-weight: 700; color: #09549E; padding-bottom: 8px; font-size: 14px; text-align: {textAlign};"">
                                        {(isRtl ? "الديوان الوطني للتطهير (ONAS)" : "Office National de l'Assainissement (ONAS)")}
                                    </td>
                                </tr>
                                <tr>
                                    <td style=""color: #475569; padding-bottom: 4px; text-align: {textAlign};"">
                                        <span style=""color: #09549E; font-size: 14px; margin-right: 6px;"">📍</span>
                                        {(isRtl ? "العنوان : 32، نهج الهادي نويرة، تونس" : "Adresse : 32, Rue Hédi Nouira, Tunis")}
                                    </td>
                                </tr>
                                <tr>
                                    <td style=""color: #475569; padding-bottom: 4px; text-align: {textAlign};"">
                                        <span style=""color: #09549E; font-size: 14px; margin-right: 6px;"">📞</span> 
                                        {(isRtl ? "الهاتف : (+216) 71 346 100 | الفاكس : (+216) 71 350 411" : "Tél : (+216) 71 346 100 | Fax : (+216) 71 350 411")}
                                    </td>
                                </tr>
                                <tr>
                                    <td style=""color: #475569; text-align: {textAlign};"">
                                        <span style=""color: #09549E; font-size: 14px; margin-right: 6px;"">✉️</span>
                                        Email Support : <a href=""mailto:{supportEmail}"" style=""color: #09549E; text-decoration: none; font-weight: 600;"">{supportEmail}</a>
                                    </td>
                                </tr>
                                <tr>
                                    <td style=""padding-top: 25px; font-size: 11px; color: #94a3b8; text-align: center; border-top: 1px solid #E2E8F0; margin-top: 15px;"">
                                        &copy; {DateTime.Now.Year} ONAS. {(isRtl ? "جميع الحقوق محفوظة." : "Tous droits réservés.")}
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>
                </table>
            </td>
        </tr>
    </table>
</body>
</html>";
        }

        private Notification CreatePortalNotificationInternal(Branchement branchement, string targetEtat)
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
                Console.WriteLine($"[Portal Notification] Duplicate prevented in citoyen backend for EventType: {eventToCheck}, DemandeId: {branchement.Id}");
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

        public async Task<Notification> CreatePortalNotificationAsync(Branchement branchement, string targetEtat, string lang = "fr", bool emailSent = false)
        {
            var notif = CreatePortalNotificationInternal(branchement, targetEtat);
            if (notif != null)
            {
                notif.EmailSent = emailSent;
                await _repository.notifications.ReplaceOneAsync(x => x.Id == notif.Id, notif);
            }
            return notif;
        }

        public static bool IsValidEmailAddress(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            try
            {
                var addr = new System.Net.Mail.MailAddress(email.Trim());
                return addr.Address == email.Trim();
            }
            catch
            {
                return false;
            }
        }

        private bool IsValidEmail(string email) => IsValidEmailAddress(email);

        public static string ResolvePaymentConfirmationRecipient(Branchement demand, ObjetMetier.PaiementDevis.PaymentTransaction transaction = null)
        {
            if (demand == null) return null;

            // Authoritative business rule: Branchement.Usr is the citizen login and authoritative email.
            // Valid Usr must ALWAYS take precedence over Branchement.Mail, UserLogin, or SMTP config.
            if (IsValidEmailAddress(demand.Usr))
            {
                return demand.Usr.Trim();
            }

            // Fallback 1: Branchement.Mail (only if Usr is null, empty or not a valid email address)
            if (IsValidEmailAddress(demand.Mail))
            {
                Console.WriteLine($"[Email Notification] Notice: Branchement.Usr ('{demand.Usr}') is not a valid email for demand '{demand.NumeroDemande}'. Falling back to Branchement.Mail ('{demand.Mail}').");
                return demand.Mail.Trim();
            }

            // Fallback 2: PaymentTransaction.UserLogin (only if both Usr and Mail are invalid/missing)
            if (transaction != null && IsValidEmailAddress(transaction.UserLogin))
            {
                Console.WriteLine($"[Email Notification] Notice: Branchement.Usr and Mail are not valid emails for demand '{demand.NumeroDemande}'. Falling back to transaction.UserLogin ('{transaction.UserLogin}').");
                return transaction.UserLogin.Trim();
            }

            return null;
        }

        public async Task<bool> SendPaymentConfirmationEmailAsync(
            Branchement demand,
            ObjetMetier.PaiementDevis.PaymentTransaction transaction,
            Notification portalNotification,
            string lang = null)
        {
            if (demand == null || transaction == null || portalNotification == null)
            {
                Console.WriteLine("[Email Notification] SendPaymentConfirmationEmailAsync aborted: demand, transaction, or portalNotification is null.");
                return false;
            }

            // 1. Idempotency check: if the portalNotification already has EmailSent == true, skip
            if (portalNotification.EmailSent)
            {
                Console.WriteLine($"[Email Notification] Idempotency: Payment confirmation email already sent for notification '{portalNotification.Id}'. Skipping.");
                return true;
            }

            // Also check if another notification for this demand & transaction already had EmailSent == true
            try
            {
                var existingSent = await _repository.notifications
                    .Find(n => n.SourceType == "PORTAIL"
                            && n.DemandeId == demand.IdString
                            && n.EventType == "PAYMENT_SUCCEEDED"
                            && n.EmailSent == true
                            && n.Id != portalNotification.Id
                            && (n.ActionTargetId == (transaction.IdString ?? demand.IdString) || n.NumeroDemande == demand.NumeroDemande))
                    .FirstOrDefaultAsync();

                if (existingSent != null)
                {
                    Console.WriteLine($"[Email Notification] Idempotency: Payment confirmation email already recorded as sent for demand '{demand.NumeroDemande}'. Skipping.");
                    portalNotification.EmailSent = true;
                    await _repository.notifications.ReplaceOneAsync(x => x.Id == portalNotification.Id, portalNotification);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Email Notification] Warning checking existing sent notification: {ex.Message}");
            }

            // 2. Language resolution
            if (string.IsNullOrEmpty(lang))
            {
                lang = CultureContext.CurrentLanguage;
            }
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

            // 3. Email recipient resolution & validation
            // Authoritative business rule: Branchement.Usr is the citizen login and authoritative email.
            // Valid Usr must ALWAYS take precedence over Branchement.Mail, UserLogin, or SMTP config.
            string emailAddress = ResolvePaymentConfirmationRecipient(demand, transaction);

            if (string.IsNullOrEmpty(emailAddress))
            {
                Console.WriteLine($"[Email Notification] WARNING: Invalid or missing recipient email address. Usr: '{demand.Usr}', Mail: '{demand.Mail}', UserLogin: '{transaction.UserLogin}' for NumeroDemande: '{demand.NumeroDemande}'. EmailSent remains false.");
                return false;
            }

            // 4. Resolve human-readable quote reference
            string quoteRef = transaction.QuoteId;
            try
            {
                var devis = await _repository.devis
                    .Find(d => (d.SicDevisId == transaction.QuoteId || d.IdString == transaction.QuoteId)
                            && (d.ReferenceDemande == demand.NumeroDemande || d.BranchementId == demand.Id))
                    .FirstOrDefaultAsync();
                if (devis != null && !string.IsNullOrWhiteSpace(devis.ReferenceDevis))
                {
                    quoteRef = devis.ReferenceDevis.Trim();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Email Notification] Warning resolving ReferenceDevis: {ex.Message}");
            }

            // 5. Citizen name
            string citizenName = demand.Name;
            if (string.IsNullOrEmpty(citizenName))
            {
                citizenName = $"{demand.FName} {demand.LName}".Trim();
            }
            if (string.IsNullOrEmpty(citizenName))
            {
                citizenName = demand.Usr ?? transaction.UserLogin;
            }

            // 6. Payment method label
            string paymentMethodLabel;
            if (lang == "ar")
            {
                paymentMethodLabel = transaction.PaymentMethod switch
                {
                    ObjetMetier.PaiementDevis.PaymentMethod.CcpTransfer => "تحويل بريدي",
                    ObjetMetier.PaiementDevis.PaymentMethod.BankTransfer => "تحويل بنكي",
                    ObjetMetier.PaiementDevis.PaymentMethod.WebClickToPay => "دفع إلكتروني",
                    _ => "دفع إلكتروني"
                };
            }
            else
            {
                paymentMethodLabel = transaction.PaymentMethod switch
                {
                    ObjetMetier.PaiementDevis.PaymentMethod.CcpTransfer => "Virement CCP",
                    ObjetMetier.PaiementDevis.PaymentMethod.BankTransfer => "Virement bancaire",
                    ObjetMetier.PaiementDevis.PaymentMethod.WebClickToPay => "Paiement en ligne",
                    _ => "Paiement en ligne"
                };
            }

            // 7. Quote type label
            string quoteTypeLabel;
            if (lang == "ar")
            {
                quoteTypeLabel = transaction.QuoteType == ObjetMetier.PaiementDevis.QuoteType.TechnicalSupport
                    ? "مساعدة فنية"
                    : "أشغال كاملة";
            }
            else
            {
                quoteTypeLabel = transaction.QuoteType == ObjetMetier.PaiementDevis.QuoteType.TechnicalSupport
                    ? "Assistance technique"
                    : "Travaux complets";
            }

            // 8. Amount and date formatting
            string formattedAmount = $"{transaction.QuoteAmount:N3} {(string.IsNullOrWhiteSpace(transaction.Currency) ? "DT" : transaction.Currency)}";
            string paymentDate = (transaction.PaymentDate ?? transaction.CompletedAtUtc ?? DateTime.UtcNow).ToString("dd/MM/yyyy HH:mm");
            string supportEmail = _configuration["Email:SupportEmail"] ?? "boc@onas.nat.tn";
            string portalUrl = _configuration["AppBaseUrl"] ?? "http://localhost:4200";

            // 9. Subject
            string subject = MailSubjectResolver.GetSubject("PAYMENT_CONFIRMATION", lang, demand.NumeroDemande);

            // 10. Construct placeholders
            var placeholders = new Dictionary<string, string>
            {
                { "{{CITIZEN_NAME}}", citizenName },
                { "{{NUMERO_DEMANDE}}", demand.NumeroDemande ?? string.Empty },
                { "{{QUOTE_REFERENCE}}", quoteRef ?? string.Empty },
                { "{{QUOTE_TYPE}}", quoteTypeLabel },
                { "{{QUOTE_AMOUNT}}", formattedAmount },
                { "{{PAYMENT_METHOD}}", paymentMethodLabel },
                { "{{PAYMENT_DATE}}", paymentDate },
                { "{{SUPPORT_EMAIL}}", supportEmail },
                { "{{PORTAL_URL}}", portalUrl },
                { "{{CURRENT_YEAR}}", DateTime.Now.Year.ToString() }
            };

            // 11. Render template with in-code fallback
            string baseTemplateName = "devis-payment-confirmation";
            string htmlContent = RenderMailTemplate(baseTemplateName, lang, placeholders);
            if (string.IsNullOrEmpty(htmlContent))
            {
                Console.WriteLine($"[Email Notification] Warning: Template file '{baseTemplateName}-{lang}.html' not found. Falling back to in-code template.");
                htmlContent = GeneratePaymentConfirmationFallbackBody(demand, citizenName, quoteRef, quoteTypeLabel, formattedAmount, paymentMethodLabel, paymentDate, supportEmail, portalUrl, lang);
            }

            // 12. Send email & update notification EmailSent atomically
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
                    Console.WriteLine($"[Email Notification] SUCCESS: Payment confirmation email sent. Recipient: '{emailAddress}', NumeroDemande: '{demand.NumeroDemande}', QuoteRef: '{quoteRef}'");
                    portalNotification.EmailSent = true;
                    await _repository.notifications.ReplaceOneAsync(x => x.Id == portalNotification.Id, portalNotification);
                    return true;
                }
                else
                {
                    Console.WriteLine($"[Email Notification] FAILURE: SMTP returned false for recipient '{emailAddress}', NumeroDemande: '{demand.NumeroDemande}'.");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Email Notification] FAILURE: Exception thrown while sending payment confirmation email: {ex.Message}. Recipient: '{emailAddress}', NumeroDemande: '{demand.NumeroDemande}'. Payment status is NOT affected.");
                return false;
            }
        }

        private string GeneratePaymentConfirmationFallbackBody(
            Branchement demand,
            string citizenName,
            string quoteRef,
            string quoteType,
            string amount,
            string paymentMethod,
            string paymentDate,
            string supportEmail,
            string portalUrl,
            string lang)
        {
            bool isRtl = lang == "ar";
            string direction = isRtl ? "rtl" : "ltr";
            string textAlign = isRtl ? "right" : "left";
            string title = isRtl ? "تأكيد خلاص تقدير المصاريف" : "Confirmation de paiement de devis";
            string intro = isRtl
                ? $"يسعدنا إعلامكم بتسجيل وتأكيد خلاص تقدير المصاريف المتعلق بطلب الربط بشبكة التطهير رقم <strong>{demand.NumeroDemande}</strong> عبر بوابة المواطن للديوان الوطني للتطهير."
                : $"Nous vous confirmons l'enregistrement du paiement de votre devis relatif à la demande de branchement au réseau d'assainissement numéro <strong>{demand.NumeroDemande}</strong> sur le Portail Citoyen de l'ONAS.";
            string disclaimer = isRtl
                ? "<strong>إشعار إداري :</strong> تم تسجيل وتأكيد هذا الخلاص عبر بوابة المواطن للديوان الوطني للتطهير، وستتم معالجته إدارياً من قبل المصالح المختصة للديوان."
                : "<strong>Information administrative :</strong> Ce paiement a été enregistré et confirmé sur le Portail Citoyen de l'ONAS. Il fera l'objet du traitement administratif prévu par les services compétents de l'Office.";

            return $@"<!DOCTYPE html>
<html {(isRtl ? "dir='rtl' lang='ar'" : "")}>
<head><meta charset='utf-8'><title>{title}</title></head>
<body style=""margin: 0; padding: 0; background-color: #F5F7FA; font-family: 'Segoe UI', Arial, sans-serif; -webkit-font-smoothing: antialiased; text-align: {textAlign};"">
    <table border='0' cellpadding='0' cellspacing='0' width='100%' bgcolor='#F5F7FA' style='padding: 40px 0;'>
        <tr><td align='center'>
            <table border='0' cellpadding='0' cellspacing='0' width='100%' style='max-width: 600px; background-color: #ffffff; border-radius: 24px; overflow: hidden; border: 1px solid #DDE7F0;'>
                <tr>
                    <td align='center' style='padding: 20px 40px 40px 40px; background: linear-gradient(135deg, #09549E 0%, #226A7B 100% ); color: #ffffff;'>
                        <div style='font-size: 24px; font-weight: 700;'>{(isRtl ? "بوابة المواطن للديوان الوطني للتطهير" : "PORTAIL CITOYEN ONAS")}</div>
                        <div style='font-size: 13px; opacity: 0.9; padding-top: 8px;'>{(isRtl ? "الديوان الوطني للتطهير" : "OFFICE NATIONAL DE L'ASSAINISSEMENT")}</div>
                    </td>
                </tr>
                <tr>
                    <td style='padding: 40px 45px; color: #334155; text-align: {textAlign};' dir='{direction}'>
                        <h2 style='font-size: 22px; font-weight: 800; color: #09549E; text-align: center;'>{title}</h2>
                        <p style='font-size: 16px; font-weight: 600; color: #09549E;'>{(isRtl ? "مرحباً" : "Bonjour")} {citizenName},</p>
                        <p style='font-size: 15px; line-height: 1.6; color: #475569;'>{intro}</p>
                        <table border='0' cellpadding='0' cellspacing='0' width='100%' style='background-color: #F8FAFC; border-radius: 12px; border: 1px solid #E2E8F0; padding: 20px;'>
                            <tr><td style='padding-bottom: 8px; font-size: 14px; text-align: {textAlign};'><strong>{(isRtl ? "رقم الطلب :" : "Numéro de demande :")}</strong> {demand.NumeroDemande}</td></tr>
                            <tr><td style='padding-bottom: 8px; font-size: 14px; text-align: {textAlign};'><strong>{(isRtl ? "مرجع تقدير المصاريف :" : "Référence devis :")}</strong> {quoteRef}</td></tr>
                            <tr><td style='padding-bottom: 8px; font-size: 14px; text-align: {textAlign};'><strong>{(isRtl ? "نوع تقدير المصاريف :" : "Type de devis :")}</strong> {quoteType}</td></tr>
                            <tr><td style='padding-bottom: 8px; font-size: 14px; text-align: {textAlign};'><strong>{(isRtl ? "المبلغ المدفوع :" : "Montant réglé :")}</strong> <span style='font-weight: 700; color: #09549E;'>{amount}</span></td></tr>
                            <tr><td style='padding-bottom: 8px; font-size: 14px; text-align: {textAlign};'><strong>{(isRtl ? "طريقة الدفع :" : "Mode de paiement :")}</strong> {paymentMethod}</td></tr>
                            <tr><td style='padding-bottom: 8px; font-size: 14px; text-align: {textAlign};'><strong>{(isRtl ? "تاريخ الدفع :" : "Date de paiement :")}</strong> {paymentDate}</td></tr>
                            <tr><td style='font-size: 14px; text-align: {textAlign};'><strong>{(isRtl ? "حالة الدفع :" : "Statut du paiement :")}</strong> <span style='display: inline-block; padding: 3px 8px; background-color: #E6F7ED; color: #1E854A; border-radius: 6px; font-weight: 700; font-size: 12px;'>{(isRtl ? "تم التأكيد" : "CONFIRMÉ")}</span></td></tr>
                        </table>
                        <div style='margin-top: 20px; padding: 15px; background-color: #F1F5F9; border-{(isRtl ? "right" : "left")}: 4px solid #09549E; border-radius: 6px; font-size: 13px; color: #475569; line-height: 1.5;'>
                            {disclaimer}
                        </div>
                        <div style='text-align: center; margin-top: 30px;'>
                            <a href='{portalUrl}' style='display: inline-block; padding: 12px 30px; background-color: #09549E; color: #ffffff; text-decoration: none; border-radius: 12px; font-weight: bold;'>{(isRtl ? "الدخول إلى فضاء المواطن" : "Accéder à mon espace citoyen")}</a>
                        </div>
                    </td>
                </tr>
                <tr>
                    <td style='padding: 30px 45px; background-color: #F8FAFC; border-top: 1px solid #DDE7F0; font-size: 13px; color: #64748b; text-align: {textAlign};' dir='{direction}'>
                        <div style='font-weight: 700; color: #09549E;'>{(isRtl ? "الديوان الوطني للتطهير (ONAS)" : "Office National de l'Assainissement (ONAS)")}</div>
                        <div>Email Support : {supportEmail}</div>
                    </td>
                </tr>
            </table>
        </td></tr>
    </table>
</body>
</html>";
        }
    }
}
