using ObjetMetier;
namespace ObjetMetier.PaiementDevis {
    public class ResponseOrderStatus {
        public int OrderStatus { get; set; }
        public int ErrorCode { get; set; }
        public string ErrorMessage { get; set; }
        public string OrderNumber { get; set; }
        public string Pan { get; set; }
        public int expiration { get; set; }
        public string cardholderName { get; set; }
        public double amount { get; set; }
        public int currency { get; set; }
        public string approvalCode { get; set; }
        public string authCode { get; set; }
        public string ip { get; set; }
        public string clientId { get; set; }
        public string bindingId { get; set; }
    }
}