using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Xml.Linq;
using AydoganERP.Tests.EInvoice;
using AydoganERP.Tests.EInvoice.Bien;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class EInvoiceApiTests
{
    // Values of EInvoice.Domain.SubmissionStatus.
    private const int Queued = 1, Processing = 2, Delivered = 3, Failed = 6;

    // Values of TenantManagement.Domain.Entities.EInvoiceProvider.
    private const int MySoftProvider = 1, BienProvider = 2;

    private readonly PostgresFixture _fixture;
    private readonly HttpClient _client;

    public EInvoiceApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task IssuedEArchive_IsSentInTheBackground_AndFollowedToDelivery()
    {
        var account = await ReadyAccountAsync();
        var invoice = await IssueAsync(account.Token, "Alıcı A.Ş.");

        var queued = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);
        Assert.Equal(HttpStatusCode.Accepted, queued.StatusCode);
        Assert.Equal(Queued, (await queued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetInt32());

        var sent = await WaitForStatusAsync(account.Token, invoice.Id, Processing);
        Assert.Equal(invoice.Ettn, sent.GetProperty("ettn").GetGuid());
        var document = _fixture.MySoft.SentDocuments.Single(d => d["Ettn"]!.GetValue<string>() == invoice.Ettn.ToString());
        Assert.Equal("EARSIVFATURA", document["EDocumentType"]!.GetValue<string>());
        Assert.Equal(invoice.Number, document["DocNo"]!.GetValue<string>());

        // Asking again changes nothing.
        var again = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);
        Assert.Equal(sent.GetProperty("id").GetGuid(), (await again.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());
        Assert.Equal(1, _fixture.MySoft.SendCount(invoice.Ettn));

        _fixture.MySoft.SetStatus(invoice.Ettn, "ONAYLANDI");
        var refreshed = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/refresh", account.Token);
        var body = await refreshed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Delivered, body.GetProperty("status").GetInt32());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("nextAttemptAt").ValueKind);

        var pdf = await SendAsync(HttpMethod.Get, $"/api/einvoice/invoices/{invoice.Id}/pdf", account.Token);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        Assert.Equal(FakeMySoftServer.Pdf(invoice.Ettn.ToString()), await pdf.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Bien_ReceivesUbl_WithTheCompanyAsSeller()
    {
        var account = await RegisterAsync();
        await CreateSeriesAsync(account.Token);
        await SaveSettingsAsync(account.Token, FakeBienServer.Password, BienProvider);
        var (city, district) = await FillInCompanyAsync(account.Token);
        var invoice = await IssueAsync(account.Token, "Alıcı A.Ş.");

        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);
        await WaitForStatusAsync(account.Token, invoice.Id, Processing);

        XNamespace cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        XNamespace cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
        var ubl = FakeBienServer.Ubl(_fixture.Bien.SentInvoices.Single(i =>
            i.Descendants(cbc + "UUID").First().Value == invoice.Ettn.ToString()));
        Assert.Equal(invoice.Number, ubl.Element(cbc + "ID")!.Value);
        Assert.Equal("EARSIVFATURA", ubl.Element(cbc + "ProfileID")!.Value);
        var seller = ubl.Element(cac + "AccountingSupplierParty")!.Element(cac + "Party")!;
        Assert.Equal("9876543210", seller.Element(cac + "PartyIdentification")!.Element(cbc + "ID")!.Value);
        Assert.Equal(city, seller.Element(cac + "PostalAddress")!.Element(cbc + "CityName")!.Value);
        Assert.Equal(district, seller.Element(cac + "PostalAddress")!.Element(cbc + "CitySubdivisionName")!.Value);
        Assert.Empty(_fixture.Bien.SchemaErrors);

        _fixture.Bien.SetStatus(invoice.Ettn, "SentToGib");
        var refreshed = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/refresh", account.Token);
        Assert.Equal(Delivered, (await refreshed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetInt32());

        var pdf = await SendAsync(HttpMethod.Get, $"/api/einvoice/invoices/{invoice.Id}/pdf", account.Token);
        Assert.Equal(FakeBienServer.Pdf(invoice.Ettn), await pdf.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Bien_CompanyWithoutTaxNumber_FailsWithWhatToFillIn()
    {
        var account = await RegisterAsync();
        await CreateSeriesAsync(account.Token);
        await SaveSettingsAsync(account.Token, FakeBienServer.Password, BienProvider);
        var invoice = await IssueAsync(account.Token, "Alıcı A.Ş.");

        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);

        var failed = await WaitForStatusAsync(account.Token, invoice.Id, Failed);
        Assert.Contains("tax number", failed.GetProperty("detail").GetString());
        Assert.True(failed.GetProperty("canRetry").GetBoolean());
        Assert.Equal(0, _fixture.Bien.SendCount(invoice.Ettn));
    }

    [Fact]
    public async Task RefusedDocument_FailsWithTheReason_AndCanBeRetried()
    {
        var account = await ReadyAccountAsync();
        var invoice = await IssueAsync(account.Token, "REDDET Ltd.");
        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);

        var failed = await WaitForStatusAsync(account.Token, invoice.Id, Failed);
        Assert.Equal("Alıcı adresi hatalı. (E101)", failed.GetProperty("detail").GetString());
        Assert.True(failed.GetProperty("canRetry").GetBoolean());

        var retried = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/retry", account.Token);
        Assert.Equal(HttpStatusCode.OK, retried.StatusCode);
        Assert.Equal(Queued, (await retried.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task UnavailableIntegrator_KeepsTheDocumentQueued_ForALaterAttempt()
    {
        var account = await ReadyAccountAsync();
        var invoice = await IssueAsync(account.Token, "MESGUL Ltd.");
        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);

        var waiting = default(JsonElement);
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            waiting = await GetSubmissionAsync(account.Token, invoice.Id);
            return waiting.GetProperty("sendAttempts").GetInt32() > 0;
        }, "a failed attempt");

        Assert.Equal(Queued, waiting.GetProperty("status").GetInt32());
        Assert.True(waiting.GetProperty("nextAttemptAt").GetDateTime() > DateTime.UtcNow);
    }

    [Fact]
    public async Task LostAnswer_IsRecognisedByTheEttn_AndNotSentTwice()
    {
        var account = await ReadyAccountAsync();
        var invoice = await IssueAsync(account.Token, "KAYIP Ltd.");
        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);
        await PostgresFixture.WaitUntilAsync(async () =>
            (await GetSubmissionAsync(account.Token, invoice.Id)).GetProperty("sendAttempts").GetInt32() > 0, "a lost answer");

        // Bring the next attempt forward instead of waiting for the back-off.
        await PostgresFixture.ExecuteAsync(_fixture.AppAdminConnection,
            $"""UPDATE einvoice.submissions SET "NextAttemptAt" = now() WHERE "InvoiceId" = '{invoice.Id}'""");

        await WaitForStatusAsync(account.Token, invoice.Id, Processing);
        Assert.Equal(1, _fixture.MySoft.SendCount(invoice.Ettn));
    }

    [Fact]
    public async Task OnlyIssuedEDocuments_OfACompanyWithAnAccount_CanBeSent()
    {
        var withoutAccount = await RegisterAsync();
        await CreateSeriesAsync(withoutAccount.Token);
        var issued = await IssueAsync(withoutAccount.Token, "Alıcı A.Ş.");
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{issued.Id}/send", withoutAccount.Token)).StatusCode);

        var account = await ReadyAccountAsync();
        var draft = await CreateInvoiceAsync(account.Token, "Alıcı A.Ş.");
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{draft}/send", account.Token)).StatusCode);
    }

    [Fact]
    public async Task Submissions_AreIsolatedBetweenTenants()
    {
        var owner = await ReadyAccountAsync();
        var other = await ReadyAccountAsync();
        var invoice = await IssueAsync(owner.Token, "Alıcı A.Ş.");
        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", owner.Token);

        Assert.Equal(HttpStatusCode.NotFound,
            (await SendAsync(HttpMethod.Get, $"/api/einvoice/invoices/{invoice.Id}", other.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", other.Token)).StatusCode);
        var list = await (await SendAsync(HttpMethod.Get, "/api/einvoice/submissions", other.Token)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, list.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Taxpayer_CanBeLookedUp()
    {
        var account = await ReadyAccountAsync();

        var found = await SendAsync(HttpMethod.Get, $"/api/einvoice/taxpayers/{FakeMySoftServer.KnownTaxpayer}", account.Token);
        var body = await found.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("urn:mail:defaultpk@kayitli.com", body.GetProperty("aliases")[0].GetString());

        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, "/api/einvoice/taxpayers/2222222222", account.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Get, "/api/einvoice/taxpayers/12AB", account.Token)).StatusCode);
    }

    [Fact]
    public async Task WrongIntegratorPassword_IsReportedAsARefusal()
    {
        var account = await RegisterAsync();
        await SaveSettingsAsync(account.Token, "Yanlis-Sifre-9");

        var response = await SendAsync(HttpMethod.Get, $"/api/einvoice/taxpayers/{FakeMySoftServer.KnownTaxpayer}", account.Token);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.DoesNotContain("Yanlis-Sifre-9", await response.Content.ReadAsStringAsync());
    }

    private async Task<JsonElement> WaitForStatusAsync(string token, Guid invoiceId, int status)
    {
        var submission = default(JsonElement);
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            submission = await GetSubmissionAsync(token, invoiceId);
            return submission.GetProperty("status").GetInt32() == status;
        }, $"submission status {status}");
        return submission;
    }

    private async Task<JsonElement> GetSubmissionAsync(string token, Guid invoiceId)
    {
        var response = await SendAsync(HttpMethod.Get, $"/api/einvoice/invoices/{invoiceId}", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<IssuedInvoice> IssueAsync(string token, string buyerName)
    {
        var id = await CreateInvoiceAsync(token, buyerName);
        var response = await SendAsync(HttpMethod.Post, $"/api/finance/invoices/{id}/issue", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return new IssuedInvoice(id, body.GetProperty("documentNumber").GetString()!, body.GetProperty("ettn").GetGuid());
    }

    private async Task<Guid> CreateInvoiceAsync(string token, string buyerName)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/finance/invoices", token, new
        {
            invoiceType = 0,
            invoiceDate = "2026-12-17T09:00:00Z",
            documentType = 2,
            party = new { taxNumber = "1234567890", name = buyerName, taxOffice = "Kadıköy", city = "İstanbul", district = "Kadıköy" },
            lines = new[] { new { description = "Ürün", quantity = 1m, unitPrice = 100m, vatRate = 20m } }
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    /// <summary>A company with an e-archive series and a MySoft test account.</summary>
    private async Task<Account> ReadyAccountAsync()
    {
        var account = await RegisterAsync();
        await CreateSeriesAsync(account.Token);
        await SaveSettingsAsync(account.Token, FakeMySoftServer.Password);
        return account;
    }

    private async Task CreateSeriesAsync(string token)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/company-settings/document-series/", token,
            new { documentType = 1, prefix = "ARS", isDefault = true });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private async Task SaveSettingsAsync(string token, string password, int provider = MySoftProvider)
    {
        var response = await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", token,
            new { provider, username = "entegrator", password, isTestMode = true });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>Gives the company what GİB prints for a seller; returns the city and district names chosen.</summary>
    private async Task<(string City, string District)> FillInCompanyAsync(string token)
    {
        var company = (await (await SendAsync(HttpMethod.Get, "/api/companies/", token)).Content.ReadFromJsonAsync<JsonElement>())[0];
        var city = (await (await SendAsync(HttpMethod.Get, "/api/system-reference/cities", token)).Content.ReadFromJsonAsync<JsonElement>())
            .EnumerateArray().First(c => c.GetProperty("name").GetString() == "İstanbul");
        var district = (await (await SendAsync(HttpMethod.Get, $"/api/system-reference/cities/{city.GetProperty("id").GetGuid()}/districts", token))
            .Content.ReadFromJsonAsync<JsonElement>())[0];

        var response = await SendAsync(HttpMethod.Put, $"/api/companies/{company.GetProperty("id").GetGuid()}", token, new
        {
            name = company.GetProperty("name").GetString(), taxNumber = "9876543210", taxOffice = "Beşiktaş",
            cityId = city.GetProperty("id").GetGuid(), districtId = district.GetProperty("id").GetGuid(), addressLine = "Barbaros Blv. 10"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (city.GetProperty("name").GetString()!, district.GetProperty("name").GetString()!);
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
        return new Account(exchange.GetProperty("accessToken").GetString()!);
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

    private sealed record Account(string Token);

    private sealed record IssuedInvoice(Guid Id, string Number, Guid Ettn);
}
