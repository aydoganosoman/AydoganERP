using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Contracts.Events;
using TenantManagement.Domain.Entities;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace TenantManagement.Application.Companies;

public record CompanyDto(
    Guid Id, string Name, bool IsDefault, CompanyStatus Status, CompanyType CompanyType, string? ShortName,
    string? TradeRegisterNo, string? TradeRegisterTitle, string? MersisNo, string? TapdkNo, string? HeadquartersAddress,
    CurrencyCode Currency, decimal Capital, DateTime? EstablishmentDate, string? TaxNumber, string? TaxOffice,
    string? Email, string? Phone, string? Fax, string? Website, Guid? CityId, Guid? DistrictId, string? AddressLine)
{
    public static CompanyDto From(Company c) => new(
        c.Id, c.Name, c.IsDefault, c.Status, c.CompanyType, c.ShortName, c.TradeRegisterNo, c.TradeRegisterTitle,
        c.MersisNo, c.TapdkNo, c.HeadquartersAddress, c.Currency, c.Capital, c.EstablishmentDate, c.TaxNumber, c.TaxOffice,
        c.Email, c.Phone, c.Fax, c.Website, c.CityId, c.DistrictId, c.AddressLine);
}

public interface ICompanyDetails
{
    string Name { get; }
    CompanyType CompanyType { get; }
    string? ShortName { get; }
    string? TradeRegisterNo { get; }
    string? TradeRegisterTitle { get; }
    string? MersisNo { get; }
    string? TapdkNo { get; }
    string? HeadquartersAddress { get; }
    CurrencyCode Currency { get; }
    decimal Capital { get; }
    DateTime? EstablishmentDate { get; }
    string? TaxNumber { get; }
    string? TaxOffice { get; }
    string? Email { get; }
    string? Phone { get; }
    string? Fax { get; }
    string? Website { get; }
    Guid? CityId { get; }
    Guid? DistrictId { get; }
    string? AddressLine { get; }
}

public abstract class CompanyDetailsValidator<T> : AbstractValidator<T>
    where T : ICompanyDetails
{
    protected CompanyDetailsValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(250);
        RuleFor(c => c.CompanyType).IsInEnum();
        RuleFor(c => c.Currency).IsInEnum();
        RuleFor(c => c.Capital).GreaterThanOrEqualTo(0);
        RuleFor(c => c.ShortName).MaximumLength(100);
        RuleFor(c => c.TradeRegisterNo).MaximumLength(50);
        RuleFor(c => c.TradeRegisterTitle).MaximumLength(250);
        RuleFor(c => c.MersisNo).MaximumLength(50);
        RuleFor(c => c.TapdkNo).MaximumLength(50);
        RuleFor(c => c.HeadquartersAddress).MaximumLength(500);
        RuleFor(c => c.TaxNumber).MaximumLength(20);
        RuleFor(c => c.TaxOffice).MaximumLength(100);
        RuleFor(c => c.Email).EmailAddress().MaximumLength(150).When(c => !string.IsNullOrEmpty(c.Email));
        RuleFor(c => c.Phone).MaximumLength(30);
        RuleFor(c => c.Fax).MaximumLength(30);
        RuleFor(c => c.Website).MaximumLength(250);
        RuleFor(c => c.AddressLine).MaximumLength(500);
    }
}

internal static class CompanyAccess
{
    public static Guid RequireTenant(this ITenantContext context) =>
        context.TenantId ?? throw new ForbiddenAccessException();

