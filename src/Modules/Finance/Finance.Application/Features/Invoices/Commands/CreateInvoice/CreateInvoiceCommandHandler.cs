using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Abstractions;
using Finance.Application.Common;
using Finance.Application.Common.Helpers;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Invoices.Common;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Inventory.Contracts;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using SystemReference.Contracts;
using TenantManagement.Contracts;

namespace Finance.Application.Features.Invoices.Commands.CreateInvoice;

public class CreateInvoiceCommandHandler : ICommandHandler<CreateInvoiceCommand, InvoiceDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;
    private readonly ITaxCodeDirectory _taxCodes;
    private readonly IWarehouseDirectory? _warehouses;
    private readonly ITenantContext _context;
    private readonly ICurrentUserService _user;
    private readonly IBranchDirectory _branches;

    public CreateInvoiceCommandHandler(
        IFinanceDbContext db,
        IEnumerable<IClassificationDirectory> directory,
        ITaxCodeDirectory taxCodes,
        IEnumerable<IWarehouseDirectory> warehouses,
        ITenantContext context,
        ICurrentUserService user,
        IBranchDirectory branches)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
        _taxCodes = taxCodes;
        _warehouses = warehouses.FirstOrDefault();
        _context = context;
        _user = user;
        _branches = branches;
    }

    public async Task<InvoiceDto> Handle(CreateInvoiceCommand request, CancellationToken cancellationToken)
    {
        var branchId = await BranchScopeResolver.ResolveRequiredBranchAsync(
            _context, _user, _branches, request.BranchId, cancellationToken);
        var lines = request.ToLines().ToList();
        var problem = await _taxCodes.FindProblemAsync(
            lines.Select(l => l.VatExemptionCode), lines.Select(l => l.WithholdingCode), cancellationToken);
        Guard.Against(problem is not null, problem!);
        await DocumentWarehouses.EnsureKnownActiveAsync(_warehouses, request.WarehouseId, lines.Select(l => l.WarehouseId), cancellationToken);

        var invoice = Invoice.Create(request.InvoiceType, request.ToHeader());
        if (invoice.InvoiceType == InvoiceType.Outgoing && invoice.DocumentNumber is not null)
        {
            var duplicate = await _db.Invoices.AsNoTracking()
                .AnyAsync(i => i.InvoiceType == InvoiceType.Outgoing && i.DocumentNumber == invoice.DocumentNumber, cancellationToken);
            Guard.Against(duplicate, $"'{invoice.DocumentNumber}' numaralı giden fatura zaten mevcut.");
        }

        invoice.BranchId = branchId;
        invoice.ReplaceLines(lines);
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        invoice.Classify(classification);

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync(cancellationToken);

        return InvoiceDto.From(invoice);
    }
}
