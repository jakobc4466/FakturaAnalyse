using System.IO;
using System.Security.Cryptography;
using FakturaAutomation.Application.Contracts;
using Microsoft.Extensions.Hosting;


// umut
namespace FakturaAutomation.Infrastructure.Storage
{
    /// <summary>
    /// Represents FileSystemInvoiceFileStorage.
    /// </summary>
    public sealed class FileSystemInvoiceFileStorage : IInvoiceFileStorage
    {
        private readonly IHostEnvironment _environment;
        private const string InvoiceFolderName = "invoices";

        public FileSystemInvoiceFileStorage(IHostEnvironment environment)
        {
            _environment = environment;
        }

        public async Task<InvoiceFileLocation> SaveAsync(Stream content, string fileName, CancellationToken ct)
        {
            var root = _environment.ContentRootPath ?? "wwwroot";
            var folder = Path.Combine(root, InvoiceFolderName);
            Directory.CreateDirectory(folder);

            var fullPath = Path.Combine(folder, fileName);
            await using var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
            using var sha256 = SHA256.Create();
            var buffer = new byte[81920];
            int bytesRead;
            while ((bytesRead = await content.ReadAsync(buffer.AsMemory(0, buffer.Length), ct)) > 0)
            {
                await fs.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
                sha256.TransformBlock(buffer, 0, bytesRead, null, 0);
            }
            sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            var fileHash = Convert.ToHexString(sha256.Hash ?? Array.Empty<byte>());

            var relativePath = Path.Combine(InvoiceFolderName, fileName).Replace("\\", "/");
            return new InvoiceFileLocation(fullPath, relativePath, fileName, fileHash);
        }

        public Task<InvoiceFileReadResult?> OpenReadAsync(string relativePath, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return Task.FromResult<InvoiceFileReadResult?>(null);
            }

            var root = _environment.ContentRootPath ?? "wwwroot";
            var trimmedPath = relativePath.TrimStart('/', '\\');
            var fullPath = Path.Combine(root, trimmedPath);

            if (!File.Exists(fullPath))
            {
                return Task.FromResult<InvoiceFileReadResult?>(null);
            }

            var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var fileName = Path.GetFileName(fullPath);
            return Task.FromResult<InvoiceFileReadResult?>(new InvoiceFileReadResult(stream, fileName, "application/pdf"));
        }

        public Task DeleteAsync(string relativePath, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return Task.CompletedTask;
            }

            var root = _environment.ContentRootPath ?? "wwwroot";
            var trimmedPath = relativePath.TrimStart('/', '\\');
            var fullPath = Path.Combine(root, trimmedPath);

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            return Task.CompletedTask;
        }

    }
}
