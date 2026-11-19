using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ObjetMetier;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    public class PttPaiementController : Controller
    {
        private readonly IGestionPaiement _gestionPaiement;
        private readonly IGestionEncaissement _gestionEncaissement;
        private readonly IGestionUtilisateur _gestionUtilisateur;
        private IConfiguration _configuration;
        private readonly ILogger<NewPaiementController> _logger;
        private readonly IWebHostEnvironment _env;

        public PttPaiementController(IGestionPaiement gestionPaiement,
            IGestionEncaissement gestionEncaissement,
            IGestionUtilisateur gestionUtilisateur,
            ILogger<NewPaiementController> logger,
            IWebHostEnvironment env)
        {
            _gestionPaiement = gestionPaiement;
            _gestionEncaissement = gestionEncaissement;
            _gestionUtilisateur = gestionUtilisateur;
            _logger = logger;
            _env = env;
        }

        [HttpPost, Route("proceedpay")]
        [AllowAnonymous]
        public async Task<ActionResult> ProceeedPay([FromBody] Encaissement encaissement)
        {
            try
            {
                _configuration = new ConfigurationBuilder()
                    .SetBasePath(Environment.CurrentDirectory)
                    .AddJsonFile("appsettings.json")
                    .Build();
                string activeServiceEnc = _configuration["ActiverServiceEnc"];
                if (string.IsNullOrEmpty(activeServiceEnc))
                {
                    activeServiceEnc = "1";
                }

                if (activeServiceEnc == "0")
                {
                    return Ok(new { messageExcept = "1" });
                }
                encaissement.Usr = Utility.GetUserLoginFromHeader(Request).ToLower();
                encaissement.Type = "PTT";
                Utilisateur utilisateur =  _gestionUtilisateur.GetByLoginFromLocalDb(new Utilisateur{Login=encaissement.Usr});
                long order = _gestionEncaissement.GetCountEncPttByUsr(encaissement.Usr) + 1;
                String orderUsr = utilisateur.IdBase + '0' + order;
                encaissement.IdForPtt = Convert.ToInt64(orderUsr).ToString("#00000000000000000000");
                try
                {
                    _gestionEncaissement.PrepareEncaissement(encaissement);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, ex.Message);
                    return Unauthorized();
                }
                _gestionEncaissement.CreateForListFacture(encaissement);
                encaissement.IdString = encaissement.Id.ToString();

                var url = _configuration["PttAccount:UrlTransactCgi"];
                HttpClient restClient = new HttpClient();
                IList<KeyValuePair<string, string>> nameValueCollection = new List<KeyValuePair<string, string>> { { new KeyValuePair<string, string> ("id_tr", encaissement.IdForPtt) },
                    { new KeyValuePair<string, string> ("nom_client", encaissement.Usr) },
                    { new KeyValuePair<string, string> ("nom_commercant", _configuration["PttAccount:NomCommercant"]) },
                    { new KeyValuePair<string, string> ("objet", _configuration["PttAccount:Objet"]) },
                    { new KeyValuePair<string, string> ("carte_edinar", encaissement.WithCarteEdinar) },
                };
                _logger.LogInformation("hkh est ici avant TransactCgi : " + string.Format("{0}|{1}|{2}|{3}|{4}", url, encaissement.Usr, _configuration["PttAccount:NomCommercant"], _configuration["PttAccount:Objet"], encaissement.WithCarteEdinar));
                var httpResponse = await restClient.PostAsync(url, new FormUrlEncodedContent(nameValueCollection));
                if (!httpResponse.IsSuccessStatusCode)
                {
                    _logger.LogError(String.Format("Erreur consommation du webservice URL:{0}", url));
                }
                var content = await httpResponse.Content.ReadAsStringAsync();
                _logger.LogInformation("hkh est iciaprès TransactCgi", content);
                string urlPay = Utility.GetBaseUrl() + "/api/pttpaiement/pay";
                content = content.Replace("pay.cgi", urlPay);
                _gestionEncaissement.UpdateResponsePttByIdPtt(encaissement.IdForPtt, content);
                return Ok(new { html = content, idPtt = encaissement.IdForPtt });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }

        }

        [HttpPost, Route("pay")]
        [AllowAnonymous]
        public async Task<ActionResult> Pay()
        {
            try
            {
                IList<KeyValuePair<string, string>> nameValueCollection = new List<KeyValuePair<string, string>> { { new KeyValuePair<string, string> ("n_carte", Request.Form["n_carte"]) },
                    { new KeyValuePair<string, string> ("c_conf", Request.Form["c_conf"]) },
                    { new KeyValuePair<string, string> ("mois", Request.Form["mois"]) },
                    { new KeyValuePair<string, string> ("annee", Request.Form["annee"]) },
                    { new KeyValuePair<string, string> ("carte_edinar", Request.Form["carte_edinar"]) },
                    { new KeyValuePair<string, string> ("id_tr", Request.Form["id_tr"]) },
                    { new KeyValuePair<string, string> ("url", Request.Form["url"]) },
                    { new KeyValuePair<string, string> ("N_sess", Request.Form["N_sess"]) },
                    { new KeyValuePair<string, string> ("facture", Request.Form["facture"]) },
                    { new KeyValuePair<string, string> ("nom_client", Request.Form["nom_client"]) },
                    { new KeyValuePair<string, string> ("nom_commercant", Request.Form["nom_commercant"]) },
                    { new KeyValuePair<string, string> ("theimage1", Request.Form["theimage1"]) },
                };

                _configuration = new ConfigurationBuilder()
                    .SetBasePath(Environment.CurrentDirectory)
                    .AddJsonFile("appsettings.json")
                    .Build();

                string url = _configuration["PttAccount:UrlPayCgi"];
                HttpClient restClient = new HttpClient();
                _logger.LogInformation("hkh ptt avant pay :" + String.Format("{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}|{9}|{10}|{11}|{12}",
                    url,
                    Request.Form["n_carte"],
                    Request.Form["c_conf"],
                    Request.Form["mois"],
                    Request.Form["annee"],
                    Request.Form["carte_edinar"],
                    Request.Form["id_tr"],
                    Request.Form["url"],
                    Request.Form["N_sess"],
                    Request.Form["facture"],
                    Request.Form["nom_client"],
                    Request.Form["nom_commercant"],
                    Request.Form["theimage1"]));
                var httpResponse = await restClient.PostAsync(url, new FormUrlEncodedContent(nameValueCollection));
                if (!httpResponse.IsSuccessStatusCode)
                {
                    _logger.LogError(String.Format("Erreur consommation du webservice URL:{0}", url));
                }

                string content = await httpResponse.Content.ReadAsStringAsync();
                _logger.LogInformation("hkh ptt après pay : " + content);
                string url2 = "";
                if (string.IsNullOrEmpty(content.Trim()))
                {
                    Encaissement enc = _gestionEncaissement.GetByIdForPtt(Request.Form["id_tr"].ToString());
                    url2 = Utility.GetBaseUrl() + "/recu?ref=" + enc.Id.ToString();
                    //url2 = Utility.GetBaseUrl () + "/imprimepttrecu?idref=" + Request.Form["id_tr"].ToString ();
                }
                else
                {
                    _gestionEncaissement.UpdateErreurPttByIdPtt(Request.Form["id_tr"], content);
                    url2 = Utility.GetBaseUrl() + "/rejetptt?error=" + Request.Form["id_tr"].ToString();
                }
                RedirectResult redirectResult = new RedirectResult(url2, true);
                return redirectResult;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                throw ex;
            }
        }

        [HttpGet, Route("verifEncaissement/{idref}")]
        [AllowAnonymous]
        public IActionResult verifEncaissementValide(string idref)
        {
            try
            {
                Encaissement encaissement = _gestionEncaissement.GetByIdForPtt(idref);
                if (encaissement != null)
                {
                    return Ok(encaissement);
                }
                else
                {
                    return Ok();
                }

            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        [HttpGet, Route("setcmd")]
        [AllowAnonymous]
        public void SetCmd()
        {
            _configuration = new ConfigurationBuilder()
                .SetBasePath(Environment.CurrentDirectory)
                .AddJsonFile("appsettings.json")
                .Build();
            string idTr = Request.Query["id_tr"].ToString();
            Encaissement enc = _gestionEncaissement.GetByIdForPtt(idTr);
            string facture = String.Format("{0}{1}{2}", "0", DateTime.Now.DayOfYear.ToString("#000"), (DateTime.Now.Year - 2000).ToString("#00"));
            string typeDoc = _configuration["PttAccount:TypeDoc"];
            string codeMarchant = _configuration["PttAccount:CodeMarchant"];
            string transaction = String.Format("{0}|{1}|{2}|{3}|{4}", idTr, facture, typeDoc, enc.Montant, codeMarchant);
            _logger.LogInformation("hkh ptt à setcmd : " + transaction);
            Response.WriteAsync(transaction);
        }

        [HttpGet, Route("getcmd")]
        [AllowAnonymous]
        public ActionResult GetCmd()
        {
            string idTr = Request.Query["id_tr"].ToString();
            string refPay = Request.Query["ref_pay"].ToString();
            string numFact = Request.Query["num_fact"].ToString();
            string montant = Request.Query["montant"].ToString();
            _logger.LogInformation("hkh ptt à getcmd : " + String.Format("{0}|{1}|{2}|{3}", idTr, refPay, numFact, montant));
            Encaissement enc = _gestionEncaissement.ValidateEncaissementForPtt(idTr, refPay);
            return Ok();
        }
    }
}