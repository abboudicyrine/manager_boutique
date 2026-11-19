using Microsoft.AspNetCore.Mvc;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class AbonnementController : Controller
    {
        private readonly IGestionAbonnement _gestionAbonnement;

        public AbonnementController(IGestionAbonnement gestionAbonnement)
        {
            _gestionAbonnement = gestionAbonnement;
        }
    }
}