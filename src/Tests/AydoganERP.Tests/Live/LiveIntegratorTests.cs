using System.Text.Json;
using EInvoice.Abstractions;
using EInvoice.Integrators.Bien;
using EInvoice.Integrators.MySoft;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TenantManagement.Contracts;
using Xunit.Abstractions;

namespace AydoganERP.Tests.Live;

/// <summary>
/// Read-only calls against the integrators' real test environments. They run only when the person running them
/// has filled in src/Tests/AydoganERP.Tests/live-integrators.json (git-ignored), and say so otherwise:
/// <code>
/// { "MySoft": { "Username": "...", "Password": "...", "TaxNumber": "VKN", "Url": "optional base url" },
///   "Bien":   { "Username": "...", "Password": "...", "TaxNumber": "VKN" } }
/// </code>
/// Run them alone: dotnet test --filter Category=Live. Nothing here sends a document; credentials are never printed.
/// </summary>
[Trait("Category", "Live")]
public class LiveIntegratorTests
{
    private static readonly string SettingsPath = FindSettings();

    /// <summary>The file sits next to the test project, which is found by walking up from the test's output folder.</summary>
    private static string FindSettings()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "AydoganERP.Tests.csproj")))
            {
                return Path.Combine(folder.FullName, "live-integrators.json");
            }
        }

        return Path.Combine(AppContext.BaseDirectory, "live-integrators.json");
    }

    private readonly ITestOutputHelper _output;

    public LiveIntegratorTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public Task MySoft_TestAccount_ReadsItsRegistryEntryAndInboxes() => RunAsync("MySoft");

    [Fact]
    public Task Bien_TestAccount_ReadsItsRegistryEntryAndInboxes() => RunAsync("Bien");

    private async Task RunAsync(string provider)
    {
        var section = Settings()?.GetSection(provider);
        if (section is null || string.IsNullOrWhiteSpace(section["Username"]) || string.IsNullOrWhiteSpace(section["Password"]))
        {
            _output.WriteLine($"{provider}: no test account in {SettingsPath}; skipped.");
            return;
        }

        var integrator = Create(provider, section["Url"]);
        var account = new EInvoiceCredentials(provider.ToLowerInvariant(), section["Username"]!, section["Password"]!, section["ConnectorGuid"], true);
        var taxNumber = section["TaxNumber"];
        _output.WriteLine($"{provider}: test environment {section["Url"] ?? "(default test url)"}");

        if (!string.IsNullOrWhiteSpace(taxNumber))
        {
            var taxpayer = await integrator.FindTaxpayerAsync(account, taxNumber, CancellationToken.None);
            _output.WriteLine(taxpayer is null
                ? $"Registry: {taxNumber} is not an e-invoice taxpayer."
                : $"Registry: {taxpayer.Name}, aliases: {string.Join(", ", taxpayer.Aliases)}");
        }

        var now = DateTime.UtcNow;
        var query = new InboxQuery(now.AddDays(-30), now, null, string.IsNullOrWhiteSpace(taxNumber) ? null : taxNumber);

        var invoices = await integrator.ListInboxAsync(account, query, CancellationToken.None);
        _output.WriteLine($"Invoice inbox, last 30 days, first page: {invoices.Items.Count} (more pages: {invoices.NextCursor is not null})");
        foreach (var item in invoices.Items.Take(5))
        {
            _output.WriteLine($"  {item.DocumentNumber} {item.IssueDate} {item.SenderName} {item.PayableAmount} {item.Currency} {item.Status.State}");
        }

        try
        {
            var despatches = await integrator.ListDespatchInboxAsync(account, query, CancellationToken.None);
            _output.WriteLine($"Despatch inbox, last 30 days, first page: {despatches.Items.Count}");
            foreach (var item in despatches.Items.Take(5))
            {
                _output.WriteLine($"  {item.DocumentNumber} {item.IssueDate} {item.SenderName} {item.State} ({item.ProviderStatus})");
            }
        }
        catch (Exception exception) when (exception is IntegratorRejectedException or IntegratorUnavailableException)
        {
            // An account without e-despatch says so here; the app reads invoices regardless.
            _output.WriteLine($"Despatch inbox could not be read: {exception.Message}");
        }
    }

    private static IConfiguration? Settings() =>
        File.Exists(SettingsPath) ? new ConfigurationBuilder().AddJsonFile(SettingsPath, optional: true).Build() : null;

    private static IEInvoiceIntegrator Create(string provider, string? url)
    {
        var overrides = new Dictionary<string, string?>();
        if (!string.IsNullOrWhiteSpace(url))
        {
            overrides[$"EInvoice:Integrators:{provider}:TestUrl"] = url;
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(overrides).Build();
        var services = new ServiceCollection();
        if (provider == "Bien")
        {
            services.AddBienIntegrator(configuration);
        }
        else
        {
            services.AddMySoftIntegrator(configuration);
        }

        return services.BuildServiceProvider().GetRequiredService<IEInvoiceIntegrator>();
    }
}
