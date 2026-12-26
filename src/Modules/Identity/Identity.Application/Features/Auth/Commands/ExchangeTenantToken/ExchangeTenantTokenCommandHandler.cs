using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Auth.Commands.ExchangeTenantToken;

public class ExchangeTenantTokenCommandHandler : ICommandHandler<ExchangeTenantTokenCommand, ExchangeTenantTokenResult>
{
    private readonly IIdentityDbContext _db;
    private readonly TenantTokenIssuer _tokenIssuer;

    public ExchangeTenantTokenCommandHandler(IIdentityDbContext db, TenantTokenIssuer tokenIssuer)
    {
        _db = db;
        _tokenIssuer = tokenIssuer;
    }

    public async Task<ExchangeTenantTokenResult> Handle(ExchangeTenantTokenCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);
        if (user is null)
        {
            return new ExchangeTenantTokenResult(ExchangeTenantTokenOutcome.Unauthorized);
        }

        return await _tokenIssuer.IssueAsync(
            user,
            request.TenantId,
            request.CompanyId,
            request.BranchId,
            request.AllBranches,
            cancellationToken);
    }
}
