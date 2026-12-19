using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Contracts;
using CompanySettings.Domain.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application;

public record CompanyDefaultsDto(
    decimal DefaultVatRate,
    bool DefaultPriceIncludesVat,
    string DefaultUnitCode,
    CurrencyCode DefaultCurrency,
    DefaultInvoiceScenario DefaultInvoiceScenario,
    int? DefaultSalesDueDays,
    bool StockFollowsDocuments,
    string? Ean13Prefix
)
{
    public static CompanyDefaultsDto From(CompanyDefaults d) =>
        new(d.VatRate, d.PriceIncludesVat, d.UnitCode, d.Currency, d.InvoiceScenario, d.SalesDueDays, d.StockFollowsDocuments, d.Ean13Prefix);
}

/// <summary>The defaults of the company in the caller's token; the standard ones until the company saves its own.</summary>
public record GetCompanyDefaultsQuery : IRequest<CompanyDefaultsDto>, ICompanySettingsRequest;

public class GetCompanyDefaultsHandler : IRequestHandler<GetCompanyDefaultsQuery, CompanyDefaultsDto>
{
    private readonly ICompanySettingsDbContext _db;

    public GetCompanyDefaultsHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<CompanyDefaultsDto> Handle(GetCompanyDefaultsQuery request, CancellationToken cancellationToken) =>
        CompanyDefaultsDto.From(
            await _db.CompanyDefaults.AsNoTracking().FirstOrDefaultAsync(cancellationToken) ?? CompanyDefaults.Standard()
        );
}

public record SaveCompanyDefaultsCommand(
    decimal DefaultVatRate = CompanyDefaults.StandardVatRate,
    bool DefaultPriceIncludesVat = false,
    string DefaultUnitCode = CompanyDefaults.StandardUnitCode,
    CurrencyCode DefaultCurrency = CurrencyCode.Try,
    DefaultInvoiceScenario DefaultInvoiceScenario = DefaultInvoiceScenario.Basic,
    int? DefaultSalesDueDays = null,
    bool StockFollowsDocuments = true,
    string? Ean13Prefix = null
) : IRequest<CompanyDefaultsDto>, ICompanySettingsRequest;

public class SaveCompanyDefaultsValidator : AbstractValidator<SaveCompanyDefaultsCommand>
{
    public SaveCompanyDefaultsValidator()
    {
        RuleFor(c => c.DefaultVatRate).InclusiveBetween(0, 100);
        RuleFor(c => c.DefaultUnitCode)
            .NotEmpty()
            .Matches("^[A-Za-z0-9]{1,10}$")
            .WithMessage("Varsayılan birim kodu 1-10 harf ya da rakamdan oluşmalı.");
        RuleFor(c => c.DefaultCurrency).IsInEnum();
        RuleFor(c => c.DefaultInvoiceScenario).IsInEnum();
        RuleFor(c => c.DefaultSalesDueDays).InclusiveBetween(0, CompanyDefaults.MaxDueDays);
    }
}

public class SaveCompanyDefaultsHandler : IRequestHandler<SaveCompanyDefaultsCommand, CompanyDefaultsDto>
{
    private readonly ICompanySettingsDbContext _db;

    public SaveCompanyDefaultsHandler(ICompanySettingsDbContext db)
    {
        _db = db;
    }

    public async Task<CompanyDefaultsDto> Handle(SaveCompanyDefaultsCommand request, CancellationToken cancellationToken)
    {
        var defaults = await _db.CompanyDefaults.FirstOrDefaultAsync(cancellationToken);
        if (defaults is null)
        {
            defaults = new CompanyDefaults(Guid.NewGuid());
            _db.CompanyDefaults.Add(defaults);
        }

        defaults.Update(
            request.DefaultVatRate,
            request.DefaultPriceIncludesVat,
            request.DefaultUnitCode,
            request.DefaultCurrency,
            request.DefaultInvoiceScenario,
            request.DefaultSalesDueDays,
            request.StockFollowsDocuments,
            request.Ean13Prefix
        );
        await _db.SaveChangesAsync(cancellationToken);
        return CompanyDefaultsDto.From(defaults);
    }
}
