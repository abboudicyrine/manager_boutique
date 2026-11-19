using ObjetMetier;
using ObjetMetier.PaiementDevis;
using IGestionMetier.PaiementDevis;
using System;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier;

namespace GestionMetier.PaiementDevis
{
    public class LocalMockClickToPayGateway : IClickToPayGateway
    {
        public Task<InitializePaymentResult> InitializeAsync(
            InitializePaymentRequest request,
            CancellationToken cancellationToken = default)
        {
            var extTxId = $"SMT-MOCK-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";
            
            // Redirect to a local mock checkout page on the frontend
            // ReturnUrl will be something like http://localhost:4200/branchement/paiement
            var redirectUrl = $"{request.ReturnUrl}/mock-smt-checkout" +
                              $"?paymentId={request.InternalTransactionId}" +
                              $"&amount={request.Amount.ToString("F3")}" +
                              $"&extTxId={extTxId}" +
                              $"&numero={request.NumeroDemande}";

            return Task.FromResult(new InitializePaymentResult
            {
                Success = true,
                ExternalTransactionId = extTxId,
                RedirectUrl = redirectUrl,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15)
            });
        }

        public Task<VerifyPaymentResult> VerifyAsync(
            string externalTransactionId,
            CancellationToken cancellationToken = default)
        {
            // By default, a mock verification returns success.
            // If the user cancels/fails, they return to the failure endpoint which marks it failed.
            return Task.FromResult(new VerifyPaymentResult
            {
                Success = true,
                ExternalTransactionId = externalTransactionId,
                AuthorizationCode = "MOCK-AUTH-12345",
                CardMask = "4000-12XX-XXXX-1111",
                Amount = 0, // In mock we don't strictly enforce amount check, or we can map it
                Currency = "TND"
            });
        }
    }
}
