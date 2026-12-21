using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Shared.Contracts;

namespace Finance.Application.Features.Classification.Queries.GetDocumentClassificationOptions;

/// <summary>The categories, folders and tags offered on invoices and despatches.</summary>
public record GetDocumentClassificationOptionsQuery : IQuery<ClassificationOptions>, IFinanceRequest;
