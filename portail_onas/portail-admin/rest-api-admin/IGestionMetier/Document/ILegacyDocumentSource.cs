using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ObjetMetier.Document;

namespace IGestionMetier.Document
{
    public interface ILegacyDocumentSource
    {
        Task<List<DocumentReadDto>> SearchLegacyDocumentsAsync(DocumentSearchRequest criteria, CancellationToken cancellationToken = default);
    }
}