    /// <summary>master.companies has no RLS, so every lookup must name the current tenant.</summary>
    public static async Task<Company> GetOwnedAsync(this ITenantManagementDbContext db, ITenantContext context, Guid id,
        CancellationToken cancellationToken)
    {
        var tenantId = context.RequireTenant();
        return await db.Companies.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), id);
    }

    /// <summary>
    /// The token's permissions belong to its active company. Acting on any other company of the
    /// tenant needs the same permission from a tenant-wide role.
    /// </summary>
    public static void RequireAuthorityOver(this ICurrentUserService user, ITenantContext context, Guid companyId, string permission)
    {
        if (context.CompanyId != companyId && !user.HasTenantPermission(permission))
        {
            throw new ForbiddenAccessException();
        }
    }

    public static void Apply(this Company company, ICompanyDetails d) => company.UpdateDetails(
        d.CompanyType, d.ShortName, d.TradeRegisterNo, d.TradeRegisterTitle, d.MersisNo, d.TapdkNo, d.HeadquartersAddress,
        d.Currency, d.Capital, d.EstablishmentDate, d.TaxNumber, d.TaxOffice, d.Email, d.Phone, d.Fax, d.Website,
        d.CityId, d.DistrictId, d.AddressLine);
}

public record ListCompaniesQuery : IRequest<IReadOnlyList<CompanyDto>>;

public class ListCompaniesHandler : IRequestHandler<ListCompaniesQuery, IReadOnlyList<CompanyDto>>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;

    private readonly ICurrentUserService _user;

    public ListCompaniesHandler(ITenantManagementDbContext db, ITenantContext context, ICurrentUserService user)
    {
        _db = db;
        _context = context;
        _user = user;
    }

    public async Task<IReadOnlyList<CompanyDto>> Handle(ListCompaniesQuery request, CancellationToken cancellationToken)
    {
        var tenantId = _context.RequireTenant();
        var seesAll = _user.HasTenantPermission("company.read");
        var activeCompany = _context.CompanyId;
        var companies = await _db.Companies.AsNoTracking()
            .Where(c => c.TenantId == tenantId && (seesAll || c.Id == activeCompany))
            .OrderByDescending(c => c.IsDefault).ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

        return companies.Select(CompanyDto.From).ToList();
    }
}

public record GetCompanyByIdQuery(Guid Id) : IRequest<CompanyDto>;

public class GetCompanyByIdHandler : IRequestHandler<GetCompanyByIdQuery, CompanyDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;

    private readonly ICurrentUserService _user;

    public GetCompanyByIdHandler(ITenantManagementDbContext db, ITenantContext context, ICurrentUserService user)
    {
        _db = db;
        _context = context;
        _user = user;
    }

    public async Task<CompanyDto> Handle(GetCompanyByIdQuery request, CancellationToken cancellationToken)
    {
        var company = await _db.GetOwnedAsync(_context, request.Id, cancellationToken);
        _user.RequireAuthorityOver(_context, company.Id, "company.read");
        return CompanyDto.From(company);
    }
}

public record CreateCompanyCommand(
    string Name, CompanyType CompanyType = CompanyType.Corporate, string? ShortName = null, string? TradeRegisterNo = null,
    string? TradeRegisterTitle = null, string? MersisNo = null, string? TapdkNo = null, string? HeadquartersAddress = null,
    CurrencyCode Currency = CurrencyCode.Try, decimal Capital = 0, DateTime? EstablishmentDate = null, string? TaxNumber = null,
    string? TaxOffice = null, string? Email = null, string? Phone = null, string? Fax = null, string? Website = null,
    Guid? CityId = null, Guid? DistrictId = null, string? AddressLine = null)
    : IRequest<CompanyDto>, ICompanyDetails;

public class CreateCompanyValidator : CompanyDetailsValidator<CreateCompanyCommand>;

