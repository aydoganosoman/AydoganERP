using EInvoice.Abstractions;

namespace EInvoice.Application.Abstractions;

/// <summary>The integrators this installation can talk to, by provider key.</summary>
public class IntegratorRegistry
{
    private readonly Dictionary<string, IEInvoiceIntegrator> _integrators;

    public IntegratorRegistry(IEnumerable<IEInvoiceIntegrator> integrators) =>
        _integrators = integrators.ToDictionary(i => i.ProviderKey, StringComparer.OrdinalIgnoreCase);

    public IEInvoiceIntegrator? Find(string providerKey) => _integrators.GetValueOrDefault(providerKey);
}
