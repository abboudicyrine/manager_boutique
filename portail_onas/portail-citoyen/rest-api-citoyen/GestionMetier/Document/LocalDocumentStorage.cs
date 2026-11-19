using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier.Document;
using Microsoft.Extensions.Options;
using ObjetMetier.Document;

namespace GestionMetier.Document
{
    public class LocalDocumentStorage : IDocumentStorage
    {
        private readonly DocumentStorageSettings _settings;

        public LocalDocumentStorage(IOptions<DocumentStorageSettings> settings)
        {
            _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
        }

        public async Task<string> SaveAsync(Stream fileStream, string folder, string fileName, CancellationToken cancellationToken = default)
        {
            if (fileStream == null) throw new ArgumentNullException(nameof(fileStream));
            if (string.IsNullOrWhiteSpace(folder)) throw new ArgumentException("Folder cannot be empty.", nameof(folder));
            if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("File name cannot be empty.", nameof(fileName));

            var rootPath = _settings.RootPath;
            if (string.IsNullOrWhiteSpace(rootPath))
            {
                throw new InvalidOperationException("Document storage root path is not configured.");
            }

            var cleanFolder = folder.Replace('\\', '/').Trim('/');
            var cleanFileName = Path.GetFileName(fileName);
            var relativePath = $"{cleanFolder}/{cleanFileName}";

            var physicalPath = ResolvePhysicalPath(relativePath);
            var physicalDir = Path.GetDirectoryName(physicalPath);

            if (!Directory.Exists(physicalDir))
            {
                Directory.CreateDirectory(physicalDir);
            }

            using (var fileDest = File.Create(physicalPath))
            {
                await fileStream.CopyToAsync(fileDest, cancellationToken);
            }

            return relativePath;
        }

        public Task<Stream> OpenReadAsync(string storagePath, CancellationToken cancellationToken = default)
        {
            var physicalPath = ResolvePhysicalPath(storagePath);
            if (!File.Exists(physicalPath))
            {
                throw new FileNotFoundException("File not found in storage.", storagePath);
            }

            Stream stream = File.OpenRead(physicalPath);
            return Task.FromResult(stream);
        }

        public Task<bool> ExistsAsync(string storagePath, CancellationToken cancellationToken = default)
        {
            var physicalPath = ResolvePhysicalPath(storagePath);
            return Task.FromResult(File.Exists(physicalPath));
        }

        public Task<bool> DeleteAsync(string storagePath, CancellationToken cancellationToken = default)
        {
            var physicalPath = ResolvePhysicalPath(storagePath);
            if (File.Exists(physicalPath))
            {
                File.Delete(physicalPath);
                return Task.FromResult(true);
            }
            return Task.FromResult(false);
        }

        public Task<long> GetSizeAsync(string storagePath, CancellationToken cancellationToken = default)
        {
            var physicalPath = ResolvePhysicalPath(storagePath);
            if (File.Exists(physicalPath))
            {
                return Task.FromResult(new FileInfo(physicalPath).Length);
            }
            return Task.FromResult(0L);
        }

        private string ResolvePhysicalPath(string storagePath)
        {
            if (string.IsNullOrWhiteSpace(storagePath))
            {
                throw new ArgumentException("Storage path cannot be empty.", nameof(storagePath));
            }

            var rootPath = _settings.RootPath;
            if (string.IsNullOrWhiteSpace(rootPath))
            {
                throw new InvalidOperationException("Document storage root path is not configured.");
            }

            var relativePath = storagePath.Replace('\\', '/').TrimStart('/');
            var fullPath = Path.GetFullPath(Path.Combine(rootPath, relativePath));
            var normalizedRoot = Path.GetFullPath(rootPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

            var comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            if (!fullPath.StartsWith(normalizedRoot, comparison))
            {
                throw new UnauthorizedAccessException("Path traversal detected or access denied.");
            }

            return fullPath;
        }
    }
}
