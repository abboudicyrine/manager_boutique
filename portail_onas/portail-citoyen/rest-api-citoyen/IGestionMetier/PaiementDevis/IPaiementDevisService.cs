using ObjetMetier.PaiementDevis;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ObjetMetier;

namespace IGestionMetier.PaiementDevis
{
    public interface IPaiementDevisService
    {
        Task<PaymentQuoteContextDto> GetQuoteContextAsync(
            string demandeId, 
            string username, 
            CancellationToken cancellationToken = default);

        Task<FacilitySimulationResultDto> SimulateFacilityAsync(
            FacilitySimulationRequestDto request, 
            string username, 
            CancellationToken cancellationToken = default);

        Task<InitializePaymentResultDto> InitializeWebPaymentAsync(
            InitializePaymentRequestDto request, 
            string username, 
            string baseUrl, 
            CancellationToken cancellationToken = default);

        Task<PaymentTransaction> UploadPaymentProofAsync(
            string paymentId, 
            string paymentMethod, 
            string reference, 
            string fileName, 
            Stream fileStream, 
            string contentType, 
            long size, 
            string username, 
            string quoteId = null,
            CancellationToken cancellationToken = default);

        Task<PaymentTransaction> GenerateFacilityCommitmentAsync(
            string demandeId, 
            string quoteId, 
            decimal firstPaymentAmount, 
            int durationYears, 
            string username, 
            CancellationToken cancellationToken = default);

        Task<PaymentTransaction> UploadFacilityCommitmentAsync(
            string paymentId, 
            string fileName, 
            Stream fileStream, 
            string contentType, 
            long size, 
            string username, 
            CancellationToken cancellationToken = default);

        Task<FacilityCommitmentDto> UploadFacilityCommitmentByQuoteAsync(
            string quoteId,
            string demandeId,
            decimal firstPaymentAmount,
            int durationYears,
            string fileName,
            Stream fileStream,
            string contentType,
            long size,
            string username,
            CancellationToken cancellationToken = default);

        Task<(Stream FileStream, string MimeType, string FileName)> GetFacilityCommitmentDocumentAsync(
            string paymentId, 
            string username, 
            CancellationToken cancellationToken = default);

        Task<(Stream FileStream, string MimeType, string FileName)> GetFacilityCommitmentDocumentByQuoteAsync(
            string quoteId,
            string username,
            CancellationToken cancellationToken = default);

        Task<FacilityCommitmentDto> GetFacilityCommitmentStatusByQuoteAsync(
            string quoteId,
            string username,
            CancellationToken cancellationToken = default);

        Task<FacilityValidationResultDto> ValidateFacilityByQuoteAsync(
            string quoteId,
            string username,
            string demandeId = null,
            CancellationToken cancellationToken = default);

        Task<(Stream FileStream, string MimeType, string FileName)> GetQuotePdfAsync(
            string demandeId, 
            string quoteId, 
            string username, 
            CancellationToken cancellationToken = default);

        Task<bool> ProcessSmtCallbackAsync(
            string paymentId, 
            string externalTransactionId, 
            string responseCode, 
            string authCode, 
            string failureReason, 
            CancellationToken cancellationToken = default);

        Task<PaymentTransaction> GetPaymentTransactionAsync(
            string paymentId, 
            string username, 
            CancellationToken cancellationToken = default);

        Task<PaymentFacilitySettings> GetFacilitySettingsAsync(
            CancellationToken cancellationToken = default);

        Task UpdateFacilitySettingsAsync(
            PaymentFacilitySettings settings, 
            string updatedBy, 
            CancellationToken cancellationToken = default);
    }
}
