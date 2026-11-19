using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using ObjetMetier;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    public class UtilisateurController : Controller
    {
        private readonly IGestionUtilisateur _gestionUtilisateur;
        private IConfiguration _config;
        private ILogger<UtilisateurController> _logger;

        public UtilisateurController(IGestionUtilisateur gestionUtilisateur, ILogger<UtilisateurController> logger)
        {
            _gestionUtilisateur = gestionUtilisateur;
            _logger = logger;
        }

        [HttpPost, AllowAnonymous]
        public IActionResult Create([FromBody] Utilisateur utilisateur)
        {
            try
            {
                utilisateur.Login = utilisateur.Login.ToLower();
                Utilisateur user = _gestionUtilisateur.GetByLogin(utilisateur);
                if (user == null)
                {
                    utilisateur.Statut = "-1";
                    utilisateur.MdpNotHash = utilisateur.Mdp;
                    utilisateur.Mdp = Utility.HashPassword(utilisateur.Mdp);
                    utilisateur.HostValue = Utility.GetBaseUrl();
                    utilisateur.DateCreation = DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToShortTimeString();
                    _gestionUtilisateur.Create(utilisateur);
                    return Ok(new { exist = false });

                }
                else
                {
                    return Ok(new { exist = true });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [AllowAnonymous]
        [HttpPost("auth")]
        public IActionResult Authentification([FromBody] Utilisateur utilisateur)
        {
            try
            {
                utilisateur.Login = utilisateur.Login.ToLower();
                IActionResult response = Unauthorized();
                utilisateur.Mdp = Utility.HashPassword(utilisateur.Mdp);
                Utilisateur userAuthent = _gestionUtilisateur.Authentification(utilisateur.Login, utilisateur.Mdp);
                if (userAuthent != null)
                {
                    if (userAuthent.Statut.Equals("1"))
                    {
                        var tokenString = BuildToken(userAuthent);
                        userAuthent.Mail = null;
                        response = Ok(new { token = tokenString, user = userAuthent });
                    }
                    else if (userAuthent.Statut.Equals("3"))
                    {
                        response = Ok(new { bloquer = "1" });
                    }
                    else
                    {
                        response = Ok(new { enAttente = "1" });
                    }
                }
                else
                {
                    response = Ok(new { unauthorized = "1" });
                }
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }

        }

        private string BuildToken(Utilisateur utilisateur)
        {
            _config = new ConfigurationBuilder()
                .SetBasePath(Environment.CurrentDirectory)
                .AddJsonFile("appsettings.json")
                .Build();
            var claims = new[] {
                new Claim (JwtRegisteredClaimNames.NameId, utilisateur.Login),
                new Claim (JwtRegisteredClaimNames.Jti, Guid.NewGuid ().ToString ())
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            double dureeSession = 30;

            try
            {
                dureeSession = Convert.ToDouble(_config["DureeSession"]);
            }
            catch (Exception) { }

            var token = new JwtSecurityToken(_config["Jwt:Issuer"],
                _config["Jwt:Issuer"],
                claims,
                expires: DateTime.Now.AddMinutes(dureeSession),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        [HttpGet, Route("validation/{id}"), AllowAnonymous]
        public IActionResult Validate([FromRoute] string id)
        {
            try
            {
                Utilisateur inv = _gestionUtilisateur.GetById(id);
                if (inv != null)
                {
                    _gestionUtilisateur.Validate(id);
                    return Ok(id);
                }
                else
                {
                    throw new Exception("Utilisateur inéxistant");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpPost, Route("addbranchement"), Authorize]
        public IActionResult AddBranchement([FromBody] HistoRoleClient histoRoleClient)
        {
            try
            {
                histoRoleClient.Usr = Utility.GetUserLoginFromHeader(Request).ToLower();
                Utilisateur usr = _gestionUtilisateur.AddContrat(histoRoleClient);
                return Ok(new { utilisateur = usr });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Ok(new { except = ex.Message });
            }
        }

        [HttpPost, Route("enleverbranchement"), Authorize]
        public IActionResult EnleverBranchement([FromBody] HistoRoleClient histoRoleClient)
        {
            try
            {
                histoRoleClient.Usr = Utility.GetUserLoginFromHeader(Request).ToLower();
                Utilisateur usr = _gestionUtilisateur.EnleverBranchement(histoRoleClient);
                return Ok(new { utilisateur = usr });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Ok(new { except = ex.Message });
            }

        }

        [HttpPost, Route("mdpoublie"), AllowAnonymous]
        public IActionResult MotPasseOublieeAsync([FromBody] Utilisateur user)
        {
            try
            {
                user.Login = user.Login.ToLower();
                Utilisateur utilisateur = _gestionUtilisateur.GetByLoginFromLocalDb(new Utilisateur { Login = user.Login });
                if (utilisateur == null)
                {
                    return NotFound("Compte non existant");
                }
                if (utilisateur.Statut != "1")
                {
                    return Problem("Veuillez valider votre compte avant de changer le mot de passe");
                }
                utilisateur.HostValue = Utility.GetBaseUrl();
                var cle = new PasswordOptions
                {
                    RequiredLength = 64,
                    RequiredUniqueChars = 4,
                    RequireDigit = true,
                    RequireLowercase = true,
                    RequireNonAlphanumeric = false,
                    RequireUppercase = true
                };
                utilisateur.Cle = Utility.GenerateRandomPassword(cle);
                _gestionUtilisateur.MotPasseOubliee(utilisateur);
                return Ok(new { retour = true });

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpPost, Route("changempd"), AllowAnonymous]
        public IActionResult ChangeMdp([FromBody] Utilisateur user)
        {
            try
            {
                Utilisateur utilisateur = _gestionUtilisateur.GetById(user.IdString);
                if (utilisateur == null)
                {
                    return NotFound(new { });
                }
                if (!utilisateur.Cle.Equals(user.Cle))
                {
                    return BadRequest(new { });
                }
                utilisateur.Mdp = Utility.HashPassword(user.Mdp);
                _gestionUtilisateur.ChangeMdp(utilisateur);
                return Ok(new { retour = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }

        }

        [HttpPut, Route("modifmpd"), Authorize]
        public IActionResult ModifMdp([FromBody] Utilisateur user)
        {
            try
            {
                user.Login = Utility.GetUserLoginFromHeader(Request).ToLower();
                Utilisateur utilisateur = _gestionUtilisateur.GetByLoginFromLocalDb(user);
                if (utilisateur == null)
                {
                    return NotFound(new { });
                }

                if (string.IsNullOrEmpty(user.CurrentMdp))
                {
                    return BadRequest(new { message = "Le mot de passe actuel est obligatoire." });
                }

                string hashedCurrent = Utility.HashPassword(user.CurrentMdp);
                if (utilisateur.Mdp != hashedCurrent)
                {
                    return BadRequest(new { message = "Mot de passe actuel incorrect." });
                }

                if (user.Mdp == user.CurrentMdp)
                {
                    return BadRequest(new { message = "Le nouveau mot de passe doit être différent du mot de passe actuel." });
                }

                utilisateur.Mdp = Utility.HashPassword(user.Mdp);
                _gestionUtilisateur.ChangeMdp(utilisateur);
                return Ok(new { retour = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }

        }

        [HttpPost, Route("sendmailcontact"), AllowAnonymous]
        public IActionResult SendMailContact([FromBody] Message message)
        {
            try
            {
                _gestionUtilisateur.SendMailContact(message);
                return Ok(new { retour = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpPost, Route("reenvoimailvalid"), AllowAnonymous]
        public IActionResult ReenvoiMailValidationAsync([FromBody] Utilisateur user)
        {
            try
            {
                user.Login = user.Login.ToLower();
                Utilisateur utilisateur = _gestionUtilisateur.GetByLoginFromLocalDb(new Utilisateur { Login = user.Login });
                if (utilisateur == null)
                {
                    return NotFound();
                }
                if (utilisateur.Statut == "1")
                {
                    return Ok(new { exceptMessage = "Compte déjà valide" });
                }
                utilisateur.HostValue = Utility.GetBaseUrl();
                _gestionUtilisateur.ReenvoiMailValidation(utilisateur);
                return Ok(new { retour = true });

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpPut, Route("modifierUser"), Authorize]
        public IActionResult Update([FromBody] Utilisateur utilisateur)
        {
            string logFilePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs", "temp_debug.txt");
            Action<string> log = (msg) => {
                try {
                    string dir = System.IO.Path.GetDirectoryName(logFilePath);
                    if (!System.IO.Directory.Exists(dir)) {
                        System.IO.Directory.CreateDirectory(dir);
                    }
                    string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                    System.IO.File.AppendAllText(logFilePath, $"[{timestamp}] [Controller-Update] {msg}{Environment.NewLine}");
                } catch {}
                try {
                    _logger.LogInformation($"[DEBUG-Controller-Update] {msg}");
                } catch {}
            };

            try
            {
                log("Entering Update()");
                utilisateur.Login = Utility.GetUserLoginFromHeader(Request).ToLower();
                
                log("Loading existing user via GetByLoginFromLocalDb");
                Utilisateur user = _gestionUtilisateur.GetByLoginFromLocalDb(utilisateur);
                log($"User loaded: {(user != null ? user.Login : "null")}");

                if (user != null)
                {
                    log("Calling ModifierUser");
                    var userUpdated = _gestionUtilisateur.ModifierUser(utilisateur);
                    log("ModifierUser returned successfully");
                    userUpdated.Mdp = null;
                    return Ok(new { utilisateur = userUpdated });
                }
                else
                {
                    log("User not found, returning exist = false");
                    return Ok(new { exist = false });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpGet, Route("refreshaccueil"), Authorize]
        public IActionResult RefreshAccueil()
        {
            try
            {
                Utilisateur utilisateur = new Utilisateur { Login = Utility.GetUserLoginFromHeader(Request).ToLower() };
                _gestionUtilisateur.ChargerInformationsAccueil(utilisateur);
                return Ok(utilisateur);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Ok(new { except = ex.Message });
            }

        }

        [HttpPost, Route("corrigeridbase"), AllowAnonymous]
        public IActionResult CorrigerIdBase()
        {
            try
            {
                _gestionUtilisateur.CorrigerIdBase();
                return Ok(new { retour = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpGet, Route("connect"), AllowAnonymous]
        public IActionResult Connect()
        {
            try
            {
                return Ok(new { retour = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

    }
}