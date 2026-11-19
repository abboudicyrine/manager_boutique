using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ObjetMetier;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class HistoRoleClientController : Controller
    {
        private readonly IGestionHistoRoleClient _gestionHistoRoleClient;
        private ILogger<HistoRoleClientController> _logger;

        public HistoRoleClientController(IGestionHistoRoleClient gestionHistoRoleClient, ILogger<HistoRoleClientController> logger)
        {
            _gestionHistoRoleClient = gestionHistoRoleClient;
            _logger = logger;
        }

        [HttpGet, Route("listbyclient/{idClient}")]
        public IActionResult ListByClient([FromRoute] string idClient)
        {
            try
            {
                return Ok(_gestionHistoRoleClient.ListByClient(idClient));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpGet, Route("listbyuser")]
        public IActionResult ListByUser()
        {
            try
            {
                string login = Utility.GetUserLoginFromHeader(Request).ToLower();
                return Ok(_gestionHistoRoleClient.ListByUser(login));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpGet, Route("synchronameprop"), AllowAnonymous]
        public IActionResult SynchroNameProp()
        {
            try
            {
                _gestionHistoRoleClient.SynchroniserNameProp();
                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }
    }
}