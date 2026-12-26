using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Abstractions;
using Finance.Application.Common;
using Finance.Application.Common.Helpers;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Despatches.Common;
using Finance.Application.Features.Despatches.Dtos;
using Finance.Domain.Entities;
using Inventory.Contracts;
using Shared.Contracts;
using TenantManagement.Contracts;

namespace Finance.Application.Features.Despatches.Commands.CreateDespatch;

public class CreateDespatchCommandHandler : ICommandHandler<CreateDespatchCommand, DespatchDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;
    private readonly IWarehouseDirectory? _warehouses;
    private readonly ITenantContext _context;
    private readonly ICurrentUserService _user;
    private readonly IBranchDirectory _branches;

    public CreateDespatchCommandHandler(
        IFinanceDbContext db,
        IEnumerable<IClassificationDirectory> directory,
        IEnumerable<IWarehouseDirectory> warehouses,
        ITenantContext context,
        ICurrentUserService user,
        IBranchDirectory branches)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
        _warehouses = warehouses.FirstOrDefault();
        _context = context;
        _user = user;
        _branches = branches;
    }

    public async Task<DespatchDto> Handle(CreateDespatchCommand request, CancellationToken cancellationToken)
    {
        var branchId = await BranchScopeResolver.ResolveRequiredBranchAsync(
            _context, _user, _branches, request.BranchId, cancellationToken);
        var lines = request.ToLines().ToList();
        await DocumentWarehouses.EnsureKnownActiveAsync(_warehouses, request.WarehouseId, lines.Select(l => l.WarehouseId), cancellationToken);

        var despatch = Despatch.Create(request.ToHeader());
        despatch.BranchId = branchId;
        despatch.ReplaceLines(lines);
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        despatch.Classify(classification);
        _db.Despatches.Add(despatch);
        await _db.SaveChangesAsync(cancellationToken);
        return DespatchDto.From(despatch);
    }
}
