using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AydoganERP.Tests.Integration;

/// <summary>
/// End-to-end integration tests for Phase 2 requirements (warehouse/location GPS coordinates,
/// RabbitMQ outbox/inbox CompanySettings provisioning, tenant-managed VAT rates CRUD,
/// atomic product/customer code counters, and GİB tax offices with SuperAdmin CRUD/sync)
/// against real PostgreSQL (RLS) and RabbitMQ via <see cref="PostgresFixture"/>.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class Phase2E2EApiTests
{
    private readonly HttpClient _client;
    private readonly TestAccounts _accounts;

    public Phase2E2EApiTests(PostgresFixture fixture)
    {
        _client = fixture.Factory.CreateClient();
        _accounts = new TestAccounts(_client);
    }

    // ── 1. Warehouse & Location Coordinates + Warehouse CityId/DistrictId ─────────────────────────

    [Fact]
    public async Task WarehouseAndLocations_PersistCityDistrictAndCoordinates()
    {
        var account = await ReadyAccountAsync();

        var cities = (await _accounts.GetJsonAsync("/api/system-reference/cities", account.Token))
            .EnumerateArray()
            .ToList();
        Assert.True(cities.Count >= 2);

        var city1 = cities.First(c => c.GetProperty("plateCode").GetString() == "26");
        var city1Id = city1.GetProperty("id").GetGuid();
        var city1Districts = (await _accounts.GetJsonAsync($"/api/system-reference/cities/{city1Id}/districts", account.Token))
            .EnumerateArray()
            .ToList();
        Assert.NotEmpty(city1Districts);
        var district1Id = city1Districts[0].GetProperty("id").GetGuid();

        var city2 = cities.First(c => c.GetProperty("plateCode").GetString() == "34");
        var city2Id = city2.GetProperty("id").GetGuid();
        var city2Districts = (await _accounts.GetJsonAsync($"/api/system-reference/cities/{city2Id}/districts", account.Token))
            .EnumerateArray()
            .ToList();
        Assert.NotEmpty(city2Districts);
        var district2Id = city2Districts[0].GetProperty("id").GetGuid();

        // Create warehouse with cityId, districtId, latitude, longitude
        const decimal lat1 = 39.776667m;
        const decimal lon1 = 30.520556m;
        var createWhRes = await _accounts.SendAsync(HttpMethod.Post, "/api/warehouses", account.Token, new
        {
            code = "P2-GPS-WH",
            name = "Eskişehir Merkez Depo",
            cityId = city1Id,
            districtId = district1Id,
            latitude = lat1,
            longitude = lon1
        });
        Assert.True(createWhRes.StatusCode == HttpStatusCode.Created, await createWhRes.Content.ReadAsStringAsync());
        var createdWh = await createWhRes.Content.ReadFromJsonAsync<JsonElement>();
        var whId = createdWh.GetProperty("id").GetGuid();
        Assert.Equal(city1Id, createdWh.GetProperty("cityId").GetGuid());
        Assert.Equal(district1Id, createdWh.GetProperty("districtId").GetGuid());
        Assert.Equal(lat1, createdWh.GetProperty("latitude").GetDecimal());
        Assert.Equal(lon1, createdWh.GetProperty("longitude").GetDecimal());

        // Verify persisted on GET /api/warehouses and GET /api/warehouses/{id}
        var whList = (await _accounts.GetJsonAsync("/api/warehouses", account.Token)).EnumerateArray().ToList();
        var listedWh = whList.Single(w => w.GetProperty("id").GetGuid() == whId);
        Assert.Equal(city1Id, listedWh.GetProperty("cityId").GetGuid());
        Assert.Equal(district1Id, listedWh.GetProperty("districtId").GetGuid());
        Assert.Equal(lat1, listedWh.GetProperty("latitude").GetDecimal());
        Assert.Equal(lon1, listedWh.GetProperty("longitude").GetDecimal());

        var fetchedWh = await _accounts.GetJsonAsync($"/api/warehouses/{whId}", account.Token);
        Assert.Equal(city1Id, fetchedWh.GetProperty("cityId").GetGuid());
        Assert.Equal(district1Id, fetchedWh.GetProperty("districtId").GetGuid());
        Assert.Equal(lat1, fetchedWh.GetProperty("latitude").GetDecimal());
        Assert.Equal(lon1, fetchedWh.GetProperty("longitude").GetDecimal());

        // Update warehouse coordinates and cityId/districtId
        const decimal lat2 = 41.008238m;
        const decimal lon2 = 28.978359m;
        var updateWhRes = await _accounts.SendAsync(HttpMethod.Put, $"/api/warehouses/{whId}", account.Token, new
        {
            name = "İstanbul Merkez Depo",
            cityId = city2Id,
            districtId = district2Id,
            latitude = lat2,
            longitude = lon2
        });
        Assert.True(updateWhRes.StatusCode == HttpStatusCode.OK, await updateWhRes.Content.ReadAsStringAsync());

        var updatedWh = await _accounts.GetJsonAsync($"/api/warehouses/{whId}", account.Token);
        Assert.Equal("İstanbul Merkez Depo", updatedWh.GetProperty("name").GetString());
        Assert.Equal(city2Id, updatedWh.GetProperty("cityId").GetGuid());
        Assert.Equal(district2Id, updatedWh.GetProperty("districtId").GetGuid());
        Assert.Equal(lat2, updatedWh.GetProperty("latitude").GetDecimal());
        Assert.Equal(lon2, updatedWh.GetProperty("longitude").GetDecimal());

        // Create and update warehouse location with latitude & longitude
        const decimal locLat1 = 41.008301m;
        const decimal locLon1 = 28.978402m;
        var createLocRes = await _accounts.SendAsync(
            HttpMethod.Post,
            $"/api/warehouses/{whId}/locations",
            account.Token,
            new
            {
                code = "A-01-01",
                name = "Koridor A Raf 1",
                latitude = locLat1,
                longitude = locLon1
            });
        Assert.True(createLocRes.StatusCode == HttpStatusCode.Created, await createLocRes.Content.ReadAsStringAsync());
        var locId = (await createLocRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var locationsAfterCreate = (await _accounts.GetJsonAsync($"/api/warehouses/{whId}/locations", account.Token))
            .EnumerateArray()
            .ToList();
        var createdLoc = locationsAfterCreate.Single(l => l.GetProperty("id").GetGuid() == locId);
        Assert.Equal(locLat1, createdLoc.GetProperty("latitude").GetDecimal());
        Assert.Equal(locLon1, createdLoc.GetProperty("longitude").GetDecimal());

        const decimal locLat2 = 41.008555m;
        const decimal locLon2 = 28.978666m;
        var updateLocRes = await _accounts.SendAsync(
            HttpMethod.Put,
            $"/api/warehouses/{whId}/locations/{locId}",
            account.Token,
            new
            {
                name = "Koridor A Raf 1 (Güncel)",
                latitude = locLat2,
                longitude = locLon2
            });
        Assert.True(updateLocRes.StatusCode == HttpStatusCode.OK, await updateLocRes.Content.ReadAsStringAsync());

        var locationsAfterUpdate = (await _accounts.GetJsonAsync($"/api/warehouses/{whId}/locations", account.Token))
            .EnumerateArray()
            .ToList();
        var updatedLoc = locationsAfterUpdate.Single(l => l.GetProperty("id").GetGuid() == locId);
        Assert.Equal("Koridor A Raf 1 (Güncel)", updatedLoc.GetProperty("name").GetString());
        Assert.Equal(locLat2, updatedLoc.GetProperty("latitude").GetDecimal());
        Assert.Equal(locLon2, updatedLoc.GetProperty("longitude").GetDecimal());
    }

    // ── 2. Tenant Provisioning via Real RabbitMQ Outbox -> Inbox ──────────────────────────────────

    [Fact]
    public async Task TenantProvisioning_AutoSeedsVatRatesAndCodeCountersViaRabbitMq()
    {
        var account = await _accounts.RegisterAsync();

        var vatRates = new List<JsonElement>();
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            var res = await _accounts.SendAsync(HttpMethod.Get, "/api/company-settings/vat-rates", account.Token);
            if (res.StatusCode == HttpStatusCode.OK)
            {
                var items = (await res.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
                var rates = items.Select(v => v.GetProperty("rate").GetDecimal()).ToHashSet();
                if (new[] { 0m, 1m, 10m, 20m }.All(rates.Contains))
                {
                    vatRates = items;
                    break;
                }
            }

            await Task.Delay(150);
        }

        Assert.NotEmpty(vatRates);
        Assert.Equal([0m, 1m, 10m, 20m], vatRates.Select(v => v.GetProperty("rate").GetDecimal()).OrderBy(r => r));
        Assert.Single(vatRates, v => v.GetProperty("isDefault").GetBoolean());

        var counters = (await _accounts.GetJsonAsync("/api/company-settings/code-counters", account.Token))
            .EnumerateArray()
            .ToList();
        var productCounter = counters.Single(c => c.GetProperty("counterType").GetInt32() == 0);
        var customerCounter = counters.Single(c => c.GetProperty("counterType").GetInt32() == 1);
        Assert.Equal("STK-", productCounter.GetProperty("prefix").GetString());
        Assert.Equal("CRI-", customerCounter.GetProperty("prefix").GetString());
    }

    // ── 3. Tenant-Managed VAT Rates CRUD ──────────────────────────────────────────────────────────

    [Fact]
    public async Task VatRates_CrudActiveFilterAndDefaultExclusivity()
    {
        var account = await ReadyCompanySettingsAsync();

        var initialRates = (await _accounts.GetJsonAsync("/api/company-settings/vat-rates", account.Token))
            .EnumerateArray()
            .ToList();
        var originalDefaultId = initialRates.Single(v => v.GetProperty("isDefault").GetBoolean()).GetProperty("id").GetGuid();

        // Create custom VAT rate (non-default)
        var createRes = await _accounts.SendAsync(HttpMethod.Post, "/api/company-settings/vat-rates", account.Token, new
        {
            code = "KDV8",
            name = "KDV %8 Özel",
            rate = 8m,
            okcDepartmentNo = 5,
            isDefault = false,
            isActive = true,
            sortOrder = 50
        });
        Assert.True(createRes.StatusCode == HttpStatusCode.Created, await createRes.Content.ReadAsStringAsync());
        var created = await createRes.Content.ReadFromJsonAsync<JsonElement>();
        var customId = created.GetProperty("id").GetGuid();
        Assert.Equal("KDV8", created.GetProperty("code").GetString());
        Assert.Equal(8m, created.GetProperty("rate").GetDecimal());
        Assert.Equal(5, created.GetProperty("okcDepartmentNo").GetInt32());
        Assert.False(created.GetProperty("isDefault").GetBoolean());

        // Update custom VAT rate and promote it to default -> clears previous default
        var promoteRes = await _accounts.SendAsync(HttpMethod.Put, $"/api/company-settings/vat-rates/{customId}", account.Token, new
        {
            code = "KDV8",
            name = "KDV %8 Güncel",
            rate = 8m,
            okcDepartmentNo = 6,
            isDefault = true,
            isActive = true,
            sortOrder = 15
        });
        Assert.True(promoteRes.StatusCode == HttpStatusCode.OK, await promoteRes.Content.ReadAsStringAsync());

        var afterPromote = (await _accounts.GetJsonAsync("/api/company-settings/vat-rates", account.Token))
            .EnumerateArray()
            .ToList();
        var defaultsAfterPromote = afterPromote.Where(v => v.GetProperty("isDefault").GetBoolean()).ToList();
        Assert.Single(defaultsAfterPromote);
        Assert.Equal(customId, defaultsAfterPromote[0].GetProperty("id").GetGuid());
        Assert.Equal("KDV %8 Güncel", defaultsAfterPromote[0].GetProperty("name").GetString());
        Assert.Equal(6, defaultsAfterPromote[0].GetProperty("okcDepartmentNo").GetInt32());
        Assert.False(afterPromote.Single(v => v.GetProperty("id").GetGuid() == originalDefaultId).GetProperty("isDefault").GetBoolean());

        // Restore original default so custom rate can be deactivated & deleted
        var original = afterPromote.Single(v => v.GetProperty("id").GetGuid() == originalDefaultId);
        var restoreRes = await _accounts.SendAsync(HttpMethod.Put, $"/api/company-settings/vat-rates/{originalDefaultId}", account.Token, new
        {
            code = original.GetProperty("code").GetString(),
            name = original.GetProperty("name").GetString(),
            rate = original.GetProperty("rate").GetDecimal(),
            okcDepartmentNo = original.GetProperty("okcDepartmentNo").ValueKind == JsonValueKind.Null
                ? (int?)null
                : original.GetProperty("okcDepartmentNo").GetInt32(),
            isDefault = true,
            isActive = true,
            sortOrder = original.GetProperty("sortOrder").GetInt32()
        });
        Assert.True(restoreRes.StatusCode == HttpStatusCode.OK, await restoreRes.Content.ReadAsStringAsync());

        // Deactivate custom rate and verify ?isActive=true excludes it
        var deactivateRes = await _accounts.SendAsync(HttpMethod.Put, $"/api/company-settings/vat-rates/{customId}", account.Token, new
        {
            code = "KDV8",
            name = "KDV %8 Güncel",
            rate = 8m,
            okcDepartmentNo = 6,
            isDefault = false,
            isActive = false,
            sortOrder = 15
        });
        Assert.True(deactivateRes.StatusCode == HttpStatusCode.OK, await deactivateRes.Content.ReadAsStringAsync());

        var activeOnly = (await _accounts.GetJsonAsync("/api/company-settings/vat-rates?isActive=true", account.Token))
            .EnumerateArray()
            .ToList();
        Assert.DoesNotContain(activeOnly, v => v.GetProperty("id").GetGuid() == customId);

        var inactiveOnly = (await _accounts.GetJsonAsync("/api/company-settings/vat-rates?isActive=false", account.Token))
            .EnumerateArray()
            .ToList();
        Assert.Contains(inactiveOnly, v => v.GetProperty("id").GetGuid() == customId);

        // Delete custom rate and confirm removal
        var deleteRes = await _accounts.SendAsync(HttpMethod.Delete, $"/api/company-settings/vat-rates/{customId}", account.Token);
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        var remaining = (await _accounts.GetJsonAsync("/api/company-settings/vat-rates", account.Token))
            .EnumerateArray()
            .ToList();
        Assert.DoesNotContain(remaining, v => v.GetProperty("id").GetGuid() == customId);
    }

    // ── 4. Code Counters + Atomic next-code & Empty-Code Creation ─────────────────────────────────

    [Fact]
    public async Task CodeCounters_AtomicSequentialGenerationAndManualCodeAdvancement()
    {
        var account = await ReadyCompanySettingsAsync();

        var upsertRes = await _accounts.SendAsync(HttpMethod.Put, "/api/company-settings/code-counters", account.Token, new
        {
            counters = new[]
            {
                new { counterType = 0, prefix = "URN-", digitLength = 4, lastNumber = 10L, autoGenerate = true },
                new { counterType = 1, prefix = "MUS-", digitLength = 4, lastNumber = 20L, autoGenerate = true }
            }
        });
        Assert.True(upsertRes.StatusCode == HttpStatusCode.OK, await upsertRes.Content.ReadAsStringAsync());

        var nextProductCode = (await _accounts.GetJsonAsync("/api/products/next-code", account.Token))
            .GetProperty("code").GetString();
        Assert.Equal("URN-0011", nextProductCode);

        var nextCustomerCode = (await _accounts.GetJsonAsync("/api/customers/next-code", account.Token))
            .GetProperty("code").GetString();
        Assert.Equal("MUS-0021", nextCustomerCode);

        // Create 2 products with empty/null SKU -> atomic sequential codes
        var prod1 = await CreateProductAsync(account.Token, new { name = "Otomatik Ürün 1", sku = (string?)null, productType = 0 });
        var prod2 = await CreateProductAsync(account.Token, new { name = "Otomatik Ürün 2", sku = "", productType = 0 });
        Assert.Equal("URN-0011", prod1.GetProperty("sku").GetString());
        Assert.Equal("URN-0012", prod2.GetProperty("sku").GetString());

        // Create 2 customers with empty/null code -> atomic sequential codes
        var cust1 = await CreateCustomerAsync(account.Token, "Otomatik Cari 1", null);
        var cust2 = await CreateCustomerAsync(account.Token, "Otomatik Cari 2", "");
        Assert.Equal("MUS-0021", cust1.GetProperty("code").GetString());
        Assert.Equal("MUS-0022", cust2.GetProperty("code").GetString());

        // Create product with higher manual SKU -> advances counter
        var manualProd = await CreateProductAsync(account.Token, new { name = "Manuel Ürün", sku = "URN-0050", productType = 0 });
        Assert.Equal("URN-0050", manualProd.GetProperty("sku").GetString());

        var advancedNextCode = (await _accounts.GetJsonAsync("/api/products/next-code", account.Token))
            .GetProperty("code").GetString();
        Assert.Equal("URN-0051", advancedNextCode);
    }

    // ── 5. GİB Tax Offices (81 Cities) + SuperAdmin CRUD/Sync ─────────────────────────────────────

    [Fact]
    public async Task TaxOffices_CoversAll81CitiesIncludingEskisehirAndSupportsSuperAdminCrudAndSync()
    {
        var tenantAccount = await ReadyAccountAsync();

        // Eskişehir (plate 26) tax offices present
        var eskisehir = (await _accounts.GetJsonAsync("/api/system-reference/tax-offices?cityPlateCode=26", tenantAccount.Token))
            .EnumerateArray()
            .ToList();
        Assert.NotEmpty(eskisehir);
        Assert.All(eskisehir, o => Assert.Equal("26", o.GetProperty("cityPlateCode").GetString()));

        // Unfiltered endpoint intentionally caps at 100 items; verify all 81 provinces via cityPlateCode
        var cappedAll = (await _accounts.GetJsonAsync("/api/system-reference/tax-offices", tenantAccount.Token))
            .EnumerateArray()
            .ToList();
        Assert.Equal(100, cappedAll.Count);

        var cities = (await _accounts.GetJsonAsync("/api/system-reference/cities", tenantAccount.Token))
            .EnumerateArray()
            .ToList();
        Assert.Equal(81, cities.Count);

        var coveredPlates = new HashSet<string>();
        foreach (var city in cities)
        {
            var plate = city.GetProperty("plateCode").GetString()!;
            var offices = (await _accounts.GetJsonAsync($"/api/system-reference/tax-offices?cityPlateCode={plate}", tenantAccount.Token))
                .EnumerateArray()
                .ToList();
            Assert.NotEmpty(offices);
            coveredPlates.Add(plate);
        }

        Assert.Equal(81, coveredPlates.Count);

        // Non-SuperAdmin tenant user must get 403 Forbidden
        var forbiddenRes = await _accounts.SendAsync(HttpMethod.Post, "/api/system-reference/tax-offices", tenantAccount.Token, new
        {
            code = "990101",
            name = "Yetkisiz Vergi Dairesi",
            cityPlateCode = "26",
            cityName = "Eskişehir"
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRes.StatusCode);

        // SuperAdmin CRUD & idempotent sync
        var superAdminToken = await SuperAdminTokenAsync();

        const string createdCode = "990101";
        var createRes = await _accounts.SendAsync(HttpMethod.Post, "/api/system-reference/tax-offices", superAdminToken, new
        {
            code = createdCode,
            name = "Test Eskişehir VD",
            cityPlateCode = "26",
            cityName = "Eskişehir"
        });
        Assert.True(createRes.StatusCode == HttpStatusCode.Created, await createRes.Content.ReadAsStringAsync());

        var updateRes = await _accounts.SendAsync(HttpMethod.Put, $"/api/system-reference/tax-offices/{createdCode}", superAdminToken, new
        {
            name = "Test Eskişehir VD Güncel",
            cityPlateCode = "26",
            cityName = "Eskişehir"
        });
        Assert.True(updateRes.StatusCode == HttpStatusCode.OK, await updateRes.Content.ReadAsStringAsync());
        var updatedOffice = await updateRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Test Eskişehir VD Güncel", updatedOffice.GetProperty("name").GetString());

        const string syncedNewCode = "990102";
        var syncPayload = new
        {
            items = new[]
            {
                new { code = createdCode, name = "Test Eskişehir VD Senkron", cityPlateCode = "26", cityName = "Eskişehir" },
                new { code = syncedNewCode, name = "Test Yeni Senkron VD", cityPlateCode = "26", cityName = "Eskişehir" }
            }
        };

        var sync1Res = await _accounts.SendAsync(HttpMethod.Post, "/api/system-reference/tax-offices/sync", superAdminToken, syncPayload);
        Assert.True(sync1Res.StatusCode == HttpStatusCode.OK, await sync1Res.Content.ReadAsStringAsync());
        var sync1 = await sync1Res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, sync1.GetProperty("added").GetInt32());
        Assert.Equal(1, sync1.GetProperty("updated").GetInt32());

        // Idempotent second sync adds 0
        var sync2Res = await _accounts.SendAsync(HttpMethod.Post, "/api/system-reference/tax-offices/sync", superAdminToken, syncPayload);
        Assert.True(sync2Res.StatusCode == HttpStatusCode.OK, await sync2Res.Content.ReadAsStringAsync());
        var sync2 = await sync2Res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, sync2.GetProperty("added").GetInt32());

        var afterSync = (await _accounts.GetJsonAsync("/api/system-reference/tax-offices?cityPlateCode=26", superAdminToken))
            .EnumerateArray()
            .ToList();
        Assert.Equal("Test Eskişehir VD Senkron", afterSync.Single(o => o.GetProperty("code").GetString() == createdCode).GetProperty("name").GetString());
        Assert.Equal("Test Yeni Senkron VD", afterSync.Single(o => o.GetProperty("code").GetString() == syncedNewCode).GetProperty("name").GetString());
    }

    // ── Helpers ───────────────────────────────────────────────────────────────────────────────────

    private async Task<TestAccounts.Account> ReadyAccountAsync()
    {
        var account = await _accounts.RegisterAsync();
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            var res = await _accounts.SendAsync(HttpMethod.Get, "/api/warehouses", account.Token);
            return res.StatusCode == HttpStatusCode.OK;
        }, "account provisioning ready");
        return account;
    }

    private async Task<TestAccounts.Account> ReadyCompanySettingsAsync()
    {
        var account = await ReadyAccountAsync();
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            var res = await _accounts.SendAsync(HttpMethod.Get, "/api/company-settings/vat-rates", account.Token);
            if (res.StatusCode != HttpStatusCode.OK)
            {
                return false;
            }

            var items = await res.Content.ReadFromJsonAsync<JsonElement>();
            return items.GetArrayLength() >= 4;
        }, "company settings VAT rates seeded");
        return account;
    }

    private async Task<string> SuperAdminTokenAsync()
    {
        var res = await _client.PostAsJsonAsync("/api/identity/login", new
        {
            email = PostgresFixture.SuperAdminEmail,
            password = PostgresFixture.SuperAdminPassword
        });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("userToken").GetString()!;
    }

    private async Task<JsonElement> CreateProductAsync(string token, object body)
    {
        var res = await _accounts.SendAsync(HttpMethod.Post, "/api/products", token, body);
        Assert.True(res.StatusCode == HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<JsonElement> CreateCustomerAsync(string token, string customerName, string? code)
    {
        var res = await _accounts.SendAsync(HttpMethod.Post, "/api/customers", token, new
        {
            code,
            customerName,
            name = (string?)null,
            surName = (string?)null,
            type = 2, // Both
            partyType = 2, // Entity
            taxNumber = "1234567890",
            taxOffice = "Kadıköy",
            email = (string?)null,
            phone = (string?)null,
            fax = (string?)null,
            website = (string?)null,
            cityId = (Guid?)null,
            districtId = (Guid?)null,
            addressLine = "Test Mah. 1"
        });
        Assert.True(res.StatusCode == HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }
}
