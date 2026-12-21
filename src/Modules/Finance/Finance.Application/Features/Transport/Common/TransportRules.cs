using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Transport.Common;

internal static class TransportRules
{
    public static async Task EnsureUniqueDriverAsync(
        IFinanceDbContext db,
        string idNumber,
        Guid? exceptId,
        CancellationToken cancellationToken
    )
    {
        if (await db.Drivers.AnyAsync(d => d.IdNumber == idNumber && d.Id != exceptId, cancellationToken))
        {
            throw new DomainException("Bu T.C. kimlik numarasıyla kayıtlı bir şoför var.");
        }
    }

    public static async Task EnsureUniquePlateAsync(
        IFinanceDbContext db,
        string plate,
        Guid? exceptId,
        CancellationToken cancellationToken
    )
    {
        if (await db.Vehicles.AnyAsync(v => v.PlateNumber == plate && v.Id != exceptId, cancellationToken))
        {
            throw new DomainException("Bu plaka zaten kayıtlı.");
        }
    }
}
