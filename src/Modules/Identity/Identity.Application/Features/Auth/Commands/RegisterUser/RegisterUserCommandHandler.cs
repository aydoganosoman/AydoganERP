using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TenantManagement.Contracts;

namespace Identity.Application.Features.Auth.Commands.RegisterUser;

public class RegisterUserCommandHandler : ICommandHandler<RegisterUserCommand, RegisterUserResult>
{
    private readonly IIdentityDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITenantProvisioningService _tenants;

    public RegisterUserCommandHandler(
        IIdentityDbContext db,
        IPasswordHasher passwordHasher,
        ITenantProvisioningService tenants)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _tenants = tenants;
    }

    public async Task<RegisterUserResult> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.ToLowerInvariant().Trim();
        if (await _db.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            return new RegisterUserResult(RegisterUserOutcome.BadRequest, "Bu e-posta ile kayıtlı bir kullanıcı zaten var.");
        }

        if (request.Password is not { Length: >= 8 and <= 72 })
        {
            return new RegisterUserResult(RegisterUserOutcome.BadRequest, "Şifre 8 ile 72 karakter arasında olmalı.");
        }

        var wantsTenant = !string.IsNullOrWhiteSpace(request.TenantName) && !string.IsNullOrWhiteSpace(request.Subdomain);
        if (wantsTenant && !await _tenants.IsSubdomainAvailableAsync(request.Subdomain!, cancellationToken))
        {
            return new RegisterUserResult(RegisterUserOutcome.BadRequest, "Bu alt alan adı zaten kullanılıyor.");
        }

        var user = new User(Guid.NewGuid(), email, _passwordHasher.HashPassword(request.Password));

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        Guid? tenantId = null;
        if (wantsTenant)
        {
            tenantId = await _tenants.CreateTenantAsync(
                new NewTenant(request.TenantName!, request.Subdomain!, request.CustomDomain, request.Plan ?? "Basic", user.Id),
                _db.CurrentDbTransaction!,
                cancellationToken);

            if (tenantId is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new RegisterUserResult(RegisterUserOutcome.Conflict, "Bu alt alan adı ya da özel alan adı zaten kullanılıyor.");
            }
        }

        await transaction.CommitAsync(cancellationToken);

        return new RegisterUserResult(
            RegisterUserOutcome.Success,
            UserId: user.Id,
            Email: user.Email,
            TenantId: tenantId,
            TenantProvisioning: tenantId.HasValue);
    }
}
