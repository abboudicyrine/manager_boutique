using Microsoft.AspNetCore.Mvc;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class ClientController : Controller
    {
        private readonly IGestionClient _gestionClient;

        public ClientController(IGestionClient gestionClient)
        {
            _gestionClient = gestionClient;
        }

        [HttpGet, Route("isLogged")]
        public IActionResult IsLogged()
        {
            return Ok();
        }
    }
}