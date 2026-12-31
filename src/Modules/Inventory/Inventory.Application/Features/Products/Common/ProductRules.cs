using FluentValidation;

namespace Inventory.Application.Features.Products.Common;

/// <summary>The fields a product card shares between create and update.</summary>
public interface IProductFields
{
    string Name { get; }
    string? Name2 { get; }
    string? Description { get; }
    string? Barcode { get; }
    string? UnitCode { get; }
    string? Brand { get; }
    string? Gtip { get; }
    string? OriginCountryCode { get; }
    decimal PurchasePrice { get; }
    decimal SalesPrice { get; }
    decimal PurchaseVatRate { get; }
    decimal SalesVatRate { get; }
    string? VatExemptionCode { get; }
    string? WithholdingCode { get; }
}

/// <summary>Length and range checks; the product itself enforces the business rules.</summary>
internal class ProductFieldsValidator : AbstractValidator<IProductFields>
{
    public ProductFieldsValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.Name2).MaximumLength(150);
        RuleFor(c => c.Description).MaximumLength(1000);
        RuleFor(c => c.Barcode).MaximumLength(100);
        RuleFor(c => c.UnitCode).MaximumLength(10);
        RuleFor(c => c.Brand).MaximumLength(100);
        RuleFor(c => c.Gtip).MaximumLength(20);
        RuleFor(c => c.OriginCountryCode).MaximumLength(10);
        RuleFor(c => c.PurchasePrice).GreaterThanOrEqualTo(0);
        RuleFor(c => c.SalesPrice).GreaterThanOrEqualTo(0);
        RuleFor(c => c.PurchaseVatRate).InclusiveBetween(0, 100);
        RuleFor(c => c.SalesVatRate).InclusiveBetween(0, 100);
        RuleFor(c => c.VatExemptionCode).MaximumLength(10);
        RuleFor(c => c.WithholdingCode).MaximumLength(10);
    }
}
