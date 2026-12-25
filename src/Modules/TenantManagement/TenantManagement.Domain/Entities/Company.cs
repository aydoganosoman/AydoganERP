using System;
using BuildingBlocks.Domain.Common;

namespace TenantManagement.Domain.Entities;

public enum CompanyStatus
{
    Active = 0,
    Suspended = 1
}

public enum CompanyType
{
    Corporate = 0,
    Individual = 1
}

public class Company
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = null!;
    public bool IsDefault { get; private set; }
    public CompanyStatus Status { get; private set; }
    public CompanyType CompanyType { get; private set; }
    public string? ShortName { get; private set; }
    public string? TradeRegisterNo { get; private set; }
    public string? TradeRegisterTitle { get; private set; }
    public string? MersisNo { get; private set; }
    public string? TapdkNo { get; private set; }
    public string? HeadquartersAddress { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public decimal Capital { get; private set; }
    public DateTime? EstablishmentDate { get; private set; }
    public string? TaxNumber { get; private set; }
    public string? TaxOffice { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? Fax { get; private set; }
    public string? Website { get; private set; }
    public Guid? CityId { get; private set; }
    public Guid? DistrictId { get; private set; }
    public string? AddressLine { get; private set; }

    // EF Core Constructor
    private Company() { }

    public Company(Guid id, Guid tenantId, string name, bool isDefault = false)
    {
        Id = id;
        TenantId = tenantId;
        IsDefault = isDefault;
        Status = CompanyStatus.Active;
        Rename(name);
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Company name is required.", nameof(name));
        Name = name.Trim();
    }

    public void UpdateDetails(CompanyType companyType, string? shortName, string? tradeRegisterNo, string? tradeRegisterTitle,
        string? mersisNo, string? tapdkNo, string? headquartersAddress, string currency, decimal capital,
        DateTime? establishmentDate, string? taxNumber, string? taxOffice, string? email, string? phone, string? fax,
        string? website, Guid? cityId, Guid? districtId, string? addressLine)
    {
        CompanyType = companyType;
        ShortName = shortName?.Trim();
        TradeRegisterNo = tradeRegisterNo?.Trim();
        TradeRegisterTitle = tradeRegisterTitle?.Trim();
        MersisNo = mersisNo?.Trim();
        TapdkNo = tapdkNo?.Trim();
        HeadquartersAddress = headquartersAddress?.Trim();
        Currency = CurrencyCodes.Normalize(currency);
        Capital = capital;
        EstablishmentDate = establishmentDate.HasValue
            ? DateTime.SpecifyKind(establishmentDate.Value, DateTimeKind.Utc)
            : null;
        TaxNumber = taxNumber?.Trim();
        TaxOffice = taxOffice?.Trim();
        Email = email?.Trim();
        Phone = phone?.Trim();
        Fax = fax?.Trim();
        Website = website?.Trim();
        CityId = cityId;
        DistrictId = districtId;
        AddressLine = addressLine?.Trim();
    }

    /// <summary>The default company is what a token falls back to, so it must stay active.</summary>
    public bool CanBeSuspended => !IsDefault;

    public void Suspend()
    {
        if (!CanBeSuspended) throw new InvalidOperationException("The default company cannot be suspended.");
        Status = CompanyStatus.Suspended;
    }

    public void Activate() => Status = CompanyStatus.Active;
}
