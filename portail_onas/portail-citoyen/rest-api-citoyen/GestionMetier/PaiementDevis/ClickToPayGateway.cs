using ObjetMetier;
using ObjetMetier.PaiementDevis;
using IGestionMetier.PaiementDevis;
using System;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;

namespace GestionMetier.PaiementDevis
{
    public class ClickToPayGateway : IClickToPayGateway
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public ClickToPayGateway(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public async Task<InitializePaymentResult> InitializeAsync(
            InitializePaymentRequest request,
            CancellationToken cancellationToken = default)
        {
            var merchantId = _configuration["PaymentProviders:ClickToPay:MerchantId"];
            var secretKey = _configuration["PaymentProviders:ClickToPay:SecretKey"];
            var apiEndpoint = _configuration["PaymentProviders:ClickToPay:ApiEndpoint"];

            if (string.IsNullOrEmpty(merchantId) || string.IsNullOrEmpty(secretKey) || string.IsNullOrEmpty(apiEndpoint))
            {
                throw new InvalidOperationException("ClickToPay API configuration is missing. Gateway is inactive.");
            }

            try
            {
                var client = _httpClientFactory.CreateClient();
                
                // SMT expected payload
                var payload = new
                {
                    MerchantId = merchantId,
                    OrderId = request.InternalTransactionId,
                    Amount = (int)(request.Amount * 1000), // convert to millimes (ONAS DT uses 3 decimals)
                    Currency = request.Currency == "TND" ? "788" : "788", // TND numeric code is 788
                    CallbackUrl = request.CallbackUrl,
                    ReturnUrl = request.ReturnUrl,
                    Signature = ComputeSignature(request.InternalTransactionId, request.Amount, merchantId, secretKey)
                };

                var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
                var response = await client.PostAsync(apiEndpoint + "/initialize", content, cancellationToken);
                
                if (!response.IsSuccessStatusCode)
                {
                    return new InitializePaymentResult
                    {
                        Success = false,
                        ErrorMessage = $"SMT initialization failed with status: {response.StatusCode}"
                    };
                }

                var responseBody = await response.Content.ReadAsStringAsync();
                var apiResult = JsonConvert.DeserializeObject<SmtInitializeResponse>(responseBody);

                return new InitializePaymentResult
                {
                    Success = apiResult.Status == "SUCCESS",
                    ExternalTransactionId = apiResult.TransactionId,
                    RedirectUrl = apiResult.PaymentUrl,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(15)
                };
            }
            catch (Exception ex)
            {
                return new InitializePaymentResult
                {
                    Success = false,
                    ErrorMessage = $"ClickToPay Gateway connection error: {ex.Message}"
                };
            }
        }

        public async Task<VerifyPaymentResult> VerifyAsync(
            string externalTransactionId,
            CancellationToken cancellationToken = default)
        {
            var merchantId = _configuration["PaymentProviders:ClickToPay:MerchantId"];
            var secretKey = _configuration["PaymentProviders:ClickToPay:SecretKey"];
            var apiEndpoint = _configuration["PaymentProviders:ClickToPay:ApiEndpoint"];

            if (string.IsNullOrEmpty(merchantId) || string.IsNullOrEmpty(secretKey) || string.IsNullOrEmpty(apiEndpoint))
            {
                throw new InvalidOperationException("ClickToPay API configuration is missing. Gateway is inactive.");
            }

            try
            {
                var client = _httpClientFactory.CreateClient();
                
                var verifyUrl = $"{apiEndpoint}/verify?merchantId={merchantId}&transactionId={externalTransactionId}&signature={ComputeVerificationSignature(externalTransactionId, merchantId, secretKey)}";
                var response = await client.GetAsync(verifyUrl, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    return new VerifyPaymentResult { Success = false };
                }

                var responseBody = await response.Content.ReadAsStringAsync();
                var apiResult = JsonConvert.DeserializeObject<SmtVerifyResponse>(responseBody);

                return new VerifyPaymentResult
                {
                    Success = apiResult.Status == "APPROVED",
                    ExternalTransactionId = externalTransactionId,
                    AuthorizationCode = apiResult.AuthCode,
                    FailureCode = apiResult.ErrorCode,
                    FailureReason = apiResult.ErrorMessage,
                    CardMask = apiResult.CardMask,
                    Amount = apiResult.Amount / 1000m,
                    Currency = apiResult.Currency == "788" ? "TND" : "TND"
                };
            }
            catch (Exception)
            {
                return new VerifyPaymentResult { Success = false };
            }
        }

        private string ComputeSignature(string orderId, decimal amount, string merchantId, string secretKey)
        {
            // SMT specific signature formula: Hash(merchantId + orderId + (amount*1000) + secretKey)
            var rawData = $"{merchantId}{orderId}{(int)(amount * 1000)}{secretKey}";
            using (var sha256 = SHA256.Create())
            {
                var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(rawData));
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
            }
        }

        private string ComputeVerificationSignature(string transactionId, string merchantId, string secretKey)
        {
            var rawData = $"{merchantId}{transactionId}{secretKey}";
            using (var sha256 = SHA256.Create())
            {
                var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(rawData));
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
            }
        }
    }

    internal class SmtInitializeResponse
    {
        public string Status { get; set; }
        public string TransactionId { get; set; }
        public string PaymentUrl { get; set; }
    }

    internal class SmtVerifyResponse
    {
        public string Status { get; set; }
        public string AuthCode { get; set; }
        public string ErrorCode { get; set; }
        public string ErrorMessage { get; set; }
        public string CardMask { get; set; }
        public int Amount { get; set; }
        public string Currency { get; set; }
    }
}
