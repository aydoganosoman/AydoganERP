using BuildingBlocks.Application.Messaging;

namespace Identity.Application.Features.Auth.Commands.RefreshToken;

public record RefreshTokenCommand(
    string RefreshToken,
    Guid? TenantId = null,
    Guid? CompanyId = null,
    Guid? BranchId = null,
    bool? AllBranches = null,
    string? IpAddress = null,
    string? UserAgent = null,
    string? DeviceName = null) : ICommand<RefreshTokenResult>;
