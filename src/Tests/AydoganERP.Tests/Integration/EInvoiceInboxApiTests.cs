using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AydoganERP.Tests.EInvoice;
using AydoganERP.Tests.EInvoice.Bien;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class EInvoiceInboxApiTests
{
    // Values of EInvoice.Domain.IncomingInvoiceStatus.
    private const int Received = 1, AwaitingAnswer = 2, Accepted = 3, Rejected = 4, Cancelled = 5;

    // Values of TenantManagement.Domain.Entities.EInvoiceProvider.
    private const int MySoftProvider = 1, BienProvider = 2;

    private readonly PostgresFixture _fixture;
    private readonly HttpClient _client;

    public EInvoiceInboxApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task Worker_ReadsANewCompanysInbox_AndMarksItTaken()
    {
        var username = NewUsername();
        var invoice = _fixture.MySoft.Inbox.Add(username, new FakeInboxInvoice
        {
            Status = "ALICIYA_ULASTI", Profile = "TEMELFATURA", Number = "MSF2026000000007", SenderName = "Tedarikçi Ltd.",
            SenderTaxNumber = "4440001112", PayableAmount = 120m, TaxExclusiveAmount = 100m, TaxTotal = 20m
        });

        // Nobody asks for a sync: the worker finds the company on its own.
        var token = await AccountAsync(username, MySoftProvider);
        var listed = await WaitForInboxAsync(token, 1, sync: false);

        var item = listed[0];
        Assert.Equal(invoice.Ettn, item.GetProperty("ettn").GetGuid());
        Assert.Equal("MSF2026000000007", item.GetProperty("documentNumber").GetString());
        Assert.Equal("TEMELFATURA", item.GetProperty("profile").GetString());
        Assert.Equal("Tedarikçi Ltd.", item.GetProperty("senderName").GetString());
        Assert.Equal(120m, item.GetProperty("payableAmount").GetDecimal());
        Assert.Equal(Received, item.GetProperty("status").GetInt32());
        Assert.False(item.GetProperty("canAnswer").GetBoolean());
        await PostgresFixture.WaitUntilAsync(() => Task.FromResult(invoice.Taken), "the invoice marked taken");

        var sync = await GetJsonAsync("/api/einvoice/inbox/sync", token);
        Assert.Equal(JsonValueKind.String, sync.GetProperty("lastSyncedAt").ValueKind);
        Assert.Equal(0, sync.GetProperty("failures").GetInt32());
    }

    [Fact]
    public async Task Bien_CommercialInvoice_IsAccepted_AndReadingAgainAddsNothing()
    {
        var username = NewUsername();
        var commercial = _fixture.Bien.Inbox.Add(username, new FakeInboxInvoice { Status = "WaitingForAprovement", Number = "TSS2026000000156" });
        var basic = _fixture.Bien.Inbox.Add(username, new FakeInboxInvoice { Status = "SentToGib", Profile = "TEMELFATURA" });
        var token = await AccountAsync(username, BienProvider);

        var listed = await WaitForInboxAsync(token, 2);
        await SyncAsync(token);
        Assert.Equal(2, (await ListAsync(token)).Count);
        Assert.Empty(_fixture.Bien.SchemaErrors);

        var waiting = listed.Single(i => i.GetProperty("ettn").GetGuid() == commercial.Ettn);
        Assert.Equal(AwaitingAnswer, waiting.GetProperty("status").GetInt32());
        Assert.True(waiting.GetProperty("canAnswer").GetBoolean());
        Assert.Equal(JsonValueKind.String, waiting.GetProperty("answerDeadline").ValueKind);
        var id = waiting.GetProperty("id").GetGuid();

        var accepted = await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/accept", token);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        var body = await accepted.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Accepted, body.GetProperty("status").GetInt32());
        Assert.False(body.GetProperty("canAnswer").GetBoolean());
        Assert.Equal("Approved", commercial.Answer);

        // Answered once is answered.
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/accept", token)).StatusCode);

        // A basic invoice takes no answer, and nothing reaches Bien.
        var basicId = listed.Single(i => i.GetProperty("ettn").GetGuid() == basic.Ettn).GetProperty("id").GetGuid();
        var refused = await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{basicId}/accept", token);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Null(basic.Answer);
    }

    [Fact]
    public async Task MySoft_Rejection_NeedsAReason_AndCarriesIt()
    {
        var username = NewUsername();
        var invoice = _fixture.MySoft.Inbox.Add(username, new FakeInboxInvoice { Status = "YANIT_BEKLENIYOR" });
        var token = await AccountAsync(username, MySoftProvider);
        var id = (await WaitForInboxAsync(token, 1))[0].GetProperty("id").GetGuid();

        var withoutReason = await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/reject", token, new { reason = " " });
        Assert.Equal(HttpStatusCode.BadRequest, withoutReason.StatusCode);
        Assert.Null(invoice.Answer);

        var rejected = await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/reject", token, new { reason = "Miktar eksik" });
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        var body = await rejected.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Rejected, body.GetProperty("status").GetInt32());
        Assert.Equal("Miktar eksik", body.GetProperty("answerReason").GetString());
        Assert.Equal(("RED", "Miktar eksik"), (invoice.Answer, invoice.Reason));

        // MySoft still shows the answer queued; the sync keeps the answer.
        await SyncAsync(token);
        Assert.Equal(Rejected, (await GetJsonAsync($"/api/einvoice/inbox/{id}", token)).GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task Pdf_IsFetchedFromTheIntegrator_AndRefreshReadsTheLatestStatus()
    {
        var username = NewUsername();
        var invoice = _fixture.Bien.Inbox.Add(username, new FakeInboxInvoice { Status = "WaitingForAprovement", Number = "TSS2026000000200" });
        var token = await AccountAsync(username, BienProvider);
        var id = (await WaitForInboxAsync(token, 1))[0].GetProperty("id").GetGuid();

        var pdf = await SendAsync(HttpMethod.Get, $"/api/einvoice/inbox/{id}/pdf", token);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        Assert.Equal("TSS2026000000200.pdf", pdf.Content.Headers.ContentDisposition?.FileName);
        Assert.Equal(FakeBienServer.Pdf(invoice.Ettn), await pdf.Content.ReadAsByteArrayAsync());

        invoice.Status = "Canceled";
        var refreshed = await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/refresh", token);
        Assert.Equal(Cancelled, (await refreshed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task List_FiltersByStatusAndSearch()
    {
        var username = NewUsername();
        _fixture.MySoft.Inbox.Add(username, new FakeInboxInvoice { Status = "YANIT_BEKLENIYOR", SenderName = "Kırtasiye Dünyası A.Ş." });
        _fixture.MySoft.Inbox.Add(username, new FakeInboxInvoice { Status = "ALICIYA_ULASTI", Profile = "TEMELFATURA", SenderName = "Yakıt Ltd." });
        var token = await AccountAsync(username, MySoftProvider);
        await WaitForInboxAsync(token, 2);

        var waiting = await GetJsonAsync($"/api/einvoice/inbox?status={AwaitingAnswer}", token);
        Assert.Equal(1, waiting.GetProperty("totalCount").GetInt32());
        var found = await GetJsonAsync("/api/einvoice/inbox?search=yakıt", token);
        Assert.Equal("Yakıt Ltd.", found.GetProperty("items")[0].GetProperty("senderName").GetString());
        Assert.Equal(0, (await GetJsonAsync("/api/einvoice/inbox?search=%25", token)).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task IncomingInvoices_AreIsolatedBetweenTenants()
    {
        var username = NewUsername();
        _fixture.MySoft.Inbox.Add(username, new FakeInboxInvoice { Status = "YANIT_BEKLENIYOR" });
        var owner = await AccountAsync(username, MySoftProvider);
        var id = (await WaitForInboxAsync(owner, 1))[0].GetProperty("id").GetGuid();

        var other = await AccountAsync(NewUsername(), MySoftProvider);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, $"/api/einvoice/inbox/{id}", other)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/accept", other)).StatusCode);
        Assert.Equal(0, (await GetJsonAsync("/api/einvoice/inbox", other)).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Sync_WithoutAnAccount_IsABusinessError()
    {
        var token = await RegisterAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, "/api/einvoice/inbox/sync", token)).StatusCode);
    }

    private static string NewUsername() => "u" + Guid.NewGuid().ToString("N")[..12];

    /// <summary>
    /// Reads the inbox until it lists <paramref name="count"/> invoices. The worker may be reading it at the same
    /// time, in which case the sync answers 409 and the next round sees the worker's result.
    /// </summary>
    private async Task<List<JsonElement>> WaitForInboxAsync(string token, int count, bool sync = true)
    {
        var items = new List<JsonElement>();
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            if (sync)
            {
                var response = await SendAsync(HttpMethod.Post, "/api/einvoice/inbox/sync", token);
                Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict, $"sync answered {response.StatusCode}");
            }

            items = await ListAsync(token);
            return items.Count >= count;
        }, $"{count} received invoices");
        return items;
    }

    private async Task SyncAsync(string token)
    {
        await PostgresFixture.WaitUntilAsync(async () =>
            (await SendAsync(HttpMethod.Post, "/api/einvoice/inbox/sync", token)).StatusCode == HttpStatusCode.OK, "a sync");
    }

    private async Task<List<JsonElement>> ListAsync(string token) =>
        (await GetJsonAsync("/api/einvoice/inbox?pageSize=100", token)).GetProperty("items").EnumerateArray().ToList();

    private async Task<JsonElement> GetJsonAsync(string path, string token)
    {
        var response = await SendAsync(HttpMethod.Get, path, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>A company whose integrator account has its own username, and so its own inbox at the fake.</summary>
    private async Task<string> AccountAsync(string username, int provider)
    {
        var token = await RegisterAsync();
        var password = provider == BienProvider ? FakeBienServer.Password : FakeMySoftServer.Password;
        var response = await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", token,
            new { provider, username, password, isTestMode = true });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return token;
    }

    private async Task<string> RegisterAsync()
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
        return exchange.GetProperty("accessToken").GetString()!;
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
}
