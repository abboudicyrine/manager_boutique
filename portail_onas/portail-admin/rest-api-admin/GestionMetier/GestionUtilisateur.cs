using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using GMF.GestionMetierGmf;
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
        IGestionHistoRoleClient _gestionHistoRoleClient;
        IGestionPointsDeComptage _gestionPointsDeComptage;
        IGestionReleve _gestionReleve;
        IGestionSynchronisation _gestionSychronisation;
        IGestionAdminTrace<Utilisateur> _gestionAdminTraceUtilisateur;

        private IConfiguration _configuration;
        public GestionUtilisateur(MongoRepository repository)
        {
            _repository = repository;
        }

        public Utilisateur Authentification(string login, string mdp)
        {
            _gestionFacture = new GestionFacture(_repository);
            _gestionHistoReclamation = new GestionHistoReclamation(_repository);

            Utilisateur utilisateur = _repository.utilisateurs.Find(new BsonDocument { { "Login", login }, { "Mdp", mdp }, }).FirstOrDefault();
            if (utilisateur != null)
            {
                utilisateur.NbreImpayees = _gestionFacture.NbreImpayeesByUtilisateur(login);
                utilisateur.NbreReclamEnCours = _gestionHistoReclamation.NbreEnCoursByUtilisateur(login);
                utilisateur.NbreReclamEnAnnul = _gestionHistoReclamation.NbreAnnulByUtilisateur(login);
                utilisateur.NbreNotification = 0;
            }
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

        public void DeleteByUser(string login)
        {
            _repository.utilisateurs.DeleteMany(u => u.Login == login);
        }

        public async Task<Utilisateur> GetByLogin(Utilisateur utilisateur)
        {
            GestionGmfUtilisateur gestionGmfUtilisateur = new GestionGmfUtilisateur();
            if (gestionGmfUtilisateur.ExistUser(utilisateur))
                return utilisateur;
            var filter = Builders<Utilisateur>.Filter.Eq("Login", utilisateur.Login);
            return await _repository.utilisateurs.Find(filter).FirstOrDefaultAsync();
        }

        public async Task<Utilisateur> GetByLoginFromLocalDb(Utilisateur utilisateur)
        {
            var filter = Builders<Utilisateur>.Filter.Eq("Login", utilisateur.Login);
            return await _repository.utilisateurs.Find(filter).FirstOrDefaultAsync();
        }

        public void Create(Utilisateur utilisateur)
        {

            try
            {
                _configuration = new ConfigurationBuilder()
                    .SetBasePath(Environment.CurrentDirectory)
                    .AddJsonFile("appsettings.json")
                    .Build();
                string baseUrl = _configuration["URL_EXTERNE"];
                _repository.utilisateurs.InsertOne(utilisateur);
                utilisateur.IdString = utilisateur.Id.ToString();
                /*Operation operation = new Operation
                {
                    Type = (int)TypeOperationEnum.Inscription,
                    Investisseur = investisseur.Name,
                    DateOperation = DateTime.Now
                };
                _operationService.Create(operation);*/

                StringBuilder mailBody = new StringBuilder();
                mailBody.Append("Vous êtes maintenant inscrit sur le portail client de la SONEDE<br><br>");
                mailBody.Append("Votre login est : <strong>" + utilisateur.Login + "</strong><br>");
                mailBody.Append("Votre mot de passe est : <strong>" + utilisateur.MdpNotHash + "</strong><br><br>");
                mailBody.Append("Pour l'activation de votre compte cliquez sur le lien suivant : <br>");
                mailBody.Append("<strong><a href='" + utilisateur.HostValue + "/login?id=" + utilisateur.IdString + "'>Cliquer ici pour l'activation de votre compte </a><strong>");
                Message message = new Message();
                message.MailFor = utilisateur.Login;
                message.Objet = "Activation du compte portail SONEDE";
                message.Corps = mailBody.ToString();
                SendMail(message);
            }
            catch (Exception ex)
            {
                _repository.utilisateurs.DeleteMany(u => u.Login == utilisateur.Login);
                throw ex;
            }
        }

        public async Task<Utilisateur> GetById(string id)
        {
            var filter = Builders<Utilisateur>.Filter.Eq("_id", ObjectId.Parse(id));
            return await _repository.utilisateurs.Find(filter).FirstOrDefaultAsync();
        }

        public async Task<bool> Validate(string id)
        {
            var filter = Builders<Utilisateur>.Filter.Eq("_id", ObjectId.Parse(id));
            var inv = _repository.utilisateurs.Find(filter).FirstOrDefaultAsync();
            if (inv.Result == null)
                return false;
            var update = Builders<Utilisateur>.Update
                .Set(x => x.Statut, "1")
                .Set(x => x.DateValidation, DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToShortTimeString());
            await _repository.utilisateurs.UpdateOneAsync(filter, update);
            return true;
        }

        public Utilisateur AddContrat(string login, string contrat)
        {
            login = login.ToLower();
            Utilisateur utilisateur = GetByLoginFromLocalDb(new Utilisateur { Login = login }).Result;
            if (utilisateur == null || (utilisateur != null && !utilisateur.Statut.Equals("1")))
            {
                throw new Exception("Compte non trouvé ou non valide");
            }

            _gestionAbonnement = new GestionAbonnement(_repository);
            if (_gestionAbonnement.ExistByReferenceAndUser(contrat, login))
            {
                throw new Exception("Contrat déjà affecté au compte actuel");
            }

            GestionGmfAbonnement gestionGmfAbonnement = new GestionGmfAbonnement();
            Abonnement abn = gestionGmfAbonnement.ExistContrat(contrat);
            if (abn == null)
            {
                throw new Exception("Numéro du contrat saisie est erronné");
            }

            try
            {
                GestionGmfUtilisateur gestionGmfUtilisateur = new GestionGmfUtilisateur();
                gestionGmfUtilisateur.CreateUtilisateur(utilisateur);
                gestionGmfUtilisateur.AffectContratToUser(utilisateur.IdBase, Convert.ToInt32(abn.IdBase));
                abn.Usr = utilisateur.Login;
                _gestionSychronisation = new GestionSynchronisation(_repository);
                _gestionSychronisation.SynchroniserByUserAndContrat(abn);
                _gestionFacture = new GestionFacture(_repository);
                _gestionHistoReclamation = new GestionHistoReclamation(_repository);
                utilisateur.NbreImpayees = _gestionFacture.NbreImpayeesByUtilisateur(login);
                utilisateur.NbreReclamEnCours = _gestionHistoReclamation.NbreEnCoursByUtilisateur(login);
                utilisateur.NbreReclamEnAnnul = _gestionHistoReclamation.NbreAnnulByUtilisateur(login);
                utilisateur.NbreNotification = 0;
                //utilisateur.ListRole = _gestionHistoRoleClient.ListByUser(login).Result.ToList();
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
            _gestionReleve = new GestionReleve(_repository);

            _gestionAbonnement.DeleteByUserAndContrat(histoRoleClient.Usr.ToLower(), histoRoleClient.IdContrat);
            _gestionFacture.DeleteByUserAndContrat(histoRoleClient.Usr.ToLower(), histoRoleClient.IdContrat);
            _gestionHistoReclamation.DeleteByUserAndContrat(histoRoleClient.Usr.ToLower(), histoRoleClient.IdPdl);
            _gestionHistoRoleClient.DeleteByUserAndContrat(histoRoleClient.Usr.ToLower(), histoRoleClient.IdContrat);
            _gestionPointsDeComptage.DeleteByUserAndContrat(histoRoleClient.Usr.ToLower(), histoRoleClient.IdContrat);
            _gestionReleve.DeleteByUserAndContrat(histoRoleClient.Usr.ToLower(), histoRoleClient.IdPdl);

            Utilisateur utilisateur = new Utilisateur();
            utilisateur.NbreImpayees = _gestionFacture.NbreImpayeesByUtilisateur(histoRoleClient.Usr);
            utilisateur.NbreReclamEnCours = _gestionHistoReclamation.NbreEnCoursByUtilisateur(histoRoleClient.Usr);
            utilisateur.NbreReclamEnAnnul = _gestionHistoReclamation.NbreAnnulByUtilisateur(histoRoleClient.Usr);
            utilisateur.NbreNotification = 0;
            return utilisateur;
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
                StringBuilder mailBody = new StringBuilder();
                mailBody.Append("Une requête de réinitialisation de votre compte a été lancée<br><br>");
                mailBody.Append("Pour modifier votre mot de passe veuillez cliquer sur ce lien </strong><br>");
                mailBody.Append("<strong><a href='" + utilisateur.HostValue + "/login?idchng=" + utilisateur.IdString + "&cle=" + utilisateur.Cle + "'>Cliquer ici pour modifier votre mot de passe</a><strong>");
                Message message = new Message();
                message.MailFor = utilisateur.Login;
                message.Objet = "Initialisation du compte du portail SONEDE";
                message.Corps = mailBody.ToString();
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
                    /* var credential = new NetworkCredential
                    {
                    UserName = _configuration["Email:Email"],
                    Password = _configuration["Email:Password"]
                     };*/

                    //client.Credentials = credential;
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

        public List<Utilisateur> GetAllUtilisateurs(ChercherUtilisateur chercherUsers)
        {
            List<Utilisateur> ListUtilisateur = new List<Utilisateur>();

            FilterDefinition<Utilisateur> filterDateMinCreation = FilterDefinition<Utilisateur>.Empty;
            FilterDefinition<Utilisateur> filterDateMaxCreation = FilterDefinition<Utilisateur>.Empty;
            FilterDefinition<Utilisateur> filterDateMinValidation = FilterDefinition<Utilisateur>.Empty;
            FilterDefinition<Utilisateur> filterDateMaxValidation = FilterDefinition<Utilisateur>.Empty;
            FilterDefinition<Utilisateur> filterLogin = FilterDefinition<Utilisateur>.Empty;
            FilterDefinition<Utilisateur> filterStatut = FilterDefinition<Utilisateur>.Empty;
            FilterDefinition<Utilisateur> filterName = FilterDefinition<Utilisateur>.Empty;
            FilterDefinition<Utilisateur> filterTelPro = FilterDefinition<Utilisateur>.Empty;
            FilterDefinition<Utilisateur> filterReference = FilterDefinition<Utilisateur>.Empty;

            if (chercherUsers.DateCreationMinForFilter != null)
            {
                filterDateMinCreation = Builders<Utilisateur>.Filter.Gte("DateCreateDate", chercherUsers.DateCreationMinForFilter.Value);
            }
            if (chercherUsers.DateCreationMaxForFilter != null)
            {
                filterDateMaxCreation = Builders<Utilisateur>.Filter.Lte("DateCreateDate", chercherUsers.DateCreationMaxForFilter.Value);
            }
            if (chercherUsers.DateValidationMinForFilter != null)
            {
                filterDateMinValidation = Builders<Utilisateur>.Filter.Gte("DateValideDate", chercherUsers.DateValidationMinForFilter.Value);
            }
            if (chercherUsers.DateValidationMaxForFilter != null)
            {
                filterDateMaxValidation = Builders<Utilisateur>.Filter.Lte("DateValideDate", chercherUsers.DateValidationMaxForFilter.Value);
            }

            if (!string.IsNullOrEmpty(chercherUsers.Login))
            {
                // Exact or contains search on Login, case-insensitive
                filterLogin = Builders<Utilisateur>.Filter.Regex("Login", new MongoDB.Bson.BsonRegularExpression(chercherUsers.Login.Trim(), "i"));
            }

            if (!string.IsNullOrEmpty(chercherUsers.Statut) && chercherUsers.Statut != "2")
            {
                filterStatut = Builders<Utilisateur>.Filter.Eq("Statut", chercherUsers.Statut);
            }

            if (!string.IsNullOrEmpty(chercherUsers.Name))
            {
                // Contains search on Name, case-insensitive
                filterName = Builders<Utilisateur>.Filter.Regex("Name", new MongoDB.Bson.BsonRegularExpression(chercherUsers.Name.Trim(), "i"));
            }

            if (!string.IsNullOrEmpty(chercherUsers.TelPro))
            {
                // Contains or exact search on TelPro, case-insensitive
                filterTelPro = Builders<Utilisateur>.Filter.Regex("TelPro", new MongoDB.Bson.BsonRegularExpression(chercherUsers.TelPro.Trim(), "i"));
            }

            if (!string.IsNullOrEmpty(chercherUsers.Reference))
            {
                // Exact or contains search on Reference, case-insensitive
                filterReference = Builders<Utilisateur>.Filter.Regex("Reference", new MongoDB.Bson.BsonRegularExpression(chercherUsers.Reference.Trim(), "i"));
            }

            // Safe limit calculation
            int limitVal = chercherUsers.Limit ?? chercherUsers.PageSize ?? 100;
            if (limitVal <= 0 || limitVal > 500) limitVal = 100;

            // Skip calculation
            int skipVal = 0;
            if (chercherUsers.Skip.HasValue)
            {
                skipVal = chercherUsers.Skip.Value;
            }
            else if (chercherUsers.Page.HasValue && chercherUsers.PageSize.HasValue)
            {
                skipVal = (chercherUsers.Page.Value - 1) * chercherUsers.PageSize.Value;
            }
            if (skipVal < 0) skipVal = 0;

            ListUtilisateur = _repository.utilisateurs.Aggregate().AppendStage<Utilisateur>
                ("{$addFields: {'DateCreateDate': {'$dateFromString': {'dateString': '$DateCreation','format': '%d/%m/%Y %H:%M'} }}}")
                .AppendStage<Utilisateur>("{$addFields: {'DateValidateDate': {'$dateFromString': {'dateString': '$DateValidation','format': '%d/%m/%Y %H:%M'} }}}")
                .Match(filterDateMinCreation)
                .Match(filterDateMaxCreation)
                .Match(filterDateMinValidation)
                .Match(filterDateMaxValidation)
                .Match(filterLogin)
                .Match(filterStatut)
                .Match(filterName)
                .Match(filterTelPro)
                .Match(filterReference)
                .Skip(skipVal)
                .Limit(limitVal)
                .ToList();

            return ListUtilisateur;
        }

        public List<Utilisateur> ListWithoutDtCreate()
        {
            return null;
            /*var filterList = Builders<Utilisateur>.Filter.Eq (u => u.DateCreation, null);
            List<Utilisateur> list = _repository.utilisateurs.Find (filterList).ToList ();

            list.ForEach (utl => {
                var filterUpdate = Builders<Utilisateur>.Filter.Eq ("_id", utl.Id);
                var update = Builders<Utilisateur>.Update
                    .Set (x => x.DateCreation, utl.CreatedAt);
                _repository.utilisateurs.UpdateOne (filterUpdate, update);

            });

            return list;*/
        }

        public async Task<Utilisateur> GetByLogin(string login)
        {
            var filter = Builders<Utilisateur>.Filter.Eq("Login", login);
            return await _repository.utilisateurs.Find(filter).FirstOrDefaultAsync();
        }

        public Utilisateur InitialisePassword(InitTraced initTraced, string mdpNotHash, string mdp)
        {
            try
            {
                _gestionAdminTraceUtilisateur = new GestionAdminTrace<Utilisateur>(_repository);
                initTraced.utilisateur.Login = initTraced.utilisateur.Login.ToLower();
                Utilisateur userBefore = GetByLoginFromLocalDb(initTraced.utilisateur).Result;

                if (userBefore == null)
                {
                    return null;
                }
                else
                {
                    Utilisateur userAfter = UtilityObject.DeepCopy(userBefore);
                    userAfter.MdpNotHash = mdpNotHash;
                    userAfter.Mdp = mdp;
                    AdminTrace adminTrace = new AdminTrace
                    {
                        Admin = initTraced.administrateur.Login,
                        DateAction = DateTime.Now.ToString(),
                        Domaine = DomaineEnum.Utilisateur.ToString(),
                        LibelleAction = "CITIZEN_PASSWORD_RESET_REQUESTED",
                        IdAction = ((int)ActionEnum.InitMdp).ToString()
                    };
                    ChangeMdp(userAfter);
                    _gestionAdminTraceUtilisateur.Insert(adminTrace, userBefore, userAfter);
                    return userAfter;
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        public async Task<Utilisateur> ActivateUser(InitTraced initTraced)
        {
            try
            {
                _gestionAdminTraceUtilisateur = new GestionAdminTrace<Utilisateur>(_repository);
                initTraced.utilisateur.Login = initTraced.utilisateur.Login.ToLower();
                Utilisateur userBefore = GetByLoginFromLocalDb(initTraced.utilisateur).Result;

                if (userBefore == null)
                {
                    return null;
                }
                else
                {
                    Utilisateur userAfter = UtilityObject.DeepCopy(userBefore);
                    userAfter.Statut = "1";
                    userAfter.DateValidation = DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToShortTimeString();

                    AdminTrace adminTrace = new AdminTrace
                    {
                        Admin = initTraced.administrateur.Login,
                        DateAction = DateTime.Now.ToString(),
                        Domaine = DomaineEnum.Utilisateur.ToString(),
                        LibelleAction = "CITIZEN_VALIDATED",
                        IdAction = ((int)ActionEnum.ActivationUser).ToString()
                    };
                    await Validate(userBefore.Id.ToString());
                    _gestionAdminTraceUtilisateur.Insert(adminTrace, userBefore, userAfter);
                    return userAfter;
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
    }
}