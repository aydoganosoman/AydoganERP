using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class FinanceApiTests
{
    private readonly PostgresFixture _fixture;
    private readonly HttpClient _client;

    public FinanceApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    private static object Party(string taxNumber = "1234567890") => new
    {
        taxNumber,
        name = "Alıcı A.Ş.",
        taxOffice = "Kadıköy",
        city = "İstanbul",
        district = "Kadıköy",
        addressLine = "Moda Cd. 1"
    };

    private static object EArchiveInvoice(object? party = null) => new
    {
        invoiceType = 0,
        invoiceDate = "2026-12-17T09:00:00Z",
        documentType = 2,
        party = party ?? Party(),
        lines = new[]
        {
            new { description = "Ürün", quantity = 3m, unitPrice = 33.33m, vatRate = 20m, discountRate = 10m, productCode = "P-1" }
        }
    };

    [Fact]
    public async Task OutgoingInvoice_IsIssuedWithTheSeriesNumber_AndKeepsTheBuyerCopy()
    {
        var account = await RegisterAsync();
        await CreateSeriesAsync(account.Token, documentType: 1, prefix: "ARS");

        var created = await CreateAsync(account.Token, EArchiveInvoice());
        Assert.Equal(7, created.GetProperty("scenario").GetInt32());
        Assert.Equal(107.99m, created.GetProperty("total").GetDecimal());
        Assert.Equal("Alıcı A.Ş.", created.GetProperty("customerName").GetString());
        Assert.Equal(0, created.GetProperty("issueProblems").GetArrayLength());

        var issued = await IssueAsync(account.Token, created.GetProperty("id").GetString()!);
        Assert.Equal(HttpStatusCode.OK, issued.StatusCode);
        var body = await issued.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ARS2026000000001", body.GetProperty("documentNumber").GetString());
        Assert.NotEqual(JsonValueKind.Null, body.GetProperty("ettn").ValueKind);
        Assert.Equal("Kadıköy", body.GetProperty("party").GetProperty("district").GetString());

        var second = await CreateAsync(account.Token, EArchiveInvoice());
        var secondIssued = await (await IssueAsync(account.Token, second.GetProperty("id").GetString()!)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ARS2026000000002", secondIssued.GetProperty("documentNumber").GetString());
    }

    [Fact]
    public async Task InvoiceWithProblems_IsRejected_AndDoesNotSpendANumber()
    {
        var account = await RegisterAsync();
        await CreateSeriesAsync(account.Token, documentType: 1, prefix: "ARS");

        var broken = await CreateAsync(account.Token, EArchiveInvoice(new { taxNumber = "1234567890", name = "Eksik" }));
        Assert.True(broken.GetProperty("issueProblems").GetArrayLength() > 0);
        Assert.Equal(HttpStatusCode.BadRequest, (await IssueAsync(account.Token, broken.GetProperty("id").GetString()!)).StatusCode);

        var valid = await CreateAsync(account.Token, EArchiveInvoice());
        var issued = await (await IssueAsync(account.Token, valid.GetProperty("id").GetString()!)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ARS2026000000001", issued.GetProperty("documentNumber").GetString());
    }

    [Fact]
    public async Task OutgoingInvoice_WithoutASeries_IsRejected()
    {
        var account = await RegisterAsync();
        var created = await CreateAsync(account.Token, EArchiveInvoice());

        Assert.Equal(HttpStatusCode.BadRequest, (await IssueAsync(account.Token, created.GetProperty("id").GetString()!)).StatusCode);
    }

    [Fact]
    public async Task IssuedInvoice_CannotBeEdited()
    {
        var account = await RegisterAsync();
        await CreateSeriesAsync(account.Token, documentType: 1, prefix: "ARS");
        var id = (await CreateAsync(account.Token, EArchiveInvoice())).GetProperty("id").GetString()!;
        await IssueAsync(account.Token, id);

        var update = await SendAsync(HttpMethod.Put, $"/api/finance/invoices/{id}", account.Token, EArchiveInvoice());

        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
        var problem = await update.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("taslak", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task DraftLines_CanBeReplaced_AndKeepTheirOrder()
    {
        var account = await RegisterAsync();
        var id = (await CreateAsync(account.Token, EArchiveInvoice())).GetProperty("id").GetString()!;

        var update = await SendAsync(HttpMethod.Put, $"/api/finance/invoices/{id}", account.Token, new
        {
            invoiceType = 0,
            invoiceDate = "2026-12-17T09:00:00Z",
            documentType = 2,
            party = Party(),
            lines = new[] { "Birinci", "İkinci", "Üçüncü" }
                .Select(d => new { description = d, quantity = 1m, unitPrice = 10m, vatRate = 20m })
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var invoice = await (await SendAsync(HttpMethod.Get, $"/api/finance/invoices/{id}", account.Token)).Content.ReadFromJsonAsync<JsonElement>();
        var lines = invoice.GetProperty("lines").EnumerateArray().ToList();
        Assert.Equal(["Birinci", "İkinci", "Üçüncü"], lines.Select(l => l.GetProperty("description").GetString()));
        Assert.Equal([1, 2, 3], lines.Select(l => l.GetProperty("lineNumber").GetInt32()));
    }

    [Fact]
    public async Task IncomingInvoice_KeepsTheSuppliersNumber()
    {
        var account = await RegisterAsync();
        var created = await CreateAsync(account.Token, new
        {
            invoiceType = 1,
            invoiceDate = "2026-12-17T09:00:00Z",
            party = new { name = "Tedarikçi" },
            lines = new[] { new { description = "Hizmet", quantity = 1m, unitPrice = 100m, vatRate = 20m } }
        });
        var id = created.GetProperty("id").GetString()!;

        Assert.Equal(HttpStatusCode.BadRequest, (await IssueAsync(account.Token, id)).StatusCode);
        var issued = await SendAsync(HttpMethod.Post, $"/api/finance/invoices/{id}/issue", account.Token, new { documentNumber = "TED2026000000123" });

        Assert.Equal(HttpStatusCode.OK, issued.StatusCode);
        Assert.Equal("TED2026000000123", (await issued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("documentNumber").GetString());
    }

    [Fact]
    public async Task IncomingNumber_MayRepeatAcrossSellers_ButNotForOneSeller()
    {
        var account = await RegisterAsync();

        async Task<HttpResponseMessage> RecordAsync(string sellerTaxNumber)
        {
            var created = await CreateAsync(account.Token, new
            {
                invoiceType = 1,
                invoiceDate = "2026-12-17T09:00:00Z",
                party = new { taxNumber = sellerTaxNumber, name = "Tedarikçi " + sellerTaxNumber },
                lines = new[] { new { description = "Hizmet", quantity = 1m, unitPrice = 100m, vatRate = 20m } }
            });
            return await SendAsync(HttpMethod.Post, $"/api/finance/invoices/{created.GetProperty("id").GetString()}/issue",
                account.Token, new { documentNumber = "ABC2026000000001" });
        }

        Assert.Equal(HttpStatusCode.OK, (await RecordAsync("1111111111")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RecordAsync("2222222222")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await RecordAsync("1111111111")).StatusCode);
    }

    [Fact]
    public async Task Invoices_AreIsolatedBetweenTenants()
    {
        var owner = await RegisterAsync();
        var other = await RegisterAsync();
        var id = (await CreateAsync(owner.Token, EArchiveInvoice())).GetProperty("id").GetString()!;

        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, $"/api/finance/invoices/{id}", other.Token)).StatusCode);
        var lines = await PostgresFixture.ScalarAsync<long>(_fixture.AppConnection, "SELECT count(*) FROM finance.invoice_lines");
        Assert.Equal(0L, lines);
    }

    [Fact]
    public async Task MalformedTaxNumber_IsRejectedOnSave()
    {
        var account = await RegisterAsync();

        var response = await SendAsync(HttpMethod.Post, "/api/finance/invoices", account.Token, EArchiveInvoice(Party("12AB")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<JsonElement> CreateAsync(string token, object invoice)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/finance/invoices", token, invoice);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private Task<HttpResponseMessage> IssueAsync(string token, string id) =>
        SendAsync(HttpMethod.Post, $"/api/finance/invoices/{id}/issue", token);

    private async Task CreateSeriesAsync(string token, int documentType, string prefix)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/company-settings/document-series/", token,
            new { documentType, prefix, isDefault = true });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private async Task<Account> RegisterAsync()
    {
        var email = "u" + Guid.NewGuid().ToString("N") + "@test.local";
        var register = await _client.PostAsJsonAsync("/api/identity/register",
            new { email, password = "Test-Pass-1", tenantName = "Firma", subdomain = "s" + Guid.NewGuid().ToString("N") });
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var login = default(JsonElement);
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            login = await (await _client.PostAsJsonAsync("/api/identity/login", new { email, password = "Test-Pass-1" })).Content.ReadFromJsonAsync<JsonElement>();
            return login.GetProperty("tenantMemberships").GetArrayLength() > 0;
        }, "tenant membership");

        var userToken = login.GetProperty("userToken").GetString()!;
        var tenantId = login.GetProperty("tenantMemberships")[0].GetProperty("tenantId").GetString()!;
        var exchange = await (await SendAsync(HttpMethod.Post, "/api/identity/token", userToken, new { tenantId })).Content.ReadFromJsonAsync<JsonElement>();
        return new Account(tenantId, exchange.GetProperty("accessToken").GetString()!);
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? token, object? body = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (token != null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        if (body != null)
        {
            request.Content = JsonContent.Create(body);
        }

        return _client.SendAsync(request);
    }

    private sealed record Account(string TenantId, string Token);
}
