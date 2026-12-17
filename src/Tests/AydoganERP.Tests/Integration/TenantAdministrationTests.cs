using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AydoganERP.Tests.Integration;

/// <summary>The global SuperAdmin's tenant administration, and the suspension it enforces.</summary>
[Collection(PostgresCollection.Name)]
public class TenantAdministrationTests
{
    private const string Password = "Test-Pass-1";

    private readonly HttpClient _client;

    public TenantAdministrationTests(PostgresFixture fixture)
    {
        _client = fixture.Factory.CreateClient();
    }

    [Theory]
    [InlineData("GET", "/api/tenants")]
    [InlineData("GET", "/api/tenants/plans")]
    [InlineData("GET", "/api/tenants/{id}")]
    [InlineData("POST", "/api/tenants/{id}/suspend")]
    [InlineData("POST", "/api/tenants/{id}/reactivate")]
    [InlineData("PUT", "/api/tenants/{id}/plan")]
    public async Task AdminEndpoints_RefuseTenantAdmin_AndAnonymous(string method, string path)
    {
        var account = await RegisterAsync();
        var url = path.Replace("{id}", account.TenantId);
        var body = method == "PUT" ? new { plan = "Enterprise" } : null;

        var anonymous = await SendAsync(new HttpMethod(method), url, body: body);
        var tenantAdmin = await SendAsync(new HttpMethod(method), url, account.TenantToken, body);
        var userToken = await SendAsync(new HttpMethod(method), url, account.UserToken, body);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, tenantAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, userToken.StatusCode);

