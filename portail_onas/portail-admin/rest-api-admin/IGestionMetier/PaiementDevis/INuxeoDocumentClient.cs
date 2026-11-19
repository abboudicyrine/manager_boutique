using System.Threading;
using System.Threading.Tasks;

namespace IGestionMetier.PaiementDevis
{
    public interface INuxeoDocumentClient
    {
        Task<byte[]> GetDocumentPdfBytesAsync(string nuxeoPath, CancellationToken cancellationToken = default);
    }
}
