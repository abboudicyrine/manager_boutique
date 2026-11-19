using System;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ObjetMetier;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class PointsDeComptageController : Controller
    {
        private readonly IGestionPointsDeComptage _gestionPointsDeComptage;

        private ILogger<PointsDeComptageController> _logger;

        public PointsDeComptageController(IGestionPointsDeComptage gestionPointsDeComptage, ILogger<PointsDeComptageController> logger)
        {
            _gestionPointsDeComptage = gestionPointsDeComptage;
            _logger = logger;
        }

        [HttpGet, Route("getbyidbase/{idBase}")]
        public IActionResult GetByIdBase([FromRoute] string idBase)
        {
            try
            {
                PointsDeComptage pointsDeComptage = _gestionPointsDeComptage.GetByIdBase(idBase);
                if (!pointsDeComptage.Usr.ToLower().Equals(Utility.GetUserLoginFromHeader(Request)))
                {
                    return Unauthorized();
                }
                return Ok(pointsDeComptage);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpGet, Route("getbyidwithalldetails/{idBase}/{idClient}")]
        public IActionResult GetByIdWithAllDetails([FromRoute] string idBase, [FromRoute] string idClient)
        {
            try
            {
                return Ok(_gestionPointsDeComptage.GetByIdWithAllDetails(idBase, idClient));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpGet, Route("getbyidwithalldetails2/{idBase}")]
        public IActionResult GetByIdWithAllDetails2([FromRoute] string idBase)
        {
            try
            {
                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                return Ok(_gestionPointsDeComptage.GetByIdWithAllDetails2(idBase, login));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }
    }
}