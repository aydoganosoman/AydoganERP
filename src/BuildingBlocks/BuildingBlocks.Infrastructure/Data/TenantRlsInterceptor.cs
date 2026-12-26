using System;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BuildingBlocks.Infrastructure.Data;

/// <summary>
/// Publishes the current tenant to PostgreSQL for row-level security.
/// The setting is transaction-local, so it must run after BEGIN (TransactionStarted, not
/// TransactionStarting) and it never leaks through pooled connections. Queries that run outside
/// a transaction have no tenant and return no rows from RLS-protected tables.
/// </summary>
public class TenantRlsInterceptor : DbTransactionInterceptor
{
    private const string SetTenantSql =
        "SELECT set_config('app.current_tenant_id', @tenantId, true), " +
        "set_config('app.current_company_id', @companyId, true), " +
        "set_config('app.current_branch_id', @branchId, true), " +
        "set_config('app.current_branch_scope', @branchScope, true);";

    private readonly ITenantContext _tenantContext;

    public TenantRlsInterceptor(ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
    }

    public override async ValueTask<DbTransaction> TransactionStartedAsync(
        DbConnection connection,
        TransactionEndEventData eventData,
        DbTransaction result,
        CancellationToken cancellationToken = default)
    {
        await using var command = CreateSetTenantCommand(connection, result);
        await command.ExecuteNonQueryAsync(cancellationToken);
        return result;
    }

    public override DbTransaction TransactionStarted(
        DbConnection connection,
        TransactionEndEventData eventData,
        DbTransaction result)
    {
        using var command = CreateSetTenantCommand(connection, result);
        command.ExecuteNonQuery();
        return result;
    }

    private DbCommand CreateSetTenantCommand(DbConnection connection, DbTransaction transaction)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = SetTenantSql;

        AddParameter(command, "tenantId", _tenantContext.TenantId);
        AddParameter(command, "companyId", _tenantContext.CompanyId);
        AddParameter(command, "branchId", _tenantContext.BranchId);

        var branchScope = _tenantContext.IsAllBranchesScope
            ? "all"
            : _tenantContext.BranchId.HasValue
                ? "branch"
                : string.Empty;
        var scopeParam = command.CreateParameter();
        scopeParam.ParameterName = "branchScope";
        scopeParam.DbType = DbType.String;
        scopeParam.Value = branchScope;
        command.Parameters.Add(scopeParam);

        return command;
    }

    private static void AddParameter(DbCommand command, string name, Guid? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.DbType = DbType.String;
        parameter.Value = value?.ToString() ?? string.Empty;
        command.Parameters.Add(parameter);
    }
}
