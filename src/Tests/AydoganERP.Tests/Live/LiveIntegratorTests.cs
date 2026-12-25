using System.Text.Json;
using AydoganERP.Tests.EInvoice;
using EInvoice.Abstractions;
using Finance.Contracts;
using EInvoice.Integrators.AydoganGateway;
using EInvoice.Integrators.Bien;
using EInvoice.Integrators.MySoft;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TenantManagement.Contracts;
using Xunit.Abstractions;
using EInvoice.Abstractions.Enums;
using Finance.Contracts.Enums;

namespace AydoganERP.Tests.Live;

/// <summary>
/// Read-only calls against the integrators' real test environments. They run only when the person running them
/// has filled in src/Tests/AydoganERP.Tests/live-integrators.json (git-ignored), and say so otherwise:
/// <code>
/// { "MySoft": { "Username": "client_id", "Password": "client_secret", "TaxNumber": "VKN",
///                "ConnectorGuid": "optional", "Url": "optional base url" },
///   "Bien":   { "Username": "...", "Password": "...", "TaxNumber": "VKN" } }
/// </code>
/// They also need AYDOGAN_LIVE=1, so an ordinary test run never reaches the real services:
/// AYDOGAN_LIVE=1 dotnet test --filter Category=Live. Only the send tests leave a document on a test service, and they
/// also need AYDOGAN_LIVE_SEND=1. Credentials are never printed.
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

    [Fact]
    public Task AydoganGateway_MySoftAccount_ReadsRegistryAndInboxes() =>
        RunGatewayAsync("AydoganGateway (MySoft)", "AYDOGAN_GATEWAY_MYSOFT_KEY", "AydoganGatewayMySoft");

    [Fact]
    public Task AydoganGateway_BienAccount_ReadsRegistryAndInboxes() =>
        RunGatewayAsync("AydoganGateway (Bien)", "AYDOGAN_GATEWAY_BIEN_KEY", "AydoganGatewayBien");

    /// <summary>Bien checks our UBL against GİB's schema and rules without recording anything.</summary>
    [Fact]
    public async Task Bien_ValidatesOurEInvoiceEArchiveAndEDespatch()
    {
        var section = Settings()?.GetSection("Bien");
        if (section is null || string.IsNullOrWhiteSpace(section["Username"]) || string.IsNullOrWhiteSpace(section["TaxNumber"]))
        {
            _output.WriteLine($"Bien: AYDOGAN_LIVE=1 not set or no test account with a TaxNumber in {SettingsPath}; skipped.");
            return;
        }

        var bien = (BienIntegrator)Create("Bien", section["Url"]);
        var account = new EInvoiceCredentials("bien", section["Username"]!, section["Password"]!, null, true);
        var seller = new SellerParty("Test Firma A.Ş.", section["TaxNumber"], "Beşiktaş", "İstanbul", "Beşiktaş",
            "Barbaros Blv. 10", "info@firma.test", null, null, null, null);
        var now = DateTime.UtcNow.AddMinutes(-5);
        var problems = new List<string>();

        async Task Check(string name, Func<Task<string?>> validate)
        {
            var problem = await validate();
            _output.WriteLine($"{name}: {problem ?? "valid"}");
            if (problem is not null)
            {
                problems.Add($"{name}: {problem}");
            }
        }

        var invoice = EDocumentSamples.Document("BİEN TEKNOLOJİ ANONİM ŞİRKETİ", "1700318993") with
        {
            DocumentNumber = $"TST{now.Year}000000001",
            IssueDateUtc = now
        };
        invoice = invoice with { Buyer = invoice.Buyer with { PkAlias = "urn:mail:defaultpk@bienteknoloji.com.tr" } };
        await Check("e-Fatura", () => bien.ValidateInvoiceAsync(account, invoice, seller, CancellationToken.None));

        var archive = EDocumentSamples.Document("Test Kişi", "11111111111", EDocumentKind.EArchive) with
        {
            DocumentNumber = $"TSA{now.Year}000000001",
            IssueDateUtc = now
        };
        archive = archive with { Buyer = archive.Buyer with { PkAlias = null } };
        await Check("e-Arşiv", () => bien.ValidateInvoiceAsync(account, archive, seller, CancellationToken.None));

        var despatch = EDespatchTests.Document() with
        {
            DocumentNumber = $"TSI{now.Year}000000001",
            IssueDateUtc = now,
            ShipmentDateUtc = now.AddMinutes(1)
        };
        var receiver = despatch.Receiver with
        {
            TaxNumber = "1700318993", Name = "BİEN TEKNOLOJİ ANONİM ŞİRKETİ", PkAlias = "urn:mail:testirsaliyepk@bienteknoloji.com.tr"
        };
        despatch = despatch with { Receiver = receiver, DeliveryAddress = receiver };
        await Check("e-İrsaliye", () => bien.ValidateDespatchAsync(account, despatch, seller, CancellationToken.None));

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    /// <summary>
    /// Sends one e-archive invoice to Bien's test service, then reads its status and PDF. It leaves a record there,
    /// so it also needs AYDOGAN_LIVE_SEND=1.
    /// </summary>
    [Fact]
    public async Task Bien_SendsAnEArchiveInvoice_AndReadsItsStatusAndPdf()
    {
        var section = Settings()?.GetSection("Bien");
        if (Environment.GetEnvironmentVariable("AYDOGAN_LIVE_SEND") != "1" || section is null
            || string.IsNullOrWhiteSpace(section["Username"]) || string.IsNullOrWhiteSpace(section["TaxNumber"]))
        {
            _output.WriteLine("Bien send: needs AYDOGAN_LIVE=1, AYDOGAN_LIVE_SEND=1 and a test account with a TaxNumber; skipped.");
            return;
        }

        var bien = (BienIntegrator)Create("Bien", section["Url"]);
        var account = new EInvoiceCredentials("bien", section["Username"]!, section["Password"]!, null, true);
        var seller = new SellerParty("Test Firma A.Ş.", section["TaxNumber"], "Beşiktaş", "İstanbul", "Beşiktaş",
            "Barbaros Blv. 10", "info@firma.test", null, null, null, null);
        var now = DateTime.UtcNow.AddMinutes(-5);
        var sequence = Random.Shared.NextInt64(1, 999_999_999);
        // The series must be one the account may use; AYDOGAN_LIVE_SERIES picks it, AYDOGAN_LIVE_KIND=EInvoice sends an
        // e-invoice to Bien's own mailbox instead of an e-archive invoice.
        var series = Environment.GetEnvironmentVariable("AYDOGAN_LIVE_SERIES") is { Length: 3 } chosen ? chosen.ToUpperInvariant() : "TSA";
        var kind = Environment.GetEnvironmentVariable("AYDOGAN_LIVE_KIND") == "EInvoice" ? EDocumentKind.EInvoice : EDocumentKind.EArchive;
        var archive = kind == EDocumentKind.EInvoice
            ? EDocumentSamples.Document("BİEN TEKNOLOJİ ANONİM ŞİRKETİ", "1700318993")
            : EDocumentSamples.Document("Test Kişi", "11111111111", EDocumentKind.EArchive);
        archive = archive with
        {
            DocumentNumber = $"{series}{now.Year}{sequence:000000000}",
            Ettn = Guid.NewGuid(),
            IssueDateUtc = now
        };
        archive = archive with
        {
            Buyer = archive.Buyer with { PkAlias = kind == EDocumentKind.EInvoice ? "urn:mail:defaultpk@bienteknoloji.com.tr" : null }
        };
        _output.WriteLine($"Sending {kind} {archive.DocumentNumber}, ETTN {archive.Ettn}");

        var sent = await bien.SendAsync(account, archive, seller, CancellationToken.None);
        _output.WriteLine($"Sent: reference {sent.ProviderReference}, message {sent.Message ?? "-"}");

        DocumentStatus? status = null;
        for (var attempt = 0; attempt < 6; attempt++)
        {
            status = await bien.GetStatusAsync(account, archive.Ettn, kind, CancellationToken.None);
            _output.WriteLine($"Status: {status?.State.ToString() ?? "unknown"} ({status?.ProviderStatus}) {status?.Detail}");
            if (status is { State: not DocumentState.Processing })
            {
                break;
            }

            await Task.Delay(TimeSpan.FromSeconds(5));
        }

        var pdf = await bien.GetPdfAsync(account, archive.Ettn, kind, CancellationToken.None);
        _output.WriteLine($"PDF: {pdf.ContentType}, {pdf.Content.Length} bytes");
        Assert.Equal("application/pdf", pdf.ContentType);
        Assert.NotEqual(DocumentState.Failed, status?.State);
    }

    /// <summary>
    /// Sends one e-archive invoice to MySoft's test service, then reads its status and PDF. It leaves a record there,
    /// so it also needs AYDOGAN_LIVE_SEND=1. AYDOGAN_LIVE_SERIES picks a series the account may use.
    /// </summary>
    [Fact]
    public async Task MySoft_SendsAnEArchiveInvoice_AndReadsItsStatusAndPdf()
    {
        var section = Settings()?.GetSection("MySoft");
        if (Environment.GetEnvironmentVariable("AYDOGAN_LIVE_SEND") != "1" || section is null
            || string.IsNullOrWhiteSpace(section["Username"]) || string.IsNullOrWhiteSpace(section["TaxNumber"]))
        {
            _output.WriteLine("MySoft send: needs AYDOGAN_LIVE=1, AYDOGAN_LIVE_SEND=1 and a test account with a TaxNumber; skipped.");
            return;
        }

        var mysoft = Create("MySoft", section["Url"]);
        var account = new EInvoiceCredentials("mysoft", section["Username"]!, section["Password"]!, section["ConnectorGuid"], true);
        var seller = new SellerParty("Test Firma A.Ş.", section["TaxNumber"], "Beşiktaş", "İstanbul", "Beşiktaş",
            "Barbaros Blv. 10", "info@firma.test", null, null, null, null);
        var now = DateTime.UtcNow.AddMinutes(-5);
        var series = Environment.GetEnvironmentVariable("AYDOGAN_LIVE_SERIES") is { Length: 3 } chosen ? chosen.ToUpperInvariant() : "TSA";
        var archive = EDocumentSamples.Document("Test Kişi", "11111111111", EDocumentKind.EArchive) with
        {
            DocumentNumber = $"{series}{now.Year}{Random.Shared.NextInt64(1, 999_999_999):000000000}",
            Ettn = Guid.NewGuid(),
            IssueDateUtc = now
        };
        archive = archive with { Buyer = archive.Buyer with { PkAlias = null } };
        _output.WriteLine($"Sending e-archive {archive.DocumentNumber}, ETTN {archive.Ettn}");

        var sent = await mysoft.SendAsync(account, archive, seller, CancellationToken.None);
        _output.WriteLine($"Sent: reference {sent.ProviderReference}, message {sent.Message ?? "-"}");

        DocumentStatus? status = null;
        for (var attempt = 0; attempt < 6; attempt++)
        {
            status = await mysoft.GetStatusAsync(account, archive.Ettn, EDocumentKind.EArchive, CancellationToken.None);
            _output.WriteLine($"Status: {status?.State.ToString() ?? "unknown"} ({status?.ProviderStatus}) {status?.Detail}");
            if (status is { State: not DocumentState.Processing })
            {
                break;
            }

            await Task.Delay(TimeSpan.FromSeconds(5));
        }

        Assert.NotNull(status);
        Assert.NotEqual(DocumentState.Failed, status.State);
        if (status.State == DocumentState.Processing)
        {
            _output.WriteLine("MySoft is still processing the document; its PDF was not asked for.");
            return;
        }

        var pdf = await mysoft.GetPdfAsync(account, archive.Ettn, EDocumentKind.EArchive, CancellationToken.None);
        _output.WriteLine($"PDF: {pdf.ContentType}, {pdf.Content.Length} bytes");
        Assert.Equal("application/pdf", pdf.ContentType);
    }

    /// <summary>
    /// Sends one e-invoice to MySoft's own test mailbox. Needs AYDOGAN_LIVE_SEND=1; AYDOGAN_LIVE_SERIES picks the series.
    /// </summary>
    [Fact]
    public Task MySoft_SendsAnEInvoice_AndReadsItsStatusAndPdf() => SendToMySoftAsync(EDocumentKind.EInvoice);

    /// <summary>The same for an e-despatch, to MySoft's despatch test mailbox.</summary>
    [Fact]
    public Task MySoft_SendsAnEDespatch_AndReadsItsStatusAndPdf() => SendToMySoftAsync(EDocumentKind.EDespatch);

    private async Task SendToMySoftAsync(EDocumentKind kind)
    {
        var section = Settings()?.GetSection("MySoft");
        if (Environment.GetEnvironmentVariable("AYDOGAN_LIVE_SEND") != "1" || section is null
            || string.IsNullOrWhiteSpace(section["Username"]) || string.IsNullOrWhiteSpace(section["TaxNumber"]))
        {
            _output.WriteLine("MySoft send: needs AYDOGAN_LIVE=1, AYDOGAN_LIVE_SEND=1 and a test account with a TaxNumber; skipped.");
            return;
        }

        var mysoft = Create("MySoft", section["Url"]);
        var account = new EInvoiceCredentials("mysoft", section["Username"]!, section["Password"]!, section["ConnectorGuid"], true);
        var taxNumber = section["TaxNumber"]!;
        var seller = new SellerParty("Test Firma A.Ş.", taxNumber, "Beşiktaş", "İstanbul", "Beşiktaş",
            "Barbaros Blv. 10", "info@firma.test", null, null, null, null);
        var now = DateTime.UtcNow.AddMinutes(-5);
        var despatched = kind == EDocumentKind.EDespatch;
        var series = Environment.GetEnvironmentVariable("AYDOGAN_LIVE_SERIES") is { Length: 3 } chosen
            ? chosen.ToUpperInvariant()
            : despatched ? "TSI" : "TSA";
        var number = $"{series}{now.Year}{Random.Shared.NextInt64(1, 999_999_999):000000000}";
        var ettn = Guid.NewGuid();
        // The account sends to itself: its own registry entry names the buyer and the test mailbox.
        var entry = await mysoft.FindTaxpayerAsync(account, taxNumber, CancellationToken.None);
        Assert.NotNull(entry);
        var alias = Environment.GetEnvironmentVariable("AYDOGAN_LIVE_PK")
            ?? (despatched ? "urn:mail:defaultdespatchpk@mysoft.com.tr" : "urn:mail:demopk@mysoft.com.tr");
        Assert.Contains(alias, entry.Aliases);
        _output.WriteLine($"Sending {kind} {number}, ETTN {ettn}, to {alias}");

        SendResult sent;
        if (despatched)
        {
            var despatch = EDespatchTests.Document() with
            {
                DocumentNumber = number, Ettn = ettn, IssueDateUtc = now, ShipmentDateUtc = now.AddMinutes(1)
            };
            var receiver = despatch.Receiver with { TaxNumber = taxNumber, Name = entry.Name, PkAlias = alias };
            despatch = despatch with { Receiver = receiver, DeliveryAddress = receiver };
            sent = await mysoft.SendDespatchAsync(account, despatch, seller, CancellationToken.None);
        }
        else
        {
            var invoice = EDocumentSamples.Document(entry.Name, taxNumber) with
            {
                DocumentNumber = number, Ettn = ettn, IssueDateUtc = now
            };
            invoice = invoice with { Buyer = invoice.Buyer with { PkAlias = alias } };
            sent = await mysoft.SendAsync(account, invoice, seller, CancellationToken.None);
        }

        _output.WriteLine($"Sent: reference {sent.ProviderReference}, message {sent.Message ?? "-"}");

        DocumentStatus? status = null;
        for (var attempt = 0; attempt < 6; attempt++)
        {
            status = await mysoft.GetStatusAsync(account, ettn, kind, CancellationToken.None);
            _output.WriteLine($"Status: {status?.State.ToString() ?? "unknown"} ({status?.ProviderStatus}) {status?.Detail}");
            if (status is { State: not DocumentState.Processing })
            {
                break;
            }

            await Task.Delay(TimeSpan.FromSeconds(5));
        }

        Assert.NotNull(status);
        Assert.NotEqual(DocumentState.Failed, status.State);
        if (status.State == DocumentState.Processing)
        {
            _output.WriteLine("MySoft is still processing the document; its PDF was not asked for.");
            return;
        }

        var pdf = await mysoft.GetPdfAsync(account, ettn, kind, CancellationToken.None);
        _output.WriteLine($"PDF: {pdf.ContentType}, {pdf.Content.Length} bytes");
        Assert.Equal("application/pdf", pdf.ContentType);
    }

    private async Task RunAsync(string provider)
    {
        var section = Settings()?.GetSection(provider);
        if (section is null || string.IsNullOrWhiteSpace(section["Username"]) || string.IsNullOrWhiteSpace(section["Password"]))
        {
            _output.WriteLine($"{provider}: AYDOGAN_LIVE=1 not set or no test account in {SettingsPath}; skipped.");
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

    private async Task RunGatewayAsync(string label, string envKeyName, string settingsSectionName)
    {
        if (Environment.GetEnvironmentVariable("AYDOGAN_LIVE") != "1")
        {
            _output.WriteLine($"{label}: AYDOGAN_LIVE=1 not set; skipped.");
            return;
        }

        var section = Settings()?.GetSection(settingsSectionName);
        var apiKey = Environment.GetEnvironmentVariable(envKeyName)
            ?? section?["ApiKey"]
            ?? section?["Password"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _output.WriteLine($"{label}: {envKeyName} not set and no key in {SettingsPath}; skipped.");
            return;
        }

        var url = section?["Url"];
        var integrator = Create("AydoganGateway", url);
        var account = new EInvoiceCredentials("aydogangateway", "api-key", apiKey, null, true);
        var taxNumber = section?["TaxNumber"];
        if (string.IsNullOrWhiteSpace(taxNumber))
        {
            taxNumber = "1700318993"; // Bien Teknoloji public test VKN
        }

        _output.WriteLine($"{label}: test environment {url ?? "(default test url)"}");

        var taxpayer = await integrator.FindTaxpayerAsync(account, taxNumber, CancellationToken.None);
        _output.WriteLine(taxpayer is null
            ? $"Registry: {taxNumber} is not an e-invoice taxpayer."
            : $"Registry: {taxpayer.Name}, invoice aliases: {taxpayer.Aliases.Count}, despatch aliases: {taxpayer.DespatchAliases?.Count.ToString() ?? "n/a"}");

        var now = DateTime.UtcNow;
        var query = new InboxQuery(now.AddDays(-30), now, null);

        var invoices = await integrator.ListInboxAsync(account, query, CancellationToken.None);
        _output.WriteLine($"Invoice inbox, last 30 days: {invoices.Items.Count} (more pages: {invoices.NextCursor is not null})");
        foreach (var item in invoices.Items.Take(5))
        {
            _output.WriteLine($"  {item.DocumentNumber} {item.IssueDate} {item.SenderName} {item.PayableAmount} {item.Currency} {item.Status.State}");
        }

        try
        {
            var despatches = await integrator.ListDespatchInboxAsync(account, query, CancellationToken.None);
            _output.WriteLine($"Despatch inbox, last 30 days: {despatches.Items.Count} (more pages: {despatches.NextCursor is not null})");
            foreach (var item in despatches.Items.Take(5))
            {
                _output.WriteLine($"  {item.DocumentNumber} {item.IssueDate} {item.SenderName} {item.State} ({item.ProviderStatus})");
            }
        }
        catch (Exception exception) when (exception is IntegratorRejectedException or IntegratorUnavailableException)
        {
            _output.WriteLine($"Despatch inbox could not be read: {exception.Message}");
        }
    }

    private static IConfiguration? Settings() =>
        Environment.GetEnvironmentVariable("AYDOGAN_LIVE") == "1" && File.Exists(SettingsPath)
            ? new ConfigurationBuilder().AddJsonFile(SettingsPath, optional: true).Build()
            : null;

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
        else if (provider == "AydoganGateway")
        {
            services.AddAydoganGatewayIntegrator(configuration);
        }
        else
        {
            services.AddMySoftIntegrator(configuration);
        }

        return services.BuildServiceProvider().GetRequiredService<IEInvoiceIntegrator>();
    }
}
