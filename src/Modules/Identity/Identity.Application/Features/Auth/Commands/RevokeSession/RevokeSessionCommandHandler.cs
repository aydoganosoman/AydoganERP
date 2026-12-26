using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Auth.Commands.RevokeSession;

public class RevokeSessionCommandHandler : ICommandHandler<RevokeSessionCommand, bool>
{
    private readonly IIdentityDbContext _db;

    public RevokeSessionCommandHandler(IIdentityDbContext db)
    {
        _db = db;
    }

    public async Task<bool> Handle(RevokeSessionCommand request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var ip = ClientDeviceParser.NormalizeIp(request.IpAddress);

        var matchingTokens = await _db.RefreshTokens
            .Where(rt => rt.UserId == request.UserId
                && rt.RevokedAt == null
                && rt.ExpiresAt > now
                && (rt.Id == request.SessionId || rt.FamilyId == request.SessionId))
            .ToListAsync(cancellationToken);

        if (matchingTokens.Count == 0)
        {
            return false;
        }

        foreach (var token in matchingTokens)
        {
            token.Revoke("SessionRevoked", ip, now);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
