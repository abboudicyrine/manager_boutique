using ObjetMetier.PaiementDevis;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using ObjetMetier;

namespace PortailWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/[controller]")]
    public class NewPaiementController : Controller
    {
        private readonly IGestionPaiement _gestionPaiement;
        private readonly IGestionEncaissement _gestionEncaissement;
        private IConfiguration _configuration;

        private readonly ILogger<NewPaiementController> _logger;

        public NewPaiementController(IGestionPaiement gestionPaiement,
            IGestionEncaissement gestionEncaissement,
            ILogger<NewPaiementController> logger)
        {
            _gestionPaiement = gestionPaiement;
            _gestionEncaissement = gestionEncaissement;
            _logger = logger;
        }

        [HttpPost, Route("proceedpay")]
        [AllowAnonymous]
        public async Task<ActionResult> ProceedPayAsync([FromBody] Encaissement encaissement)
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
                encaissement.Type = "SMT";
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

                string baseSmtUrl = _configuration["SmtAccount:RegisterUrl"];
                string login = _configuration["SmtAccount:Login"];
                string password = _configuration["SmtAccount:Password"];
                string currency = _configuration["SmtAccount:Currency"]; ;
                string successUrl = Utility.GetBaseUrl() + "/api/newpaiement/successpay/" + encaissement.IdString;
                string rejectUrl = Utility.GetBaseUrl() + "/api/newpaiement/rejectpay/" + encaissement.IdString;

                string urlRestSmt = String.Format(baseSmtUrl + "?userName={0}&password={1}&orderNumber={2}&amount={3}&currency={4}&returnUrl={5}&failUrl={6}",
                    login, password, encaissement.IdString, encaissement.Montant.Replace(".", "").Replace(",", ""), currency, successUrl, rejectUrl);

                string content = await GetResponseRestSmtAsync(urlRestSmt);
                try
                {
                    ResponsePay responsePay = JsonConvert.DeserializeObject<ResponsePay>(content);
                    encaissement.ExternalOrderId = responsePay.orderId;
                    _gestionEncaissement.UpdateExternalOrderId(encaissement);
                    return Ok(new { formUrl = responsePay.formUrl });
                }
                catch (Exception ex1)
                {
                    throw ex1;
                    //return Problem("Problème lors de l'opération de paiement.");
                }
            }
            catch (Exception exg)
            {
                _logger.LogError(exg, "Problème général lors de l'opération de paiement.");
                return Problem("Problème général lors de l'opération de paiement.");
            }

        }

        [HttpGet, Route("successpay/{id}")]
        [AllowAnonymous]
        public async Task<ActionResult> SuccessPayAsync([FromRoute] string id)
        {
            string orderId = Request.Query["orderId"].ToString();
            string lang = Request.Query["lang"].ToString();
            string content = await GetOrderStatusResponseAsync(orderId, lang);
            var responseOrderStatus = JsonConvert.DeserializeObject<ResponseOrderStatus>(content);
            RedirectResult redirectResult = null;
            _logger.LogInformation("hkhsecure : " + responseOrderStatus);
            if (responseOrderStatus != null && !String.IsNullOrEmpty(responseOrderStatus.approvalCode))
            {
                bool retour = _gestionEncaissement.ValidateEncaissement(id, responseOrderStatus);
                if (retour)
                {
                    string url = Utility.GetBaseUrl() + "/recu?ref=" + id;
                    redirectResult = new RedirectResult(url, true);
                }
                else
                {
                    string url = Utility.GetBaseUrl() + "/rejet?msg=" + "Opération non permise";
                    redirectResult = new RedirectResult(url, true);
                }

            }
            else
            {
                string url = Utility.GetBaseUrl() + "/rejet?msg=" + "Opération non permise";
                redirectResult = new RedirectResult(url, true);
            }
            return redirectResult;
        }

        [HttpGet, Route("rejectpay/{id}")]
        [AllowAnonymous]
        public async Task<ActionResult> RejectPayAsync([FromRoute] string id)
        {
            string orderId = Request.Query["orderId"].ToString();
            string lang = Request.Query["lang"].ToString();
            string content = await GetOrderStatusResponseAsync(orderId, lang);
            var responseOrderStatus = JsonConvert.DeserializeObject<ResponseOrderStatus>(content);
            _gestionEncaissement.RejectEncaissement(id, responseOrderStatus);
            string url = Utility.GetBaseUrl() + "/rejet?msg=" + responseOrderStatus.ErrorMessage;
            RedirectResult redirectResult = new RedirectResult(url, true);
            return redirectResult;
        }

        private async Task<string> GetOrderStatusResponseAsync(string orderId, string lang)
        {
            _configuration = new ConfigurationBuilder()
                .SetBasePath(Environment.CurrentDirectory)
                .AddJsonFile("appsettings.json")
                .Build();
            string baseSmtUrl = _configuration["SmtAccount:OrderStatusUrl"];
            string login = _configuration["SmtAccount:Login"];
            string password = _configuration["SmtAccount:Password"];
            string urlRestSmt = String.Format(baseSmtUrl + "?orderId={0}&language={1}&password={2}&userName={3}",
                orderId, lang, password, login);
            string content = await GetResponseRestSmtAsync(urlRestSmt);
            return content;
        }

        private async Task<string> GetResponseRestSmtAsync(string url)
        {
            HttpClient restClient = new HttpClient();
            var httpResponse = await restClient.GetAsync(url);
            if (!httpResponse.IsSuccessStatusCode)
            {
                _logger.LogError(String.Format("Erreur consommation du webservice URL:{0}", url));
            }
            var content = await httpResponse.Content.ReadAsStringAsync();
            return content;
        }

    }
}