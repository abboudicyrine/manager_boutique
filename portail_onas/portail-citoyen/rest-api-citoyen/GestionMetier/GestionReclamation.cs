using System;
using System.Collections.Generic;
using System.IO;
using GestionMetierGmf;
using IGestionMetier;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ObjetMetier;

using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace GestionMetier
{
    public class GestionReclamation : IGestionReclamation
    {
        private readonly MongoRepository _repository = null;

        private IGestionAbonnement _gestionAbonnement;
        private IConfiguration _configuration;
        private IGestionTypesPrestation _gestionTypesPrestation;

        public GestionReclamation(MongoRepository repository)
        {
            _repository = repository;

        }
        public GestionReclamation(IOptions<Settings> settings)
        {
            _repository = new MongoRepository(settings);
        }
        public void Create(Reclamation reclamation)
        {
            _repository.reclamations.InsertOne(reclamation);

            var placeholders = new Dictionary<string, string>
            {
                { "{{USER_LOGIN}}", reclamation.Usr },
                { "{{SUPPORT_EMAIL}}", "boc@onas.nat.tn" },
                { "{{CURRENT_YEAR}}", DateTime.Now.Year.ToString() }
            };

            string htmlContent = RenderMailTemplate("reclamation-success.html", placeholders);

            if (string.IsNullOrEmpty(htmlContent))
            {
                StringBuilder mailBody = new StringBuilder();
                mailBody.Append("Votre réclamation a été créée avec succès. <br><br>");
                mailBody.Append("<br><br>Adresse : 32, Rue Hédi Nouira, Tunis | Tél : (+216) 71 346 100 | Email : boc@onas.nat.tn");
                htmlContent = mailBody.ToString();
            }

            Message message = new Message();
            message.MailFor = reclamation.Usr;
            message.Objet = MailSubjectResolver.GetSubject("RECLAMATION", CultureContext.CurrentLanguage);
            message.Corps = htmlContent;
            SendMail(message);
        }

        private string RenderMailTemplate(string templateName, Dictionary<string, string> placeholders)
        {
            try
            {
                string baseTemplateName = templateName;
                if (baseTemplateName.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
                {
                    baseTemplateName = baseTemplateName.Substring(0, baseTemplateName.Length - 5);
                }

                string lang = CultureContext.CurrentLanguage;
                if (string.IsNullOrEmpty(lang) || (lang != "fr" && lang != "ar"))
                {
                    lang = "fr";
                }

                string localizedTemplateName = $"{baseTemplateName}-{lang}.html";

                string[] searchPaths = new string[]
                {
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "MailTemplates", localizedTemplateName),
                    Path.Combine(Environment.CurrentDirectory, "MailTemplates", localizedTemplateName),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "MailTemplates", localizedTemplateName),
                    Path.Combine(Environment.CurrentDirectory, "PortailWebApi", "MailTemplates", localizedTemplateName),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "MailTemplates", localizedTemplateName),
                    Path.Combine(Environment.CurrentDirectory, "..", "PortailWebApi", "MailTemplates", localizedTemplateName)
                };

                string htmlContent = null;
                foreach (var path in searchPaths)
                {
                    try
                    {
                        if (File.Exists(path))
                        {
                            htmlContent = File.ReadAllText(path);
                            break;
                        }
                    }
                    catch {}
                }

                if (!string.IsNullOrEmpty(htmlContent))
                {
                    foreach (var kvp in placeholders)
                    {
                        htmlContent = htmlContent.Replace(kvp.Key, kvp.Value);
                    }
                    return htmlContent;
                }
            }
            catch {}

            return null;
        }

        private bool SendMail(Message message)
        {
            try
            {
                _configuration = new ConfigurationBuilder()
                    .SetBasePath(Environment.CurrentDirectory)
                    .AddJsonFile("appsettings.json")
                    .Build();
                using (var client = new SmtpClient())
                {
                    var credential = new NetworkCredential
                    {
                        UserName = _configuration["Email:User"],
                        Password = _configuration["Email:Password"],
                    };
                    if (!String.IsNullOrEmpty(credential.UserName))
                    {
                        client.Credentials = credential;
                    }
                    if (!String.IsNullOrEmpty(_configuration["Email:WithSSL"]))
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
                        //client.Send (emailMessage);
                        client.Send(emailMessage);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        public List<Reclamation> ListByUser(string user)
        {
            var filter = Builders<Reclamation>.Filter.Eq("Usr", user) &
                Builders<Reclamation>.Filter.Eq("Etat", "0");
            return _repository.reclamations.Find(filter).ToList();
        }

        public int CountByUser(string user)
        {
            var filter = Builders<Reclamation>.Filter.Eq("Usr", user) &
                Builders<Reclamation>.Filter.Eq("Etat", "0");
            return _repository.reclamations.Find(filter).ToList().Count;
        }

        public List<Reclamation> ListByPdlAndUser(string idPdl, string user)
        {
            var filter = Builders<Reclamation>.Filter.Eq("Usr", user) &
                Builders<Reclamation>.Filter.Eq("IdPdl", idPdl) &
                Builders<Reclamation>.Filter.Eq("Etat", "0");
            return _repository.reclamations.Find(filter).ToList();
        }

        public void RecupLastMrdBySpt(SimulationFacture simulationFacture)
        {
            GestionGmfPrestation gestionGmfPrestation = new GestionGmfPrestation();
            gestionGmfPrestation.RecupLastMrdBySpt(simulationFacture);
        }

        public void SimulationFacture(SimulationFacture simulationFacture)
        {
            GestionGmfPrestation gestionGmfPrestation = new GestionGmfPrestation();
            gestionGmfPrestation.SimulationFacture(simulationFacture);
        }

        public bool PrepareReclamation(Reclamation reclamation)
        {
            _gestionTypesPrestation = new GestionTypesPrestation(_repository);
            TypesPrestation typesPrestation = _gestionTypesPrestation.GetByIdBase(reclamation.IdTypPrt);
            if (typesPrestation == null)
            {
                return false;
            }
            reclamation.Type = typesPrestation.LibTypPrt;
            reclamation.Datecreation = DateTime.Now.ToString();
            reclamation.Etat = "0";
            return true;
        }
    }
}