using ObjetMetier;
namespace ObjetMetier.PaiementDevis {
    public class ResponsePay {
        public string orderId { get; set; }
        public string formUrl { get; set; }
        public string errorCode { get; set; }
        public string errorMessage { get; set; }
    }
}

