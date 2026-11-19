using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ObjetMetier;
using System.Linq;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class LigneFactureController : Controller
    {
        IGestionLigneFacture _gestionLigneFacture;
        IGestionFacture _gestionFacture;
        public LigneFactureController(IGestionLigneFacture gestionLigneFacrure,
        IGestionFacture gestionFacture)
        {
            _gestionLigneFacture = gestionLigneFacrure;
            _gestionFacture = gestionFacture;

        }

        [HttpGet, Route("lignesbyidfacture/{idFacture}")]
        public IActionResult ListByIdFacture([FromRoute] int idFacture)
        {
            Facture fact = _gestionFacture.GetByIdFactBaseAndUser(idFacture.ToString(), Utility.GetUserLoginFromHeader(Request));
            if(fact == null){
                return Unauthorized();
            }
            return Ok(_gestionLigneFacture.ListByIdFacture(idFacture).OrderBy(l => l.Numero).ToList());
        }
    }
}