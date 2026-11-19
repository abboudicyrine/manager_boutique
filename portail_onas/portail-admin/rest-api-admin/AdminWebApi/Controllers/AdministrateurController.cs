using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using MongoDB.Driver;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObjetMetier;

namespace AdminWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class AdministrateurController : ControllerBase
    {
        private ILogger<AdministrateurController> _logger;
        private IGestionAdministrateur _gestionAdministrateur;
        private readonly MongoRepository _repository = null;

        private static readonly HashSet<string> AllowedAdminRoles = new()
        {
            "1",
            "2",
            "3",
            "4",
            "5",
            "6",
            "7",
            "ROLE_SUPER_ADMIN"
        };

        private bool ValidateRoles(List<string> roles)
        {
            if (roles == null || !roles.Any())
            {
                return false;
            }
            return roles.All(r => AllowedAdminRoles.Contains(r));
        }

        public AdministrateurController(ILogger<AdministrateurController> logger,
            IGestionAdministrateur gestionAdministrateur,
            IOptions<Settings> settings)
        {
            _logger = logger;
            _gestionAdministrateur = gestionAdministrateur;
            _repository = new MongoRepository(settings);
        }

        [HttpPost, Route("listall")]
        public IActionResult ListAll()
        {
            try
            {
                List<Administrateur> list = _gestionAdministrateur.ListAll();
                return Ok(list);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpPost, Route("changemdp")]
        public IActionResult ChangeMdp([FromBody] Administrateur administrateur){
            try
            {
                administrateur.Password = Utility.HashPassword(administrateur.Password);
                Administrateur admin = _gestionAdministrateur.Authentification(administrateur);
                if(admin!=null){
                    admin.NewPassword = Utility.HashPassword(administrateur.NewPassword);
                    _gestionAdministrateur.ChangeMdp(admin);
                    admin.Password = null;
                    admin.NewPassword = null;
                    return Ok(admin);
                }else{
                    return Ok();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpPost, Route("reinitialiserpsw")]
        public IActionResult ReinitialiserPsw([FromBody] InitTraced initTraced)
        {
            try
            {
                string notHashedPasswd = Utility.GeneratePasswordForReinitPasswd();
                string passwd = Utility.HashPassword(notHashedPasswd);
                Administrateur admin = _gestionAdministrateur.InitialisePassword(initTraced, notHashedPasswd, passwd);
                return Ok(new { password = admin.NewPassword });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpPost, Route("changerstatut")]
        public IActionResult ChangerStatut([FromBody] ChangerStatutDto dto)
        {
            try
            {
                if (dto == null)
                {
                    return NotFound("Requete vide.");
                }

                if (dto.Statut != "0" && dto.Statut != "1")
                {
                    return BadRequest("Statut invalide.");
                }

                var login = GetAdminLogin();
                if (dto.Statut == "0" && !string.IsNullOrEmpty(login) && dto.Login.Equals(login, StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("Vous ne pouvez pas bloquer votre propre compte administrateur.");
                }

                var admin = new Administrateur
                {
                    Login = dto.Login,
                    Statut = dto.Statut
                };

                if (!string.IsNullOrEmpty(dto.Id))
                {
                    if (MongoDB.Bson.ObjectId.TryParse(dto.Id, out MongoDB.Bson.ObjectId objectId))
                    {
                        admin.Id = objectId;
                    }
                    else
                    {
                        admin.IdBase = dto.Id;
                    }
                }

                bool result = _gestionAdministrateur.ChangerStatut(admin);
                if (result)
                {
                    return Ok(true);
                }
                else
                {
                    return NotFound("Administrateur non trouvé.");
                }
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

        [HttpPost, Route("create")]
        public IActionResult Create([FromBody] Administrateur administrateur)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                // Check caller role is super admin (role "1" or contains "1")
                var caller = _repository.administrateur.Find(a => a.Login == login).FirstOrDefault();
                if (caller == null || caller.Statut != "1" || caller.Roles == null || !caller.Roles.Contains("1"))
                {
                    return Forbid();
                }

                if (administrateur == null)
                {
                    return BadRequest("Données invalides.");
                }

                if (string.IsNullOrEmpty(administrateur.IdBase) ||
                    string.IsNullOrEmpty(administrateur.UserName) ||
                    string.IsNullOrEmpty(administrateur.Login) ||
                    string.IsNullOrEmpty(administrateur.Password))
                {
                    return BadRequest("Tous les champs obligatoires doivent être renseignés.");
                }

                if (administrateur.Roles == null || !administrateur.Roles.Any())
                {
                    return BadRequest("Au moins un rôle doit être sélectionné.");
                }

                if (!ValidateRoles(administrateur.Roles))
                {
                    return BadRequest("Un ou plusieurs rôles sélectionnés sont invalides.");
                }

                if (administrateur.Statut != "0" && administrateur.Statut != "1")
                {
                    return BadRequest("Statut invalide.");
                }

                administrateur.Login = administrateur.Login.Trim().ToLower();
                administrateur.IdBase = administrateur.IdBase.Trim();
                administrateur.UserName = administrateur.UserName.Trim();

                // Check duplicate Login
                var existingLogin = _repository.administrateur.Find(a => a.Login == administrateur.Login).FirstOrDefault();
                if (existingLogin != null)
                {
                    return Conflict("Un administrateur avec ce Login existe déjà.");
                }

                // Check duplicate IdBase
                var existingIdBase = _repository.administrateur.Find(a => a.IdBase == administrateur.IdBase).FirstOrDefault();
                if (existingIdBase != null)
                {
                    return Conflict("Un administrateur avec cet Identifiant existe déjà.");
                }

                // Hash password
                administrateur.Password = Utility.HashPassword(administrateur.Password);

                // Insert into db
                _repository.administrateur.InsertOne(administrateur);

                // Return clean dto without password
                var cleanAdmin = new Administrateur
                {
                    Id = administrateur.Id,
                    IdBase = administrateur.IdBase,
                    UserName = administrateur.UserName,
                    Login = administrateur.Login,
                    Roles = administrateur.Roles,
                    Statut = administrateur.Statut
                };

                return Created("", cleanAdmin);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpPut, Route("{id}")]
        public IActionResult Update(string id, [FromBody] UpdateAdministrateurDto dto)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                // Check caller role is super admin (role "1" or contains "1")
                var caller = _repository.administrateur.Find(a => a.Login == login).FirstOrDefault();
                if (caller == null || caller.Statut != "1" || caller.Roles == null || !caller.Roles.Contains("1"))
                {
                    return Forbid();
                }

                if (dto == null || string.IsNullOrEmpty(id))
                {
                    return BadRequest("Données invalides.");
                }

                if (string.IsNullOrEmpty(dto.UserName) || string.IsNullOrEmpty(dto.Login))
                {
                    return BadRequest("Tous les champs obligatoires doivent être renseignés.");
                }

                if (dto.Roles == null || !dto.Roles.Any())
                {
                    return BadRequest("Au moins un rôle doit être sélectionné.");
                }

                if (!ValidateRoles(dto.Roles))
                {
                    return BadRequest("Un ou plusieurs rôles sélectionnés sont invalides.");
                }

                if (dto.Statut != "0" && dto.Statut != "1")
                {
                    return BadRequest("Statut invalide.");
                }

                // Check if admin to update exists
                MongoDB.Bson.ObjectId objectId;
                Administrateur existingAdmin = null;
                if (MongoDB.Bson.ObjectId.TryParse(id, out objectId))
                {
                    existingAdmin = _repository.administrateur.Find(a => a.Id == objectId).FirstOrDefault();
                }
                else
                {
                    existingAdmin = _repository.administrateur.Find(a => a.IdBase == id).FirstOrDefault();
                }

                if (existingAdmin == null)
                {
                    return NotFound("Administrateur non trouvé.");
                }

                // Check uniqueness of login if changed
                var newLogin = dto.Login.Trim().ToLower();
                if (!newLogin.Equals(existingAdmin.Login, StringComparison.OrdinalIgnoreCase))
                {
                    var duplicateLogin = _repository.administrateur.Find(a => a.Login == newLogin && a.Id != existingAdmin.Id).FirstOrDefault();
                    if (duplicateLogin != null)
                    {
                        return Conflict("Un administrateur avec ce Login existe déjà.");
                    }
                }

                // Update properties on the object we send to service
                var adminToUpdate = new Administrateur
                {
                    Id = existingAdmin.Id,
                    IdBase = existingAdmin.IdBase, // keep unchanged
                    UserName = dto.UserName.Trim(),
                    Login = newLogin,
                    Roles = dto.Roles,
                    Statut = dto.Statut
                };

                bool result = _gestionAdministrateur.Update(adminToUpdate);
                if (result)
                {
                    var cleanAdmin = new Administrateur
                    {
                        Id = adminToUpdate.Id,
                        IdBase = adminToUpdate.IdBase,
                        UserName = adminToUpdate.UserName,
                        Login = adminToUpdate.Login,
                        Roles = adminToUpdate.Roles,
                        Statut = adminToUpdate.Statut
                    };
                    return Ok(cleanAdmin);
                }
                else
                {
                    return Problem("Erreur lors de la mise à jour de l'administrateur.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpDelete, Route("{id}")]
        public IActionResult Delete(string id)
        {
            try
            {
                var login = GetAdminLogin();
                if (string.IsNullOrEmpty(login)) return Unauthorized();

                // Check caller role is super admin (role "1" or contains "1")
                var caller = _repository.administrateur.Find(a => a.Login == login).FirstOrDefault();
                if (caller == null || caller.Statut != "1" || caller.Roles == null || !caller.Roles.Contains("1"))
                {
                    return Forbid();
                }

                if (string.IsNullOrEmpty(id))
                {
                    return BadRequest("Identifiant invalide.");
                }

                MongoDB.Bson.ObjectId objectId;
                Administrateur adminToDelete = null;
                if (MongoDB.Bson.ObjectId.TryParse(id, out objectId))
                {
                    adminToDelete = _repository.administrateur.Find(a => a.Id == objectId).FirstOrDefault();
                }
                else
                {
                    adminToDelete = _repository.administrateur.Find(a => a.IdBase == id).FirstOrDefault();
                }

                if (adminToDelete == null)
                {
                    return NotFound("Administrateur non trouvé.");
                }

                // Auto-suppression check
                if (adminToDelete.Login.Equals(login, StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("Vous ne pouvez pas supprimer votre propre compte administrateur.");
                }

                bool result = _gestionAdministrateur.Delete(id);
                if (result)
                {
                    return Ok(new { success = true, message = "L'administrateur a été supprimé avec succès." });
                }
                else
                {
                    return Problem("Erreur lors de la suppression de l'administrateur.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }
    }

    public class ChangerStatutDto
    {
        public string Id { get; set; }
        public string Login { get; set; }
        public string Statut { get; set; }
    }

    public class UpdateAdministrateurDto
    {
        public string Id { get; set; }
        public string UserName { get; set; }
        public string Login { get; set; }
        public List<string> Roles { get; set; }
        public string Statut { get; set; }
    }
}