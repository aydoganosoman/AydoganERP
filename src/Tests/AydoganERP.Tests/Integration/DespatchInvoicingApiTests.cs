using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AydoganERP.Tests.Integration;

/// <summary>Saved drivers and vehicles, and billing issued despatches on a sales invoice draft (faturalandır).</summary>
[Collection(PostgresCollection.Name)]
public class DespatchInvoicingApiTests
{
    private readonly HttpClient _client;

    public DespatchInvoicingApiTests(PostgresFixture fixture) => _client = fixture.Factory.CreateClient();

    [Fact]
    public async Task Drivers_NeedAValidTckn_AndVehiclePlatesAreNormalized_AndUnique()
    {
        var account = await RegisterAsync();

        var bad = await SendAsync(
            HttpMethod.Post,
            "/api/finance/drivers",
            account.Token,
            new
            {
                firstName = "Ali",
                lastName = "Yılmaz",
                idNumber = "12345678901"
            }
        );
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        var created = await SendAsync(
            HttpMethod.Post,
            "/api/finance/drivers",
            account.Token,
            new
            {
                firstName = "Ali",
                lastName = "Yılmaz",
                idNumber = "10000000146",
                phone = "05320000000"
            }
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var driver = await created.Content.ReadFromJsonAsync<JsonElement>();
        var driverId = driver.GetProperty("id").GetGuid();

        var twice = await SendAsync(
            HttpMethod.Post,
            "/api/finance/drivers",
            account.Token,
            new
            {
                firstName = "Veli",
                lastName = "Kaya",
                idNumber = "10000000146"
            }
        );
        Assert.Equal(HttpStatusCode.BadRequest, twice.StatusCode);

        var updated = await (
            await SendAsync(
                HttpMethod.Put,
                $"/api/finance/drivers/{driverId}",
                account.Token,
                new
                {
                    firstName = "Ali",
                    lastName = "Yıldız",
                    idNumber = "10000000146",
                    isActive = false
                }
            )
        ).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Yıldız", updated.GetProperty("lastName").GetString());
        Assert.False(updated.GetProperty("isActive").GetBoolean());
        Assert.Equal(0, (await GetAsync(account.Token, "/api/finance/drivers?activeOnly=true")).GetArrayLength());
        Assert.Equal(1, (await GetAsync(account.Token, "/api/finance/drivers")).GetArrayLength());

        var vehicle = await SendAsync(
            HttpMethod.Post,
            "/api/finance/vehicles",
            account.Token,
            new { plateNumber = "34 abc 123", kind = 1 }
        );
        Assert.Equal(HttpStatusCode.Created, vehicle.StatusCode);
        Assert.Equal("34ABC123", (await vehicle.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("plateNumber").GetString());
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await SendAsync(
                    HttpMethod.Post,
                    "/api/finance/vehicles",
                    account.Token,
                    new { plateNumber = "34ABC 123", kind = 2 }
                )
            ).StatusCode
        );
        var trailer = await (
            await SendAsync(HttpMethod.Post, "/api/finance/vehicles", account.Token, new { plateNumber = "34 dr 9", kind = 2 })
        ).Content.ReadFromJsonAsync<JsonElement>();
        var trailers = await GetAsync(account.Token, "/api/finance/vehicles?kind=2");
        Assert.Equal("34DR9", Assert.Single(trailers.EnumerateArray()).GetProperty("plateNumber").GetString());

        Assert.Equal(
            HttpStatusCode.NoContent,
            (
                await SendAsync(HttpMethod.Delete, $"/api/finance/vehicles/{trailer.GetProperty("id").GetGuid()}", account.Token)
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await SendAsync(HttpMethod.Delete, $"/api/finance/drivers/{driverId}", account.Token)).StatusCode
        );
        Assert.Equal(1, (await GetAsync(account.Token, "/api/finance/vehicles")).GetArrayLength());

        // Another company sees none of them.
        var other = await RegisterAsync();
        Assert.Equal(0, (await GetAsync(other.Token, "/api/finance/vehicles")).GetArrayLength());
    }

