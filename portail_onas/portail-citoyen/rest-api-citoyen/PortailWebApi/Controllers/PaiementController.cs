using System;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/obselete/[controller]")]
    public class PaiementController : Controller
    {
        private readonly IGestionPaiement _gestionPaiement;

        public PaiementController(IGestionPaiement gestionPaiement)
        {
            _gestionPaiement = gestionPaiement;
        }

        [HttpGet, Route("notification")]
        [AllowAnonymous]
        public void Notification()
        {
            try
            {
                var query = Request.Query;
                string action = query["Action"];
                string reference = query["Reference"];
                string param = query["Param"];
                string dateSPS = query["dttrx"];
                string tempsSPS = query["tmtrx"];
                string montant = string.Empty;
                string retour = string.Empty;

                switch (action)
                {
                    case "DETAIL":
                        montant = _gestionPaiement.GetMontantEncaissementByRefe(reference);
                        retour = "Reference=" + reference + "&Action=" + action + "&Reponse=" + montant;
                        Response.WriteAsync(retour);
                        break;
                    case "ERREUR":
                        retour = "Reference=" + reference + "&Action=" + action + "&Reponse=OK";
                        if (_gestionPaiement.UpdateReponseSps(reference, action))
                        {
                            Response.WriteAsync(retour);
                        }
                        break;
                    case "ACCORD":
                        if (_gestionPaiement.UpdateEncaissement(reference, action, param))
                        {
                            if(_gestionPaiement.UpdateFactureEncaissees(reference))
                            {
                                retour = "Reference=" + reference + "&Action=" + action + "&Reponse=OK";
                                Response.WriteAsync(retour);
                            }
                        }
                        break;
                    case "REFUS":
                        retour = "Reference=" + reference + "&Action=" + action + "&Reponse=OK";
                        if (_gestionPaiement.UpdateReponseSps(reference, action))
                        {
                            Response.WriteAsync(retour);
                        }
                        break;
                    case "ANNULATION":
                        retour = "Reference=" + reference + "&Action=" + action + "&Reponse=OK";
                        if (_gestionPaiement.UpdateReponseSps(reference, action))
                        {
                            Response.WriteAsync(retour);
                        }
                        break;
                    case "SPSDATA":
                        break;
                    case "PAYFACT":
                        if (_gestionPaiement.UpdateEncaissement(reference, action, param))
                        {
                            retour = "Reference=" + reference + "&Action=" + action + "&Reponse=OK";
                            Response.WriteAsync(retour);
                        }
                        break;
                }
            }
            catch (Exception)
            {
                throw;
            }
        }

        [HttpPost, Route("success")]
        [AllowAnonymous]
        public ActionResult Success()
        {
            StringValues v ;
            Request.Form.TryGetValue("Reference", out v);
            string reference = v.ToString();
            string url = Utility.GetBaseUrl()+"/recu?ref="+ reference;
            return Redirect(url);
        }

        [HttpGet, Route("rejet")]
        [AllowAnonymous]
        public ActionResult Reject()
        {
            string url = Utility.GetBaseUrl() + "/rejet";
            return Redirect(url);
        }


    }
}