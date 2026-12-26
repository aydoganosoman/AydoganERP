using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;

namespace Inventory.Application.Features.Warehouses.Commands.CreateWarehouse;

public class CreateWarehouseCommandHandler(
    IInventoryDbContext db,
    ITenantContext context,
    IBranchDirectory branches)
    : ICommandHandler<CreateWarehouseCommand, WarehouseDto>
{
    public async Task<WarehouseDto> Handle(CreateWarehouseCommand request, CancellationToken cancellationToken)
    {
        Guid branchId;
        if (!context.IsAllBranchesScope)
        {
            var activeBranchId = context.BranchId ?? throw new ForbiddenAccessException();
            if (request.BranchId.HasValue && request.BranchId.Value != activeBranchId)
            {
                throw new ForbiddenAccessException();
            }
            branchId = activeBranchId;
        }
        else
        {
            Guard.Against(!request.BranchId.HasValue || request.BranchId.Value == Guid.Empty,
                "Tüm şubeler görünümünde depo oluştururken şube seçimi zorunludur.");
            var tenantId = context.TenantId ?? throw new ForbiddenAccessException();
            var companyId = context.CompanyId ?? throw new ForbiddenAccessException();
            var branchMap = await branches.GetByIdsAsync(tenantId, companyId, [request.BranchId!.Value], cancellationToken);
            Guard.Against(!branchMap.TryGetValue(request.BranchId.Value, out var b) || !b.IsActive,
                "Seçilen şube geçersiz veya aktif değil.");
            branchId = request.BranchId.Value;
        }

        var code = Warehouse.NormalizeCode(request.Code);
        Guard.Against(
            await db.Warehouses.AnyAsync(w => w.Code == code, cancellationToken),
            $"'{code}' kodlu depo zaten mevcut.");

        var hasAnyInBranch = await db.Warehouses.AnyAsync(w => w.BranchId == branchId, cancellationToken);
        var makeDefault = !hasAnyInBranch || request.IsDefault;

        if (makeDefault && hasAnyInBranch)
        {
            var currentDefaults = await db.Warehouses.Where(w => w.BranchId == branchId && w.IsDefault).ToListAsync(cancellationToken);
            if (currentDefaults.Count > 0)
            {
                foreach (var current in currentDefaults)
                {
                    current.SetDefault(false);
                }

                // Clear the previous default before inserting the new one to satisfy the partial unique index.
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        var warehouse = Warehouse.Create(Guid.NewGuid(), code, request.ToData(), makeDefault);
        warehouse.BranchId = branchId;
        db.Warehouses.Add(warehouse);
        await db.SaveChangesAsync(cancellationToken);

        return WarehouseDto.From(warehouse);
    }
}
