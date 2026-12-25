using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AydoganERP.Tests.EInvoice;

namespace AydoganERP.Tests.Integration;

/// <summary>The invoice list's filters, its CSV export and the bulk e-document actions.</summary>
[Collection(PostgresCollection.Name)]
public class InvoiceListApiTests
{
    // Values of Finance.Application.Invoices.EDocumentFilter and EInvoice.Domain.Enums.SubmissionStatus.
    private const int NotSent = 0,
        Sent = 2;
    private const int Processing = 2;

    private readonly PostgresFixture _fixture;
    private readonly HttpClient _client;

    public InvoiceListApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task List_FiltersByPeriod_Text_Status_AndAmount_NewestFirst()
    {
        var token = await ReadyAccountAsync();
        // 22:00 UTC on 30 November is already 1 December in Turkey.
        var alfa = await IssueAsync(token, "Alfa Ltd.", "1111111111", "2026-11-30T22:00:00Z", 100m);
        var beta = await IssueAsync(token, "Beta A.Ş.", "2222222222", "2026-11-01T09:00:00Z", 1000m);
        var gama = await CreateAsync(token, "Gama Tic.", "3333333333", "2026-12-10T09:00:00Z", 50m);

        Assert.Equal([gama, alfa.Id, beta.Id], await IdsAsync(token, "invoiceType=0"));
        Assert.Equal([gama, alfa.Id], await IdsAsync(token, "from=2026-12-01&to=2026-12-31"));
        Assert.Equal([beta.Id], await IdsAsync(token, "from=2026-11-01&to=2026-11-30"));
        Assert.Equal([beta.Id], await IdsAsync(token, "q=beta"));
        Assert.Equal([beta.Id], await IdsAsync(token, "q=22222"));
        Assert.Equal([alfa.Id], await IdsAsync(token, $"q={alfa.Number}"));
        Assert.Equal([gama], await IdsAsync(token, "status=0"));
        Assert.Equal([alfa.Id], await IdsAsync(token, "minTotal=100&maxTotal=500"));
        Assert.Equal([beta.Id], await IdsAsync(token, "minTotal=1000"));
        Assert.Empty(await IdsAsync(token, "invoiceType=1"));
        Assert.Empty(await IdsAsync(token, "documentType=1"));

        var page = await GetJsonAsync(token, "/api/finance/invoices?pageSize=2&page=2");
        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(beta.Id, page.GetProperty("items")[0].GetProperty("id").GetGuid());

        var item = (await GetJsonAsync(token, $"/api/finance/invoices?q={alfa.Number}")).GetProperty("items")[0];
        Assert.Equal("1111111111", item.GetProperty("taxNumber").GetString());
        Assert.Equal(alfa.Ettn, item.GetProperty("ettn").GetGuid());
        Assert.Equal(120m, item.GetProperty("payableTotal").GetDecimal());
        Assert.Equal(JsonValueKind.Null, item.GetProperty("eDocument").ValueKind);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await SendAsync(HttpMethod.Get, "/api/finance/invoices?from=2026-12-02&to=2026-12-01", token)).StatusCode
        );
    }

    [Fact]
    public async Task List_FiltersByEDocumentStatus_AndShowsIt()
    {
        var token = await ReadyAccountAsync();
        var sent = await IssueAsync(token, "Gönderilen Ltd.", "1111111111", "2026-12-01T09:00:00Z", 100m);
        var waiting = await IssueAsync(token, "Bekleyen Ltd.", "2222222222", "2026-12-02T09:00:00Z", 100m);

        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{sent.Id}/send", token);
        Assert.Equal([waiting.Id], await IdsAsync(token, $"eDocumentStatus={NotSent}"));

        await PostgresFixture.WaitUntilAsync(
            async () => (await IdsAsync(token, $"eDocumentStatus={Sent}")).SequenceEqual([sent.Id]),
            "the invoice reaching the integrator"
        );

        var item = (await GetJsonAsync(token, $"/api/finance/invoices?eDocumentStatus={Sent}")).GetProperty("items")[0];
        Assert.Equal(Processing, item.GetProperty("eDocument").GetProperty("status").GetInt32());
        Assert.NotEqual(JsonValueKind.Null, item.GetProperty("eDocument").GetProperty("sentAt").ValueKind);
    }

    [Fact]
    public async Task Export_IsSemicolonSeparatedUtf8WithBom_AndFollowsTheFilter()
    {
        var token = await ReadyAccountAsync();
        var alfa = await IssueAsync(token, "Alfa; Şirketi", "1111111111", "2026-12-01T09:00:00Z", 1234.5m);
        await IssueAsync(token, "Beta Ltd.", "2222222222", "2026-12-01T09:00:00Z", 10m);

        var response = await SendAsync(HttpMethod.Get, "/api/finance/invoices/export?q=alfa", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        Assert.EndsWith(".csv", response.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);

        var lines = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);
        Assert.StartsWith("Fatura Yönü;Belge Tipi;Fatura No;Fatura Tarihi;", lines[0]);
        Assert.Contains("ETTN", lines[0]);
        Assert.Contains($";{alfa.Number};01.12.2026;", lines[1]);
        Assert.Contains(";\"Alfa; Şirketi\";", lines[1]);
        Assert.Contains(";1481,40;", lines[1]);
    }

    [Fact]
    public async Task BulkSend_SkipsWhatCannotGo_AndQueuesTheRest()
    {
        var token = await ReadyAccountAsync();
        var already = await IssueAsync(token, "Önceden Ltd.", "1111111111", "2026-12-01T09:00:00Z", 100m);
        var draft = await CreateAsync(token, "Taslak Ltd.", "2222222222", "2026-12-01T09:00:00Z", 100m);
        var fresh = await IssueAsync(token, "Yeni Ltd.", "3333333333", "2026-12-01T09:00:00Z", 100m);
        var unknown = Guid.NewGuid();
        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{already.Id}/send", token);

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/einvoice/invoices/bulk-send",
            token,
            new { ids = new[] { already.Id, draft, unknown, fresh.Id } }
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, result.GetProperty("queued").GetInt32());
        Assert.Equal(3, result.GetProperty("skipped").GetInt32());
        var items = result.GetProperty("items").EnumerateArray().ToDictionary(i => i.GetProperty("invoiceId").GetGuid());
        Assert.True(items[fresh.Id].GetProperty("queued").GetBoolean());
        Assert.Contains("Zaten", items[already.Id].GetProperty("reason").GetString());
        Assert.False(string.IsNullOrWhiteSpace(items[draft].GetProperty("reason").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(items[unknown].GetProperty("reason").GetString()));

        // The invoice after the failures was still queued.
        Assert.Equal(
            HttpStatusCode.OK,
            (await SendAsync(HttpMethod.Get, $"/api/einvoice/invoices/{fresh.Id}", token)).StatusCode
        );
    }

    [Fact]
    public async Task BulkPdf_ZipsTheSentOnes_AndListsTheOthers()
    {
        var token = await ReadyAccountAsync();
        var sent = await IssueAsync(token, "Alıcı A.Ş.", "1111111111", "2026-12-01T09:00:00Z", 100m);
        var unsent = await IssueAsync(token, "Diğer A.Ş.", "2222222222", "2026-12-01T09:00:00Z", 100m);
        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{sent.Id}/send", token);
        await PostgresFixture.WaitUntilAsync(
            async () => (await IdsAsync(token, $"eDocumentStatus={Sent}")).Count == 1,
            "sending"
        );

        var response = await SendAsync(
            HttpMethod.Post,
            "/api/einvoice/documents/bulk-pdf",
            token,
            new { ids = new[] { sent.Id, unsent.Id } }
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/zip", response.Content.Headers.ContentType?.MediaType);
        using var zip = new ZipArchive(await response.Content.ReadAsStreamAsync());
        var pdf = zip.Entries.Single(e => e.Name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase));
        using (var stream = new MemoryStream())
        {
            await pdf.Open().CopyToAsync(stream);
            Assert.Equal(FakeMySoftServer.Pdf(sent.Ettn.ToString()), stream.ToArray());
        }
        Assert.Contains(zip.Entries, e => e.Name == "indirilemeyenler.txt");

        var none = await SendAsync(HttpMethod.Post, "/api/einvoice/documents/bulk-pdf", token, new { ids = new[] { unsent.Id } });
        Assert.Equal(HttpStatusCode.BadRequest, none.StatusCode);
    }

    private async Task<List<Guid>> IdsAsync(string token, string query)
    {
        var list = await GetJsonAsync(token, $"/api/finance/invoices?{query}");
        return list.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetGuid()).ToList();
    }

    private async Task<JsonElement> GetJsonAsync(string token, string path)
    {
        var response = await SendAsync(HttpMethod.Get, path, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<IssuedInvoice> IssueAsync(string token, string buyer, string taxNumber, string date, decimal price)
    {
        var id = await CreateAsync(token, buyer, taxNumber, date, price);
        var response = await SendAsync(HttpMethod.Post, $"/api/finance/invoices/{id}/issue", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return new IssuedInvoice(id, body.GetProperty("documentNumber").GetString()!, body.GetProperty("ettn").GetGuid());
    }

    private async Task<Guid> CreateAsync(string token, string buyer, string taxNumber, string date, decimal price)
    {
        var response = await SendAsync(
            HttpMethod.Post,
            "/api/finance/invoices",
            token,
            new
            {
                invoiceType = 0,
                invoiceDate = date,
                documentType = 2,
                party = new
                {
                    taxNumber,
                    name = buyer,
                    taxOffice = "Kadıköy",
                    city = "İstanbul",
                    district = "Kadıköy"
                },
                lines = new[]
                {
                    new
                    {
                        description = "Ürün",
                        quantity = 1m,
                        unitPrice = price,
                        vatRate = 20m
                    }
                }
            }
        );
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    /// <summary>A company with an e-archive series and a MySoft test account; returns its token.</summary>
    private async Task<string> ReadyAccountAsync()
    {
        var token = await RegisterAsync();
        var series = await SendAsync(
            HttpMethod.Post,
            "/api/company-settings/document-series/",
            token,
            new
            {
                documentType = 1,
                prefix = "ARS",
                isDefault = true
            }
        );
        Assert.Equal(HttpStatusCode.Created, series.StatusCode);
        var settings = await SendAsync(
            HttpMethod.Put,
            "/api/company-settings/einvoice/",
            token,
            new
            {
                provider = 1,
                username = "entegrator",
                password = FakeMySoftServer.Password,
                isTestMode = true
            }
        );
        Assert.Equal(HttpStatusCode.OK, settings.StatusCode);
        return token;
    }

    private async Task<string> RegisterAsync()
    {
        var email = "u" + Guid.NewGuid().ToString("N") + "@test.local";
        var register = await _client.PostAsJsonAsync(
            "/api/identity/register",
            new
            {
                email,
                password = "Test-Pass-1",
                tenantName = "Firma",
                subdomain = "s" + Guid.NewGuid().ToString("N")
            }
        );
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var login = default(JsonElement);
        await PostgresFixture.WaitUntilAsync(
            async () =>
            {
                login = await (
                    await _client.PostAsJsonAsync("/api/identity/login", new { email, password = "Test-Pass-1" })
                ).Content.ReadFromJsonAsync<JsonElement>();
                return login.GetProperty("tenantMemberships").GetArrayLength() > 0;
            },
            "tenant membership"
        );

        var userToken = login.GetProperty("userToken").GetString()!;
        var tenantId = login.GetProperty("tenantMemberships")[0].GetProperty("tenantId").GetString()!;
        var exchange = await (
            await SendAsync(HttpMethod.Post, "/api/identity/token", userToken, new { tenantId })
        ).Content.ReadFromJsonAsync<JsonElement>();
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

    private sealed record IssuedInvoice(Guid Id, string Number, Guid Ettn);
}
