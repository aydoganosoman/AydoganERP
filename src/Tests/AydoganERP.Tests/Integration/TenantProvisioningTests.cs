using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using TenantManagement.Contracts;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class TenantProvisioningTests
{
    private readonly PostgresFixture _fixture;
    private readonly HttpClient _client;

    public TenantProvisioningTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task CreateTenant_StoresEvent_AndProvisionsAdminRole()
    {
        var tenantId = await CreateTenantAsync(Unique());

        await WaitForAdminRoleAsync(tenantId);
        await PostgresFixture.WaitUntilAsync(
            async () => await ScalarAsync<long>($"""
                SELECT count(*) FROM master.outbox_messages
                WHERE "Payload"->>'TenantId' = '{tenantId}' AND "ProcessedOn" IS NOT NULL
                """) == 1,
            "event delivery");

        var permissions = await ScalarAsync<long>($"""
            SELECT count(*) FROM master.role_permissions rp
            JOIN master.roles r ON r."Id" = rp."RoleId"
            WHERE r."TenantId" = '{tenantId}'
            """);
        Assert.True(permissions > 0);
        Assert.Equal(1L, await ScalarAsync<long>($"""
            SELECT count(*) FROM master.outbox_messages
            WHERE "Payload"->>'TenantId' = '{tenantId}' AND "ProcessedOn" IS NOT NULL
            """));
    }

    [Fact]
    public async Task CreateTenant_WithTakenSubdomain_ReturnsConflict_AndStoresNoEvent()
    {
        var subdomain = Unique();
        await CreateTenantAsync(subdomain);

        var response = await PostTenantAsync(subdomain);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(1L, await ScalarAsync<long>(
            $"""SELECT count(*) FROM master.outbox_messages WHERE "Payload"->>'Subdomain' = '{subdomain}'"""));
    }

    [Fact]
    public async Task Register_WithTakenSubdomain_DoesNotCreateUser()
    {
        var subdomain = Unique();
        await CreateTenantAsync(subdomain);
        var email = Unique() + "@test.local";

        var response = await _client.PostAsJsonAsync("/api/identity/register",
            new { email, password = "Test-Pass-1", tenantName = "Firma", subdomain });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0L, await ScalarAsync<long>($"""SELECT count(*) FROM master.users WHERE "Email" = '{email}'"""));
    }

    [Fact]
    public async Task Register_WhenTenantInsertFails_RollsBackUser()
    {
        // The subdomain pre-check passes; only the database constraint catches the taken domain.
        var customDomain = Unique() + ".example.test";
        var first = await _client.PostAsJsonAsync("/api/identity/register", new
        {
            email = Unique() + "@test.local", password = "Test-Pass-1", tenantName = "Firma", subdomain = Unique(), customDomain
        });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var email = Unique() + "@test.local";

        var second = await _client.PostAsJsonAsync("/api/identity/register", new
        {
            email, password = "Test-Pass-1", tenantName = "Firma", subdomain = Unique(), customDomain
        });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(0L, await ScalarAsync<long>($"""SELECT count(*) FROM master.users WHERE "Email" = '{email}'"""));
    }

    [Fact]
    public async Task SharedTransactionRollback_RemovesTenantAndEvent()
    {
        var subdomain = Unique();
        using var scope = _fixture.Factory.Services.CreateScope();
        var identityDb = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var tenants = scope.ServiceProvider.GetRequiredService<ITenantProvisioningService>();

        await using (var transaction = await identityDb.Database.BeginTransactionAsync())
        {
            var tenantId = await tenants.CreateTenantAsync(
                new NewTenant("Firma", subdomain, null, "Basic", null), transaction.GetDbTransaction());
            Assert.NotNull(tenantId);

            await transaction.RollbackAsync();
        }

        Assert.Equal(0L, await ScalarAsync<long>($"""SELECT count(*) FROM master.tenants WHERE "Subdomain" = '{subdomain}'"""));
        Assert.Equal(0L, await ScalarAsync<long>($"""SELECT count(*) FROM master.outbox_messages WHERE "Payload"->>'Subdomain' = '{subdomain}'"""));
    }

    [Fact]
    public async Task Register_CommitsUserTenantAndEventTogether()
    {
        var email = Unique() + "@test.local";
        var subdomain = Unique();

        var response = await _client.PostAsJsonAsync("/api/identity/register",
            new { email, password = "Test-Pass-1", tenantName = "Firma", subdomain });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1L, await ScalarAsync<long>($"""SELECT count(*) FROM master.users WHERE "Email" = '{email}'"""));
        Assert.Equal(1L, await ScalarAsync<long>($"""SELECT count(*) FROM master.tenants WHERE "Subdomain" = '{subdomain}'"""));
        Assert.Equal(1L, await ScalarAsync<long>($"""SELECT count(*) FROM master.outbox_messages WHERE "Payload"->>'Subdomain' = '{subdomain}'"""));
    }

    [Fact]
    public async Task RedeliveredEvent_DoesNotDuplicateProvisioning()
    {
        var email = Unique() + "@test.local";
        var register = await _client.PostAsJsonAsync("/api/identity/register",
            new { email, password = "Test-Pass-1", tenantName = "Firma", subdomain = Unique() });
        var tenantId = (await register.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("tenantId").GetString();
        await WaitForAdminRoleAsync(tenantId!);
        await PostgresFixture.WaitUntilAsync(
            async () => await ScalarAsync<long>($"""SELECT count(*) FROM master.user_roles WHERE "TenantId" = '{tenantId}'""") == 1,
            "owner role");

        await PostgresFixture.ExecuteAsync(_fixture.MasterAdminConnection,
            $"""UPDATE master.outbox_messages SET "ProcessedOn" = NULL WHERE "Payload"->>'TenantId' = '{tenantId}'""");
        await PostgresFixture.WaitUntilAsync(
            async () => await ScalarAsync<long>($"""
                SELECT count(*) FROM master.outbox_messages
                WHERE "Payload"->>'TenantId' = '{tenantId}' AND "ProcessedOn" IS NOT NULL
                """) == 1,
            "redelivery");
        await Task.Delay(500);

        foreach (var table in new[] { "roles", "tenant_users", "user_roles" })
        {
            Assert.Equal(1L, await ScalarAsync<long>($"""SELECT count(*) FROM master.{table} WHERE "TenantId" = '{tenantId}'"""));
        }
    }

    [Fact]
    public async Task PoisonMessage_IsDeadLettered_AndDoesNotBlockQueue()
    {
        var poisonId = Guid.NewGuid();
        await PostgresFixture.ExecuteAsync(_fixture.MasterAdminConnection, $"""
            INSERT INTO master.outbox_messages ("Id", "EventType", "Payload", "OccurredOn", "RetryCount")
            VALUES ('{poisonId}', 'Missing.Type, Missing.Assembly', '{"{}"}', now() - interval '1 hour', 0)
            """);

        await PostgresFixture.WaitUntilAsync(
            async () => await ScalarAsync<long>(
                $"""SELECT count(*) FROM master.outbox_messages WHERE "Id" = '{poisonId}' AND "FailedOn" IS NOT NULL AND "RetryCount" = 5""") == 1,
            "dead letter");

        await WaitForAdminRoleAsync(await CreateTenantAsync(Unique()));
    }

    private static string Unique() => "t" + Guid.NewGuid().ToString("N");

    private Task<T> ScalarAsync<T>(string sql) => PostgresFixture.ScalarAsync<T>(_fixture.MasterAdminConnection, sql);

    private Task WaitForAdminRoleAsync(string tenantId) => PostgresFixture.WaitUntilAsync(
        async () => await ScalarAsync<long>(
            $"""SELECT count(*) FROM master.roles WHERE "TenantId" = '{tenantId}' AND "Name" = 'TenantAdmin'""") == 1,
        "TenantAdmin role");

    private async Task<string> CreateTenantAsync(string subdomain)
    {
        var response = await PostTenantAsync(subdomain);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    private async Task<HttpResponseMessage> PostTenantAsync(string subdomain)
    {
        var login = await _client.PostAsJsonAsync("/api/identity/login",
            new { email = PostgresFixture.SuperAdminEmail, password = PostgresFixture.SuperAdminPassword });
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("userToken").GetString();

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/tenants")
        {
            Content = JsonContent.Create(new { name = "Firma", subdomain, customDomain = (string?)null, plan = "Standard", adminEmail = "admin-" + subdomain + "@test.local" })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }
}
