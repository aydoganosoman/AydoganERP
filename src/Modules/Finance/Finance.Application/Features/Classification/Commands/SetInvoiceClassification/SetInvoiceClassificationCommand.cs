using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Classification.Dtos;

namespace Finance.Application.Features.Classification.Commands.SetInvoiceClassification;

/// <summary>Replaces an invoice's classification, whatever its status.</summary>
public record SetInvoiceClassificationCommand(Guid Id, Guid? CategoryId, Guid? FolderId, IReadOnlyList<Guid>? TagIds)
    : ICommand<DocumentClassificationDto>,
        IFinanceRequest;
