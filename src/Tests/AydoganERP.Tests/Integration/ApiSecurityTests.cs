using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.Tokens;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class ApiSecurityTests
{
    private const string Password = "Test-Pass-1";

    private readonly PostgresFixture _fixture;
    private readonly HttpClient _client;

    public ApiSecurityTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task Health_IsAnonymous()
    {
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/health")).StatusCode);
    }

    [Theory]
    [InlineData("/api/products/")]
    [InlineData("/api/system-reference/cities")]
    public async Task ProtectedEndpoints_RequireToken(string path)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, path)).StatusCode);
    }

    [Fact]
    public async Task Register_IgnoresSuperAdminFlag()
    {
        var account = await RegisterAsync(new { isGlobalSuperAdmin = true });

        Assert.False(account.IsSuperAdmin);
    }

    [Fact]
    public async Task TenantHeader_WithoutToken_IsRejected()
    {
        var account = await RegisterAsync();

        var response = await SendAsync(HttpMethod.Get, "/api/products/", tenantHeader: account.TenantId);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TenantHeader_WithUserToken_IsForbidden()
    {
        var account = await RegisterAsync();
        var victim = await RegisterAsync();

        var response = await SendAsync(HttpMethod.Get, "/api/products/", account.UserToken, tenantHeader: victim.TenantId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TenantHeader_CannotOverrideTokenTenant()
    {
        var owner = await RegisterAsync();
        var other = await RegisterAsync();
        await CreateProductAsync(owner.TenantToken);

        var response = await SendAsync(HttpMethod.Get, "/api/products/", other.TenantToken, tenantHeader: owner.TenantId);

        Assert.Equal(0, await CountProductsAsync(response));
    }

    [Fact]
    public async Task Products_AreIsolatedBetweenTenants()
    {
        var owner = await RegisterAsync();
        var other = await RegisterAsync();
        await CreateProductAsync(owner.TenantToken);

        Assert.Equal(1, await CountProductsAsync(await SendAsync(HttpMethod.Get, "/api/products/", owner.TenantToken)));
        Assert.Equal(0, await CountProductsAsync(await SendAsync(HttpMethod.Get, "/api/products/", other.TenantToken)));
    }

    [Fact]
    public async Task TokenExchange_ForForeignTenant_IsForbidden()
    {
        var account = await RegisterAsync();
        var victim = await RegisterAsync();

        var response = await SendAsync(HttpMethod.Post, "/api/identity/token", account.UserToken, new { tenantId = victim.TenantId });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Token_SignedWithRemovedDefaultSecret_IsRejected()
    {
        var account = await RegisterAsync();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("a_very_long_and_extremely_secure_secret_key_1234567890!"));
        var forged = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            "AydoganERP",
            "AydoganERP.Client",
            new[] { new Claim("tenant_id", account.TenantId), new Claim("permission", "product.read") },
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));

        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, "/api/products/", forged)).StatusCode);
    }

    [Fact]
    public async Task MissingPermission_BlocksWriteButNotRead()
    {
        var account = await RegisterAsync();
        await PostgresFixture.ExecuteAsync(_fixture.MasterAdminConnection, $"""
            DELETE FROM master.role_permissions
            WHERE "PermissionCode" = 'product.create'
              AND "RoleId" IN (SELECT "RoleId" FROM master.user_roles WHERE "TenantId" = '{account.TenantId}')
            """);
        var token = await ExchangeTokenAsync(account.UserToken, account.TenantId);

        var write = await SendAsync(HttpMethod.Post, "/api/products/", token, NewProduct());
        var read = await SendAsync(HttpMethod.Get, "/api/products/", token);

        Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
    }

    [Fact]
    public async Task CreateTenant_RequiresSuperAdmin()
    {
        var account = await RegisterAsync();
        var superAdmin = await LoginAsync(PostgresFixture.SuperAdminEmail, PostgresFixture.SuperAdminPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Post, "/api/tenants", body: NewTenant())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Post, "/api/tenants", account.TenantToken, NewTenant())).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/tenants", superAdmin.GetProperty("userToken").GetString(), NewTenant())).StatusCode);
    }

    [Fact]
    public async Task RemovedDefaultSuperAdminPassword_IsRejected()
    {
        var response = await SendAsync(HttpMethod.Post, "/api/identity/login",
            body: new { email = PostgresFixture.SuperAdminEmail, password = "SuperAdminPassword123!" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("", "SKU", 1, 1)]
    [InlineData("Urun", "", 1, 1)]
    [InlineData("Urun", "SKU", -1, 1)]
    [InlineData("Urun", "SKU", 1, -1)]
    public async Task CreateProduct_WithInvalidData_ReturnsValidationProblem(string name, string sku, decimal price, int stock)
    {
        var account = await RegisterAsync();

        var response = await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken,
            new { name, sku, salesPrice = price, stockQuantity = stock });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.TryGetProperty("errors", out _));
    }

    [Fact]
    public async Task CreateProduct_WithDuplicateSku_ReturnsConflict()
    {
        var account = await RegisterAsync();
        var product = new { name = "Urun", sku = "AYNI-SKU", salesPrice = 1, stockQuantity = 1 };

        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken, product)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken, product)).StatusCode);
    }

    [Fact]
    public async Task SameSku_IsAllowedForDifferentTenants()
    {
        var first = await RegisterAsync();
        var second = await RegisterAsync();
        var product = new { name = "Urun", sku = "ORTAK-SKU", salesPrice = 1, stockQuantity = 1 };

        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/products/", first.TenantToken, product)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/products/", second.TenantToken, product)).StatusCode);
    }

    [Fact]
    public void Startup_WithRlsBypassingRole_Fails()
    {
        var original = Environment.GetEnvironmentVariable("ConnectionStrings__AppDb");
        Environment.SetEnvironmentVariable("ConnectionStrings__AppDb", _fixture.AppAdminConnection);
        try
        {
            using var factory = new WebApplicationFactory<Program>();
            var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
            Assert.Contains("row-level security", exception.Message);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__AppDb", original);
        }
    }

    private static object NewProduct() => new { name = "Urun", sku = Guid.NewGuid().ToString("N"), salesPrice = 10.5, stockQuantity = 3 };

    private static object NewTenant() => new { name = "Firma", subdomain = Unique("t"), customDomain = (string?)null, plan = "Standard", adminEmail = Unique("a") + "@test.local" };

    private static string Unique(string prefix) => prefix + Guid.NewGuid().ToString("N");

    private async Task CreateProductAsync(string token)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/products/", token, NewProduct());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task<int> CountProductsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("items").GetArrayLength();
    }

    [Theory]
    [InlineData("/api/stock-movements")]
    [InlineData("/api/stock-movements?page=2&pageSize=10")]
    public async Task StockMovements_ListWithOrWithoutPaging(string path)
    {
        var account = await RegisterAsync();

        var response = await SendAsync(HttpMethod.Get, path, account.TenantToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(JsonValueKind.Array, (await response.Content.ReadFromJsonAsync<JsonElement>()).ValueKind);
    }

    [Fact]
    public async Task Places_CoverAllProvincesAndDistricts_AndTaxOfficesOfEveryCityWithOne()
    {
        var account = await RegisterAsync();
        var cities = (await (await SendAsync(HttpMethod.Get, "/api/system-reference/cities", account.TenantToken))
            .Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
        Assert.Equal(81, cities.Count);

        var districts = 0;
        foreach (var city in cities)
        {
            var list = await (await SendAsync(HttpMethod.Get,
                $"/api/system-reference/cities/{city.GetProperty("id").GetGuid()}/districts", account.TenantToken))
                .Content.ReadFromJsonAsync<JsonElement>();
            districts += list.GetArrayLength();
        }

        // The sample districts of the first seed stay beside the 973 real ones.
        Assert.InRange(districts, 973, 975);

        var antalya = await (await SendAsync(HttpMethod.Get, "/api/system-reference/tax-offices?cityPlateCode=07", account.TenantToken))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(antalya.GetArrayLength() >= 10);
        Assert.All(antalya.EnumerateArray(), o => Assert.StartsWith("007", o.GetProperty("code").GetString()));

        var all = await (await SendAsync(HttpMethod.Get, "/api/system-reference/tax-offices", account.TenantToken))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(100, all.GetArrayLength());
    }

    [Fact]
    public async Task GibCodeLists_AreServed_WithNamesAndRates()
    {
        var account = await RegisterAsync();

        var exemptions = await (await SendAsync(HttpMethod.Get, "/api/system-reference/vat-exemption-codes?kind=Kismi,Tam", account.TenantToken))
            .Content.ReadFromJsonAsync<JsonElement>();
        var byCode = exemptions.EnumerateArray().ToDictionary(c => c.GetProperty("code").GetString()!, c => c.GetProperty("name").GetString()!);
        Assert.Equal("11/1-a Mal İhracatı", byCode["301"]);
        Assert.Contains("351", byCode.Keys);
        Assert.DoesNotContain("801", byCode.Keys); // a special base, not a VAT exemption

        var otv = await (await SendAsync(HttpMethod.Get, "/api/system-reference/vat-exemption-codes?kind=Otv", account.TenantToken))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(["101", "102", "103", "104", "105", "106", "107", "108", "151"], otv.EnumerateArray().Select(c => c.GetProperty("code").GetString()));

        var withholdings = (await (await SendAsync(HttpMethod.Get, "/api/system-reference/withholding-codes", account.TenantToken))
            .Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToDictionary(c => c.GetProperty("code").GetString()!);
        Assert.Equal(52, withholdings.Count);
        Assert.Equal(40m, withholdings["601"].GetProperty("ratePercent").GetDecimal());
        Assert.Equal(90m, withholdings["602"].GetProperty("ratePercent").GetDecimal());
        Assert.Equal(100m, withholdings["801"].GetProperty("ratePercent").GetDecimal());

        var units = (await (await SendAsync(HttpMethod.Get, "/api/system-reference/unit-codes", account.TenantToken))
            .Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().Select(u => u.GetProperty("code").GetString()).ToList();
        Assert.Equal("C62", units[0]);
        Assert.Contains("KWH", units);
        Assert.Equal(units.Count, units.Distinct().Count());
    }

    [Fact]
    public async Task Product_WithUnitsAndBarcodes_IsSavedFoundBySearchAndUpdated()
    {
        var account = await RegisterAsync();
        var cartonId = Guid.NewGuid();
        var created = await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken, new
        {
            name = "Su", sku = "SU-1", salesPrice = 10, purchasePrice = 6, unitCode = "C62",
            units = new[] { new { id = cartonId, unitCode = "BX", multiplier = 12, salesPrice = 115, purchasePrice = 70 } },
            barcodes = new object[]
            {
                new { unitId = (Guid?)null, value = "4006381333931", symbology = 1, isPrimary = true },
                new { unitId = (Guid?)cartonId, value = "15400141288763", symbology = 6, isPrimary = true }
            }
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var product = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("4006381333931", product.GetProperty("barcode").GetString());
        Assert.Equal(115m, product.GetProperty("units")[0].GetProperty("salesPrice").GetDecimal());
        var id = product.GetProperty("id").GetGuid();

        // Either unit's barcode finds the product, in the list and in the line picker.
        foreach (var scan in new[] { "4006381333931", "15400141288763" })
        {
            var list = await (await SendAsync(HttpMethod.Get, $"/api/products?q={scan}", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(id, list.GetProperty("items")[0].GetProperty("id").GetGuid());
            var lookup = await (await SendAsync(HttpMethod.Get, $"/api/products/lookup?q={scan}", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(id, lookup[0].GetProperty("id").GetGuid());
        }

        // A barcode is unique within the company.
        var clash = await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken, new
        {
            name = "Baska", sku = "SU-2", barcode = "15400141288763"
        });
        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);

        // Saving the card with new lists replaces the old ones; the old single-barcode field still sets the base unit.
        var updated = await SendAsync(HttpMethod.Put, $"/api/products/{id}", account.TenantToken, new
        {
            name = "Su", salesPrice = 10, units = Array.Empty<object>(), barcode = "PLAIN-1"
        });
        Assert.True(updated.IsSuccessStatusCode, await updated.Content.ReadAsStringAsync());
        var after = await (await SendAsync(HttpMethod.Get, $"/api/products/{id}", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, after.GetProperty("units").GetArrayLength());
        Assert.Equal("PLAIN-1", Assert.Single(after.GetProperty("barcodes").EnumerateArray()).GetProperty("value").GetString());
    }

    [Fact]
    public async Task StockMovement_InAnotherUnit_IsConvertedToTheBaseUnit_AndFractionsAreKept()
    {
        var account = await RegisterAsync();
        var cartonId = Guid.NewGuid();
        var created = await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken, new
        {
            name = "Su", sku = "SU-9", salesPrice = 10, unitCode = "C62", stockQuantity = 1.5,
            units = new[] { new { id = cartonId, unitCode = "BX", multiplier = 12, salesPrice = 115, purchasePrice = 70 } }
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // Two cartons of twelve come in; half a piece goes out.
        var inbound = await SendAsync(HttpMethod.Post, "/api/stock-movements", account.TenantToken,
            new { productId = id, quantity = 2, movementType = 0, unitCode = "BX" });
        Assert.Equal(HttpStatusCode.Created, inbound.StatusCode);
        var movement = await inbound.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(24m, movement.GetProperty("quantity").GetDecimal());
        Assert.Equal("BX", movement.GetProperty("unitCode").GetString());
        Assert.Equal(2m, movement.GetProperty("unitQuantity").GetDecimal());

        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/stock-movements", account.TenantToken,
            new { productId = id, quantity = -0.5, movementType = 1 })).StatusCode);

        var product = await (await SendAsync(HttpMethod.Get, $"/api/products/{id}", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(25m, product.GetProperty("stockQuantity").GetDecimal());

        // A unit the product does not have is refused, and moves nothing.
        var wrong = await SendAsync(HttpMethod.Post, "/api/stock-movements", account.TenantToken,
            new { productId = id, quantity = 1, movementType = 0, unitCode = "PA" });
        Assert.False(wrong.IsSuccessStatusCode);
    }

    [Fact]
    public async Task OpeningStock_IsAMovement_SoTheBalanceEqualsTheSumOfMovements()
    {
        var account = await RegisterAsync();
        async Task<Guid> CreateAsync(string sku, decimal stock, int productType)
        {
            var response = await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken,
                new { name = sku, sku, salesPrice = 10, stockQuantity = stock, productType });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }

        async Task<List<JsonElement>> MovementsAsync(Guid id)
        {
            var body = await (await SendAsync(HttpMethod.Get, $"/api/stock-movements?productId={id}", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
            return (body.ValueKind == JsonValueKind.Array ? body : body.GetProperty("items")).EnumerateArray().ToList();
        }

        var goods = await CreateAsync("OP-1", 5, productType: 0);
        var empty = await CreateAsync("OP-2", 0, productType: 0);
        var service = await CreateAsync("OP-3", 0, productType: 1);

        var opening = Assert.Single(await MovementsAsync(goods));
        Assert.Equal((6, 5m), (opening.GetProperty("movementType").GetInt32(), opening.GetProperty("quantity").GetDecimal()));
        Assert.Empty(await MovementsAsync(empty));
        Assert.Empty(await MovementsAsync(service));
    }

    [Fact]
    public async Task ManualMovements_KeepTheirDate_MayTakeStockBelowZero_AndCannotBeOpeningOnes()
    {
        var account = await RegisterAsync();
        var created = await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken, new { name = "Su", sku = "NG-1", salesPrice = 10 });
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var sale = await SendAsync(HttpMethod.Post, "/api/stock-movements", account.TenantToken,
            new { productId = id, quantity = -3, movementType = 1, movedAt = "2026-12-01T10:30:00Z" });
        Assert.Equal(HttpStatusCode.Created, sale.StatusCode);
        Assert.Equal(new DateTime(2026, 12, 1, 10, 30, 0, DateTimeKind.Utc),
            (await sale.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("movedAt").GetDateTime().ToUniversalTime());

        var product = await (await SendAsync(HttpMethod.Get, $"/api/products/{id}", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(-3m, product.GetProperty("stockQuantity").GetDecimal());

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, "/api/stock-movements", account.TenantToken,
            new { productId = id, quantity = 1, movementType = 6 })).StatusCode);
    }

    [Fact]
    public async Task MovementType_SetsTheDirection_AndOnlyAdjustmentsKeepTheSignTyped()
    {
        var account = await RegisterAsync();
        async Task<Guid> CreateAsync(string sku, int productType = 0)
        {
            var created = await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken, new { name = sku, sku, salesPrice = 10, productType });
            return (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }

        async Task<decimal> MoveAsync(Guid id, decimal quantity, int type)
        {
            var response = await SendAsync(HttpMethod.Post, "/api/stock-movements", account.TenantToken, new { productId = id, quantity, movementType = type });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("quantity").GetDecimal();
        }

        var id = await CreateAsync("DR-1");

        // A sale or a return to the supplier takes stock out, a purchase or a return from a customer brings it in,
        // whatever sign was typed.
        Assert.Equal(-2m, await MoveAsync(id, 2, 1));
        Assert.Equal(-2m, await MoveAsync(id, -2, 1));
        Assert.Equal(-3m, await MoveAsync(id, 3, 3));
        Assert.Equal(4m, await MoveAsync(id, 4, 0));
        Assert.Equal(4m, await MoveAsync(id, -4, 0));
        Assert.Equal(1m, await MoveAsync(id, 1, 2));

        // An adjustment goes the way it is typed.
        Assert.Equal(5m, await MoveAsync(id, 5, 4));
        Assert.Equal(-5m, await MoveAsync(id, -5, 4));

        // A service has no stock to move.
        var service = await CreateAsync("DR-2", productType: 1);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, "/api/stock-movements", account.TenantToken,
            new { productId = service, quantity = 1, movementType = 0 })).StatusCode);
    }

    [Fact]
    public async Task SerialTrackedProduct_OpensWithOneSerialPerUnit_AndShowsWhenTheyDrift()
    {
        var account = await RegisterAsync();
        Task<HttpResponseMessage> CreateAsync(string sku, int stock, string[] serials, bool track = true) =>
            SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken,
                new { name = sku, sku, salesPrice = 10, stockQuantity = stock, trackSerial = track, serialNumbers = serials });

        // Too few, a repeat in another spelling, or serials on a card that does not track them.
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateAsync("SR-1", 2, ["A1"])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateAsync("SR-1", 2, ["A1", " a1 "])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateAsync("SR-1", 1, ["A1"], track: false)).StatusCode);

        var created = await CreateAsync("SR-1", 2, ["sn-1", "SN-2"]);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        async Task<(decimal Stock, int Serials)> StockAsync()
        {
            var rows = await (await SendAsync(HttpMethod.Get, $"/api/serial-inventory/stock?productId={id}", account.TenantToken))
                .Content.ReadFromJsonAsync<JsonElement>();
            return (rows[0].GetProperty("stockQuantity").GetDecimal(), rows[0].GetProperty("serialCount").GetInt32());
        }

        Assert.Equal((2m, 2), await StockAsync());

        // A number already registered is refused, for a later card and for a single entry.
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateAsync("SR-2", 1, ["SN-1"])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, "/api/serial-inventory/", account.TenantToken,
            new { productId = id, serialNumber = "sn-2" })).StatusCode);

        // A serial added later without stock shows as a difference.
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/serial-inventory/", account.TenantToken,
            new { productId = id, serialNumber = "SN-3" })).StatusCode);
        Assert.Equal((2m, 3), await StockAsync());

        // Marking it sold takes it out of the count again.
        var all = await (await SendAsync(HttpMethod.Get, $"/api/serial-inventory/?productId={id}", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
        var third = all.EnumerateArray().Single(r => r.GetProperty("serialNumber").GetString() == "SN-3").GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Put, $"/api/serial-inventory/{third}/status", account.TenantToken, new { status = 2 })).StatusCode);
        Assert.Equal((2m, 2), await StockAsync());

        // A card without serial tracking takes none.
        var plain = await CreateAsync("SR-3", 1, [], track: false);
        var plainId = (await plain.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, "/api/serial-inventory/", account.TenantToken,
            new { productId = plainId, serialNumber = "X-1" })).StatusCode);
    }

    [Fact]
    public async Task Barcodes_AreGeneratedUniquely_RenderedAndCheckedAgainstTheirKind()
    {
        var account = await RegisterAsync();

        var first = await (await SendAsync(HttpMethod.Post, "/api/barcodes/next?type=Ean13", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
        var value = first.GetProperty("value").GetString()!;
        Assert.Equal(13, value.Length);
        Assert.StartsWith("20", value);
        Assert.Equal(1, first.GetProperty("symbology").GetInt32());

        // The generated value is taken by a product, so the next request moves on.
        var created = await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken, new
        {
            name = "Su", sku = "BC-1", barcodes = new[] { new { unitId = (Guid?)null, value, symbology = 1, isPrimary = true } }
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var second = await (await SendAsync(HttpMethod.Post, "/api/barcodes/next?type=Ean13", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEqual(value, second.GetProperty("value").GetString());

        var carton = await (await SendAsync(HttpMethod.Post, $"/api/barcodes/next?type=Itf14&fromEan13={value}", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(14, carton.GetProperty("value").GetString()!.Length);

        var svg = await SendAsync(HttpMethod.Get, $"/api/barcodes/render?type=Ean13&value={value}", account.TenantToken);
        Assert.Equal("image/svg+xml", svg.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<svg", await svg.Content.ReadAsStringAsync());

        // A value that does not fit its kind is refused on render and on save.
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Get, "/api/barcodes/render?type=Ean13&value=4006381333932", account.TenantToken)).StatusCode);
        var bad = await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken, new
        {
            name = "Bozuk", sku = "BC-2", barcodes = new[] { new { unitId = (Guid?)null, value = "4006381333932", symbology = 1, isPrimary = true } }
        });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        // A hand-entered value (kind "other") is not checked.
        var free = await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken, new
        {
            name = "Serbest", sku = "BC-3", barcodes = new[] { new { unitId = (Guid?)null, value = "ANY-THING", symbology = 0, isPrimary = true } }
        });
        Assert.Equal(HttpStatusCode.Created, free.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Post, "/api/barcodes/next?type=Ean13")).StatusCode);
    }

    [Fact]
    public async Task GeneratedBarcodes_NeverRepeat_AndUseTheCompanysPrefix()
    {
        var account = await RegisterAsync();
        async Task<string> NextAsync(string type = "Ean13")
        {
            var response = await SendAsync(HttpMethod.Post, $"/api/barcodes/next?type={type}", account.TenantToken);
            Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("value").GetString()!;
        }

        // A number is spent when it is generated: not saving it, or deleting it later, never brings it back.
        var first = await NextAsync();
        var second = await NextAsync();
        Assert.Equal(("200000000001", "200000000002"), (first[..12], second[..12]));

        // The carton barcode counts in the same number space, so it does not repeat a piece's number.
        Assert.Equal("1200000000003", (await NextAsync("Itf14"))[..13]);

        // With a GS1 prefix the counter of that prefix starts after the numbers already typed in under it.
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken, new
        {
            name = "Eski", sku = "GS-1", barcodes = new[] { new { unitId = (Guid?)null, value = "8690000000050", symbology = 0, isPrimary = true } }
        })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Put, "/api/company-settings/defaults/", account.TenantToken,
            new { defaultUnitCode = "C62", ean13Prefix = "869" })).StatusCode);
        Assert.Equal("869000000006", (await NextAsync())[..12]);
        Assert.Equal("869000000007", (await NextAsync())[..12]);

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Put, "/api/company-settings/defaults/", account.TenantToken,
            new { defaultUnitCode = "C62", ean13Prefix = "86A" })).StatusCode);

        // A ten digit prefix leaves 99 numbers; when they are used up the answer says so.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Put, "/api/company-settings/defaults/", account.TenantToken,
            new { defaultUnitCode = "C62", ean13Prefix = "8691234567" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken, new
        {
            name = "Son", sku = "GS-2", barcodes = new[] { new { unitId = (Guid?)null, value = "8691234567990", symbology = 0, isPrimary = true } }
        })).StatusCode);
        var full = await SendAsync(HttpMethod.Post, "/api/barcodes/next?type=Ean13", account.TenantToken);
        Assert.Equal(HttpStatusCode.BadRequest, full.StatusCode);
        Assert.Contains("tükendi", System.Text.RegularExpressions.Regex.Unescape(await full.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task TaxCodes_MustBeOnGibsLists_OnCardsAndInvoiceLines()
    {
        var account = await RegisterAsync();
        Task<HttpResponseMessage> CreateProductAsync(string sku, string? exemption, string? withholding) =>
            SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken,
                new { name = sku, sku, salesPrice = 10, salesVatRate = 0, vatExemptionCode = exemption, withholdingCode = withholding });
        Task<HttpResponseMessage> CreateInvoiceAsync(string? exemption, string? withholding, decimal? rate) =>
            SendAsync(HttpMethod.Post, "/api/finance/invoices", account.TenantToken, new
            {
                invoiceType = 0, invoiceDate = "2026-12-12T09:00:00Z",
                party = new { taxNumber = "1234567890", name = "Alıcı", taxOffice = "Kadıköy", city = "İstanbul", district = "Kadıköy", addressLine = "Moda 1" },
                lines = new[] { new { description = "Hizmet", quantity = 1, unitPrice = 100, vatRate = 0,
                    vatExemptionCode = exemption, withholdingCode = withholding, withholdingRate = rate } }
            });

        Assert.Equal(HttpStatusCode.BadRequest, (await CreateProductAsync("TC-1", "999", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateProductAsync("TC-1", null, "999")).StatusCode);
        var created = await CreateProductAsync("TC-1", "351", "624");
        Assert.True(created.StatusCode == HttpStatusCode.Created, await created.Content.ReadAsStringAsync());
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Put, $"/api/products/{id}", account.TenantToken,
            new { name = "TC-1", salesPrice = 10, salesVatRate = 0, vatExemptionCode = "999", isActive = true })).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await CreateInvoiceAsync("999", null, null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateInvoiceAsync("351", "999", 20)).StatusCode);
        // The rate may differ from the code's usual one.
        var invoice = await CreateInvoiceAsync("351", "624", 50);
        Assert.True(invoice.StatusCode == HttpStatusCode.Created, await invoice.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ServiceCard_TakesNoOpeningStockOrTariffCode()
    {
        var account = await RegisterAsync();
        Task<HttpResponseMessage> CreateAsync(int stock) => SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken,
            new { name = "Montaj", sku = "HZ-1", salesPrice = 10, productType = 1, stockQuantity = stock, gtip = "8471.30.00" });

        Assert.Equal(HttpStatusCode.BadRequest, (await CreateAsync(3)).StatusCode);
        var created = await CreateAsync(0);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("gtip").ValueKind);
    }

    [Fact]
    public async Task LookupAndScan_CarryThePurchasePriceAndVat_OfTheUnitScanned()
    {
        var account = await RegisterAsync();
        var cartonId = Guid.NewGuid();
        var created = await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken, new
        {
            name = "Alis Urunu", sku = "PU-1", salesPrice = 10, purchasePrice = 6, salesVatRate = 20, purchaseVatRate = 10, unitCode = "C62",
            units = new[] { new { id = cartonId, unitCode = "BX", multiplier = 12, salesPrice = 115, purchasePrice = 70 } },
            barcodes = new object[]
            {
                new { unitId = (Guid?)null, value = "4006381333931", symbology = 1, isPrimary = true },
                new { unitId = (Guid?)cartonId, value = "15400141288763", symbology = 6, isPrimary = true }
            }
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var lookup = await (await SendAsync(HttpMethod.Get, "/api/products/lookup?q=PU-1", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((6m, 10m, 20m), (lookup[0].GetProperty("purchasePrice").GetDecimal(), lookup[0].GetProperty("purchaseVatRate").GetDecimal(),
            lookup[0].GetProperty("salesVatRate").GetDecimal()));

        var piece = await (await SendAsync(HttpMethod.Get, "/api/products/scan?code=4006381333931", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((6m, 10m), (piece.GetProperty("purchasePrice").GetDecimal(), piece.GetProperty("purchaseVatRate").GetDecimal()));

        var carton = await (await SendAsync(HttpMethod.Get, "/api/products/scan?code=15400141288763", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((70m, 10m), (carton.GetProperty("purchasePrice").GetDecimal(), carton.GetProperty("purchaseVatRate").GetDecimal()));

        // Both carry the card's units, the base unit first, each with its own prices: the line's unit picker offers exactly these.
        foreach (var units in new[] { lookup[0].GetProperty("units"), carton.GetProperty("units") })
        {
            Assert.Equal(2, units.GetArrayLength());
            Assert.Equal(("C62", 1m, 10m, 6m), (units[0].GetProperty("unitCode").GetString(), units[0].GetProperty("multiplier").GetDecimal(),
                units[0].GetProperty("salesPrice").GetDecimal(), units[0].GetProperty("purchasePrice").GetDecimal()));
            Assert.Equal(("BX", 12m, 115m, 70m), (units[1].GetProperty("unitCode").GetString(), units[1].GetProperty("multiplier").GetDecimal(),
                units[1].GetProperty("salesPrice").GetDecimal(), units[1].GetProperty("purchasePrice").GetDecimal()));
        }
    }

    [Fact]
    public async Task ScannedBarcode_FindsTheProductInTheUnitOfThatBarcode()
    {
        var account = await RegisterAsync();
        var cartonId = Guid.NewGuid();
        var created = await SendAsync(HttpMethod.Post, "/api/products/", account.TenantToken, new
        {
            name = "Su", sku = "SC-1", salesPrice = 10, unitCode = "C62",
            units = new[] { new { id = cartonId, unitCode = "BX", multiplier = 12, salesPrice = 115, purchasePrice = 70 } },
            barcodes = new object[]
            {
                new { unitId = (Guid?)null, value = "4006381333931", symbology = 1, isPrimary = true },
                new { unitId = (Guid?)cartonId, value = "15400141288763", symbology = 6, isPrimary = true }
            }
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var piece = await (await SendAsync(HttpMethod.Get, "/api/products/scan?code=4006381333931", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(("C62", 10m), (piece.GetProperty("unitCode").GetString(), piece.GetProperty("salesPrice").GetDecimal()));

        var carton = await (await SendAsync(HttpMethod.Get, "/api/products/scan?code=15400141288763", account.TenantToken)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(("BX", 115m), (carton.GetProperty("unitCode").GetString(), carton.GetProperty("salesPrice").GetDecimal()));
        Assert.Equal("SC-1", carton.GetProperty("sku").GetString());

        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, "/api/products/scan?code=0000000000000", account.TenantToken)).StatusCode);

        // Another company's barcode is not found by this one.
        var other = await RegisterAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, "/api/products/scan?code=4006381333931", other.TenantToken)).StatusCode);
    }

    private async Task<Account> RegisterAsync(object? extra = null)
    {
        var email = Unique("u") + "@test.local";
        var fields = new Dictionary<string, object?>
        {
            ["email"] = email,
            ["password"] = Password,
            ["tenantName"] = "Firma",
            ["subdomain"] = Unique("s")
        };
        foreach (var property in extra?.GetType().GetProperties() ?? [])
        {
            fields[property.Name] = property.GetValue(extra);
        }

        var register = await SendAsync(HttpMethod.Post, "/api/identity/register", body: fields);
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        // Membership is provisioned asynchronously through the outbox.
        var login = default(JsonElement);
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            login = await LoginAsync(email, Password);
            return login.GetProperty("tenantMemberships").GetArrayLength() > 0;
        }, "tenant membership");

        var userToken = login.GetProperty("userToken").GetString()!;
        var tenantId = login.GetProperty("tenantMemberships")[0].GetProperty("tenantId").GetString()!;

        return new Account(userToken, tenantId, await ExchangeTokenAsync(userToken, tenantId),
            login.GetProperty("isGlobalSuperAdmin").GetBoolean());
    }

    private async Task<JsonElement> LoginAsync(string email, string password)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/identity/login", body: new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<string> ExchangeTokenAsync(string userToken, string tenantId)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/identity/token", userToken, new { tenantId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("accessToken").GetString()!;
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? token = null,
        object? body = null, string? tenantHeader = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (token != null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        if (tenantHeader != null)
        {
            request.Headers.Add("X-Tenant-Id", tenantHeader);
        }
        if (body != null)
        {
            request.Content = JsonContent.Create(body);
        }

        return _client.SendAsync(request);
    }

    private sealed record Account(string UserToken, string TenantId, string TenantToken, bool IsSuperAdmin);
}
