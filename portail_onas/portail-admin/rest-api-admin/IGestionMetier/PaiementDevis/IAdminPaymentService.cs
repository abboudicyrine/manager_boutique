using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ObjetMetier.PaiementDevis;

namespace IGestionMetier.PaiementDevis
{
    public interface IAdminPaymentService
    {
        Task<AdminPaymentSearchResultDto> SearchPaymentsAsync(
            AdminPaymentSearchRequestDto criteria,
            CancellationToken cancellationToken = default);

        Task<AdminPaymentDetailDto> GetPaymentDetailAsync(
            string id,
            CancellationToken cancellationToken = default);

        Task<(Stream FileStream, string ContentType, string FileName)> GetPaymentProofDocumentAsync(
            string id,
            CancellationToken cancellationToken = default);

        Task<(Stream FileStream, string ContentType, string FileName)> GetPaymentCommitmentDocumentAsync(
            string id,
            CancellationToken cancellationToken = default);

        Task<(byte[] FileBytes, string ContentType, string FileName)> GenerateWebPaymentSlipPdfAsync(
            string id,
            CancellationToken cancellationToken = default);

        Task<MarkPaymentProcessedResultDto> MarkProcessedAsync(
            string id,
            string adminLogin,
            string notes,
            CancellationToken cancellationToken = default);

        Task<FacilityPaymentAdminDto> GetFacilityPaymentByDemandeIdAsync(
            string demandeId,
            CancellationToken cancellationToken = default);

        Task<(Stream FileStream, string ContentType, string FileName)> GetFacilityCommitmentByDemandeIdAsync(
            string demandeId,
            CancellationToken cancellationToken = default);
    }
}
