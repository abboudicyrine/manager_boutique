using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ObjetMetier;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class FactureController : Controller
    {
        private readonly IGestionFacture _gestionFacture;
        private ILogger<FactureController> _logger;

        public FactureController(IGestionFacture gestionFacture, ILogger<FactureController> logger)
        {
            _gestionFacture = gestionFacture;
            _logger = logger;
        }

        [HttpGet, Route("getbyidbase/{idBase}")]
        public IActionResult GetByIdBase([FromRoute] string idBase)
        {
            try
            {
                Facture fact = _gestionFacture.GetByIdBase(idBase);
                if (fact == null)
                {
                    return NotFound();
                }
                if (!fact.Usr.ToLower().Equals(Utility.GetUserLoginFromHeader(Request)))
                {
                    return Unauthorized();
                }
                return Ok(fact);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return Problem(ex.Message);
            }
        }

        [HttpGet, Route("listimpbyidclient/{idClient}")]
        public IActionResult ListImpayeesByClient([FromRoute] string idClient)
        {
            try
            {
                return Ok(_gestionFacture.ListImpayeesByClient(idClient));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpGet, Route("listimpbyiduser")]
        public IActionResult ListImpayeesByUser()
        {
            try
            {
                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                List<Facture> list  = _gestionFacture.ListImpayeesByUser(login) ;
                return Ok(list);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpGet, Route("nbreimpbyiduser")]
        public IActionResult NbreImpayeesByUser()
        {
            try
            {
                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                return Ok(_gestionFacture.NbreImpayeesByUtilisateur(login));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }
    }
}