using ObjetMetier.Synchronisation;
using System;
using System.IO;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using GestionMetier;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;
using Newtonsoft.Json;
using ObjetMetier;
using Serilog.Core;

namespace AdminWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class UtilisateurController : ControllerBase
    {
        private readonly IGestionUtilisateur _gestionUtilisateur;
        private IConfiguration _config;
        private ILogger<UtilisateurController> _logger;
        private IGestionAdminTrace<TypeSynchronisation> _gestionAdminTrace;
        private IGestionSynchronisationObject _gestionSynchronisationObject;
        private IGestionTypeSynchronisation _gestionTypeSynchronisation;
        private Synchronisation _synchronisation;
        private readonly MongoRepository _repository = null;

        public UtilisateurController(IGestionUtilisateur gestionUtilisateur, ILogger<UtilisateurController> logger,
            IGestionAdminTrace<TypeSynchronisation> gestionAdminTrace, IGestionSynchronisationObject gestionSynchronisationObject,
            IGestionTypeSynchronisation gestionTypeSynchronisation, IOptions<Settings> settings)
        {
            _gestionUtilisateur = gestionUtilisateur;
            _logger = logger;
            _gestionAdminTrace = gestionAdminTrace;
            _gestionSynchronisationObject = gestionSynchronisationObject;
            _gestionTypeSynchronisation = gestionTypeSynchronisation;
            _repository = new MongoRepository(settings);
        }

        [HttpPost, Route("getusersbysearch")]
        public List<Utilisateur> GetUsersbySearch([FromBody] ChercherUtilisateur chercherUsers)
        {
            try
            {
                List<Utilisateur> ListeUtilisateurs = _gestionUtilisateur.GetAllUtilisateurs(chercherUsers);
                return ListeUtilisateurs;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpGet, Route("listwithoutdtcreate")]
        public List<Utilisateur> ListWithoutDtCreate()
        {
            try
            {
                TypeSynchronisation typeSynchronisationB = new TypeSynchronisation
                {
                    Frequence = "24"
                };
                TypeSynchronisation typeSynchronisationA = new TypeSynchronisation
                {
                    Frequence = "240"
                };

                AdminTrace adminTrace = new AdminTrace
                {
                    Admin = "admin123",
                    Domaine = "TypeSynchro",
                    IdAction = "5",
                    LibelleAction = "TEST MAJ TYPESYNCH",

                };
                _gestionAdminTrace.Insert(adminTrace, typeSynchronisationB, typeSynchronisationA);

                //List<Utilisateur> ListeUtilisateurs = _gestionUtilisateur.ListWithoutDtCreate();
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpGet, Route("getuserbylogin/{login}")]
        public async Task<IActionResult> GetUserByLogin(string login)
        {
            try
            {
                login = login.ToLower();
                Utilisateur user = await _gestionUtilisateur.GetByLogin(login);
                user.Mdp = null;
                user.MdpNotHash = null;
                user.IdString = user.Id.ToString();
                if (user == null)
                {
                    return Ok(new { exist = false });
                }
                else
                {
                    return Ok(new { utilisateur = user });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpPost, Route("reinitialiserpsw")]
        public async Task<IActionResult> ReinitialiserPsw([FromBody] InitTraced initTraced)
        {
            try
            {
                if (initTraced == null || initTraced.utilisateur == null || string.IsNullOrEmpty(initTraced.utilisateur.Login))
                {
                    return BadRequest(new PasswordResetResultDto { Success = false, PasswordReset = false, EmailSent = false, Message = "Requête invalide." });
                }

                initTraced.utilisateur.Login = initTraced.utilisateur.Login.ToLower();
                var userBefore = await _repository.utilisateurs.Find(x => x.Login == initTraced.utilisateur.Login).FirstOrDefaultAsync();
                if (userBefore == null)
                {
                    return NotFound(new PasswordResetResultDto { Success = false, PasswordReset = false, EmailSent = false, Message = "Citoyen non trouvé." });
                }

                string recipient = null;
                bool emailSent = false;

                if (!string.IsNullOrWhiteSpace(userBefore.Login) && IsValidEmail(userBefore.Login))
                {
                    recipient = userBefore.Login;
                }
                else
                {
                    _logger.LogWarning(
                        "Impossible d'envoyer l'email de réinitialisation : Login invalide. IdBase={IdBase}",
                        userBefore.IdBase
                    );

                    if (!string.IsNullOrWhiteSpace(userBefore.Mail) && IsValidEmail(userBefore.Mail))
                    {
                        recipient = userBefore.Mail;
                    }
                }

                if (string.IsNullOrEmpty(recipient))
                {
                    return Ok(new PasswordResetResultDto 
                    { 
                        Success = true, 
                        PasswordReset = false, 
                        EmailSent = false, 
                        Message = "Aucune adresse email valide pour le citoyen." 
                    });
                }

                string notHashedPasswd = Utility.GeneratePasswordForReinitPasswd();
                string passwd = Utility.HashPassword(notHashedPasswd);

                bool passwordReset = false;
                try
                {
                    Utilisateur userAfter = _gestionUtilisateur.InitialisePassword(initTraced, notHashedPasswd, passwd);
                    if (userAfter != null)
                    {
                        passwordReset = true;
                    }
                }
                catch (Exception dbEx)
                {
                    _logger.LogError(dbEx, "Échec de l'enregistrement du nouveau mot de passe en base pour le citoyen {Login}.", userBefore.Login);
                    return StatusCode(500, new PasswordResetResultDto
                    {
                        Success = false,
                        PasswordReset = false,
                        EmailSent = false,
                        Message = "Erreur lors de la réinitialisation du mot de passe en base."
                    });
                }

                try
                {
                    _logger.LogInformation("Début envoi reset password pour le citoyen {Login} à l'adresse {RecipientEmail}.", userBefore.Login, recipient);

                    var config = new ConfigurationBuilder()
                        .SetBasePath(Environment.CurrentDirectory)
                        .AddJsonFile("appsettings.json")
                        .Build();

                    string supportEmail = config["Email:SupportEmail"] ?? "boc@onas.nat.tn";
                    string portalUrl = config["AppBaseUrl"] ?? "http://localhost:4200";
                    string logoUrl = $"{portalUrl.TrimEnd('/')}/assets/images/onas-logo.png";
                    string currentYear = DateTime.Now.Year.ToString();

                    var placeholders = new Dictionary<string, string>
                    {
                        { "{{LOGIN}}", userBefore.Login },
                        { "{{TEMPORARY_PASSWORD}}", notHashedPasswd },
                        { "{{PORTAL_URL}}", portalUrl },
                        { "{{SUPPORT_EMAIL}}", supportEmail },
                        { "{{CURRENT_YEAR}}", currentYear },
                        { "{{LOGO_URL}}", logoUrl }
                    };

                    string lang = "fr";
                    var acceptLang = Request.Headers["Accept-Language"].ToString();
                    if (!string.IsNullOrEmpty(acceptLang) && acceptLang.StartsWith("ar", StringComparison.OrdinalIgnoreCase))
                    {
                        lang = "ar";
                    }
                    _logger.LogInformation("Reset password email language resolved: {Lang}", lang);

                    string baseTemplateName = "citizen-password-reset";
                    string htmlBody = RenderMailTemplate(baseTemplateName, lang, placeholders, userBefore.Name);

                    if (string.IsNullOrEmpty(htmlBody))
                    {
                        _logger.LogError("Impossible de charger le template de réinitialisation de mot de passe '{TemplateName}-{Lang}.html'. Envoi annulé.", baseTemplateName, lang);
                        emailSent = false;
                    }
                    else
                    {
                        string subject = MailSubjectResolver.GetSubject("RESET_PASSWORD", lang);
                        if (string.IsNullOrEmpty(subject))
                        {
                            subject = "Réinitialisation de votre mot de passe - Portail ONAS";
                        }

                        var message = new Message
                        {
                            MailFor = recipient,
                            Objet = subject,
                            Corps = htmlBody
                        };

                        emailSent = await SendMailAsync(message);
                        if (emailSent)
                        {
                            _logger.LogInformation("Succès email reset password pour le citoyen {Login}.", userBefore.Login);
                        }
                        else
                        {
                            _logger.LogError("Échec email reset password (sans exception) pour le citoyen {Login}.", userBefore.Login);
                        }
                    }
                }
                catch (Exception mailEx)
                {
                    _logger.LogError(mailEx, "Échec email reset password pour le citoyen {Login} à l'adresse {RecipientEmail}.", userBefore.Login, recipient);
                    emailSent = false;
                }

                return Ok(new PasswordResetResultDto
                {
                    Success = true,
                    PasswordReset = passwordReset,
                    EmailSent = emailSent,
                    Message = emailSent 
                        ? "La procédure de réinitialisation a été effectuée et les instructions ont été envoyées par email." 
                        : "Le mot de passe a été réinitialisé, mais l'email n'a pas pu être envoyé."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpPost, Route("validation")]
        public async Task<IActionResult> ValidateUser([FromBody] InitTraced initTraced)
        {
            try
            {
                Utilisateur user = await _gestionUtilisateur.ActivateUser(initTraced);
                return Ok(new { utilisateur = user });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpGet, Route("getlistesynch/{deb}/{fin}")]
        public IActionResult GetListeSynch(int deb, int fin)
        {
            try
            {
                List<SynchronisationObject> ListSynchObj = _gestionSynchronisationObject.ListByRange(deb, fin);
                return Ok(new { listSynchObj = ListSynchObj });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpPost, Route("synchro")]
        public IActionResult Synchronisation([FromBody] InitSynchro initSynchro)
        {
            try
            {
                _synchronisation = new Synchronisation(_repository, _logger);
                _synchronisation.SynchroniserToutSelonConfig(initSynchro);
                return Ok(new { synchro = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        private string GetAdminLogin()
        {
            var identity = HttpContext.User.Identity as ClaimsIdentity;
            var claim = identity?.FindFirst(ClaimTypes.NameIdentifier);
            return claim?.Value;
        }

        [HttpGet, Route("getuserbyid/{id}")]
        public async Task<IActionResult> GetUserById(string id)
        {
            try
            {
                Utilisateur user = null;
                if (MongoDB.Bson.ObjectId.TryParse(id, out MongoDB.Bson.ObjectId objectId))
                {
                    user = await _repository.utilisateurs.Find(x => x.Id == objectId).FirstOrDefaultAsync();
                }
                
                if (user == null)
                {
                    user = await _repository.utilisateurs.Find(x => x.IdBase == id).FirstOrDefaultAsync();
                }

                if (user == null)
                {
                    string lowId = id.ToLower();
                    user = await _repository.utilisateurs.Find(x => x.Login == lowId).FirstOrDefaultAsync();
                }

                if (user == null)
                {
                    return NotFound(new { exist = false });
                }

                var dto = new CitizenDetailDto
                {
                    Id = user.Id.ToString(),
                    IdBase = user.IdBase,
                    Reference = user.Reference,
                    Login = user.Login,
                    FName = user.FName,
                    LName = user.LName,
                    Name = user.Name,
                    Adress = user.Adress,
                    TelPers = user.TelPers,
                    TelPro = user.TelPro,
                    TelMob = user.TelMob,
                    Statut = user.Statut,
                    TypePieceIdentite = user.TypePieceIdentite,
                    NumPieceIdentite = user.NumPieceIdentite,
                    DateCreation = user.DateCreation
                };

                return Ok(new { utilisateur = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpPost, Route("changerstatut")]
        public async Task<IActionResult> ChangerStatut([FromBody] ChangerStatutUtilisateurDto dto)
        {
            try
            {
                if (dto == null)
                {
                    return BadRequest("Requete vide.");
                }

                if (dto.Statut != "0" && dto.Statut != "1" && dto.Statut != "3")
                {
                    return BadRequest("Statut invalide.");
                }

                var adminLogin = GetAdminLogin() ?? "admin";

                Utilisateur userBefore = null;
                if (!string.IsNullOrEmpty(dto.Id) && MongoDB.Bson.ObjectId.TryParse(dto.Id, out MongoDB.Bson.ObjectId objectId))
                {
                    userBefore = await _gestionUtilisateur.GetById(dto.Id);
                }
                if (userBefore == null && !string.IsNullOrEmpty(dto.Login))
                {
                    userBefore = await _gestionUtilisateur.GetByLogin(dto.Login);
                }

                if (userBefore == null)
                {
                    return NotFound("Citoyen non trouvé.");
                }

                Utilisateur userAfter = UtilityObject.DeepCopy(userBefore);
                userAfter.Statut = dto.Statut;

                var filter = Builders<Utilisateur>.Filter.Eq("_id", userBefore.Id);
                var update = Builders<Utilisateur>.Update.Set(x => x.Statut, dto.Statut);

                if (dto.Statut == "1" && userBefore.Statut == "0")
                {
                    string dateVal = DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToShortTimeString();
                    userAfter.DateValidation = dateVal;
                    update = Builders<Utilisateur>.Update
                        .Set(x => x.Statut, dto.Statut)
                        .Set(x => x.DateValidation, dateVal);
                }

                await _repository.utilisateurs.UpdateOneAsync(filter, update);

                string actionLibelle = "CITIZEN_VALIDATED";
                if (dto.Statut == "3")
                {
                    actionLibelle = "CITIZEN_BLOCKED";
                }
                else if (dto.Statut == "1" && userBefore.Statut == "3")
                {
                    actionLibelle = "CITIZEN_UNBLOCKED";
                }

                var adminTrace = new AdminTrace
                {
                    Admin = adminLogin,
                    DateAction = DateTime.Now.ToString(),
                    Domaine = DomaineEnum.Utilisateur.ToString(),
                    LibelleAction = actionLibelle,
                    IdAction = ((int)ActionEnum.StatUtilisateur).ToString()
                };

                var traceLogger = new GestionAdminTrace<Utilisateur>(_repository);
                traceLogger.Insert(adminTrace, userBefore, userAfter);

                return Ok(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        private bool IsValidEmail(string email)
        {
            if (string.IsNullOrEmpty(email)) return false;
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        private async Task<bool> SendMailAsync(Message message)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var config = new ConfigurationBuilder()
                        .SetBasePath(Environment.CurrentDirectory)
                        .AddJsonFile("appsettings.json")
                        .Build();

                    var hostSmtp = config["Email:Host"];
                    var portStr = config["Email:Port"];
                    var user = config["Email:User"] ?? config["Email:Email"];
                    var password = config["Email:Password"];
                    var emailFrom = config["Email:Email"];
                    var enableSsl = !string.IsNullOrEmpty(config["Email:WithSSL"]);

                    if (string.IsNullOrEmpty(hostSmtp) || string.IsNullOrEmpty(emailFrom) || string.IsNullOrEmpty(message.MailFor))
                    {
                        return false;
                    }

                    using (var client = new SmtpClient(hostSmtp, int.Parse(portStr)))
                    {
                        if (!string.IsNullOrEmpty(user))
                        {
                            client.Credentials = new NetworkCredential(user, password);
                        }
                        client.EnableSsl = enableSsl;

                        using (var emailMessage = new MailMessage())
                        {
                            emailMessage.To.Add(new MailAddress(message.MailFor));
                            emailMessage.From = new MailAddress(emailFrom);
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
                    _logger.LogError(ex, "Exception SMTP lors de l'envoi de mail à {MailFor}", message.MailFor);
                    return false;
                }
            });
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
                        if (System.IO.File.Exists(path))
                        {
                            return System.IO.File.ReadAllText(path);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Erreur lors de la lecture du template {FileName} à {Path}", fileName, path);
                    }
                }
                _logger.LogError("Template file '{FileName}' non trouvé.", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception lors de la résolution du template {FileName}", fileName);
            }

            return null;
        }

        private string RenderMailTemplate(string baseTemplateName, string lang, Dictionary<string, string> placeholders, string citizenName)
        {
            string templateFileName = $"{baseTemplateName}-{lang}.html";
            string htmlContent = LoadTemplateFile(templateFileName);

            if (string.IsNullOrEmpty(htmlContent))
            {
                return null;
            }

            // Handle the Bonjour / Salut name placeholder cleanly without weird trailing spaces/punctuation
            if (string.IsNullOrWhiteSpace(citizenName))
            {
                htmlContent = htmlContent.Replace("Bonjour {{CITIZEN_NAME}},", "Bonjour,");
                htmlContent = htmlContent.Replace("مرحباً {{CITIZEN_NAME}}،", "مرحباً،");
            }
            else
            {
                htmlContent = htmlContent.Replace("{{CITIZEN_NAME}}", citizenName.Trim());
            }

            foreach (var kvp in placeholders)
            {
                htmlContent = htmlContent.Replace(kvp.Key, kvp.Value);
            }

            return htmlContent;
        }
    }

    public class CitizenDetailDto
    {
        public string Id { get; set; }
        public string IdBase { get; set; }
        public string Reference { get; set; }
        public string Login { get; set; }
        public string FName { get; set; }
        public string LName { get; set; }
        public string Name { get; set; }
        public string Adress { get; set; }
        public string TelPers { get; set; }
        public string TelPro { get; set; }
        public string TelMob { get; set; }
        public string Statut { get; set; }
        public string TypePieceIdentite { get; set; }
        public string NumPieceIdentite { get; set; }
        public string DateCreation { get; set; }
    }

    public class ChangerStatutUtilisateurDto
    {
        public string Id { get; set; }
        public string Login { get; set; }
        public string Statut { get; set; }
    }

    public class PasswordResetResultDto
    {
        public bool Success { get; set; }
        public bool PasswordReset { get; set; }
        public bool EmailSent { get; set; }
        public string Message { get; set; }
    }
}