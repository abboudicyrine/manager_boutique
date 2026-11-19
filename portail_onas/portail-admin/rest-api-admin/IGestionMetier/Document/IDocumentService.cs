using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ObjetMetier.Document;

namespace IGestionMetier.Document
{
    public interface IDocumentService
    {
        Task<ObjetMetier.Document.Document> UploadAsync(
            Stream fileStream,
            string fileName,
            string contentType,
            long size,
            DocumentModule module,
            string entityType,
            string entityId,
            string numeroDossier,
            string citizenId,
            string documentType,
            string operatorUsername,
            CancellationToken cancellationToken = default);

        Task<(Stream FileStream, ObjetMetier.Document.Document Document)> GetFileAsync(
            string documentId,
            string username,
            bool isAdmin,
            CancellationToken cancellationToken = default);

        Task<DocumentPagedResult> SearchAsync(
            DocumentSearchRequest criteria,
            string adminUsername,
            CancellationToken cancellationToken = default);

        Task<DocumentReadPagedResult> SearchUnifiedAsync(
            DocumentSearchRequest criteria,
            string adminUsername,
            CancellationToken cancellationToken = default);

        Task<ObjetMetier.Document.Document> SoftDeleteAsync(
            string documentId,
            string username,
            bool isAdmin,
            string reason,
            CancellationToken cancellationToken = default);

        Task<ObjetMetier.Document.Document> ArchiveAsync(
            string documentId,
            string adminUsername,
            CancellationToken cancellationToken = default);

        Task<ObjetMetier.Document.Document> RestoreAsync(
            string documentId,
            string adminUsername,
            CancellationToken cancellationToken = default);

        Task<DocumentReadDto> GetUnifiedByIdAsync(
            string documentId,
            string username,
            bool isAdmin,
            CancellationToken cancellationToken = default);

        Task<(Stream FileStream, string FileName, string MimeType)> GetUnifiedFileAsync(
            string documentId,
            string username,
            bool isAdmin,
            string action = "DOWNLOAD",
            CancellationToken cancellationToken = default);

        Task<bool> CheckIntegrityAsync(
            string documentId,
            CancellationToken cancellationToken = default);

        Task<DocumentAuditPagedResult> GetUnifiedAuditsAsync(
            string documentId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default);

        Task<DocumentIntegrityResultDto> GetUnifiedIntegrityAsync(
            string documentId,
            CancellationToken cancellationToken = default);

        Task<DocumentIntegritySummaryDto> GetIntegritySummaryAsync(
            CancellationToken cancellationToken = default);

        Task<bool> StartIntegrityScanAsync(
            CancellationToken cancellationToken = default);

        Task<DocumentIntegrityScanStatusDto> GetIntegrityScanStatusAsync(
            CancellationToken cancellationToken = default);
    }
}
