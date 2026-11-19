using Microsoft.AspNetCore.Mvc;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class HistoContactPdlController : Controller
    {
        private readonly IGestionHistoContactPdl _gestionHistoContactPdl;

        public HistoContactPdlController(IGestionHistoContactPdl gestionHistoContactPdl)
        {
            _gestionHistoContactPdl = gestionHistoContactPdl;
        }
    }
}