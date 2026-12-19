using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class CustomerApiTests
{
    private const string ValidIban = "TR330006100519786457841326";
    private const string OtherValidIban = "DE89370400440532013000";

    private readonly PostgresFixture _fixture;
    private readonly HttpClient _client;

    public CustomerApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Theory]
    [InlineData("customers")]
    [InlineData("customer_bank_accounts")]
    [InlineData("customer_branches")]
    [InlineData("customer_contacts")]
    [InlineData("customer_numbers")]
    [InlineData("customer_notes")]
    [InlineData("customer_einvoice_aliases")]
    public async Task EveryCustomerTable_HasForcedRls(string table)
    {
        Assert.True(await PostgresFixture.ScalarAsync<bool>(_fixture.AppAdminConnection,
            $"SELECT relrowsecurity AND relforcerowsecurity FROM pg_class WHERE oid = 'customers.{table}'::regclass"));
        Assert.Contains("app.current_company_id", await PostgresFixture.ScalarAsync<string>(_fixture.AppAdminConnection,
            $"SELECT pg_get_expr(polqual, polrelid) FROM pg_policy WHERE polrelid = 'customers.{table}'::regclass"));
    }

    [Fact]
    public async Task Create_StoresCustomerWithAllDetails()
    {
        var token = await RegisterAsync();

        var created = await CreateAsync(token, FullCustomer("cri-1"));
        var loaded = await GetAsync(token, created.GetProperty("id").GetString()!);

        Assert.Equal("CRI-1", loaded.GetProperty("code").GetString());
        Assert.Equal("1234567890", loaded.GetProperty("taxInfo").GetProperty("taxNumber").GetString());
        Assert.Equal("info@test.local", loaded.GetProperty("contact").GetProperty("email").GetString());
        Assert.Equal("Merkez", loaded.GetProperty("address").GetProperty("line").GetString());
        Assert.Equal(ValidIban, loaded.GetProperty("bankAccounts")[0].GetProperty("iban").GetString());
        Assert.Equal(1, loaded.GetProperty("branches").GetArrayLength());
        Assert.Equal(1, loaded.GetProperty("contacts").GetArrayLength());
        Assert.Equal(1, loaded.GetProperty("numbers").GetArrayLength());
        Assert.Equal(1, loaded.GetProperty("notes").GetArrayLength());
    }

    [Fact]
    public async Task Customer_WithoutOptionalValues_RoundTrips()
    {
        var token = await RegisterAsync();

        var created = await CreateAsync(token, Minimal("MIN-1"));
        var loaded = await GetAsync(token, created.GetProperty("id").GetString()!);

        Assert.Equal(JsonValueKind.Null, loaded.GetProperty("taxInfo").GetProperty("taxNumber").ValueKind);
        Assert.Equal(JsonValueKind.Null, loaded.GetProperty("address").GetProperty("line").ValueKind);
        Assert.Equal(0, loaded.GetProperty("bankAccounts").GetArrayLength());
    }

    [Theory]
    [InlineData("123")]
    [InlineData("123456789012")]
    [InlineData("12345ABCDE")]
    public async Task TaxNumber_ThatIsNotAVknOrTckn_IsRefused(string taxNumber)
    {
        var token = await RegisterAsync();

        var response = await SendAsync(HttpMethod.Post, "/api/customers/", token,
            new Dictionary<string, object?>(Minimal("VKN-1")) { ["taxNumber"] = taxNumber });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_AddsChangesAndRemovesChildren()
    {
        var token = await RegisterAsync();
        var customer = await CreateAsync(token, new Dictionary<string, object?>(Minimal("UPD-1"))
        {
            ["bankAccounts"] = new[]
            {
                new { iban = ValidIban, bankName = "Silinecek" },
                new { iban = OtherValidIban, bankName = "Eski Ad" }
            }
        });
        var id = customer.GetProperty("id").GetString()!;
        var accounts = customer.GetProperty("bankAccounts").EnumerateArray().ToList();
        var kept = accounts.Single(a => a.GetProperty("bankName").GetString() == "Eski Ad").GetProperty("id").GetString();

        var response = await SendAsync(HttpMethod.Put, $"/api/customers/{id}", token, new Dictionary<string, object?>(Minimal("IGNORED"))
        {
            ["customerName"] = "Yeni Unvan",
            ["taxNumber"] = "9999999999",
            ["bankAccounts"] = new object[]
            {
                new { id = kept, iban = OtherValidIban, bankName = "Yeni Ad" },
                new { iban = ValidIban, bankName = "Eklenen" }
            }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var loaded = await GetAsync(token, id);
        Assert.Equal("Yeni Unvan", loaded.GetProperty("customerName").GetString());
        Assert.Equal("9999999999", loaded.GetProperty("taxInfo").GetProperty("taxNumber").GetString());
        Assert.Equal("UPD-1", loaded.GetProperty("code").GetString());
        var names = loaded.GetProperty("bankAccounts").EnumerateArray().Select(a => a.GetProperty("bankName").GetString()).Order().ToList();
        Assert.Equal(new[] { "Eklenen", "Yeni Ad" }, names);
    }

    [Fact]
    public async Task Update_WithNullList_KeepsChildren_AndEmptyListRemovesThem()
    {
        var token = await RegisterAsync();
        var customer = await CreateAsync(token, FullCustomer("KEEP-1"));
        var id = customer.GetProperty("id").GetString()!;

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Put, $"/api/customers/{id}", token, Minimal("X"))).StatusCode);
        Assert.Equal(1, (await GetAsync(token, id)).GetProperty("bankAccounts").GetArrayLength());

        var clear = new Dictionary<string, object?>(Minimal("X")) { ["bankAccounts"] = Array.Empty<object>() };
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Put, $"/api/customers/{id}", token, clear)).StatusCode);
        Assert.Equal(0, (await GetAsync(token, id)).GetProperty("bankAccounts").GetArrayLength());
    }

    [Fact]
    public async Task Update_WithUnknownChildId_ReturnsNotFound_AndChangesNothing()
    {
        var token = await RegisterAsync();
        var customer = await CreateAsync(token, FullCustomer("BAD-1"));
        var id = customer.GetProperty("id").GetString()!;

        var response = await SendAsync(HttpMethod.Put, $"/api/customers/{id}", token, new Dictionary<string, object?>(Minimal("X"))
        {
            ["customerName"] = "Degismemeli",
            ["bankAccounts"] = new[] { new { id = Guid.NewGuid(), iban = ValidIban, bankName = "X" } }
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.NotEqual("Degismemeli", (await GetAsync(token, id)).GetProperty("customerName").GetString());
    }

    [Fact]
    public async Task Tenants_CannotReachEachOthersCustomers()
    {
        var owner = await RegisterAsync();
        var other = await RegisterAsync();
        var id = (await CreateAsync(owner, FullCustomer("GIZLI-1"))).GetProperty("id").GetString();

        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, $"/api/customers/{id}", other)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Put, $"/api/customers/{id}", other, Minimal("X"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(new HttpMethod("PATCH"), $"/api/customers/{id}/status", other, new { status = 2 })).StatusCode);

        var list = await (await SendAsync(HttpMethod.Get, "/api/customers/", other)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, list.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task DuplicateCode_IsRejectedCaseInsensitively_ButAllowedAcrossTenants()
    {
        var first = await RegisterAsync();
        var second = await RegisterAsync();
        await CreateAsync(first, Minimal("ayni-kod"));

        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(HttpMethod.Post, "/api/customers/", first, Minimal("AYNI-KOD"))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/customers/", second, Minimal("AYNI-KOD"))).StatusCode);
    }

    [Fact]
    public async Task FailedCreate_LeavesNoChildRows()
    {
        var token = await RegisterAsync();
        await CreateAsync(token, Minimal("TEK-1"));

        var response = await SendAsync(HttpMethod.Post, "/api/customers/", token, new Dictionary<string, object?>(Minimal("TEK-1"))
        {
            ["notes"] = new[] { new { date = DateTime.UtcNow, note = "yetim-not-testi" } }
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(0L, await PostgresFixture.ScalarAsync<long>(_fixture.AppAdminConnection,
            """SELECT count(*) FROM customers.customer_notes WHERE "Note" = 'yetim-not-testi'"""));
    }

    [Theory]
    [InlineData("customerName", "")]
    [InlineData("type", 9)]
    [InlineData("partyType", 0)]
    [InlineData("email", "gecersiz")]
    public async Task Create_WithInvalidField_ReturnsBadRequest(string field, object value)
    {
        var token = await RegisterAsync();
        var body = new Dictionary<string, object?>(Minimal("VAL-1")) { [field] = value };

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, "/api/customers/", token, body)).StatusCode);
    }

    [Theory]
    [InlineData("TR330006100519786457841327")]
    [InlineData("abc")]
    [InlineData("")]
    public async Task Create_WithInvalidIban_ReturnsBadRequest(string iban)
    {
        var token = await RegisterAsync();
        var body = new Dictionary<string, object?>(Minimal("IBAN-1"))
        {
            ["bankAccounts"] = new[] { new { iban, bankName = "Banka" } }
        };

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, "/api/customers/", token, body)).StatusCode);
    }

    [Fact]
    public async Task Iban_WithSpacesAndLowercase_IsNormalized()
    {
        var token = await RegisterAsync();
        var created = await CreateAsync(token, new Dictionary<string, object?>(Minimal("IBAN-2"))
        {
            ["bankAccounts"] = new[] { new { iban = "tr33 0006 1005 1978 6457 8413 26", bankName = "Banka" } }
        });

        Assert.Equal(ValidIban, created.GetProperty("bankAccounts")[0].GetProperty("iban").GetString());
    }

    [Fact]
    public async Task Status_CanChange_AndInvalidValueIsRejected()
    {
        var token = await RegisterAsync();
        var id = (await CreateAsync(token, Minimal("ST-1"))).GetProperty("id").GetString()!;

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(new HttpMethod("PATCH"), $"/api/customers/{id}/status", token, new { status = 2 })).StatusCode);
        Assert.Equal(2, (await GetAsync(token, id)).GetProperty("status").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(new HttpMethod("PATCH"), $"/api/customers/{id}/status", token, new { status = 7 })).StatusCode);
    }

    [Fact]
    public async Task NextCode_IsNumeric_AndIgnoresOtherFormats()
    {
        var token = await RegisterAsync();
        Assert.Equal("CRI-00001", await NextCodeAsync(token));

        await CreateAsync(token, Minimal("CRI-99999"));
        await CreateAsync(token, Minimal("CRI-100000"));
        await CreateAsync(token, Minimal("CRI-ABC"));

        Assert.Equal("CRI-100001", await NextCodeAsync(token));
    }

    [Fact]
    public async Task CheckCode_ReturnsCustomerName_AndHonoursExclusion()
    {
        var token = await RegisterAsync();
        var id = (await CreateAsync(token, Minimal("CHK-1"))).GetProperty("id").GetString();

        var found = await (await SendAsync(HttpMethod.Get, "/api/customers/check-code?code=chk-1", token)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(found.GetProperty("exists").GetBoolean());
        Assert.Equal("Musteri", found.GetProperty("existingCustomerName").GetString());

        var excluded = await (await SendAsync(HttpMethod.Get, $"/api/customers/check-code?code=CHK-1&excludeCustomerId={id}", token)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(excluded.GetProperty("exists").GetBoolean());
    }

    [Fact]
    public async Task List_IsPagedAndOrdered_AndRejectsOversizedPages()
    {
        var token = await RegisterAsync();
        foreach (var code in new[] { "C", "A", "B" })
        {
            await CreateAsync(token, Minimal(code));
        }

        var page = await (await SendAsync(HttpMethod.Get, "/api/customers/?page=2&pageSize=2", token)).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
        Assert.Equal("C", page.GetProperty("items")[0].GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Get, "/api/customers/?pageSize=101", token)).StatusCode);
    }

    [Fact]
    public async Task List_FiltersBySearchTypeAndStatus()
    {
        var token = await RegisterAsync();
        await CreateAsync(token, new Dictionary<string, object?>(Minimal("F-1")) { ["customerName"] = "Deniz Gıda", ["taxNumber"] = "1111111111" });
        await CreateAsync(token, new Dictionary<string, object?>(Minimal("F-2")) { ["customerName"] = "Kara Ltd", ["type"] = 1 });
        var both = await CreateAsync(token, new Dictionary<string, object?>(Minimal("F-3")) { ["customerName"] = "Deniz İnşaat", ["type"] = 2 });
        await SendAsync(HttpMethod.Patch, $"/api/customers/{both.GetProperty("id").GetString()}/status", token, new { status = 1 });

        async Task<string[]> CodesAsync(string query)
        {
            var page = await (await SendAsync(HttpMethod.Get, "/api/customers/?" + query, token)).Content.ReadFromJsonAsync<JsonElement>();
            return page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("code").GetString()!).ToArray();
        }

        Assert.Equal(new[] { "F-1", "F-3" }, await CodesAsync("q=deniz"));
        Assert.Equal(new[] { "F-1" }, await CodesAsync("q=11111"));
        Assert.Equal(new[] { "F-2" }, await CodesAsync("q=f-2"));
        Assert.Equal(new[] { "F-2", "F-3" }, await CodesAsync("type=1"));
        Assert.Equal(new[] { "F-1", "F-2" }, await CodesAsync("status=0"));
        Assert.Equal(new[] { "F-1", "F-2", "F-3" }, await CodesAsync(""));
    }

    [Fact]
    public async Task CardDetails_RoundTrip_AndLookupReturnsThem()
    {
        var token = await RegisterAsync();
        var cityId = await PostgresFixture.ScalarAsync<Guid>(_fixture.AppAdminConnection,
            """SELECT "Id" FROM system.cities ORDER BY "Name" LIMIT 1""");
        var body = new Dictionary<string, object?>(Minimal("LK-1"))
        {
            ["customerName"] = "Lookup Firma",
            ["taxNumber"] = "9876543210",
            ["taxOffice"] = "Kadıköy",
            ["taxOfficeCode"] = "034252",
            ["cityId"] = cityId,
            ["addressLine"] = "Merkez",
            ["neighborhood"] = "Moda Mah.",
            ["street"] = "Bahariye Cad.",
            ["buildingNumber"] = "12",
            ["doorNumber"] = "3",
            ["postalCode"] = "34710",
            ["salesDueDays"] = 30,
            ["purchaseDueDays"] = 45,
            ["categoryId1"] = Guid.NewGuid(),
            ["eInvoiceAliases"] = new object[]
            {
                new { alias = "urn:mail:defaultpk@lookup.com", documentKind = 1, isDefault = true },
                new { alias = "urn:mail:irsaliyepk@lookup.com", documentKind = 2, isDefault = false },
            },
            ["branches"] = new[] { new { name = "Depo", cityId, postalCode = "34000", addressLine = "Depo adresi" } },
            ["notes"] = new[] { new { date = DateTime.UtcNow, note = "İlk not" } },
        };
        var created = await CreateAsync(token, body);
        await CreateAsync(token, new Dictionary<string, object?>(Minimal("LK-2")) { ["customerName"] = "Lookup Pasif" });
        var passive = (await CreateAsync(token, new Dictionary<string, object?>(Minimal("LK-3")) { ["customerName"] = "Lookup Kapalı" }))
            .GetProperty("id").GetString();
        await SendAsync(HttpMethod.Patch, $"/api/customers/{passive}/status", token, new { status = 1 });

        var loaded = await GetAsync(token, created.GetProperty("id").GetString()!);
        Assert.Equal("034252", loaded.GetProperty("taxInfo").GetProperty("taxOfficeCode").GetString());
        Assert.Equal("34710", loaded.GetProperty("address").GetProperty("postalCode").GetString());
        Assert.Equal(30, loaded.GetProperty("salesDueDays").GetInt32());
        Assert.Equal(2, loaded.GetProperty("eInvoiceAliases").GetArrayLength());
        var note = loaded.GetProperty("notes")[0];
        Assert.EndsWith("@test.local", note.GetProperty("createdBy").GetString());
        Assert.NotEqual(JsonValueKind.Null, note.GetProperty("createdAt").ValueKind);

        var found = await (await SendAsync(HttpMethod.Get, "/api/customers/lookup?q=lookup", token)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(new[] { "LK-1", "LK-2" }, found.EnumerateArray().Select(c => c.GetProperty("code").GetString()).Order().ToArray());

        var match = found.EnumerateArray().Single(c => c.GetProperty("code").GetString() == "LK-1");
        Assert.Equal("Lookup Firma", match.GetProperty("name").GetString());
        Assert.Equal("034252", match.GetProperty("taxOfficeCode").GetString());
        Assert.Equal("Bahariye Cad.", match.GetProperty("street").GetString());
        Assert.False(string.IsNullOrEmpty(match.GetProperty("cityName").GetString()));
        Assert.Equal("Türkiye", match.GetProperty("country").GetString());
        Assert.Equal(45, match.GetProperty("purchaseDueDays").GetInt32());
        Assert.Equal("urn:mail:defaultpk@lookup.com", match.GetProperty("aliases")[0].GetProperty("alias").GetString());
        var branch = match.GetProperty("branches")[0];
        Assert.Equal("Depo", branch.GetProperty("name").GetString());
        Assert.Equal("34000", branch.GetProperty("postalCode").GetString());
        Assert.Equal(match.GetProperty("cityName").GetString(), branch.GetProperty("cityName").GetString());

        var byId = await (await SendAsync(HttpMethod.Get, $"/api/customers/lookup?id={passive}", token)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("LK-3", byId[0].GetProperty("code").GetString());
    }

    [Theory]
    [InlineData("postalCode", "3400")]
    [InlineData("salesDueDays", 400)]
    public async Task Create_WithInvalidCardDetail_ReturnsBadRequest(string field, object value)
    {
        var token = await RegisterAsync();
        var response = await SendAsync(HttpMethod.Post, "/api/customers/", token, new Dictionary<string, object?>(Minimal("BAD-1")) { [field] = value });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Aliases_WithTwoDefaultsForOneKind_AreRejected()
    {
        var token = await RegisterAsync();
        var response = await SendAsync(HttpMethod.Post, "/api/customers/", token, new Dictionary<string, object?>(Minimal("PK-1"))
        {
            ["eInvoiceAliases"] = new object[]
            {
                new { alias = "urn:mail:a@firma.com", documentKind = 1, isDefault = true },
                new { alias = "urn:mail:b@firma.com", documentKind = 1, isDefault = true },
            },
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Endpoints_RequirePermissions()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, "/api/customers/", null)).StatusCode);

        var (token, tenantId, userToken) = await RegisterWithDetailsAsync();
        await PostgresFixture.ExecuteAsync(_fixture.MasterAdminConnection, $"""
            DELETE FROM master.role_permissions
            WHERE "PermissionCode" = 'customer.update'
              AND "RoleId" IN (SELECT "RoleId" FROM master.user_roles WHERE "TenantId" = '{tenantId}')
            """);
        var id = (await CreateAsync(token, Minimal("PERM-1"))).GetProperty("id").GetString();
        var limited = await ExchangeAsync(userToken, tenantId);

        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Put, $"/api/customers/{id}", limited, Minimal("X"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, $"/api/customers/{id}", limited)).StatusCode);
    }

    [Fact]
    public async Task NewPermissions_ReachExistingTenantAdmins_WithoutRestoringRemovedOnes()
    {
        var (_, tenantId, _) = await RegisterWithDetailsAsync();
        var role = $"""(SELECT "Id" FROM master.roles WHERE "TenantId" = '{tenantId}')""";
        await PostgresFixture.ExecuteAsync(_fixture.MasterAdminConnection, $"""
            DELETE FROM master.role_permissions WHERE "RoleId" = {role} AND "PermissionCode" = 'product.delete';
            DELETE FROM master.permissions WHERE "Code" = 'user.invite';
            """);

        var options = new DbContextOptionsBuilder<IdentityDbContext>().UseNpgsql(_fixture.MasterAdminConnection).Options;
        await using (var db = new IdentityDbContext(options))
        {
            PermissionSeeder.Seed(db);
        }

        Assert.Equal(1L, await PostgresFixture.ScalarAsync<long>(_fixture.MasterAdminConnection,
            $"""SELECT count(*) FROM master.role_permissions WHERE "RoleId" = {role} AND "PermissionCode" = 'user.invite'"""));
        Assert.Equal(0L, await PostgresFixture.ScalarAsync<long>(_fixture.MasterAdminConnection,
            $"""SELECT count(*) FROM master.role_permissions WHERE "RoleId" = {role} AND "PermissionCode" = 'product.delete'"""));
    }

    private static Dictionary<string, object?> Minimal(string code) => new()
    {
        ["code"] = code,
        ["customerName"] = "Musteri",
        ["type"] = 0,
        ["partyType"] = 2
    };

    private static Dictionary<string, object?> FullCustomer(string code) => new(Minimal(code))
    {
        ["taxNumber"] = "1234567890",
        ["taxOffice"] = "Kadikoy",
        ["email"] = "info@test.local",
        ["phone"] = "02120000000",
        ["cityId"] = Guid.NewGuid(),
        ["addressLine"] = "Merkez",
        ["bankAccounts"] = new[] { new { iban = ValidIban, bankName = "Banka", currencyType = 1, sortOrder = 1 } },
        ["branches"] = new[] { new { name = "Sube", email = "sube@test.local", cityId = Guid.NewGuid() } },
        ["contacts"] = new[] { new { name = "Ayse", surname = "Yilmaz", title = "Muhasebe" } },
        ["numbers"] = new[] { new { numberType = 2, description = "0123" } },
        ["notes"] = new[] { new { date = DateTime.UtcNow, note = "Not" } }
    };

    private async Task<string> NextCodeAsync(string token)
    {
        var body = await (await SendAsync(HttpMethod.Get, "/api/customers/next-code", token)).Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("code").GetString()!;
    }

    private async Task<JsonElement> CreateAsync(string token, object body)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/customers/", token, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<JsonElement> GetAsync(string token, string id)
    {
        var response = await SendAsync(HttpMethod.Get, $"/api/customers/{id}", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<string> RegisterAsync() => (await RegisterWithDetailsAsync()).Token;

    private async Task<(string Token, string TenantId, string UserToken)> RegisterWithDetailsAsync()
    {
        var email = "u" + Guid.NewGuid().ToString("N") + "@test.local";
        var register = await _client.PostAsJsonAsync("/api/identity/register",
            new { email, password = "Test-Pass-1", tenantName = "Firma", subdomain = "s" + Guid.NewGuid().ToString("N") });
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var login = default(JsonElement);
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            var response = await _client.PostAsJsonAsync("/api/identity/login", new { email, password = "Test-Pass-1" });
            login = await response.Content.ReadFromJsonAsync<JsonElement>();
            return login.GetProperty("tenantMemberships").GetArrayLength() > 0;
        }, "tenant membership");

        var userToken = login.GetProperty("userToken").GetString()!;
        var tenantId = login.GetProperty("tenantMemberships")[0].GetProperty("tenantId").GetString()!;
        return (await ExchangeAsync(userToken, tenantId), tenantId, userToken);
    }

    private async Task<string> ExchangeAsync(string userToken, string tenantId)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/identity/token", userToken, new { tenantId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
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
