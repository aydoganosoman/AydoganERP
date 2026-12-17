using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Transport;

// The company's saved drivers and vehicles, picked on a despatch to fill its transport fields.

public record DriverDto(Guid Id, string FirstName, string LastName, string IdNumber, string? Phone, bool IsActive)
{
    public static DriverDto From(Driver d) => new(d.Id, d.FirstName, d.LastName, d.IdNumber, d.Phone, d.IsActive);
}

public record VehicleDto(Guid Id, string PlateNumber, VehicleKind Kind, bool IsActive)
{
    public static VehicleDto From(Vehicle v) => new(v.Id, v.PlateNumber, v.Kind, v.IsActive);
}

public interface IDriverInput
{
    string FirstName { get; }
    string LastName { get; }
    string IdNumber { get; }
    string? Phone { get; }
}

public abstract class DriverInputValidator<T> : AbstractValidator<T>
    where T : IDriverInput
{
    protected DriverInputValidator()
    {
        RuleFor(c => c.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(c => c.LastName).NotEmpty().MaximumLength(100);
        RuleFor(c => c.IdNumber)
            .NotEmpty()
            .Must(id => Tckn.IsValid(id?.Trim()))
            .WithMessage("Şoförün T.C. kimlik numarası geçerli değil.");
        RuleFor(c => c.Phone).MaximumLength(50);
    }
}

public interface IVehicleInput
{
    string PlateNumber { get; }
    VehicleKind Kind { get; }
}

public abstract class VehicleInputValidator<T> : AbstractValidator<T>
    where T : IVehicleInput
{
    protected VehicleInputValidator()
    {
        RuleFor(c => c.PlateNumber)
            .NotEmpty()
            .Must(p => Plate.Normalize(p) is { Length: <= 20 })
            .WithMessage("Plaka en fazla 20 karakter olabilir.");
        RuleFor(c => c.Kind).IsInEnum();
    }
}

public record ListDriversQuery(bool ActiveOnly = false) : IRequest<IReadOnlyList<DriverDto>>, IFinanceRequest;

public class ListDriversHandler : IRequestHandler<ListDriversQuery, IReadOnlyList<DriverDto>>
{
    private readonly IFinanceDbContext _db;

    public ListDriversHandler(IFinanceDbContext db) => _db = db;

    public async Task<IReadOnlyList<DriverDto>> Handle(ListDriversQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Drivers.AsNoTracking();
        if (request.ActiveOnly)
        {
            query = query.Where(d => d.IsActive);
        }

        var drivers = await query.OrderBy(d => d.FirstName).ThenBy(d => d.LastName).ToListAsync(cancellationToken);
        return drivers.Select(DriverDto.From).ToList();
    }
}

public record CreateDriverCommand(string FirstName, string LastName, string IdNumber, string? Phone = null, bool IsActive = true)
    : IRequest<DriverDto>,
        IFinanceRequest,
        IDriverInput;

public class CreateDriverValidator : DriverInputValidator<CreateDriverCommand>;

public class CreateDriverHandler : IRequestHandler<CreateDriverCommand, DriverDto>
{
    private readonly IFinanceDbContext _db;

    public CreateDriverHandler(IFinanceDbContext db) => _db = db;

    public async Task<DriverDto> Handle(CreateDriverCommand request, CancellationToken cancellationToken)
    {
        var driver = Driver.Create(request.FirstName, request.LastName, request.IdNumber, request.Phone, request.IsActive);
        await TransportRules.EnsureUniqueDriverAsync(_db, driver.IdNumber, null, cancellationToken);
        _db.Drivers.Add(driver);
        await _db.SaveChangesAsync(cancellationToken);
        return DriverDto.From(driver);
    }
}

public record UpdateDriverCommand(
    Guid Id,
    string FirstName,
    string LastName,
    string IdNumber,
    string? Phone = null,
    bool IsActive = true
) : IRequest<DriverDto>, IFinanceRequest, IDriverInput;

public class UpdateDriverValidator : DriverInputValidator<UpdateDriverCommand>;

public class UpdateDriverHandler : IRequestHandler<UpdateDriverCommand, DriverDto>
{
    private readonly IFinanceDbContext _db;

    public UpdateDriverHandler(IFinanceDbContext db) => _db = db;

    public async Task<DriverDto> Handle(UpdateDriverCommand request, CancellationToken cancellationToken)
    {
        var driver =
            await _db.Drivers.FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Driver), request.Id);
        driver.Update(request.FirstName, request.LastName, request.IdNumber, request.Phone, request.IsActive);
        await TransportRules.EnsureUniqueDriverAsync(_db, driver.IdNumber, driver.Id, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return DriverDto.From(driver);
    }
}

/// <summary>A despatch keeps its own copy of the driver, so deleting one changes no document.</summary>
public record DeleteDriverCommand(Guid Id) : IRequest<bool>, IFinanceRequest;

