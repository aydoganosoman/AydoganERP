using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Finance.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;

namespace AydoganERP.Tests.Integration;

/// <summary>
/// Issuing a despatch or an invoice moves the company's stock, once: the finance module says what happened through its
/// outbox, and the inventory module acts on it.
/// </summary>
[Collection(PostgresCollection.Name)]
public class StockPostingApiTests
{
    private readonly TestAccounts _accounts;
    private readonly PostgresFixture _fixture;

    public StockPostingApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _accounts = new TestAccounts(fixture.Factory.CreateClient());
    }

    [Fact]
    public async Task IssuedDespatch_TakesStockOut_InTheBaseUnit_AndOnlyOnce()
    {
        var account = await ReadyAccountAsync();
        var (productId, cartonId) = await CreateProductAsync(account.Token, "V-1", stock: 30);

        // Two cartons of twelve, then half a dozen pieces more on a second line of the same product.
        var despatch = await CreateDespatchAsync(account.Token, Line(productId, 2, "BX"), Line(productId, 6, "C62"));
        var issued = await IssueAsync(account.Token, $"/api/finance/despatches/{despatch}/issue");
        var handled = await _accounts.ForStockAsync(account.Token, "Despatch", despatch);

        Assert.Empty(handled.GetProperty("warnings").EnumerateArray());
        Assert.Equal(0m, await StockAsync(account.Token, productId));
        var movement = Assert.Single(await MovementsAsync(account.Token, productId), m => m.GetProperty("movementType").GetInt32() == 1);
        Assert.Equal(-30m, movement.GetProperty("quantity").GetDecimal());
        Assert.Equal(issued.GetProperty("documentNumber").GetString(), movement.GetProperty("referenceDocument").GetString());

        // Issuing a despatch that is already issued does not take the stock again.
        await IssueAsync(account.Token, $"/api/finance/despatches/{despatch}/issue");
        Assert.Equal(0m, await StockAsync(account.Token, productId));
        Assert.NotEqual(Guid.Empty, cartonId);

        // Finance's outbox Id arrives as the MassTransit MessageId and is recorded in Inventory's inbox.
        var outboxId = await PostgresFixture.ScalarAsync<Guid>(_fixture.AppAdminConnection, $"""
            SELECT "Id" FROM finance.outbox_messages WHERE "Payload"->>'DespatchId' = '{despatch}'
            """);
        Assert.Equal(1L, await PostgresFixture.ScalarAsync<long>(_fixture.AppAdminConnection, $"""
            SELECT count(*) FROM inventory.inbox_messages
            WHERE "MessageId" = '{outboxId}' AND "Consumer" = 'StockDocumentConsumer'
            """));
    }

    [Fact]
    public async Task IssuedSale_KeepsTheUnitItWasSoldIn_AndWarnsWhenStockGoesNegative()
    {
        var account = await ReadyAccountAsync();
        var (productId, _) = await CreateProductAsync(account.Token, "V-2", stock: 5);

        var invoice = await CreateInvoiceAsync(account.Token, InvoiceLine(productId, 1, "BX"));
        await IssueAsync(account.Token, $"/api/finance/invoices/{invoice}/issue");
        var handled = await _accounts.ForStockAsync(account.Token, "Invoice", invoice);

        // One carton is twelve pieces; five were on hand, so the invoice is issued and stock is seven short.
        Assert.Equal(-7m, await StockAsync(account.Token, productId));
        var warnings = handled.GetProperty("warnings").EnumerateArray().Select(w => w.GetString()).ToList();
        Assert.Contains(warnings, w => w!.Contains("V-2") && w.Contains("-7"));
        var movement = Assert.Single(await MovementsAsync(account.Token, productId), m => m.GetProperty("movementType").GetInt32() == 1);
        Assert.Equal((-12m, "BX", -1m), (movement.GetProperty("quantity").GetDecimal(), movement.GetProperty("unitCode").GetString(),
            movement.GetProperty("unitQuantity").GetDecimal()));
    }

    [Fact]
    public async Task ABilledDespatch_DoesNotTakeTheStockAgain_WhenItsInvoiceIsIssued()
    {
        var account = await ReadyAccountAsync();
        var (productId, _) = await CreateProductAsync(account.Token, "V-3", stock: 10);
        var despatch = await CreateDespatchAsync(account.Token, Line(productId, 4, "C62"));
        await IssueAsync(account.Token, $"/api/finance/despatches/{despatch}/issue");
        await _accounts.ForStockAsync(account.Token, "Despatch", despatch);
        Assert.Equal(6m, await StockAsync(account.Token, productId));

        var billed = await _accounts.SendAsync(HttpMethod.Post, "/api/finance/despatches/invoice", account.Token, new { ids = new[] { despatch } });
        Assert.Equal(HttpStatusCode.Created, billed.StatusCode);
        var invoiceId = (await billed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("invoiceId").GetGuid();

        await IssueAsync(account.Token, $"/api/finance/invoices/{invoiceId}/issue");
        await _accounts.ForStockAsync(account.Token, "Invoice", invoiceId, "CoveredByDespatches");

        Assert.Equal(6m, await StockAsync(account.Token, productId));
        Assert.Single(await MovementsAsync(account.Token, productId), m => m.GetProperty("movementType").GetInt32() == 1);
    }

    [Fact]
    public async Task AUnitTheCardLacks_LeavesTheProductOutWithAWarning_AndServicesAndFreeLinesMoveNothing()
    {
        var account = await ReadyAccountAsync();
        var (productId, _) = await CreateProductAsync(account.Token, "V-4", stock: 10);
        var service = await CreateProductAsync(account.Token, "H-1", stock: 0, productType: 1);

        var invoice = await CreateInvoiceAsync(account.Token, InvoiceLine(productId, 2, "KGM"), InvoiceLine(service.ProductId, 1, "C62"), InvoiceLine(null, 1, "C62"));
        await IssueAsync(account.Token, $"/api/finance/invoices/{invoice}/issue");
        var handled = await _accounts.ForStockAsync(account.Token, "Invoice", invoice);

        Assert.Equal(10m, await StockAsync(account.Token, productId));
        var warning = Assert.Single(handled.GetProperty("warnings").EnumerateArray()).GetString()!;
        Assert.Contains("V-4", warning);
        Assert.Contains("KGM", warning);
        Assert.Empty(await MovementsAsync(account.Token, service.ProductId));
    }

    [Fact]
    public async Task WithTheSettingOff_DocumentsMoveNoStock()
    {
        var account = await ReadyAccountAsync();
        var (productId, _) = await CreateProductAsync(account.Token, "V-5", stock: 10);
        Assert.Equal(HttpStatusCode.OK, (await _accounts.SendAsync(HttpMethod.Put, "/api/company-settings/defaults/", account.Token,
            new { defaultUnitCode = "C62", stockFollowsDocuments = false })).StatusCode);

        var despatch = await CreateDespatchAsync(account.Token, Line(productId, 4, "C62"));
        await IssueAsync(account.Token, $"/api/finance/despatches/{despatch}/issue");
        var invoice = await CreateInvoiceAsync(account.Token, InvoiceLine(productId, 3, "C62"));
        await IssueAsync(account.Token, $"/api/finance/invoices/{invoice}/issue");
        await _accounts.ForStockAsync(account.Token, "Despatch", despatch, "SettingOff");
        await _accounts.ForStockAsync(account.Token, "Invoice", invoice, "SettingOff");

        Assert.Equal(10m, await StockAsync(account.Token, productId));
        Assert.DoesNotContain(await MovementsAsync(account.Token, productId), m => m.GetProperty("movementType").GetInt32() == 1);
    }

    [Fact]
    public async Task AnotherCompanysStock_IsNeverTouched()
    {
        var account = await ReadyAccountAsync();
        var other = await ReadyAccountAsync();
        var (mine, _) = await CreateProductAsync(account.Token, "V-6", stock: 10);

        // The other company names this company's product on its own despatch: nothing of ours moves.
        var despatch = await CreateDespatchAsync(other.Token, Line(mine, 3, "C62"));
        await IssueAsync(other.Token, $"/api/finance/despatches/{despatch}/issue");
        await _accounts.ForStockAsync(other.Token, "Despatch", despatch);

        Assert.Equal(10m, await StockAsync(account.Token, mine));
    }

    [Fact]
    public async Task PurchaseInvoice_BringsStockIn_AReturnToTheSupplierTakesItOut_AndCancellingReversesIt()
    {
        var account = await ReadyAccountAsync();
        var (productId, _) = await CreateProductAsync(account.Token, "A-1", stock: 2);

        var purchase = await CreateIncomingInvoiceAsync(account.Token, kind: 1, InvoiceLine(productId, 5, "C62"));
        await IssueWithNumberAsync(account.Token, purchase, "TED2026000000001");
        await _accounts.ForStockAsync(account.Token, "Invoice", purchase);
        Assert.Equal(7m, await StockAsync(account.Token, productId));
        Assert.Single(await MovementsAsync(account.Token, productId), m => m.GetProperty("movementType").GetInt32() == 0);

        var supplierReturn = await CreateIncomingInvoiceAsync(account.Token, kind: 2, InvoiceLine(productId, 3, "C62"));
        await IssueWithNumberAsync(account.Token, supplierReturn, "TED2026000000002");
        await _accounts.ForStockAsync(account.Token, "Invoice", supplierReturn);
        Assert.Equal(4m, await StockAsync(account.Token, productId));
        Assert.Single(await MovementsAsync(account.Token, productId), m => m.GetProperty("movementType").GetInt32() == 3);

        // Cancelling the purchase takes its five back out.
        Assert.Equal(HttpStatusCode.NoContent, (await _accounts.SendAsync(HttpMethod.Delete, $"/api/finance/invoices/{purchase}", account.Token)).StatusCode);
        await _accounts.ForStockAsync(account.Token, "Invoice", purchase, "Cancelled");
        Assert.Equal(-1m, await StockAsync(account.Token, productId));
    }

    [Fact]
    public async Task CompletingStock_PostsWhatWasMissed_OnceOnly()
    {
        var account = await ReadyAccountAsync();
        var (productId, _) = await CreateProductAsync(account.Token, "K-1", stock: 10);
        await SetStockSettingAsync(account.Token, false);

        var despatch = await CreateDespatchAsync(account.Token, Line(productId, 4, "C62"));
        await IssueAsync(account.Token, $"/api/finance/despatches/{despatch}/issue");
        await _accounts.ForStockAsync(account.Token, "Despatch", despatch, "SettingOff");
        var apply = $"/api/stock-documents/Despatch/{despatch}/apply";

        // Still off: the answer says so and nothing moves.
        var off = await IssueAsync(account.Token, apply);
        Assert.False(off.GetProperty("enabled").GetBoolean());
        Assert.Equal(10m, await StockAsync(account.Token, productId));

        await SetStockSettingAsync(account.Token, true);
        var done = await IssueAsync(account.Token, apply);
        Assert.True(done.GetProperty("enabled").GetBoolean());
        Assert.Equal("Posted", done.GetProperty("status").GetString());
        Assert.Equal(6m, await StockAsync(account.Token, productId));

        // A second time posts nothing more.
        await IssueAsync(account.Token, apply);
        Assert.Equal(6m, await StockAsync(account.Token, productId));

        // A draft was never issued, so there is nothing to complete.
        var draft = await CreateDespatchAsync(account.Token, Line(productId, 1, "C62"));
        var nothing = await IssueAsync(account.Token, $"/api/stock-documents/Despatch/{draft}/apply");
        Assert.Equal("Pending", nothing.GetProperty("status").GetString());
        Assert.Equal(6m, await StockAsync(account.Token, productId));
    }

    [Fact]
    public async Task ARedeliveredMessage_MovesNothingTwice_AndACancellationThatArrivesFirstIsRemembered()
    {
        var account = await ReadyAccountAsync();
        var (productId, _) = await CreateProductAsync(account.Token, "M-1", stock: 10);
        var (tenant, company) = (Guid.Parse(account.TenantId), Guid.Parse(account.CompanyId));
        var bus = _fixture.Factory.Services.GetRequiredService<IBus>();
        InvoiceIssuedIntegrationEvent Issued(Guid id) => new(tenant, company, id, "X1", Incoming: false, IsReturn: false,
            CoveredByDespatches: false, DateTime.UtcNow, [new DocumentProductLine(productId, "C62", 3)]);

        var twice = Issued(Guid.NewGuid());
        await bus.Publish(twice);
        await bus.Publish(twice);
        await _accounts.ForStockAsync(account.Token, "Invoice", twice.InvoiceId, "Posted");

        var overtaken = Issued(Guid.NewGuid());
        await bus.Publish(new InvoiceCancelledIntegrationEvent(tenant, company, overtaken.InvoiceId, "X1", DateTime.UtcNow));
        await _accounts.ForStockAsync(account.Token, "Invoice", overtaken.InvoiceId, "Cancelled");
        await bus.Publish(overtaken);

        // A later document is the sign that the ones before it have been through.
        var last = Issued(Guid.NewGuid());
        await bus.Publish(last);
        await _accounts.ForStockAsync(account.Token, "Invoice", last.InvoiceId, "Posted");
        await Task.Delay(1000);

        Assert.Equal(4m, await StockAsync(account.Token, productId));
        await _accounts.ForStockAsync(account.Token, "Invoice", overtaken.InvoiceId, "Cancelled");
    }

    [Fact]
    public async Task DocumentsIssuedTogether_DoNotOverwriteEachOthersStock()
    {
        var account = await ReadyAccountAsync();
        var (productId, _) = await CreateProductAsync(account.Token, "M-2", stock: 100);
        var despatches = new List<Guid>();
        for (var i = 0; i < 8; i++)
        {
            despatches.Add(await CreateDespatchAsync(account.Token, Line(productId, 1, "C62")));
        }

        foreach (var despatch in despatches)
        {
            await IssueAsync(account.Token, $"/api/finance/despatches/{despatch}/issue");
        }

        foreach (var despatch in despatches)
        {
            await _accounts.ForStockAsync(account.Token, "Despatch", despatch);
        }

        Assert.Equal(92m, await StockAsync(account.Token, productId));
    }

    [Fact]
    public async Task LinesThatCancelOut_MoveNothing_AndAreStillRecorded()
    {
        var account = await ReadyAccountAsync();
        var (productId, _) = await CreateProductAsync(account.Token, "M-3", stock: 10);
        var message = new InvoiceIssuedIntegrationEvent(Guid.Parse(account.TenantId), Guid.Parse(account.CompanyId), Guid.NewGuid(), "X2",
            Incoming: false, IsReturn: false, CoveredByDespatches: false, DateTime.UtcNow,
            [new DocumentProductLine(productId, "C62", 3), new DocumentProductLine(productId, "C62", -3)]);

        await _fixture.Factory.Services.GetRequiredService<IBus>().Publish(message);
        await _accounts.ForStockAsync(account.Token, "Invoice", message.InvoiceId, "Posted");

        Assert.Equal(10m, await StockAsync(account.Token, productId));
    }

    // --- Helpers -------------------------------------------------------------------------------------------

    private async Task<TestAccounts.Account> ReadyAccountAsync()
    {
        var account = await _accounts.RegisterAsync();
        foreach (var (type, prefix) in new[] { (0, "EFA"), (1, "ARS"), (2, "IRS") })
        {
            var series = await _accounts.SendAsync(HttpMethod.Post, "/api/company-settings/document-series/", account.Token,
                new { documentType = type, prefix, isDefault = true });
            Assert.Equal(HttpStatusCode.Created, series.StatusCode);
        }

        return account;
    }

    private async Task<(Guid ProductId, Guid CartonId)> CreateProductAsync(string token, string sku, decimal stock, int productType = 0)
    {
        var cartonId = Guid.NewGuid();
        var response = await _accounts.SendAsync(HttpMethod.Post, "/api/products", token, new
        {
            name = sku, sku, salesPrice = 10m, unitCode = "C62", stockQuantity = stock, productType,
            units = new[] { new { id = cartonId, unitCode = "BX", multiplier = 12m, salesPrice = 115m, purchasePrice = 70m } }
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return ((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid(), cartonId);
    }

    private static object Line(Guid productId, decimal quantity, string unitCode) =>
        new { productId = (Guid?)productId, productCode = (string?)null, description = "Ürün", quantity, unitCode, unitPrice = (decimal?)1m };

    private static object InvoiceLine(Guid? productId, decimal quantity, string unitCode) =>
        new { productId, description = "Ürün", quantity, unitCode, unitPrice = 10m, vatRate = 20m };

    private async Task<Guid> CreateDespatchAsync(string token, params object[] lines)
    {
        var response = await _accounts.SendAsync(HttpMethod.Post, "/api/finance/despatches", token, new
        {
            despatchDate = "2026-12-12T09:00:00Z",
            shipmentDate = "2026-12-12T09:00:00Z",
            party = new
            {
                taxNumber = "1234567890", name = "Alıcı A.Ş.", taxOffice = "Kadıköy", city = "İstanbul", district = "Kadıköy",
                addressLine = "Moda Cd. 1", pkAlias = "urn:mail:irsaliyepk@alici.com"
            },
            transport = new { driverName = "Ali", driverSurname = "Yılmaz", driverIdNumber = "10000000146", vehiclePlate = "34 abc 123" },
            deliveryPostalCode = "34710",
            lines
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<Guid> CreateInvoiceAsync(string token, params object[] lines)
    {
        var response = await _accounts.SendAsync(HttpMethod.Post, "/api/finance/invoices", token, new
        {
            invoiceType = 0,
            invoiceDate = "2026-12-12T09:00:00Z",
            documentType = 2,
            party = new { taxNumber = "1234567890", name = "Alıcı A.Ş.", taxOffice = "Kadıköy", city = "İstanbul", district = "Kadıköy", addressLine = "Moda Cd. 1" },
            lines
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task SetStockSettingAsync(string token, bool on) =>
        Assert.Equal(HttpStatusCode.OK, (await _accounts.SendAsync(HttpMethod.Put, "/api/company-settings/defaults/", token,
            new { defaultUnitCode = "C62", stockFollowsDocuments = on })).StatusCode);

    private async Task<Guid> CreateIncomingInvoiceAsync(string token, int kind, params object[] lines)
    {
        var response = await _accounts.SendAsync(HttpMethod.Post, "/api/finance/invoices", token, new
        {
            invoiceType = 1,
            kind,
            invoiceDate = "2026-12-12T09:00:00Z",
            documentType = 0,
            returnInvoiceNumber = kind == 2 ? "TED2026000000001" : null,
            returnInvoiceDate = kind == 2 ? "2026-12-11T09:00:00Z" : null,
            party = new { taxNumber = "1234567890", name = "Tedarikçi A.Ş.", taxOffice = "Kadıköy", city = "İstanbul", district = "Kadıköy", addressLine = "Moda Cd. 1" },
            lines
        });
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task IssueWithNumberAsync(string token, Guid invoiceId, string documentNumber)
    {
        var response = await _accounts.SendAsync(HttpMethod.Post, $"/api/finance/invoices/{invoiceId}/issue", token, new { documentNumber });
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
    }

    private async Task<JsonElement> IssueAsync(string token, string path)
    {
        var response = await _accounts.SendAsync(HttpMethod.Post, path, token);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<decimal> StockAsync(string token, Guid productId) =>
        (await _accounts.GetJsonAsync($"/api/products/{productId}", token)).GetProperty("stockQuantity").GetDecimal();

    private async Task<List<JsonElement>> MovementsAsync(string token, Guid productId)
    {
        var body = await _accounts.GetJsonAsync($"/api/stock-movements?productId={productId}&pageSize=100", token);
        return (body.ValueKind == JsonValueKind.Array ? body : body.GetProperty("items")).EnumerateArray().ToList();
    }
}
