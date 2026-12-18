using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AydoganERP.Tests.Integration;

/// <summary>Registers tenants and members through the API for the dashboard and company defaults tests.</summary>
internal sealed class TestAccounts
{
    private readonly HttpClient _client;

    public TestAccounts(HttpClient client) => _client = client;

    public sealed record Account(string UserToken, string TenantId, string CompanyId, string Token);

    public async Task<Account> RegisterAsync()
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
        return new Account(
            userToken,
            tenantId,
            exchange.GetProperty("companyId").GetString()!,
            exchange.GetProperty("accessToken").GetString()!
        );
    }

    /// <summary>A second user of the account's tenant whose only role grants the given permissions.</summary>
    public async Task<string> MemberTokenAsync(Account account, params string[] permissions)
    {
        var role = await SendAsync(
            HttpMethod.Post,
            "/api/roles/",
            account.Token,
            new { name = "Rol " + Guid.NewGuid().ToString("N"), permissions }
        );
        var roleId = (await role.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        var email = "u" + Guid.NewGuid().ToString("N") + "@test.local";
        var invitation = await SendAsync(
            HttpMethod.Post,
            "/api/invitations/",
            account.Token,
            new { email, assignments = new[] { new { roleId, companyId = (string?)null } } }
        );
        var token = (await invitation.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        await _client.PostAsJsonAsync("/api/invitations/accept", new { token, password = "Test-Pass-1" });

        var login = await (
            await _client.PostAsJsonAsync("/api/identity/login", new { email, password = "Test-Pass-1" })
        ).Content.ReadFromJsonAsync<JsonElement>();
        var exchange = await SendAsync(
            HttpMethod.Post,
            "/api/identity/token",
            login.GetProperty("userToken").GetString(),
            new { tenantId = account.TenantId }
        );
        return (await exchange.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
    }

    public Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? token, object? body = null)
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

    public async Task<JsonElement> GetJsonAsync(string path, string token)
    {
        var response = await SendAsync(HttpMethod.Get, path, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