        // The refused calls changed nothing.
        var detail = await GetTenantAsync(account.TenantId);
        Assert.True(detail.GetProperty("isActive").GetBoolean());
        Assert.Equal("Basic", detail.GetProperty("plan").GetString());
    }

    [Fact]
    public async Task List_SearchesAndCountsUsersAndCompanies()
    {
        var account = await RegisterAsync();

        var response = await SendAsync(HttpMethod.Get, $"/api/tenants?search={account.Subdomain.ToUpperInvariant()}&pageSize=5",
            await SuperAdminTokenAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
        var tenant = page.GetProperty("items")[0];
        Assert.Equal(account.TenantId, tenant.GetProperty("id").GetString());
        Assert.Equal(account.Subdomain, tenant.GetProperty("subdomain").GetString());
        Assert.Equal(1, tenant.GetProperty("userCount").GetInt32());
        Assert.Equal(1, tenant.GetProperty("companyCount").GetInt32());
        Assert.True(tenant.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task List_PagesAndFiltersByStatus()
    {
        var token = await SuperAdminTokenAsync();
        var marker = "pg" + Guid.NewGuid().ToString("N")[..8];
        for (var i = 0; i < 3; i++)
        {
            var created = await SendAsync(HttpMethod.Post, "/api/tenants", token,
                new { name = $"{marker} Firma {i}", subdomain = $"{marker}-{i}", customDomain = (string?)null, plan = "Standard" });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        var second = await (await SendAsync(HttpMethod.Get, $"/api/tenants?search={marker}&page=2&pageSize=2", token))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3, second.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, second.GetProperty("items").GetArrayLength());

        var suspended = await (await SendAsync(HttpMethod.Get, $"/api/tenants?search={marker}&isActive=false", token))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, suspended.GetProperty("totalCount").GetInt32());

        var invalid = await SendAsync(HttpMethod.Get, "/api/tenants?pageSize=1000", token);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task Detail_ListsUsersWithRolesAndCompanies()
    {
        var account = await RegisterAsync();

        var detail = await GetTenantAsync(account.TenantId);

        var user = Assert.Single(detail.GetProperty("users").EnumerateArray());
        Assert.Equal(account.Email, user.GetProperty("email").GetString());
        Assert.Equal("Active", user.GetProperty("status").GetString());
        Assert.Contains(user.GetProperty("roles").EnumerateArray(), r => r.GetProperty("roleName").GetString() == "TenantAdmin");
        var company = Assert.Single(detail.GetProperty("companies").EnumerateArray());
        Assert.True(company.GetProperty("isDefault").GetBoolean());
    }

    [Fact]
    public async Task Detail_OfUnknownTenant_IsNotFound()
    {
        var response = await SendAsync(HttpMethod.Get, $"/api/tenants/{Guid.NewGuid()}", await SuperAdminTokenAsync());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SuspendedTenant_RefusesNewAndExistingTokens_ButNotTheSuperAdmin()
    {
        var account = await RegisterAsync();
        var superAdmin = await SuperAdminTokenAsync();
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/products/", account.TenantToken)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent,
            (await SendAsync(HttpMethod.Post, $"/api/tenants/{account.TenantId}/suspend", superAdmin)).StatusCode);

        // The token issued before the suspension no longer works.
        var existing = await SendAsync(HttpMethod.Get, "/api/products/", account.TenantToken);
        Assert.Equal(HttpStatusCode.Forbidden, existing.StatusCode);
        Assert.Equal("tenant_suspended", (await existing.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        // Nor can the user get a new one; the login shows the tenant as suspended.
        var exchange = await SendAsync(HttpMethod.Post, "/api/identity/token", account.UserToken, new { tenantId = account.TenantId });
        Assert.Equal(HttpStatusCode.Forbidden, exchange.StatusCode);
        Assert.Equal("tenant_suspended", (await exchange.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        var login = await LoginAsync(account.Email, Password);
        Assert.False(login.GetProperty("tenantMemberships")[0].GetProperty("isActive").GetBoolean());

        // The SuperAdmin can still enter the tenant and work in it.
        var visit = await ExchangeTokenAsync(superAdmin, account.TenantId);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/products/", visit)).StatusCode);

        Assert.False((await GetTenantAsync(account.TenantId)).GetProperty("isActive").GetBoolean());

        // Reactivation reopens it, the old token included.
        Assert.Equal(HttpStatusCode.NoContent,
            (await SendAsync(HttpMethod.Post, $"/api/tenants/{account.TenantId}/reactivate", superAdmin)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/products/", account.TenantToken)).StatusCode);
        Assert.False(string.IsNullOrEmpty(await ExchangeTokenAsync(account.UserToken, account.TenantId)));
    }

    [Fact]
    public async Task SuspendingUnknownTenant_IsNotFound()
    {
        var response = await SendAsync(HttpMethod.Post, $"/api/tenants/{Guid.NewGuid()}/suspend", await SuperAdminTokenAsync());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ChangePlan_AcceptsKnownPlansOnly()
    {
        var account = await RegisterAsync();
        var superAdmin = await SuperAdminTokenAsync();

        var changed = await SendAsync(HttpMethod.Put, $"/api/tenants/{account.TenantId}/plan", superAdmin, new { plan = "Enterprise" });
        var unknown = await SendAsync(HttpMethod.Put, $"/api/tenants/{account.TenantId}/plan", superAdmin, new { plan = "Gold" });

        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal("Enterprise", (await GetTenantAsync(account.TenantId)).GetProperty("plan").GetString());
    }

    [Theory]
    [InlineData("Firma", "ok-sub", "Gold")]
    [InlineData("", "ok-sub", "Basic")]
    [InlineData("Firma", "-bad", "Basic")]
    [InlineData("Firma", "bad sub", "Basic")]
    public async Task CreateTenant_RejectsInvalidInput(string name, string subdomain, string plan)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/tenants", await SuperAdminTokenAsync(),
            new { name, subdomain = subdomain + Guid.NewGuid().ToString("N")[..6], customDomain = (string?)null, plan });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Plans_ListsTheKnownPlans()
    {
        var plans = await (await SendAsync(HttpMethod.Get, "/api/tenants/plans", await SuperAdminTokenAsync()))
            .Content.ReadFromJsonAsync<string[]>() ?? [];

        Assert.Equal(["Basic", "Standard", "Enterprise"], plans);
    }

    private async Task<JsonElement> GetTenantAsync(string tenantId)
    {
        var response = await SendAsync(HttpMethod.Get, $"/api/tenants/{tenantId}", await SuperAdminTokenAsync());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<string> SuperAdminTokenAsync() =>
        (await LoginAsync(PostgresFixture.SuperAdminEmail, PostgresFixture.SuperAdminPassword)).GetProperty("userToken").GetString()!;

    private async Task<Account> RegisterAsync()
    {
        var email = "u" + Guid.NewGuid().ToString("N") + "@test.local";
        var subdomain = "s" + Guid.NewGuid().ToString("N");

        var register = await SendAsync(HttpMethod.Post, "/api/identity/register", body: new
        {
            email, password = Password, tenantName = "Firma", subdomain
        });
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        // Membership and the TenantAdmin role are provisioned asynchronously through the outbox.
        var login = default(JsonElement);
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            login = await LoginAsync(email, Password);
            return login.GetProperty("tenantMemberships").GetArrayLength() > 0;
        }, "tenant membership");

        var userToken = login.GetProperty("userToken").GetString()!;
        var tenantId = login.GetProperty("tenantMemberships")[0].GetProperty("tenantId").GetString()!;
        return new Account(email, subdomain, userToken, tenantId, await ExchangeTokenAsync(userToken, tenantId));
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
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? token = null, object? body = null)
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

    private sealed record Account(string Email, string Subdomain, string UserToken, string TenantId, string TenantToken);
}
