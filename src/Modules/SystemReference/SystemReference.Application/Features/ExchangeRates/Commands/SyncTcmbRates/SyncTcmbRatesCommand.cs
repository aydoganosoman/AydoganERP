using BuildingBlocks.Application.Messaging;
using SystemReference.Application.Abstractions;

namespace SystemReference.Application.Features.ExchangeRates.Commands.SyncTcmbRates;

public sealed record SyncTcmbRatesCommand() : ICommand<SyncExchangeRatesResult>;
