using FluentValidation;

namespace Finance.Application.Features.Despatches.Common;

/// <summary>Checks shape and lengths; GİB rules are checked by the despatch when it is issued.</summary>
public abstract class DespatchInputValidator<T> : AbstractValidator<T> where T : IDespatchInput
{
    protected DespatchInputValidator()
    {
        RuleFor(c => c.DespatchDate).NotEmpty();
        RuleFor(c => c.ShipmentDate).NotEmpty();
        RuleFor(c => c.Notes).MaximumLength(2000);
        RuleFor(c => c.DeliveryPostalCode).MaximumLength(10);

        RuleFor(c => c.Party!).ChildRules(party =>
        {
            party.RuleFor(p => p.TaxNumber).Matches("^[0-9]{10,11}$").When(p => !string.IsNullOrWhiteSpace(p.TaxNumber))
                .WithMessage("Vergi numarası 10 ya da 11 haneli olmalı.");
            party.RuleFor(p => p.Name).MaximumLength(250);
            party.RuleFor(p => p.TaxOffice).MaximumLength(100);
            party.RuleFor(p => p.Country).MaximumLength(100);
            party.RuleFor(p => p.City).MaximumLength(100);
            party.RuleFor(p => p.District).MaximumLength(100);
            party.RuleFor(p => p.AddressLine).MaximumLength(500);
            party.RuleFor(p => p.Email).MaximumLength(150).EmailAddress().When(p => !string.IsNullOrWhiteSpace(p.Email));
            party.RuleFor(p => p.Phone).MaximumLength(50);
            party.RuleFor(p => p.PkAlias).MaximumLength(150);
        }).When(c => c.Party != null);

        RuleFor(c => c.Transport!).ChildRules(transport =>
        {
            transport.RuleFor(t => t.CarrierTaxNumber).Matches("^[0-9]{10,11}$")
                .When(t => !string.IsNullOrWhiteSpace(t.CarrierTaxNumber))
                .WithMessage("Taşıyıcının vergi numarası 10 ya da 11 haneli olmalı.");
            transport.RuleFor(t => t.CarrierName).MaximumLength(250);
            transport.RuleFor(t => t.DriverName).MaximumLength(100);
            transport.RuleFor(t => t.DriverSurname).MaximumLength(100);
            transport.RuleFor(t => t.DriverIdNumber).Matches("^[0-9]{11}$")
                .When(t => !string.IsNullOrWhiteSpace(t.DriverIdNumber))
                .WithMessage("Şoförün TCKN'si 11 haneli olmalı.");
            transport.RuleFor(t => t.VehiclePlate).MaximumLength(20);
            transport.RuleFor(t => t.TrailerPlate).MaximumLength(20);
            transport.RuleFor(t => t.CarrierCity).MaximumLength(100);
            transport.RuleFor(t => t.CarrierDistrict).MaximumLength(100);
        }).When(c => c.Transport != null);

        RuleFor(c => c.DeliveryAddress!).ChildRules(address =>
        {
            address.RuleFor(a => a.City).MaximumLength(100);
            address.RuleFor(a => a.District).MaximumLength(100);
            address.RuleFor(a => a.AddressLine).MaximumLength(500);
        }).When(c => c.DeliveryAddress != null);

        RuleForEach(c => c.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Description).NotEmpty().MaximumLength(500);
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.ProductCode).MaximumLength(100);
            line.RuleFor(l => l.Barcode).MaximumLength(100);
            line.RuleFor(l => l.UnitCode).MaximumLength(10);
        });
    }
}
