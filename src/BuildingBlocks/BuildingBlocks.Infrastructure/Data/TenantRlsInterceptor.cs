using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BuildingBlocks.Infrastructure.Data;

public class TenantRlsInterceptor : DbTransactionInterceptor
{
    private readonly ITenantContext _tenantContext;

    public TenantRlsInterceptor(ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
    }

    public override async ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(
        DbConnection connection,
        TransactionStartingEventData eventData,
        InterceptionResult<DbTransaction> result,
        CancellationToken cancellationToken = default)
    {
        await SetTenantIdAsync(connection, cancellationToken);
        return await base.TransactionStartingAsync(connection, eventData, result, cancellationToken);
    }

    public override InterceptionResult<DbTransaction> TransactionStarting(
        DbConnection connection,
        TransactionStartingEventData eventData,
        InterceptionResult<DbTransaction> result)
    {
        SetTenantId(connection);
        return base.TransactionStarting(connection, eventData, result);
    }

    private async Task SetTenantIdAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT set_config('app.current_tenant_id', @tenantId, true);";
        
        var param = cmd.CreateParameter();
        param.ParameterName = "tenantId";
        param.Value = _tenantContext.TenantId?.ToString() ?? (object)DBNull.Value;
        cmd.Parameters.Add(param);
        
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    private void SetTenantId(DbConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT set_config('app.current_tenant_id', @tenantId, true);";
        
        var param = cmd.CreateParameter();
        param.ParameterName = "tenantId";
        param.Value = _tenantContext.TenantId?.ToString() ?? (object)DBNull.Value;
        cmd.Parameters.Add(param);
        
        cmd.ExecuteNonQuery();
    }
}
