using System;
using System.Collections.Generic;
using System.Linq;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObjetMetier;

namespace AdminWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class AdminTraceController : ControllerBase
    {
        private ILogger<AdminTraceController> _logger;
        private IGestionAdminTrace<AdminTrace> _gestionAdminTrace;
        private readonly MongoRepository _repository = null;
        public AdminTraceController(ILogger<AdminTraceController> logger,
            IGestionAdminTrace<AdminTrace> gestionAdminTrace,
            IOptions<Settings> settings)
        {
            _logger = logger;
            _gestionAdminTrace = gestionAdminTrace;
            _repository = new MongoRepository(settings);
        }

        [HttpPost, Route("listrecherche")]
        public IActionResult ListSelonRecherche(RechercheTrace rechercheTrace)
        {
            try
            {
                List<AdminTrace> list = _gestionAdminTrace.ListSelonRecherche(rechercheTrace);
                return Ok(list);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpGet, Route("listactions")]
        public IActionResult ListAction()
        {
            List<ActionTrace> list = new List<ActionTrace>();
            List<ActionEnum> listEnum = Enum.GetValues(typeof(ActionEnum)).Cast<ActionEnum>().ToList();
            ActionTrace at = null;
            listEnum.ForEach(a =>
            {
                if ((int)a == 3 || (int)a == 5 || (int)a == 6 || (int)a == 7)
                {
                    at = new ActionTrace();
                    at.Id = (int)a;
                    at.Libelle = a.ToString();
                    list.Add(at);
                }

            });
            return Ok(list);
        }

        [HttpGet, Route("listdomaines")]
        public IActionResult ListDomaine()
        {
            List<DomainTrace> list = new List<DomainTrace>();
            List<DomaineEnum> listEnum = Enum.GetValues(typeof(DomaineEnum)).Cast<DomaineEnum>().ToList();
            DomainTrace dt = null;
            listEnum.ForEach(d =>
            {
                dt = new DomainTrace();
                dt.Id = (int)d;
                dt.Libelle = d.ToString();
                list.Add(dt);
            });
            return Ok(list);
        }
    }
}