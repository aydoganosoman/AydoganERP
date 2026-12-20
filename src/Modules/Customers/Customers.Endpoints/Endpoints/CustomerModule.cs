using System;
using System.Threading;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using BuildingBlocks.Infrastructure.Storage;
using Carter;
using Customers.Application.Commands;
using Customers.Application.Documents;
using Customers.Application.Queries;
using Customers.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Customers.Endpoints.Endpoints;

public class CustomerModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customers");

        group
            .MapGet(
                "/",
                async (
                    ISender sender,
                    CancellationToken cancellationToken,
                    int page = 1,
                    int pageSize = 20,
                    string? q = null,
                    CustomerType? type = null,
                    CustomerStatus? status = null
                ) => Results.Ok(await sender.Send(new ListCustomersQuery(page, pageSize, q, type, status), cancellationToken))
            )
            .RequirePermission("customer.read");

        // For invoice and despatch forms: active customers with addresses, aliases and branches, at most 20.
        group
            .MapGet(
                "/lookup",
                async (
                    ISender sender,
                    CancellationToken cancellationToken,
                    string? q = null,
                    Guid? id = null,
                    CustomerType? type = null
                ) => Results.Ok(await sender.Send(new LookupCustomersQuery(q, id, type), cancellationToken))
            )
            .RequirePermission("customer.read");

        group
            .MapGet(
                "/check-code",
                async (string code, Guid? excludeCustomerId, ISender sender, CancellationToken cancellationToken) =>
                    Results.Ok(await sender.Send(new CheckCustomerCodeQuery(code, excludeCustomerId), cancellationToken))
            )
            .RequirePermission("customer.read");

        group
            .MapGet(
                "/next-code",
                async (ISender sender, CancellationToken cancellationToken, string prefix = "CRI") =>
                    Results.Ok(new { Code = await sender.Send(new GetNextCustomerCodeQuery(prefix), cancellationToken) })
            )
            .RequirePermission("customer.read");

        group
            .MapGet(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    Results.Ok(await sender.Send(new GetCustomerByIdQuery(id), cancellationToken))
            )
            .RequirePermission("customer.read");

        group
            .MapPost(
                "/",
                async (CreateCustomerCommand command, ISender sender, CancellationToken cancellationToken) =>
                {
                    var customer = await sender.Send(command, cancellationToken);
                    return Results.Created($"/api/customers/{customer.Id}", customer);
                }
            )
            .RequirePermission("customer.create");

        group
            .MapPut(
                "/{id:guid}",
                async (Guid id, UpdateCustomerCommand command, ISender sender, CancellationToken cancellationToken) =>
                    Results.Ok(await sender.Send(command with { Id = id }, cancellationToken))
            )
            .RequirePermission("customer.update");

        group
            .MapPatch(
                "/{id:guid}/status",
                async (Guid id, ChangeStatusRequest request, ISender sender, CancellationToken cancellationToken) =>
                {
                    await sender.Send(new ChangeCustomerStatusCommand(id, request.Status), cancellationToken);
                    return Results.NoContent();
                }
            )
            .RequirePermission("customer.update");

        // ── Customer Documents ───────────────────────────────────────
        group
            .MapGet(
                "/{customerId:guid}/documents",
                async (Guid customerId, CustomerDocumentType? documentType, ISender sender, CancellationToken cancellationToken) =>
                    Results.Ok(await sender.Send(new ListCustomerDocumentsQuery(customerId, documentType), cancellationToken))
            )
            .RequirePermission("customer.read");

        group
            .MapPost(
                "/{customerId:guid}/documents",
                async (Guid customerId, HttpRequest httpRequest, ISender sender, CancellationToken cancellationToken) =>
                {
                    var form = await httpRequest.ReadFormAsync(cancellationToken);
                    var file = form.Files.GetFile("file");
                    if (file is null)
                    {
                        return Results.BadRequest(new { title = "Dosya seçilmedi." });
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

                    return Results.Created($"/api/customers/{customerId}/documents/{created.Id}", created);
                }
            )
            .RequirePermission("customer.update")
            .DisableAntiforgery();

        group
            .MapGet(
                "/{customerId:guid}/documents/{documentId:guid}",
                async (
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
                }
            )
            .RequirePermission("customer.read");

        group
            .MapDelete(
                "/{customerId:guid}/documents/{documentId:guid}",
                async (Guid customerId, Guid documentId, ISender sender, CancellationToken cancellationToken) =>
                {
                    await sender.Send(new DeleteCustomerDocumentCommand(customerId, documentId), cancellationToken);
                    return Results.NoContent();
                }
            )
            .RequirePermission("customer.update");
    }
}

public record ChangeStatusRequest(CustomerStatus Status);
