namespace Finance.Domain.Enums;

/// <summary>Whether entered unit prices on a receipt exclude or include VAT.</summary>
public enum PriceMode : short
{
    VatExcluded = 0,
    VatIncluded = 1
}
