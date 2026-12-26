using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Auth.Commands.RevokeRefreshToken;

public class RevokeRefreshTokenCommandHandler : ICommandHandler<RevokeRefreshTokenCommand, bool>
{
    private readonly IIdentityDbContext _db;

    public RevokeRefreshTokenCommandHandler(IIdentityDbContext db)
    {
        _db = db;
    }

    public async Task<bool> Handle(RevokeRefreshTokenCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return false;
        }

        var tokenHash = Domain.Entities.RefreshToken.HashToken(request.RefreshToken);
        var token = await _db.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (token is null)
        {
            return false;
        }

        if (!token.IsRevoked)
        {
            token.Revoke("Logout", ClientDeviceParser.NormalizeIp(request.IpAddress), DateTime.UtcNow);
            await _db.SaveChangesAsync(cancellationToken);
        }

        return true;
    }
}
