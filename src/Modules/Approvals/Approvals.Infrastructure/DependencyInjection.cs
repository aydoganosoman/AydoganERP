using Approvals.Application.Abstractions;
using Approvals.Contracts;
using Approvals.Infrastructure.Data;
using Approvals.Infrastructure.Services;
using BuildingBlocks.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Approvals.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddApprovalsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<ApprovalsDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("AppDb")));

        services.AddScoped<IApprovalsDbContext>(provider => provider.GetRequiredService<ApprovalsDbContext>());
        services.AddScoped<IApprovalSubmissionService, ApprovalSubmissionService>();
        services.AddModuleOutbox<ApprovalsDbContext>("approvals");
        services.AddModuleInbox<ApprovalsDbContext>();

        return services;
    }
}
