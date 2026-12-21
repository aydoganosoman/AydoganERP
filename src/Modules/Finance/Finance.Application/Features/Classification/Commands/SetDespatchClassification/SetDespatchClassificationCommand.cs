using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Classification.Dtos;

namespace Finance.Application.Features.Classification.Commands.SetDespatchClassification;

/// <summary>Replaces a despatch's classification, whatever its status.</summary>
public record SetDespatchClassificationCommand(Guid Id, Guid? CategoryId, Guid? FolderId, IReadOnlyList<Guid>? TagIds)
    : ICommand<DocumentClassificationDto>,
        IFinanceRequest;
