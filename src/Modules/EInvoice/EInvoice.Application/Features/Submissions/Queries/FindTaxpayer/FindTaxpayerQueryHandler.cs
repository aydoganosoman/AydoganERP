using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;
using EInvoice.Application.Features.Submissions.Services;

namespace EInvoice.Application.Features.Submissions.Queries.FindTaxpayer;

public class FindTaxpayerQueryHandler : IQueryHandler<FindTaxpayerQuery, TaxpayerInfo?>
{
    private readonly SubmissionProcessor _processor;

    public FindTaxpayerQueryHandler(SubmissionProcessor processor) => _processor = processor;

    public Task<TaxpayerInfo?> Handle(FindTaxpayerQuery request, CancellationToken cancellationToken) =>
        _processor.FindTaxpayerAsync(request.TaxNumber, cancellationToken);
}
