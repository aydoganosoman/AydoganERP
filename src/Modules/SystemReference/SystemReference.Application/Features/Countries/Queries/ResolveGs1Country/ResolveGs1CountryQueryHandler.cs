using BuildingBlocks.Application.Messaging;
using SystemReference.Contracts;

namespace SystemReference.Application.Features.Countries.Queries.ResolveGs1Country;

public class ResolveGs1CountryQueryHandler : IQueryHandler<ResolveGs1CountryQuery, Gs1ResolutionResult>
{
    private readonly ICountryDirectory _countryDirectory;

    public ResolveGs1CountryQueryHandler(ICountryDirectory countryDirectory)
    {
        _countryDirectory = countryDirectory;
    }

    public Task<Gs1ResolutionResult> Handle(ResolveGs1CountryQuery request, CancellationToken cancellationToken) =>
        _countryDirectory.ResolveByBarcodeAsync(request.Barcode, cancellationToken);
}
