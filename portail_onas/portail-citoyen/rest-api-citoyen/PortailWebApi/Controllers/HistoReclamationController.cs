using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using IGestionMetier;
using ObjetMetier;
using Microsoft.AspNetCore.Authorization;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class HistoReclamationController : Controller
    {
        private readonly IGestionHistoReclamation _gestionHistoReclamation;

        public HistoReclamationController(IGestionHistoReclamation gestionHistoReclamation)
        {
            _gestionHistoReclamation = gestionHistoReclamation;
        }

        [HttpGet, Route("listannulbyclient/{idClient}")]
        public IActionResult ListAnnuleesByClient([FromRoute] string idClient)
        {
            return Ok(_gestionHistoReclamation.ListAnnuleesByClient(idClient));
        }

        [HttpGet, Route("listencoursbyclient/{idClient}")]
        public IActionResult ListEnCoursByClient([FromRoute] string idClient)
        {
            return Ok(_gestionHistoReclamation.ListEnCoursByClient(idClient));
        }

        [HttpGet, Route("listencoursbyuser")]
        public IActionResult ListEnCoursByUser()
        {
            string login = Utility.GetUserLoginFromHeader(Request).ToLower();
            return Ok(_gestionHistoReclamation.ListEnCoursByUser(login));
        }

        [HttpGet, Route("listannulbyuser")]
        public IActionResult ListAnnuleesByUser()
        {
            string login = Utility.GetUserLoginFromHeader(Request).ToLower();
            return Ok(_gestionHistoReclamation.ListAnnuleesByUser(login));
        }
    }
}