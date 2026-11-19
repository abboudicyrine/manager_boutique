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
    public class ReclamationController : Controller
    {
        IGestionReclamation _gestionReclamation;
        IGestionAbonnement _gestionAbonnement;
        IGestionTypesPrestation _gestionTypesPrestation;
        IGestionHistoReclamation _gestionHistoReclamation;
        ILogger<ReclamationController> _logger;
        public ReclamationController(IGestionReclamation gestionReclamation,
        IGestionAbonnement gestionAbonnement,
        IGestionTypesPrestation gestionTypesPrestation,
        IGestionHistoReclamation gestionHistoReclamation,
        ILogger<ReclamationController> logger)
        {
            _gestionReclamation = gestionReclamation;
            _gestionAbonnement = gestionAbonnement;
            _gestionTypesPrestation = gestionTypesPrestation;
            _gestionHistoReclamation = gestionHistoReclamation;
            _logger = logger;
        }

        [HttpPost, Route("create")]
        public IActionResult Create([FromBody] Reclamation reclamation)
        {
            try
            {
                reclamation.Usr = Utility.GetUserLoginFromHeader(Request);
                if (!_gestionReclamation.PrepareReclamation(reclamation))
                {
                    return Unauthorized();
                }
                _gestionReclamation.Create(reclamation);
                Int32 nbre = _gestionHistoReclamation.NbreEnCoursByUtilisateur(reclamation.Usr);
                return Ok(new { retour = true, nbreEnCours = nbre });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpPost, Route("recuplastmrdbyspt")]
        public IActionResult RecupLastMrdBySpt([FromBody] SimulationFacture simulationFacture)
        {
            try
            {
                Abonnement abn = _gestionAbonnement.GetByPdlAndUsr(simulationFacture.SptId.ToString(), Utility.GetUserLoginFromHeader(Request));
                if (abn == null)
                {
                    return Unauthorized();
                }
                _gestionReclamation.RecupLastMrdBySpt(simulationFacture);
                return Ok(simulationFacture);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpPost, Route("simulationfacture")]
        public IActionResult SimulationFacture([FromBody] SimulationFacture simulationFacture)
        {
            try
            {
                Abonnement abn = _gestionAbonnement.GetByPdlAndUsr(simulationFacture.SptId.ToString(), Utility.GetUserLoginFromHeader(Request));
                if (abn == null)
                {
                    return Unauthorized();
                }
                _gestionReclamation.SimulationFacture(simulationFacture);
                return Ok(simulationFacture);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }
    }
}