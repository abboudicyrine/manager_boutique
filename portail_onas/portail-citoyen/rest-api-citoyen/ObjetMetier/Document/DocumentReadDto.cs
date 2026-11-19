using System;

namespace ObjetMetier.Document
{
    public class DocumentReadDto
    {
        public string Id { get; set; } // Identifiant stable (ex: LEGACY|BRANCHEMENT|{entityId}|{code})
        public string Source { get; set; } // "CENTRAL" | "LEGACY"

        public DocumentModule Module { get; set; }
        public string EntityType { get; set; }
        public string EntityId { get; set; }
        public string NumeroDossier { get; set; }
        public string CitizenId { get; set; }
        public string DocumentType { get; set; }

        public string OriginalFileName { get; set; }
        public string Extension { get; set; }
        public string MimeType { get; set; }
        public long Size { get; set; }

        public string UploadedBy { get; set; }
        public DateTime UploadedAtUtc { get; set; }

        public DocumentStatus Status { get; set; }

        public bool CanPreview { get; set; }
        public bool CanDownload { get; set; }
    }
}
