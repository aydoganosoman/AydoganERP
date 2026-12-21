using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;

namespace Finance.Application.Features.Despatches.Commands.DeleteDespatch;

public record DeleteDespatchCommand(Guid Id) : ICommand<bool>, IFinanceRequest;
