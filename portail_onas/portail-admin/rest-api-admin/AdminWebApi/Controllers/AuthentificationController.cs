using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using ObjetMetier;
using Microsoft.Extensions.Configuration;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using GestionMetier;

namespace AdminWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    public class AuthentificationController : Controller
    {
        private readonly IGestionAdministrateur _gestionAdministrateur;

        private IConfiguration _config;

        public AuthentificationController(IGestionAdministrateur gestionAdministrateur)
        {
            _gestionAdministrateur = gestionAdministrateur;
        }

        [HttpPost, AllowAnonymous]
        public IActionResult Authentification([FromBody] Administrateur administrateur)
        {
            IActionResult response = Unauthorized();
            administrateur.Password = Utility.HashPassword(administrateur.Password);
            Administrateur AdminAuthent = _gestionAdministrateur.Authentification(administrateur);

            if (AdminAuthent != null)
            {
                if (AdminAuthent.Statut == "0")
                {
                    return StatusCode(403, new {
                        code = "ACCOUNT_BLOCKED",
                        message = "Votre compte est bloqué. Veuillez contacter ladministration ONAS."
                    });
                }
                var tokenString = BuildToken(AdminAuthent);
                AdminAuthent.Password = null;
                response = Ok(new { token = tokenString, Administrateur = AdminAuthent });
            }

            return response;
        }
        
        [HttpPost, Route("isconnected"),Authorize]
        public IActionResult isConnected(){
            return Ok(true);
        }

        private string BuildToken(Administrateur admin)
        {
            _config = new ConfigurationBuilder()
                            .SetBasePath(Environment.CurrentDirectory)
                            .AddJsonFile("appsettings.json")
                            .Build();
            var claims = new[] {
                                new Claim(JwtRegisteredClaimNames.NameId, admin.Login),
                                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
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

    }
}