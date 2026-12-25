using System.Data.Common;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Abstractions;

public interface IBarcodeSequences
{
    /// <summary>
    /// Advances the counter of a kind and prefix on the caller's transaction and returns the number now taken;
    /// <paramref name="startAt"/> is the number a counter that does not exist yet begins with.
    /// </summary>
    Task<long> NextAsync(DbTransaction transaction, BarcodeSymbology symbology, string prefix, long startAt, CancellationToken cancellationToken);
}
