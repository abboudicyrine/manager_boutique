using Microsoft.AspNetCore.Mvc;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using ObjetMetier;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class EncaissementController : Controller
    {
        private readonly IGestionEncaissement _gestionEncaissement;

        public EncaissementController(IGestionEncaissement gestionEncaissement)
        {
            _gestionEncaissement = gestionEncaissement;
        }

        [HttpPost]
        public IActionResult CreateForListFacture([FromBody] Encaissement encaissement)
        {
            _gestionEncaissement.CreateForListFacture(encaissement);
            encaissement.IdString = encaissement.Id.ToString();
            return Ok(new { result = encaissement });
        }

        [HttpGet, Route("getwithlistfacturebyid/{id}")]
        public IActionResult GetWithListFacture([FromRoute] string id)
        {
            string user = Utility.GetUserLoginFromHeader(Request);
            Encaissement encaissement = _gestionEncaissement.GetWithListFacture(id, user);
            if (encaissement == null)
            {
                return Unauthorized();
            }
            if (encaissement.Etat != "1")
            {
                encaissement = new Encaissement();
            }
            return Ok(encaissement);
        }

        /*[HttpGet, Route("intergrerencaissement/{id}"), AllowAnonymous]
        public IActionResult IntegrerEncaissement([FromRoute] string id)
        {
            try
            {
                _gestionEncaissement.IntegrerEncaissement(id);
                return Ok();
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }*/
    }
}