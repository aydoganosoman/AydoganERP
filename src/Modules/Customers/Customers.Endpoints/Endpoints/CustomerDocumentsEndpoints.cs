using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using BuildingBlocks.Infrastructure.Storage;
using Carter;
using Customers.Application.Features.Documents.Commands.DeleteCustomerDocument;
using Customers.Application.Features.Documents.Commands.UploadCustomerDocument;
using Customers.Application.Features.Documents.Queries.DownloadCustomerDocument;
using Customers.Application.Features.Documents.Queries.ListCustomerDocuments;
using Customers.Application.Features.Documents.Dtos;
using Customers.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Customers.Domain.Enums;

namespace Customers.Endpoints.Endpoints;

public class CustomerDocumentsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customers/{customerId:guid}/documents").WithTags("Customers - Documents");

        group.MapGet("/", async (Guid customerId, CustomerDocumentType? documentType, ISender sender, CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.Send(new ListCustomerDocumentsQuery(customerId, documentType), cancellationToken)))
            .RequirePermission("customer.read");

        group.MapPost("/", async Task<Results<Created<CustomerDocumentDto>, BadRequest<ErrorTitleResponse>>> (
                Guid customerId, HttpRequest httpRequest, ISender sender, CancellationToken cancellationToken) =>
            {
                var form = await httpRequest.ReadFormAsync(cancellationToken);
                var file = form.Files.GetFile("file");
                if (file is null)
                {
                    return TypedResults.BadRequest(new ErrorTitleResponse("Dosya seçilmedi."));
                }

                var docTypeRaw = form["documentType"].FirstOrDefault();
                var documentType = int.TryParse(docTypeRaw, out var parsedType) && Enum.IsDefined(typeof(CustomerDocumentType), parsedType)
                    ? (CustomerDocumentType)parsedType
                    : CustomerDocumentType.Other;

                var title = form["title"].FirstOrDefault() ?? string.Empty;
                var description = form["description"].FirstOrDefault();
                DateOnly? validUntil = DateOnly.TryParse(form["validUntil"].FirstOrDefault(), out var parsedDate)
                    ? parsedDate
                    : null;

                await using var stream = file.OpenReadStream();
                var created = await sender.Send(
                    new UploadCustomerDocumentCommand(
                        customerId,
                        documentType,
                        title,
                        description,
                        validUntil,
                        stream,
                        file.FileName,
                        file.ContentType,
                        file.Length),
                    cancellationToken);

                return TypedResults.Created($"/api/customers/{customerId}/documents/{created.Id}", created);
            })
            .RequirePermission("customer.update")
            .Accepts<UploadCustomerDocumentFormRequest>("multipart/form-data")
            .DisableAntiforgery();

        group.MapGet("/{documentId:guid}", async (
                Guid customerId,
                Guid documentId,
                bool? download,
                HttpContext httpContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new DownloadCustomerDocumentQuery(customerId, documentId), cancellationToken);
                var canInline = !download.GetValueOrDefault()
                    && (result.Meta.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
                        || result.Meta.ContentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase));
                return StoredFileHttpResults.FromDownload(
                    httpContext,
                    result.File,
                    result.Meta.OriginalFileName,
                    inline: canInline);
            })
            .RequirePermission("customer.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/octet-stream");

        group.MapDelete("/{documentId:guid}", async (Guid customerId, Guid documentId, ISender sender, CancellationToken cancellationToken) =>
            {
                await sender.Send(new DeleteCustomerDocumentCommand(customerId, documentId), cancellationToken);
                return TypedResults.NoContent();
            })
            .RequirePermission("customer.update");
    }
}

public record ErrorTitleResponse(string Title);

public record UploadCustomerDocumentFormRequest(
    IFormFile File,
    CustomerDocumentType? DocumentType,
    string? Title,
    string? Description,
    DateOnly? ValidUntil);
