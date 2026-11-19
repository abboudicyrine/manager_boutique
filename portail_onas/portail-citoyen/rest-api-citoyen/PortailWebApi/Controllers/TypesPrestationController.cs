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
    [Produces ("application/json")]
    [Route ("api/[controller]"), Authorize]
    public class TypePrestationController : Controller {
        private readonly IGestionTypesPrestation _gestionTypesPrestation;
        private ILogger<TypePrestationController> _logger;
        public TypePrestationController (IGestionTypesPrestation gestionTypesPrestation, ILogger<TypePrestationController> logger) {
            _gestionTypesPrestation = gestionTypesPrestation;
            _logger = logger;
        }

        [HttpGet, Route ("listall")]
        public IActionResult ListAll () {
            try {
                return Ok(_gestionTypesPrestation.ListAll ());
            } catch (Exception ex) {
                _logger.LogError(ex, ex.Message);
                throw;
            }
        }
    }
}