using System;
using System.Collections.Generic;
using Identity.Domain.Entities;

namespace Identity.Infrastructure.Services;

public interface IJwtTokenService
{
    string GenerateUserToken(User user);
    string GenerateTenantToken(User user, Tenant tenant, List<string> roles, List<string> permissions, Guid? companyId = null,
        IEnumerable<string>? tenantPermissions = null);
}
