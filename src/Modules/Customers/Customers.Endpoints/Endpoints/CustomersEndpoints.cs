using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Customers.Application.Features.Customers.Commands.ChangeCustomerStatus;
using Customers.Application.Features.Customers.Commands.CreateCustomer;
using Customers.Application.Features.Customers.Commands.UpdateCustomer;
using Customers.Application.Features.Customers.Queries.CheckCustomerCode;
using Customers.Application.Features.Customers.Queries.GetCustomerById;
using Customers.Application.Features.Customers.Queries.GetNextCustomerCode;
using Customers.Application.Features.Customers.Queries.ListCustomers;
using Customers.Application.Features.Customers.Queries.LookupCustomers;
using Customers.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Customers.Domain.Enums;

namespace Customers.Endpoints.Endpoints;

public class CustomersEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customers").WithTags("Customers - Customers");

        group.MapGet("/", async (
                ISender sender,
                CancellationToken cancellationToken,
                int page = 1,
                int pageSize = 20,
                string? q = null,
                CustomerType? type = null,
                CustomerStatus? status = null) =>
                TypedResults.Ok(await sender.Send(new ListCustomersQuery(page, pageSize, q, type, status), cancellationToken)))
            .RequirePermission("customer.read");

        group.MapGet("/lookup", async (
                ISender sender,
                CancellationToken cancellationToken,
                string? q = null,
                Guid? id = null,
                CustomerType? type = null) =>
                TypedResults.Ok(await sender.Send(new LookupCustomersQuery(q, id, type), cancellationToken)))
            .RequirePermission("customer.read");

        group.MapGet("/check-code", async (
                string code,
                Guid? excludeCustomerId,
                ISender sender,
                CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.Send(new CheckCustomerCodeQuery(code, excludeCustomerId), cancellationToken)))
            .RequirePermission("customer.read");

        group.MapGet("/next-code", async (
                ISender sender,
                CancellationToken cancellationToken,
                string prefix = "CRI") =>
                TypedResults.Ok(new NextCustomerCodeResponse(await sender.Send(new GetNextCustomerCodeQuery(prefix), cancellationToken))))
            .RequirePermission("customer.read");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.Send(new GetCustomerByIdQuery(id), cancellationToken)))
            .RequirePermission("customer.read");

        group.MapPost("/", async (CreateCustomerCommand command, ISender sender, CancellationToken cancellationToken) =>
            {
                var customer = await sender.Send(command, cancellationToken);
                return TypedResults.Created($"/api/customers/{customer.Id}", customer);
            })
            .RequirePermission("customer.create");

        group.MapPut("/{id:guid}", async (Guid id, UpdateCustomerCommand command, ISender sender, CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.Send(command with { Id = id }, cancellationToken)))
            .RequirePermission("customer.update");

        group.MapPatch("/{id:guid}/status", async (Guid id, ChangeStatusRequest request, ISender sender, CancellationToken cancellationToken) =>
            {
                await sender.Send(new ChangeCustomerStatusCommand(id, request.Status), cancellationToken);
                return TypedResults.NoContent();
            })
            .RequirePermission("customer.update");
    }
}

public record ChangeStatusRequest(CustomerStatus Status);
public record NextCustomerCodeResponse(string Code);
