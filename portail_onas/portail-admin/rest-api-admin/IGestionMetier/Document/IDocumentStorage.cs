using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace IGestionMetier.Document
{
    public interface IDocumentStorage
    {
        Task<string> SaveAsync(Stream fileStream, string folder, string fileName, CancellationToken cancellationToken = default);
        Task<Stream> OpenReadAsync(string storagePath, CancellationToken cancellationToken = default);
        Task<bool> ExistsAsync(string storagePath, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(string storagePath, CancellationToken cancellationToken = default);
        Task<long> GetSizeAsync(string storagePath, CancellationToken cancellationToken = default);
    }
}
