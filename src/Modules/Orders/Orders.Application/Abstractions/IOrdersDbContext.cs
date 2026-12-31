using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Orders.Domain.Entities;

namespace Orders.Application.Abstractions;

public interface IOrdersDbContext
{
    DbSet<Quote> Quotes { get; }
    DbSet<QuoteLine> QuoteLines { get; }
    DbSet<Order> Orders { get; }
    DbSet<OrderLine> OrderLines { get; }
    DbSet<OrderDocumentLink> OrderDocumentLinks { get; }
    DatabaseFacade Database { get; }
    DbTransaction? CurrentDbTransaction { get; }

    void AddOutboxEvent(object integrationEvent);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
