using System.Reflection;
using Approvals.Application.Abstractions;
using Orders.Application.Abstractions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using Customers.Application.Abstractions;
using Finance.Application.Abstractions;
using Inventory.Application.Abstractions;
using Shared.Application.Abstractions;

namespace AydoganERP.Tests;

public class RequestMarkerArchitectureTests
{
    public static TheoryData<string, Assembly, Type> ModuleAssemblies =>
        new()
        {
            { "Finance.Application", typeof(IFinanceRequest).Assembly, typeof(IFinanceRequest) },
            { "Inventory.Application", typeof(IInventoryRequest).Assembly, typeof(IInventoryRequest) },
            { "Customers.Application", typeof(ICustomerRequest).Assembly, typeof(ICustomerRequest) },
            { "CompanySettings.Application", typeof(ICompanySettingsRequest).Assembly, typeof(ICompanySettingsRequest) },
            { "Shared.Application", typeof(ISharedRequest).Assembly, typeof(ISharedRequest) },
            { "Approvals.Application", typeof(IApprovalsRequest).Assembly, typeof(IApprovalsRequest) },
            { "Orders.Application", typeof(IOrdersRequest).Assembly, typeof(IOrdersRequest) }
        };

    [Theory]
    [MemberData(nameof(ModuleAssemblies))]
    public void AllRequestsInTenantScopedModules_MustImplementTransactionMarkerInterface(
        string moduleName,
        Assembly assembly,
        Type markerInterface
    )
    {
        var requestTypes = assembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } || t.IsValueType)
            .Where(t => t.GetInterfaces().Any(IsRequestInterface))
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .ToList();

        Assert.NotEmpty(requestTypes);

        var missing = requestTypes
            .Where(t => !markerInterface.IsAssignableFrom(t) && !typeof(IPlatformRequest).IsAssignableFrom(t))
            .Select(t => t.FullName ?? t.Name)
            .ToList();

        Assert.True(
            missing.Count == 0,
            $"{moduleName} has {missing.Count} request(s) missing {markerInterface.Name}:\n" + string.Join("\n", missing)
        );
    }

    private static bool IsRequestInterface(Type iface) =>
        iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(IRequest<>);
}
