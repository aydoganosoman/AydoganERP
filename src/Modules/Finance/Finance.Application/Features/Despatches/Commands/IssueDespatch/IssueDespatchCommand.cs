using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Despatches.Dtos;

namespace Finance.Application.Features.Despatches.Commands.IssueDespatch;

/// <summary>Takes the next number of the company's e-despatch series and gives the despatch its ETTN.</summary>
public record IssueDespatchCommand(Guid Id) : ICommand<DespatchDto>, IFinanceRequest;
