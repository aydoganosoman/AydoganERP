using BuildingBlocks.Application.Messaging;
using SystemReference.Contracts;

namespace SystemReference.Application.Features.Countries.Queries.ResolveGs1Country;

public sealed record ResolveGs1CountryQuery(string? Barcode) : IQuery<Gs1ResolutionResult>;
