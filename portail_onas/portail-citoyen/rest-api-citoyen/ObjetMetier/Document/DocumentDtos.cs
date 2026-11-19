using System;
using System.Collections.Generic;

namespace ObjetMetier.Document
{
    public class DocumentDto
    {
        public string Id { get; set; }
        public string OriginalFileName { get; set; }
        public string StoredFileName { get; set; }
        public string Extension { get; set; }
        public string MimeType { get; set; }
        public long Size { get; set; }
        public DocumentModule Module { get; set; }
        public string EntityType { get; set; }
        public string EntityId { get; set; }
        public string NumeroDossier { get; set; }
        public string CitizenId { get; set; }
        public string DocumentType { get; set; }
        public string UploadedBy { get; set; }
        public DateTime UploadedAtUtc { get; set; }
        public DocumentStatus Status { get; set; }
        public DocumentValidationStatus ValidationStatus { get; set; }
        public string Sha256 { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAtUtc { get; set; }
    }

    public class DocumentDetailsDto : DocumentDto
    {
        // Reserved for future audit trails or detailed relations
    }

    public class DocumentSearchRequest
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string Search { get; set; }
        public string Module { get; set; }
        public string DocumentType { get; set; }
        public string Status { get; set; }
        public string CitizenId { get; set; }
        public string NumeroDossier { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class DocumentPagedResult
    {
        public List<DocumentDto> Items { get; set; } = new List<DocumentDto>();
        public long TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

    public class DocumentReadPagedResult
    {
        public List<DocumentReadDto> Items { get; set; } = new List<DocumentReadDto>();
        public long TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

    public class DocumentAuditDto
    {
        public string Id { get; set; }
        public string DocumentId { get; set; }
        public string Action { get; set; }
        public string User { get; set; }
        public DateTime DateUtc { get; set; }
        public string OldStatus { get; set; }
        public string NewStatus { get; set; }
        public string Reason { get; set; }
    }

    public class DocumentAuditPagedResult
    {
        public List<DocumentAuditDto> Items { get; set; } = new List<DocumentAuditDto>();
        public long TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

    public class DocumentIntegrityResultDto
    {
        public string DocumentId { get; set; }
        public bool Exists { get; set; }
        public string Status { get; set; }
        public bool SizeMatches { get; set; }
        public bool HashAvailable { get; set; }
        public bool HashMatches { get; set; }
        public DateTime CheckedAtUtc { get; set; }
    }

    public class DocumentIntegritySummaryDto
    {
        public int TotalDocuments { get; set; }
        public int Active { get; set; }
        public int Archived { get; set; }
        public int SoftDeleted { get; set; }
        public int MissingFiles { get; set; }
        public int OrphanFiles { get; set; }
        public DateTime? LastCheckUtc { get; set; }
    }

    public class DocumentIntegrityScanStatusDto
    {
        public string Status { get; set; } // IDLE, RUNNING, COMPLETED, FAILED
        public DateTime? StartedAtUtc { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
        public int CheckedDocuments { get; set; }
    }

    public class ArchiveDocumentRequest
    {
        public string Reason { get; set; }
    }

    public class SoftDeleteDocumentRequest
    {
        public string Reason { get; set; }
    }
}
