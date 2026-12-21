using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;

namespace Finance.Application.Features.Transport.Commands.DeleteDriver;

/// <summary>A despatch keeps its own copy of the driver, so deleting one changes no document.</summary>
public record DeleteDriverCommand(Guid Id) : ICommand<bool>, IFinanceRequest;
