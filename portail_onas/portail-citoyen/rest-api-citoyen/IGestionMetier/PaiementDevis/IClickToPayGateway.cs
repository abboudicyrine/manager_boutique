using ObjetMetier;
using ObjetMetier.PaiementDevis;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace IGestionMetier.PaiementDevis
{
    public interface IClickToPayGateway
    {
        Task<InitializePaymentResult> InitializeAsync(
            InitializePaymentRequest request,
            CancellationToken cancellationToken = default);

        Task<VerifyPaymentResult> VerifyAsync(
            string externalTransactionId,
            CancellationToken cancellationToken = default);
    }

    public class InitializePaymentRequest
    {
        public string InternalTransactionId { get; set; }
        public string NumeroDemande { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "TND";
        public string CallbackUrl { get; set; }
        public string ReturnUrl { get; set; }
    }

    public class InitializePaymentResult
    {
        public bool Success { get; set; }
        public string ExternalTransactionId { get; set; }
        public string RedirectUrl { get; set; }
        public string ErrorMessage { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    public class VerifyPaymentResult
    {
        public bool Success { get; set; }
        public string ExternalTransactionId { get; set; }
        public string AuthorizationCode { get; set; }
        public string FailureCode { get; set; }
        public string FailureReason { get; set; }
        public string CardMask { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
    }
}
