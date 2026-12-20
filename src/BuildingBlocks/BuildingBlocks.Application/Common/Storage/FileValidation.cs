using BuildingBlocks.Application.Common.Exceptions;
using FluentValidation.Results;

namespace BuildingBlocks.Application.Common.Storage;

public sealed record FileValidationRule(
    IReadOnlySet<string> AllowedExtensions,
    IReadOnlySet<string> AllowedContentTypes,
    long MaxSizeBytes,
    bool ValidateMagicBytes = true);

public static class FileValidationPresets
{
    public static readonly FileValidationRule Image = new(
        AllowedExtensions: new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".gif" },
        AllowedContentTypes: new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg",
            "image/png",
            "image/webp",
            "image/gif"
        },
        MaxSizeBytes: 5 * 1024 * 1024,
        ValidateMagicBytes: true);

    public static readonly FileValidationRule Document = new(
        AllowedExtensions: new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".xml", ".jpg", ".jpeg", ".png", ".webp",
            ".xlsx", ".xls", ".docx", ".csv"
        },
        AllowedContentTypes: new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "application/pdf",
            "application/xml",
            "text/xml",
            "image/jpeg",
            "image/png",
            "image/webp",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "application/vnd.ms-excel",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "text/csv",
            "application/csv",
            "text/plain",
            "application/octet-stream"
        },
        MaxSizeBytes: 20 * 1024 * 1024,
        ValidateMagicBytes: true);
}

public static class FileValidator
{
    public static void Validate(FileUploadRequest request, FileValidationRule rule)
    {
        var failures = new List<ValidationFailure>();

        if (request.Length <= 0)
        {
            failures.Add(new ValidationFailure("File", "Dosya boş olamaz."));
        }
        else if (request.Length > rule.MaxSizeBytes)
        {
            var maxMb = Math.Round(rule.MaxSizeBytes / (1024d * 1024d), 1);
            failures.Add(new ValidationFailure("File", $"Dosya boyutu en fazla {maxMb} MB olabilir."));
        }

        var extension = Path.GetExtension(request.FileName)?.ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrEmpty(extension) || !rule.AllowedExtensions.Contains(extension))
        {
            failures.Add(new ValidationFailure("File", $"Desteklenmeyen dosya uzantısı: '{extension}'."));
        }

        if (string.IsNullOrWhiteSpace(request.ContentType) || !rule.AllowedContentTypes.Contains(request.ContentType))
        {
            failures.Add(new ValidationFailure("File", $"Desteklenmeyen içerik türü: '{request.ContentType}'."));
        }

        if (failures.Count == 0 && rule.ValidateMagicBytes && request.Content.CanSeek)
        {
            if (!MatchesSignature(request.Content, extension))
            {
                failures.Add(new ValidationFailure("File", "Dosya içeriği uzantısı ile uyuşmuyor."));
            }
        }

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }
    }

    private static bool MatchesSignature(Stream stream, string extension)
    {
        var originalPosition = stream.Position;
        try
        {
            Span<byte> header = stackalloc byte[16];
            var bytesRead = stream.Read(header);
            var slice = header[..bytesRead];

            return extension switch
            {
                ".jpg" or ".jpeg" => bytesRead >= 3 && slice[0] == 0xFF && slice[1] == 0xD8 && slice[2] == 0xFF,
                ".png" => bytesRead >= 8 && slice[0] == 0x89 && slice[1] == 0x50 && slice[2] == 0x4E && slice[3] == 0x47
                          && slice[4] == 0x0D && slice[5] == 0x0A && slice[6] == 0x1A && slice[7] == 0x0A,
                ".gif" => bytesRead >= 4 && slice[0] == 0x47 && slice[1] == 0x49 && slice[2] == 0x46 && slice[3] == 0x38,
                ".webp" => bytesRead >= 12 && slice[0] == 0x52 && slice[1] == 0x49 && slice[2] == 0x46 && slice[3] == 0x46
                           && slice[8] == 0x57 && slice[9] == 0x45 && slice[10] == 0x42 && slice[11] == 0x50,
                ".pdf" => bytesRead >= 4 && slice[0] == 0x25 && slice[1] == 0x50 && slice[2] == 0x44 && slice[3] == 0x46,
                ".xlsx" or ".docx" => bytesRead >= 4 && slice[0] == 0x50 && slice[1] == 0x4B && slice[2] == 0x03 && slice[3] == 0x04,
                ".xls" => bytesRead >= 4 && slice[0] == 0xD0 && slice[1] == 0xCF && slice[2] == 0x11 && slice[3] == 0xE0,
                ".xml" => StartsWithXml(slice),
                _ => true
            };
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }

    private static bool StartsWithXml(ReadOnlySpan<byte> header)
    {
        var index = 0;
        // Skip optional UTF-8 BOM
        if (header.Length >= 3 && header[0] == 0xEF && header[1] == 0xBB && header[2] == 0xBF)
        {
            index = 3;
        }

        while (index < header.Length && header[index] is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n')
        {
            index++;
        }

        return index < header.Length && header[index] == (byte)'<';
    }
}
