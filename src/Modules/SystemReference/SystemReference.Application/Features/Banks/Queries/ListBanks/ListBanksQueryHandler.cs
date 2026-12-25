using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;
using SystemReference.Application.Features.Banks.Dtos;

namespace SystemReference.Application.Features.Banks.Queries.ListBanks;

public class ListBanksQueryHandler : IQueryHandler<ListBanksQuery, IReadOnlyList<BankDto>>
{
    private readonly ISystemReferenceDbContext _db;

    public ListBanksQueryHandler(ISystemReferenceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<BankDto>> Handle(ListBanksQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Banks
            .AsNoTracking()
            .Where(b => b.IsActive);

        if (request.Kind.HasValue)
        {
            query = query.Where(b => b.Kind == request.Kind.Value);
        }

        return await query
            .OrderBy(b => b.SortOrder)
            .Select(b => new BankDto(b.Code, b.Name, b.AcquirerId, b.CardNetwork, b.Kind))
            .ToListAsync(cancellationToken);
    }
}
