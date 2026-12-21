using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Despatches.Dtos;

namespace Finance.Application.Features.Despatches.Commands.InvoiceDespatches;

/// <summary>Writes one sales invoice draft for the selected issued despatches of one receiver (faturalandır).</summary>
public record InvoiceDespatchesCommand(IReadOnlyList<Guid> Ids) : ICommand<DespatchInvoiceResult>, IFinanceRequest;
