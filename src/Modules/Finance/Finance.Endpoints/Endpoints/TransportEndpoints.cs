using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.Transport.Commands.CreateDriver;
using Finance.Application.Features.Transport.Commands.CreateVehicle;
using Finance.Application.Features.Transport.Commands.DeleteDriver;
using Finance.Application.Features.Transport.Commands.DeleteVehicle;
using Finance.Application.Features.Transport.Commands.UpdateDriver;
using Finance.Application.Features.Transport.Commands.UpdateVehicle;
using Finance.Application.Features.Transport.Queries.ListDrivers;
using Finance.Application.Features.Transport.Queries.ListVehicles;
using Finance.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Finance.Domain.Enums;

namespace Finance.Endpoints.Endpoints;

public class TransportEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // The company's saved drivers and vehicles, offered on despatches.
        var drivers = app.MapGroup("/api/finance/drivers")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Transport");

        drivers.MapGet("/", async (ISender sender, CancellationToken ct, bool activeOnly = false) =>
            TypedResults.Ok(await sender.Send(new ListDriversQuery(activeOnly), ct)))
            .RequirePermission("finance.read");

        drivers.MapPost("/", async (CreateDriverCommand command, ISender sender, CancellationToken ct) =>
        {
            var driver = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/drivers/{driver.Id}", driver);
        }).RequirePermission("finance.create");

        drivers.MapPut("/{id:guid}", async (Guid id, UpdateDriverCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("finance.update");

        drivers.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteDriverCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("finance.update");

        var vehicles = app.MapGroup("/api/finance/vehicles")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Transport");

        vehicles.MapGet("/", async (ISender sender, CancellationToken ct, bool activeOnly = false, VehicleKind? kind = null) =>
            TypedResults.Ok(await sender.Send(new ListVehiclesQuery(activeOnly, kind), ct)))
            .RequirePermission("finance.read");

        vehicles.MapPost("/", async (CreateVehicleCommand command, ISender sender, CancellationToken ct) =>
        {
            var vehicle = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/vehicles/{vehicle.Id}", vehicle);
        }).RequirePermission("finance.create");

        vehicles.MapPut("/{id:guid}", async (Guid id, UpdateVehicleCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("finance.update");

        vehicles.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteVehicleCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("finance.update");
    }
}