public class CreateCompanyHandler : IRequestHandler<CreateCompanyCommand, CompanyDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;

    private readonly ICurrentUserService _user;

    public CreateCompanyHandler(ITenantManagementDbContext db, ITenantContext context, ICurrentUserService user)
    {
        _db = db;
        _context = context;
        _user = user;
    }

    public async Task<CompanyDto> Handle(CreateCompanyCommand request, CancellationToken cancellationToken)
    {
        // A new company is outside every existing company, so only a tenant-wide role may add one.
        if (!_user.HasTenantPermission("company.create"))
        {
            throw new ForbiddenAccessException();
        }

        var tenantId = _context.RequireTenant();
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant?.CompanyLimit is { } companyLimit)
        {
            var activeCompanies = await _db.Companies.AsNoTracking()
                .CountAsync(c => c.TenantId == tenantId && c.Status == CompanyStatus.Active, cancellationToken);
            if (activeCompanies >= companyLimit)
            {
                throw new ValidationException([new ValidationFailure(nameof(request.Name),
                    $"Planınızın izin verdiği en fazla aktif firma sayısına ({companyLimit}) ulaşıldı. Yeni firma eklemek için planınızı yükseltin veya yöneticiyle iletişime geçin.")]);
            }
        }

        var company = new Company(Guid.NewGuid(), tenantId, request.Name);
        company.Apply(request);

        _db.Companies.Add(company);
        _db.EnqueueOutboxMessage(new CompanyCreatedIntegrationEvent(company.TenantId, company.Id, company.Name));
        await _db.SaveChangesAsync(cancellationToken);

        return CompanyDto.From(company);
    }
}

public record UpdateCompanyCommand(
    Guid Id, string Name, CompanyType CompanyType = CompanyType.Corporate, string? ShortName = null, string? TradeRegisterNo = null,
    string? TradeRegisterTitle = null, string? MersisNo = null, string? TapdkNo = null, string? HeadquartersAddress = null,
    CurrencyCode Currency = CurrencyCode.Try, decimal Capital = 0, DateTime? EstablishmentDate = null, string? TaxNumber = null,
    string? TaxOffice = null, string? Email = null, string? Phone = null, string? Fax = null, string? Website = null,
    Guid? CityId = null, Guid? DistrictId = null, string? AddressLine = null)
    : IRequest<CompanyDto>, ICompanyDetails;

public class UpdateCompanyValidator : CompanyDetailsValidator<UpdateCompanyCommand>;

public class UpdateCompanyHandler : IRequestHandler<UpdateCompanyCommand, CompanyDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;

    private readonly ICurrentUserService _user;

    public UpdateCompanyHandler(ITenantManagementDbContext db, ITenantContext context, ICurrentUserService user)
    {
        _db = db;
        _context = context;
        _user = user;
    }

    public async Task<CompanyDto> Handle(UpdateCompanyCommand request, CancellationToken cancellationToken)
    {
        var company = await _db.GetOwnedAsync(_context, request.Id, cancellationToken);
        _user.RequireAuthorityOver(_context, company.Id, "company.update");

        company.Rename(request.Name);
        company.Apply(request);
        await _db.SaveChangesAsync(cancellationToken);

        return CompanyDto.From(company);
    }
}

public record ChangeCompanyStatusCommand(Guid Id, CompanyStatus Status) : IRequest<bool>;

public class ChangeCompanyStatusValidator : AbstractValidator<ChangeCompanyStatusCommand>
{
    public ChangeCompanyStatusValidator()
    {
        RuleFor(c => c.Status).IsInEnum();
    }
}

public class ChangeCompanyStatusHandler : IRequestHandler<ChangeCompanyStatusCommand, bool>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;

    private readonly ICurrentUserService _user;

    public ChangeCompanyStatusHandler(ITenantManagementDbContext db, ITenantContext context, ICurrentUserService user)
    {
        _db = db;
        _context = context;
        _user = user;
    }

    public async Task<bool> Handle(ChangeCompanyStatusCommand request, CancellationToken cancellationToken)
    {
        var company = await _db.GetOwnedAsync(_context, request.Id, cancellationToken);
        _user.RequireAuthorityOver(_context, company.Id, "company.update");

        if (request.Status == CompanyStatus.Active)
        {
            company.Activate();
        }
        else if (company.CanBeSuspended)
        {
            company.Suspend();
        }
        else
        {
            throw new ValidationException(new[] { new ValidationFailure(nameof(request.Status), "Varsayılan firma askıya alınamaz.") });
        }

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
