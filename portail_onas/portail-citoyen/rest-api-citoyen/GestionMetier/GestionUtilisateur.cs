using ObjetMetier.Notifications;
using IGestionMetier.Notifications;
using IGestionMetier.Synchronisation;
using GestionMetier.Synchronisation;
using GestionMetier.Notifications;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using GMF.GestionMetierGmf;
using GMF.GestionMetierGmf.Notifications;
using IGestionMetier;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;

namespace GestionMetier
{
    public class GestionUtilisateur : IGestionUtilisateur
    {
        private readonly MongoRepository _repository = null;
        IGestionAbonnement _gestionAbonnement;
        IGestionFacture _gestionFacture;
        IGestionHistoReclamation _gestionHistoReclamation;
        IGestionNotification _gestionNotification;
        IGestionHistoRoleClient _gestionHistoRoleClient;
        IGestionPointsDeComptage _gestionPointsDeComptage;
        IGestionReleve _gestionReleve;
        IGestionSynchronisation _gestionSychronisation;
        GestionGmfNotification _gestionGmfNotification;
        GestionGmfHistoReclamation _gestionGmfHistoReclamation;
        private IConfiguration _configuration;
        public GestionUtilisateur(MongoRepository repository)
        {
            _repository = repository;
        }

        public GestionUtilisateur(IOptions<Settings> settings)
        {
            _repository = new MongoRepository(settings);
        }

        public Utilisateur Authentification(string login, string mdp)
        {
            //_gestionFacture = new GestionFacture(_repository);
            //_gestionHistoReclamation = new GestionHistoReclamation(_repository);
            //_gestionHistoRoleClient = new GestionHistoRoleClient(_repository);
            Utilisateur utilisateur = _repository.utilisateurs.Find(new BsonDocument { { "Login", login }, { "Mdp", mdp }, }).FirstOrDefault();
            /*if (utilisateur != null)
            {
                RecupererInformationsUtilisateur(utilisateur);
            }*/
            return utilisateur;
        }

        public void CreateMany(List<Utilisateur> ListUtilisateur)
        {
            if (ListUtilisateur.Count > 0)
                _repository.utilisateurs.InsertMany(ListUtilisateur);
        }

        public void DeleteAll()
        {
            var filter = new FilterDefinitionBuilder<Utilisateur>().Empty;
            _repository.utilisateurs.DeleteMany(filter);
        }

        public Utilisateur GetByLogin(Utilisateur utilisateur)
        {
            GestionGmfUtilisateur gestionGmfUtilisateur = new GestionGmfUtilisateur();
            if (gestionGmfUtilisateur.ExistUser(utilisateur))
                return utilisateur;
            var filter = Builders<Utilisateur>.Filter.Eq("Login", utilisateur.Login);
            return _repository.utilisateurs.Find(filter).FirstOrDefault();
        }

        public Utilisateur GetByCodeOnas(Utilisateur utilisateur)
        {
            GestionGmfUtilisateur gestionGmfUtilisateur = new GestionGmfUtilisateur();
            if (gestionGmfUtilisateur.ExistCodeOnas(utilisateur))
                return utilisateur;
            var filter = Builders<Utilisateur>.Filter.Eq("CodeOnas", utilisateur.CodeOnas.Trim());
            return _repository.utilisateurs.Find(filter).FirstOrDefault();
        }

        public Utilisateur GetByLoginFromLocalDb(Utilisateur utilisateur)
        {
            var filter = Builders<Utilisateur>.Filter.Eq("Login", utilisateur.Login);
            return _repository.utilisateurs.Find(filter).FirstOrDefault();
        }

