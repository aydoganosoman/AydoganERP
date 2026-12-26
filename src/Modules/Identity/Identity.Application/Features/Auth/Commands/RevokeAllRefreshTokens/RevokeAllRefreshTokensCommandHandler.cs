using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Auth.Commands.RevokeAllRefreshTokens;

public class RevokeAllRefreshTokensCommandHandler : ICommandHandler<RevokeAllRefreshTokensCommand, int>
{
    private readonly IIdentityDbContext _db;

    public RevokeAllRefreshTokensCommandHandler(IIdentityDbContext db)
    {
        _db = db;
    }

    public async Task<int> Handle(RevokeAllRefreshTokensCommand request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var ip = ClientDeviceParser.NormalizeIp(request.IpAddress);

        var activeTokens = await _db.RefreshTokens
            .Where(rt => rt.UserId == request.UserId && rt.RevokedAt == null && rt.ExpiresAt > now)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.Revoke("LogoutAll", ip, now);
        }

        if (activeTokens.Count > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return activeTokens.Count;
    }
}
