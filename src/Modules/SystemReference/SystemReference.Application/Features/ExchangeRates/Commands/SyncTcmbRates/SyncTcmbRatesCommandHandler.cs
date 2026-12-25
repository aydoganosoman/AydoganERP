using BuildingBlocks.Application.Messaging;
using SystemReference.Application.Abstractions;

namespace SystemReference.Application.Features.ExchangeRates.Commands.SyncTcmbRates;

public sealed class SyncTcmbRatesCommandHandler : ICommandHandler<SyncTcmbRatesCommand, SyncExchangeRatesResult>
{
    private readonly ITcmbRateSyncService _syncService;

    public SyncTcmbRatesCommandHandler(ITcmbRateSyncService syncService)
    {
        _syncService = syncService;
    }

    public Task<SyncExchangeRatesResult> Handle(SyncTcmbRatesCommand request, CancellationToken cancellationToken) =>
        _syncService.SyncTodayAsync(cancellationToken);
}