    [Fact]
    public async Task IssuedDespatches_AreBilledOnOneDraft_OnceOnly_AndFreedWhenItIsCancelled()
    {
        var account = await RegisterAsync();
        var series = await SendAsync(
            HttpMethod.Post,
            "/api/company-settings/document-series/",
            account.Token,
            new
            {
                documentType = 2,
                prefix = "IRS",
                isDefault = true
            }
        );
        Assert.Equal(HttpStatusCode.Created, series.StatusCode);

        var product = await (
            await SendAsync(
                HttpMethod.Post,
                "/api/products",
                account.Token,
                new
                {
                    name = "Vida",
                    sku = "V-1",
                    salesPrice = 118m,
                    priceIncludesVat = true,
                    salesVatRate = 18m
                }
            )
        ).Content.ReadFromJsonAsync<JsonElement>();
        var productId = product.GetProperty("id").GetGuid();

        var first = await IssueDespatchAsync(
            account.Token,
            "2026-12-10T09:00:00Z",
            new
            {
                productId = (Guid?)productId,
                productCode = "V-1",
                description = "Vida",
                quantity = 10m,
                unitCode = "C62",
                unitPrice = (decimal?)null
            }
        );
        var second = await IssueDespatchAsync(
            account.Token,
            "2026-12-12T09:00:00Z",
            new
            {
                productId = (Guid?)null,
                productCode = (string?)null,
                description = "Somun",
                quantity = 2m,
                unitCode = "C62",
                unitPrice = (decimal?)5m
            }
        );
        var draft = (
            await (
                await SendAsync(HttpMethod.Post, "/api/finance/despatches", account.Token, Despatch("2026-12-12T09:00:00Z"))
            ).Content.ReadFromJsonAsync<JsonElement>()
        )
            .GetProperty("id")
            .GetGuid();
        var otherReceiver = await IssueDespatchAsync(account.Token, "2026-12-12T09:00:00Z", null, taxNumber: "9876543210");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await SendAsync(
                    HttpMethod.Post,
                    "/api/finance/despatches/invoice",
                    account.Token,
                    new { ids = new[] { first.Id, otherReceiver.Id } }
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await SendAsync(
                    HttpMethod.Post,
                    "/api/finance/despatches/invoice",
                    account.Token,
                    new { ids = new[] { first.Id, draft } }
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await SendAsync(
                    HttpMethod.Post,
                    "/api/finance/despatches/invoice",
                    account.Token,
                    new { ids = Array.Empty<Guid>() }
                )
            ).StatusCode
        );

        var billed = await SendAsync(
            HttpMethod.Post,
            "/api/finance/despatches/invoice",
            account.Token,
            new { ids = new[] { second.Id, first.Id } }
        );
        Assert.Equal(HttpStatusCode.Created, billed.StatusCode);
        var invoiceId = (await billed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("invoiceId").GetGuid();

        var invoice = await GetAsync(account.Token, $"/api/finance/invoices/{invoiceId}");
        Assert.Equal(0, invoice.GetProperty("status").GetInt32());
        Assert.Equal("1234567890", invoice.GetProperty("party").GetProperty("taxNumber").GetString());
        var references = invoice
            .GetProperty("despatchReferences")
            .EnumerateArray()
            .Select(r => r.GetProperty("number").GetString())
            .ToList();
        Assert.Equal([first.Number, second.Number], references);
        var lines = invoice.GetProperty("lines");
        Assert.Equal(2, lines.GetArrayLength());
        // The product's VAT-inclusive 118 at 18% is 100 net; the despatch's own price is kept.
        Assert.Equal(
            (productId, 10m, 100m, 18m),
            (
                lines[0].GetProperty("productId").GetGuid(),
                lines[0].GetProperty("quantity").GetDecimal(),
                lines[0].GetProperty("unitPrice").GetDecimal(),
                lines[0].GetProperty("vatRate").GetDecimal()
            )
        );
        Assert.Equal(
            ("Somun", 5m),
            (lines[1].GetProperty("description").GetString(), lines[1].GetProperty("unitPrice").GetDecimal())
        );

        var despatch = await GetAsync(account.Token, $"/api/finance/despatches/{first.Id}");
        Assert.Equal(invoiceId, despatch.GetProperty("invoiceId").GetGuid());

        var invoicedList = await GetAsync(account.Token, "/api/finance/despatches?invoiced=true");
        Assert.Equal(2, invoicedList.GetProperty("totalCount").GetInt32());
        Assert.All(
            invoicedList.GetProperty("items").EnumerateArray(),
            d => Assert.Equal(invoiceId, d.GetProperty("invoiceId").GetGuid())
        );

        // Billed once only.
        var again = await SendAsync(
            HttpMethod.Post,
            "/api/finance/despatches/invoice",
            account.Token,
            new { ids = new[] { first.Id } }
        );
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        Assert.Contains("zaten faturalandırılmış", await again.Content.ReadAsStringAsync());

        // Cancelling the draft frees the despatches.
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await SendAsync(HttpMethod.Delete, $"/api/finance/invoices/{invoiceId}", account.Token)).StatusCode
        );
        Assert.Equal(
            JsonValueKind.Null,
            (await GetAsync(account.Token, $"/api/finance/despatches/{first.Id}")).GetProperty("invoiceId").ValueKind
        );
        Assert.Equal(
            HttpStatusCode.Created,
            (
                await SendAsync(
                    HttpMethod.Post,
                    "/api/finance/despatches/invoice",
                    account.Token,
                    new { ids = new[] { first.Id } }
                )
            ).StatusCode
        );
    }

    private static object Despatch(string date, object? line = null, string taxNumber = "1234567890") =>
        new
        {
            despatchDate = date,
            shipmentDate = date,
            party = new
            {
                taxNumber,
                name = "Alıcı A.Ş.",
                taxOffice = "Kadıköy",
                city = "İstanbul",
                district = "Kadıköy",
                addressLine = "Moda Cd. 1",
                pkAlias = "urn:mail:irsaliyepk@alici.com"
            },
            transport = new
            {
                driverName = "Ali",
                driverSurname = "Yılmaz",
                driverIdNumber = "10000000146",
                vehiclePlate = "34 abc 123"
            },
            deliveryPostalCode = "34710",
            lines = new[]
            {
                line
                    ?? new
                    {
                        productId = (Guid?)null,
                        productCode = (string?)null,
                        description = "Ürün",
                        quantity = 1m,
                        unitCode = "C62",
                        unitPrice = (decimal?)1m
                    }
            }
        };

    private async Task<(Guid Id, string Number)> IssueDespatchAsync(
        string token,
        string date,
        object? line,
        string taxNumber = "1234567890"
    )
    {
        var created = await SendAsync(HttpMethod.Post, "/api/finance/despatches", token, Despatch(date, line, taxNumber));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var issued = await SendAsync(HttpMethod.Post, $"/api/finance/despatches/{id}/issue", token);
        Assert.Equal(HttpStatusCode.OK, issued.StatusCode);
        return (id, (await issued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("documentNumber").GetString()!);
    }

    private async Task<JsonElement> GetAsync(string token, string path)
    {
        var response = await SendAsync(HttpMethod.Get, path, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<Account> RegisterAsync()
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
