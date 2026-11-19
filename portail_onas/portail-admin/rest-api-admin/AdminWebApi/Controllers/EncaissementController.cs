using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using ObjetMetier;

namespace AdminWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]"), Authorize]
    public class EncaissementController : ControllerBase
    {
        private readonly IGestionEncaissement _gestionEncaissement;

        public EncaissementController(IGestionEncaissement gestionEncaissement)
        {
            _gestionEncaissement = gestionEncaissement;
        }

        [HttpPost, Route("getpaiementbysearch"), AllowAnonymous]
        public List<Encaissement> getPaiementBySearch([FromBody] ChercherPaiement chercherPaiement)
        {
            try
            {
                List<Encaissement> ListPaiement = _gestionEncaissement.GetEncaissementsBysearch(chercherPaiement);
                return ListPaiement;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        [HttpPost, Route("getpaiementNotConfirm")]
        public List<Encaissement> getPaiementNotConfirm([FromBody] ChercherPaiement chercherPaiement)
        {
            try
            {
                List<Encaissement> ListPaiement = _gestionEncaissement.GetEncaissementsNotConfirm(chercherPaiement);
                return ListPaiement;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        [HttpPost, Route("confirmerPaiement")]
        public Encaissement confirmerPaiement([FromBody] InitPaiementTraced initPaiementTraced)
        {
            try
            {
                Encaissement Paiement = _gestionEncaissement.ConfirmerPaiement(initPaiementTraced);
                return Paiement;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
    }
}
