using System;
using Microsoft.AspNetCore.Mvc;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using ObjetMetier;
using Microsoft.Extensions.Configuration;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    public class AuthentificationController : Controller
    {
        private readonly IGestionClient _gestionClient;

        private IConfiguration _config;

        public AuthentificationController(IGestionClient gestionClient)
        {
            _gestionClient = gestionClient;
        }

        [AllowAnonymous]
        [HttpPost]
        public IActionResult Authentification([FromBody] Client client)
        {
            IActionResult response = Unauthorized();
            Client clientAuthent = _gestionClient.Authentification(client.Reference, client.Mdp);

            if (clientAuthent != null)
            {
                var tokenString = BuildToken(clientAuthent);
                response = Ok(new { token = tokenString, client = clientAuthent });
                //response = Ok(new { client = clientAuthent });

            }

            return response;
        }

        private string BuildToken(Client client)
        {
            _config = new ConfigurationBuilder()
                            .SetBasePath(Environment.CurrentDirectory)
                            .AddJsonFile("appsettings.json")
                            .Build();
            var claims = new[] {
                                new Claim(JwtRegisteredClaimNames.NameId, client.Reference),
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