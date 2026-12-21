namespace Finance.Application.Features.Despatches.Common;

public record DespatchAddressInput(string? City = null, string? District = null, string? AddressLine = null);