        public void Create(Utilisateur utilisateur)
        {
            GestionGmfUtilisateur gestionGmfUtilisateur = null;
            try
            {
                _configuration = new ConfigurationBuilder()
                    .SetBasePath(Environment.CurrentDirectory)
                    .AddJsonFile("appsettings.json")
                    .Build();
                gestionGmfUtilisateur = new GestionGmfUtilisateur();
                gestionGmfUtilisateur.AddUserUnitaire(utilisateur);
                utilisateur.IdBase = gestionGmfUtilisateur.GetIdBaseByLogin(utilisateur.Login.ToLower()).ToString();
                if (!string.IsNullOrEmpty(utilisateur.IdBase) && utilisateur.IdBase != "-1")
                {
                    _repository.utilisateurs.InsertOne(utilisateur);
                    if (utilisateur.Id == MongoDB.Bson.ObjectId.Empty)
                    {
                        var insertedUser = GetByLoginFromLocalDb(utilisateur);
                        if (insertedUser != null)
                        {
                            utilisateur.Id = insertedUser.Id;
                        }
                    }
                    utilisateur.IdString = utilisateur.Id.ToString();
                    SendMailValidationCompte(utilisateur);
                    gestionGmfUtilisateur.AffectPdlOnasToUser(utilisateur);
                    _gestionSychronisation = new GestionSynchronisation(_repository);
                    try
                    {
                        _gestionSychronisation.PremiereSynchronisationByUser(utilisateur.Login.Trim().ToLower());
                    }
                    catch (System.Exception) { }
                }
                else
                {
                    throw new Exception("Erreur lors de la création du compte, veuillez rééssayer ultérieurement");
                }
            }
            catch (Exception ex)
            {
                if (gestionGmfUtilisateur != null)
                    gestionGmfUtilisateur.DeleteUserUnitaire(utilisateur);
                _repository.utilisateurs.DeleteMany(u => u.Login == utilisateur.Login);
                throw ex;
            }
        }

        public Utilisateur GetById(string id)
        {
            var filter = Builders<Utilisateur>.Filter.Eq("_id", ObjectId.Parse(id));
            return _repository.utilisateurs.Find(filter).FirstOrDefault();
        }

        public bool Validate(string id)
        {
            var filter = Builders<Utilisateur>.Filter.Eq("_id", ObjectId.Parse(id));
            var inv = _repository.utilisateurs.Find(filter).FirstOrDefaultAsync();
            if (inv.Result == null)
                return false;
            var update = Builders<Utilisateur>.Update
                .Set(x => x.Statut, "1")
                .Set(x => x.DateValidation, DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToShortTimeString());
            _repository.utilisateurs.UpdateOne(filter, update);
            return true;
        }

