using Microsoft.AspNetCore.Mvc;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class CompteController : Controller
    {
        private readonly IGestionCompte _gestionCompte;

        public CompteController(IGestionCompte gestionCompte)
        {
            _gestionCompte = gestionCompte;
        }
    }
}