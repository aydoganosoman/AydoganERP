namespace Inventory.Application.Features.Reports.Dtos;

public record FileExportResult(byte[] Content, string ContentType, string FileName);
