using BuildingBlocks.Application.Common.Storage;

namespace Customers.Application.Features.Documents.Dtos;

public sealed record CustomerDocumentDownload(CustomerDocumentDto Meta, FileDownloadResult? File);