        public Utilisateur AddContrat(HistoRoleClient histoRoleClient)
        {
            histoRoleClient.Usr = histoRoleClient.Usr.ToLower();
            Utilisateur utilisateur = GetByLoginFromLocalDb(new Utilisateur { Login = histoRoleClient.Usr });
            if (utilisateur == null || (utilisateur != null && !utilisateur.Statut.Equals("1")))
            {
                throw new Exception("Compte non trouvé ou non valide");
            }

            _gestionAbonnement = new GestionAbonnement(_repository);
            if (histoRoleClient.TypeReference.Equals("0"))
            {
                if (_gestionAbonnement.ExistByReferenceAndUser(histoRoleClient.Contrat, histoRoleClient.Usr))
                {
                    throw new Exception("Contrat déjà affecté au compte actuel");
                }
            }


            GestionGmfAbonnement gestionGmfAbonnement = new GestionGmfAbonnement();
            Abonnement abn = gestionGmfAbonnement.ExistContrat(histoRoleClient);
            if (abn == null)
            {
                throw new Exception("Numéro du client/contrat saisi est erronné");
            }

            try
            {
                GestionGmfUtilisateur gestionGmfUtilisateur = new GestionGmfUtilisateur();
                gestionGmfUtilisateur.AffectContratToUser(utilisateur.IdBase, abn);
                abn.Usr = utilisateur.Login;
                _gestionSychronisation = new GestionSynchronisation(_repository);
                if (histoRoleClient.TypeReference.Equals("0"))
                {
                    _gestionSychronisation.SynchroniserByUserAndContrat(abn);
                }
                else if (histoRoleClient.TypeReference.Equals("1"))
                {
                    _gestionSychronisation.PremiereSynchronisationByUser(utilisateur.Login.ToLower());
                }
                _gestionFacture = new GestionFacture(_repository);
                _gestionHistoReclamation = new GestionHistoReclamation(_repository);
                _gestionHistoRoleClient = new GestionHistoRoleClient(_repository);
                _gestionNotification = new GestionNotification(_repository);
                RecupererInformationsUtilisateur(utilisateur);
                return utilisateur;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        public Utilisateur EnleverBranchement(HistoRoleClient histoRoleClient)
        {
            GestionGmfUtilisateur gestionGmfUtilisateur = new GestionGmfUtilisateur();
            gestionGmfUtilisateur.DeleteaAffectationContratToUser(histoRoleClient);

            _gestionAbonnement = new GestionAbonnement(_repository);
            _gestionFacture = new GestionFacture(_repository);
            _gestionHistoReclamation = new GestionHistoReclamation(_repository);
            _gestionHistoRoleClient = new GestionHistoRoleClient(_repository);
            _gestionPointsDeComptage = new GestionPointsDeComptage(_repository);
            _gestionNotification = new GestionNotification(_repository);

            _gestionGmfNotification = new GestionGmfNotification();
            _gestionGmfHistoReclamation = new GestionGmfHistoReclamation();

            _gestionAbonnement.DeleteByUserAndContrat(histoRoleClient.Usr.ToLower(), histoRoleClient.IdContrat);
            _gestionFacture.DeleteByUserAndContrat(histoRoleClient.Usr.ToLower(), histoRoleClient.IdContrat);
            _gestionHistoRoleClient.DeleteByUserAndContrat(histoRoleClient.Usr.ToLower(), histoRoleClient.IdContrat);
            _gestionPointsDeComptage.DeleteByUserAndContrat(histoRoleClient.Usr.ToLower(), histoRoleClient.IdContrat);
            _gestionHistoReclamation.DeleteByUser(histoRoleClient.Usr.ToLower());
            _gestionNotification.DeleteByUser(histoRoleClient.Usr.ToLower());
            _gestionHistoReclamation.CreateMany(_gestionGmfHistoReclamation.ListReclamationByUserDepuisGmf(histoRoleClient.Usr.ToLower(), null));
            _gestionNotification.CreateMany(_gestionGmfNotification.ListNotificationsByUserDepuisGmf(histoRoleClient.Usr.ToLower(), null));

            Utilisateur utilisateur = new Utilisateur();
            utilisateur.Login = histoRoleClient.Usr;
            RecupererInformationsUtilisateur(utilisateur);
            return utilisateur;
        }

        public void ChargerInformationsAccueil(Utilisateur utilisateur)
        {
            _gestionFacture = new GestionFacture(_repository);
            _gestionHistoReclamation = new GestionHistoReclamation(_repository);
            _gestionHistoRoleClient = new GestionHistoRoleClient(_repository);
            _gestionNotification = new GestionNotification(_repository);
            RecupererInformationsUtilisateur(utilisateur);
        }

        private void RecupererInformationsUtilisateur(Utilisateur utilisateur)
        {
            utilisateur.NbreImpayees = _gestionFacture.NbreImpayeesByUtilisateur(utilisateur.Login.ToLower());
            utilisateur.NbreReclamEnCours = _gestionHistoReclamation.NbreEnCoursByUtilisateur(utilisateur.Login.ToLower());
            utilisateur.NbreReclamEnAnnul = _gestionHistoReclamation.NbreAnnulByUtilisateur(utilisateur.Login.ToLower());
            utilisateur.NbreNotification = _gestionNotification.NbreNotificationByUtilisateur(utilisateur.Login.ToLower());
            utilisateur.ListRole = _gestionHistoRoleClient.ListByUser(utilisateur.Login.ToLower());
        }

        public bool MotPasseOubliee(Utilisateur utilisateur)
        {
            try
            {
                var filter = Builders<Utilisateur>.Filter.Eq("Login", utilisateur.Login);
                var update = Builders<Utilisateur>.Update
                    .Set(x => x.Mdp, utilisateur.Mdp)
                    .Set(x => x.Cle, utilisateur.Cle);
                _repository.utilisateurs.UpdateOne(filter, update);
                utilisateur.IdString = utilisateur.Id.ToString();

                string resetLink = utilisateur.HostValue + "/security/changepw?idchng=" + utilisateur.IdString + "&cle=" + utilisateur.Cle;

                var placeholders = new Dictionary<string, string>
                {
                    { "{{RESET_LINK}}", resetLink },
                    { "{{USER_LOGIN}}", utilisateur.Login },
                    { "{{SUPPORT_EMAIL}}", "boc@onas.nat.tn" },
                    { "{{CURRENT_YEAR}}", DateTime.Now.Year.ToString() }
                };

                string htmlContent = RenderMailTemplate("reset-password.html", placeholders);

                if (string.IsNullOrEmpty(htmlContent))
                {
                    htmlContent = $@"
                    <html>
                    <body style='font-family: sans-serif; padding: 20px; color: #333;'>
                        <h2>Réinitialisation de votre mot de passe</h2>
                        <p>Bonjour {utilisateur.Login},</p>
                        <p>Une demande de réinitialisation de votre mot de passe a été lancée.</p>
                        <p><a href='{resetLink}' style='background-color: #09549E; color: white; padding: 12px 25px; text-decoration: none; border-radius: 8px; display: inline-block; font-weight: bold;'>Modifier mon mot de passe</a></p>
                        <hr style='border: 0; border-top: 1px solid #ccc; margin: 20px 0;'>
                        <p style='font-size: 12px; color: #666;'>Office National de l'Assainissement (ONAS)<br>32, Rue Hédi Nouira, Tunis | Tél : (+216) 71 346 100<br>Email Support: boc@onas.nat.tn</p>
                    </body>
                    </html>";
                }

                Message message = new Message();
                message.MailFor = utilisateur.Login;
                message.Objet = MailSubjectResolver.GetSubject("RESET_PASSWORD", CultureContext.CurrentLanguage);
                message.Corps = htmlContent;
                SendMail(message);
            }
            catch (Exception ex)
            {
                throw ex;
            }
            return true;
        }

        public bool ChangeMdp(Utilisateur utilisateur)
        {
            var filter = Builders<Utilisateur>.Filter.Eq("Login", utilisateur.Login);
            var update = Builders<Utilisateur>.Update
                .Set(x => x.Mdp, utilisateur.Mdp)
                .Set(x => x.Cle, null);
            _repository.utilisateurs.UpdateOne(filter, update);
            return true;
        }

        public bool SendMailContact(Message message)
        {
            try
            {
                return SendMail(message);
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        public void ReenvoiMailValidation(Utilisateur utilisateur)
        {
            try
            {
                SendMailValidationCompte(utilisateur);
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        private void SendMailValidationCompte(Utilisateur utilisateur)
        {
            if (string.IsNullOrWhiteSpace(utilisateur.IdString))
            {
                utilisateur.IdString = utilisateur.Id.ToString();
            }

            string activationLink =
                utilisateur.HostValue.Replace("/#", "").Replace("#", "").TrimEnd('/')
                + "/security/login?id="
                + utilisateur.IdString;

            var placeholders = new Dictionary<string, string>
            {
                { "{{ACTIVATION_LINK}}", activationLink },
                { "{{USER_LOGIN}}", utilisateur.Login },
                { "{{SUPPORT_EMAIL}}", "boc@onas.nat.tn" },
                { "{{CURRENT_YEAR}}", DateTime.Now.Year.ToString() }
            };

            string htmlContent = RenderMailTemplate("account-validation.html", placeholders);

            if (string.IsNullOrEmpty(htmlContent))
            {
                StringBuilder mailBody = new StringBuilder();
                mailBody.Append("Vous êtes maintenant inscrit sur le portail client de l'ONAS <br><br>");
                mailBody.Append("Votre login est : <strong>" + utilisateur.Login + "</strong><br>");
                mailBody.Append("Pour l'activation de votre compte cliquez sur le lien suivant : <br>");
                mailBody.Append("<strong><a href='" + activationLink + "'>Cliquer ici pour l'activation de votre compte </a><strong>");
                mailBody.Append("<br><br>Adresse : 32, Rue Hédi Nouira, Tunis | Tél : (+216) 71 346 100 | Email : boc@onas.nat.tn");
                htmlContent = mailBody.ToString();
            }

            Message message = new Message();
            message.MailFor = utilisateur.Login;
            message.Objet = MailSubjectResolver.GetSubject("ACCOUNT_VALIDATION", CultureContext.CurrentLanguage);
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

        public Utilisateur ModifierUser(Utilisateur utilisateur)
        {
            string logFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs", "temp_debug.txt");
            Action<string> log = (msg) => {
                try {
                    string dir = Path.GetDirectoryName(logFilePath);
                    if (!Directory.Exists(dir)) {
                        Directory.CreateDirectory(dir);
                    }
                    string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                    File.AppendAllText(logFilePath, $"[{timestamp}] {msg}{Environment.NewLine}");
                } catch {}
                try {
                    Console.WriteLine($"[DEBUG-ModifierUser] {msg}");
                } catch {}
            };

            log("Entering ModifierUser()");

            log("Loading existing user");
            var filter = Builders<Utilisateur>.Filter.Eq("Login", utilisateur.Login);
            var existingUser = _repository.utilisateurs.Find(filter).FirstOrDefault();
            log($"Existing user loaded: {(existingUser != null ? existingUser.Login : "null")}");

            log("Updating MongoDB");
            var update = Builders<Utilisateur>.Update
                .Set(x => x.Reference, utilisateur.Reference)
                .Set(x => x.Name, utilisateur.Name)
                .Set(x => x.Adress, utilisateur.Adress)
                .Set(x => x.TelPro, utilisateur.TelPro);
            _repository.utilisateurs.UpdateOne(filter, update);
            log("MongoDB updated successfully");

            log("Returning updated user");
            var updatedUser = _repository.utilisateurs.Find(filter).FirstOrDefault();
            log($"Updated user retrieved: {(updatedUser != null ? updatedUser.Login : "null")}");

            return updatedUser;
        }

        public void CorrigerIdBase()
        {
            var filter = Builders<Utilisateur>.Filter.Eq(u => u.IdBase, null);
            List<Utilisateur> list = _repository.utilisateurs.Find(filter).ToList();
            GestionGmfUtilisateur gestionGmfUtilisateur = new GestionGmfUtilisateur();

            foreach (var item in list)
            {
                int idBase = gestionGmfUtilisateur.GetIdBaseByLogin(item.Login.ToLower());
                var filter2 = Builders<Utilisateur>.Filter.Eq("Login", item.Login.ToLower());
                var update = Builders<Utilisateur>.Update
                .Set(x => x.IdBase, idBase.ToString());
                _repository.utilisateurs.UpdateOne(filter2, update);
            }
        }

        public bool VerifieCodeOnas(Utilisateur utilisateur)
        {
            GestionGmfPointsDeComptage gestionGmfPointsDeComptage = new GestionGmfPointsDeComptage();
            return gestionGmfPointsDeComptage.VerifiePdlOnas(utilisateur.CodeOnas.Trim());
        }
    }

}