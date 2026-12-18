using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class CompanyTests
{
    private readonly PostgresFixture _fixture;
    private readonly HttpClient _client;

    public CompanyTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task NewTenant_GetsDefaultCompany_InToken()
    {
        var account = await RegisterAsync();

        var companies = await ListCompaniesAsync(account.Token);

        var company = Assert.Single(companies);
        Assert.True(company.GetProperty("isDefault").GetBoolean());
        Assert.Equal(company.GetProperty("id").GetString(), CompanyClaim(account.Token));
    }

    [Fact]
    public async Task TokenExchange_SelectsRequestedCompany_AndListsAlternatives()
    {
        var account = await RegisterAsync();
        var second = await CreateCompanyAsync(account.Token, "Ikinci");

        var exchange = await ExchangeAsync(account, second);

        Assert.Equal(second, exchange.GetProperty("companyId").GetString());
        Assert.Equal(2, exchange.GetProperty("companies").GetArrayLength());
        Assert.Equal(second, CompanyClaim(exchange.GetProperty("accessToken").GetString()!));
    }

    [Fact]
    public async Task Customers_AreIsolatedBetweenCompaniesOfSameTenant()
    {
        var account = await RegisterAsync();
        var secondToken = (await ExchangeAsync(account, await CreateCompanyAsync(account.Token, "Ikinci"))).GetProperty("accessToken").GetString()!;
        var created = await SendAsync(HttpMethod.Post, "/api/customers/", account.Token, Customer("ORTAK-1"));
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, $"/api/customers/{id}", secondToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Put, $"/api/customers/{id}", secondToken, Customer("X"))).StatusCode);

        var list = await (await SendAsync(HttpMethod.Get, "/api/customers/", secondToken)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, list.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Codes_AreUniquePerCompany()
    {
        var account = await RegisterAsync();
        var secondToken = (await ExchangeAsync(account, await CreateCompanyAsync(account.Token, "Ikinci"))).GetProperty("accessToken").GetString()!;

        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/customers/", account.Token, Customer("AYNI"))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/customers/", secondToken, Customer("AYNI"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(HttpMethod.Post, "/api/customers/", secondToken, Customer("AYNI"))).StatusCode);
    }

    [Fact]
    public async Task Products_AreIsolatedBetweenCompaniesOfSameTenant()
    {
        var account = await RegisterAsync();
        var secondToken = (await ExchangeAsync(account, await CreateCompanyAsync(account.Token, "Ikinci"))).GetProperty("accessToken").GetString()!;
        var product = new { name = "Urun", sku = "AYNI-SKU", salesPrice = 1, stockQuantity = 1 };

        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/products/", account.Token, product)).StatusCode);

        var list = await (await SendAsync(HttpMethod.Get, "/api/products/", secondToken)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, list.GetProperty("items").GetArrayLength());
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/products/", secondToken, product)).StatusCode);
    }

    [Fact]
    public async Task TokenExchange_ForAnotherTenantsCompany_IsForbidden()
    {
        var account = await RegisterAsync();
        var victim = await RegisterAsync();
        var victimCompany = (await ListCompaniesAsync(victim.Token))[0].GetProperty("id").GetString();

        var response = await SendAsync(HttpMethod.Post, "/api/identity/token", account.UserToken,
            new { tenantId = account.TenantId, companyId = victimCompany });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CompanyHeader_CannotOverrideTokenCompany()
    {
        var account = await RegisterAsync();
        var second = await CreateCompanyAsync(account.Token, "Ikinci");
        var secondToken = (await ExchangeAsync(account, second)).GetProperty("accessToken").GetString()!;
        await SendAsync(HttpMethod.Post, "/api/customers/", secondToken, Customer("GIZLI"));

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/customers/");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", account.Token);
        request.Headers.Add("X-Company-Id", second);
        var list = await (await _client.SendAsync(request)).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(0, list.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task SuspendedCompany_CannotBeSelected_UntilReactivated()
    {
        var account = await RegisterAsync();
        var second = await CreateCompanyAsync(account.Token, "Ikinci");
        Assert.Equal(HttpStatusCode.NoContent, (await ChangeStatusAsync(account.Token, second, 1)).StatusCode);

        var blocked = await SendAsync(HttpMethod.Post, "/api/identity/token", account.UserToken, new { tenantId = account.TenantId, companyId = second });
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await ChangeStatusAsync(account.Token, second, 0)).StatusCode);
        Assert.Equal(second, (await ExchangeAsync(account, second)).GetProperty("companyId").GetString());
    }

    [Fact]
    public async Task DefaultCompany_CannotBeSuspended()
    {
        var account = await RegisterAsync();
        var id = (await ListCompaniesAsync(account.Token))[0].GetProperty("id").GetString()!;

        Assert.Equal(HttpStatusCode.BadRequest, (await ChangeStatusAsync(account.Token, id, 1)).StatusCode);
    }

    [Fact]
    public async Task Companies_AreInvisibleToOtherTenants()
    {
        var owner = await RegisterAsync();
        var other = await RegisterAsync();
        var id = await CreateCompanyAsync(owner.Token, "Gizli Sirket");

        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, $"/api/companies/{id}", other.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Put, $"/api/companies/{id}", other.Token, new { name = "Ele Gecirildi" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ChangeStatusAsync(other.Token, id, 1)).StatusCode);
        Assert.Single(await ListCompaniesAsync(other.Token));
    }

    [Fact]
    public async Task Update_StoresDetails()
    {
        var account = await RegisterAsync();
        var id = await CreateCompanyAsync(account.Token, "Eski Ad");

        var response = await SendAsync(HttpMethod.Put, $"/api/companies/{id}", account.Token, new
        {
            name = "Yeni Ad", taxNumber = "1234567890", taxOffice = "Kadikoy", currency = 1, capital = 1000.50, mersisNo = "0123"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var company = await (await SendAsync(HttpMethod.Get, $"/api/companies/{id}", account.Token)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Yeni Ad", company.GetProperty("name").GetString());
        Assert.Equal("1234567890", company.GetProperty("taxNumber").GetString());
        Assert.Equal(1000.50m, company.GetProperty("capital").GetDecimal());
    }

    [Fact]
    public async Task DuplicateName_InTenant_ReturnsConflict()
    {
        var account = await RegisterAsync();
        await CreateCompanyAsync(account.Token, "Ayni Ad");

        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(HttpMethod.Post, "/api/companies/", account.Token, new { name = "Ayni Ad" })).StatusCode);
    }

    [Theory]
    [InlineData("")]
    public async Task Create_WithInvalidName_ReturnsBadRequest(string name)
    {
        var account = await RegisterAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, "/api/companies/", account.Token, new { name })).StatusCode);
    }

    [Fact]
    public async Task CompanyEndpoints_RequirePermission()
    {
        var account = await RegisterAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, "/api/companies/", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Get, "/api/companies/", account.UserToken)).StatusCode);
    }

    private static object Customer(string code) => new { code, customerName = "Musteri", type = 0, partyType = 2 };

    private static string? CompanyClaim(string token) =>
        new JwtSecurityTokenHandler().ReadJwtToken(token).Claims.FirstOrDefault(c => c.Type == "company_id")?.Value;

    private Task<HttpResponseMessage> ChangeStatusAsync(string token, string id, int status) =>
        SendAsync(new HttpMethod("PATCH"), $"/api/companies/{id}/status", token, new { status });

    private async Task<List<JsonElement>> ListCompaniesAsync(string token)
    {
        var response = await SendAsync(HttpMethod.Get, "/api/companies/", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
    }

    private async Task<string> CreateCompanyAsync(string token, string name)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/companies/", token, new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    private async Task<JsonElement> ExchangeAsync(Account account, string? companyId)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/identity/token", account.UserToken, new { tenantId = account.TenantId, companyId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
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
            var response = await _client.PostAsJsonAsync("/api/identity/login", new { email, password = "Test-Pass-1" });
            login = await response.Content.ReadFromJsonAsync<JsonElement>();
            return login.GetProperty("tenantMemberships").GetArrayLength() > 0;
        }, "tenant membership");

        var userToken = login.GetProperty("userToken").GetString()!;
        var tenantId = login.GetProperty("tenantMemberships")[0].GetProperty("tenantId").GetString()!;
        var account = new Account(userToken, tenantId, string.Empty);
        return account with { Token = (await ExchangeAsync(account, null)).GetProperty("accessToken").GetString()! };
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

    private sealed record Account(string UserToken, string TenantId, string Token);
}
