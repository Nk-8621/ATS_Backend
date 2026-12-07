using Ats.Api.Logic.Common.Constants;
using Ats.Api.Logic.CustomExceptions;
using Microsoft.AspNetCore.Http;

namespace Ats.Api.Logic.Helpers
{
    /// <summary>A file that passed UploadedFileValidator: a safe original name, its extension and content type.</summary>
    public record ValidatedFile(string OriginalFileName, string Extension, string ContentType, int SizeBytes);

    /// <summary>
    /// Common checks for every upload (JD, resume, PAN): present, allowed type, up to 500 KB, and the file's
    /// first bytes match its type (so a renamed .exe is not accepted as a .pdf).
    /// Errors are returned as a 400 with the message on <paramref name="field"/>.
    /// </summary>
    public static class UploadedFileValidator
    {
        private const int MaxFileNameLength = 255;

        public static async Task<ValidatedFile> ValidateAsync(
            IFormFile? file,
            IReadOnlyDictionary<string, string> allowedContentTypes,
            string field,
            CancellationToken ct)
        {
            if (file is null || file.Length == 0)
            {
                throw Error(field, "Choose a file to upload.");
            }

            var originalName = Path.GetFileName(file.FileName ?? string.Empty).Trim();
            var extension = Path.GetExtension(originalName).ToLowerInvariant();
            if (!allowedContentTypes.TryGetValue(extension, out var contentType))
            {
                throw Error(field, $"Only {string.Join(", ", allowedContentTypes.Keys)} files are allowed.");
            }
            if (file.Length > FileRules.MaxFileBytes)
            {
                throw Error(field, $"The file is {Math.Ceiling(file.Length / 1024d)} KB. The limit is {FileRules.MaxFileBytes / 1024} KB.");
            }
            if (!await HasExpectedSignatureAsync(file, extension, ct))
            {
                throw Error(field, $"The file does not look like a real {extension.TrimStart('.').ToUpperInvariant()} file.");
            }
            if (originalName.Length > MaxFileNameLength)
            {
                originalName = originalName[..(MaxFileNameLength - extension.Length)] + extension;
            }

            return new ValidatedFile(originalName, extension, contentType, (int)file.Length);
        }

        public static ValidationFailedException Error(string field, string message) =>
            new(new Dictionary<string, string[]> { [field] = [message] }, message);

        private static async Task<bool> HasExpectedSignatureAsync(IFormFile file, string extension, CancellationToken ct)
        {
            var header = new byte[8];
            await using var stream = file.OpenReadStream();
            var read = await stream.ReadAsync(header.AsMemory(0, header.Length), ct);

            bool Starts(params byte[] magic) => read >= magic.Length && header.AsSpan(0, magic.Length).SequenceEqual(magic);

            return extension switch
            {
                ".pdf" => Starts(0x25, 0x50, 0x44, 0x46),                                 // %PDF
                ".docx" => Starts(0x50, 0x4B, 0x03, 0x04),                                // ZIP (PK..)
                ".doc" => Starts(0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1),         // OLE2
                ".jpg" or ".jpeg" => Starts(0xFF, 0xD8, 0xFF),                            // JPEG
                ".png" => Starts(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A),         // PNG
                _ => false
            };
        }
    }
}
