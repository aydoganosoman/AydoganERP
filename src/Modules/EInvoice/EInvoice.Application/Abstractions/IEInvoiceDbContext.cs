using EInvoice.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace EInvoice.Application.Abstractions;

public interface IEInvoiceDbContext
{
    DbSet<EInvoiceSubmission> Submissions { get; }
    DbSet<IncomingInvoice> IncomingInvoices { get; }
    DbSet<InboxSync> InboxSyncs { get; }
    DbSet<IncomingDespatch> IncomingDespatches { get; }
    DbSet<DespatchAnswerRecord> DespatchAnswers { get; }
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