public class DeleteDriverHandler : IRequestHandler<DeleteDriverCommand, bool>
{
    private readonly IFinanceDbContext _db;

    public DeleteDriverHandler(IFinanceDbContext db) => _db = db;

    public async Task<bool> Handle(DeleteDriverCommand request, CancellationToken cancellationToken)
    {
        var driver =
            await _db.Drivers.FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Driver), request.Id);
        _db.Drivers.Remove(driver);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}

public record ListVehiclesQuery(bool ActiveOnly = false, VehicleKind? Kind = null)
    : IRequest<IReadOnlyList<VehicleDto>>,
        IFinanceRequest;

public class ListVehiclesHandler : IRequestHandler<ListVehiclesQuery, IReadOnlyList<VehicleDto>>
{
    private readonly IFinanceDbContext _db;

    public ListVehiclesHandler(IFinanceDbContext db) => _db = db;

    public async Task<IReadOnlyList<VehicleDto>> Handle(ListVehiclesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Vehicles.AsNoTracking();
        if (request.ActiveOnly)
        {
            query = query.Where(v => v.IsActive);
        }

        if (request.Kind.HasValue)
        {
            query = query.Where(v => v.Kind == request.Kind.Value);
        }

        var vehicles = await query.OrderBy(v => v.Kind).ThenBy(v => v.PlateNumber).ToListAsync(cancellationToken);
        return vehicles.Select(VehicleDto.From).ToList();
    }
}

public record CreateVehicleCommand(string PlateNumber, VehicleKind Kind = VehicleKind.Vehicle, bool IsActive = true)
    : IRequest<VehicleDto>,
        IFinanceRequest,
        IVehicleInput;

public class CreateVehicleValidator : VehicleInputValidator<CreateVehicleCommand>;

public class CreateVehicleHandler : IRequestHandler<CreateVehicleCommand, VehicleDto>
{
    private readonly IFinanceDbContext _db;

    public CreateVehicleHandler(IFinanceDbContext db) => _db = db;

    public async Task<VehicleDto> Handle(CreateVehicleCommand request, CancellationToken cancellationToken)
    {
        var vehicle = Vehicle.Create(request.PlateNumber, request.Kind, request.IsActive);
        await TransportRules.EnsureUniquePlateAsync(_db, vehicle.PlateNumber, null, cancellationToken);
        _db.Vehicles.Add(vehicle);
        await _db.SaveChangesAsync(cancellationToken);
        return VehicleDto.From(vehicle);
    }
}

public record UpdateVehicleCommand(Guid Id, string PlateNumber, VehicleKind Kind = VehicleKind.Vehicle, bool IsActive = true)
    : IRequest<VehicleDto>,
        IFinanceRequest,
        IVehicleInput;

public class UpdateVehicleValidator : VehicleInputValidator<UpdateVehicleCommand>;

public class UpdateVehicleHandler : IRequestHandler<UpdateVehicleCommand, VehicleDto>
{
    private readonly IFinanceDbContext _db;

    public UpdateVehicleHandler(IFinanceDbContext db) => _db = db;

    public async Task<VehicleDto> Handle(UpdateVehicleCommand request, CancellationToken cancellationToken)
    {
        var vehicle =
            await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Vehicle), request.Id);
        vehicle.Update(request.PlateNumber, request.Kind, request.IsActive);
        await TransportRules.EnsureUniquePlateAsync(_db, vehicle.PlateNumber, vehicle.Id, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return VehicleDto.From(vehicle);
    }
}

public record DeleteVehicleCommand(Guid Id) : IRequest<bool>, IFinanceRequest;

public class DeleteVehicleHandler : IRequestHandler<DeleteVehicleCommand, bool>
{
    private readonly IFinanceDbContext _db;

    public DeleteVehicleHandler(IFinanceDbContext db) => _db = db;

    public async Task<bool> Handle(DeleteVehicleCommand request, CancellationToken cancellationToken)
    {
        var vehicle =
            await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Vehicle), request.Id);
        _db.Vehicles.Remove(vehicle);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}

internal static class TransportRules
{
    public static async Task EnsureUniqueDriverAsync(
        IFinanceDbContext db,
        string idNumber,
        Guid? exceptId,
        CancellationToken cancellationToken
    )
    {
        if (await db.Drivers.AnyAsync(d => d.IdNumber == idNumber && d.Id != exceptId, cancellationToken))
        {
            throw new DomainException("Bu T.C. kimlik numarasıyla kayıtlı bir şoför var.");
        }
    }

    public static async Task EnsureUniquePlateAsync(
        IFinanceDbContext db,
        string plate,
        Guid? exceptId,
        CancellationToken cancellationToken
    )
    {
        if (await db.Vehicles.AnyAsync(v => v.PlateNumber == plate && v.Id != exceptId, cancellationToken))
        {
            throw new DomainException("Bu plaka zaten kayıtlı.");
        }
    }
}
