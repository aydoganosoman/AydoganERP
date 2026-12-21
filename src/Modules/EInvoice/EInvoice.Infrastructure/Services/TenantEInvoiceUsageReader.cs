using EInvoice.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;

namespace EInvoice.Infrastructure.Services;

/// <summary>Counts current-month outgoing e-documents for a tenant (for SuperAdmin quota overview).</summary>
public sealed class TenantEInvoiceUsageReader : ITenantEInvoiceUsageReader
{
    private readonly EInvoiceDbContext _db;
    private readonly TimeProvider _time;

    public TenantEInvoiceUsageReader(EInvoiceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public Task<int> GetCurrentMonthSubmissionCountAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        return _db.Submissions.AsNoTracking()
            .IgnoreQueryFilters()
            .CountAsync(s => s.TenantId == tenantId && s.QueuedAt >= monthStart, cancellationToken);
    }
}
