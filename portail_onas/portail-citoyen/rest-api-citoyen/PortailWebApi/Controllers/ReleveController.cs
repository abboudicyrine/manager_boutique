using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PortailWebApi.Controllers
{
    [Produces ("application/json")]
    [Route ("api/[controller]"), Authorize]
    public class ReleveController : Controller {
        private readonly IGestionReleve _gestionReleve;
        private readonly IGestionEncaissement _gestionEncaissement;

        public ReleveController (IGestionReleve gestionReleve,
            IGestionEncaissement gestionEncaissement) {
            _gestionReleve = gestionReleve;
            _gestionEncaissement = gestionEncaissement;
        }

        [HttpGet, Route ("test")]
        [AllowAnonymous]
        public string Test () {
            return "Welcome to SLAL";
        }

        [HttpGet, Route ("testinc")]
        [AllowAnonymous]
        public string TestInc () {
            //_gestionEncaissement.TmpIntegrerForPTT();
            return "";
        }

        /*
        [HttpGet, Route("listbypdl/{idPdl}")]
        public IEnumerable<Releve> ListByPdl([FromRoute] string idPdl)
        {
            return _gestionReleve.ListByPdl(idPdl);
        }*/
    }
}