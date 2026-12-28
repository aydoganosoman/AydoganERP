using BuildingBlocks.Application.Messaging;

namespace SystemReference.Application.Features.TaxOffices.Commands.SyncTaxOffices;

public sealed record SyncTaxOfficesCommand(IReadOnlyList<SyncTaxOfficeItem> Items)
    : ICommand<SyncTaxOfficesResultDto>;
