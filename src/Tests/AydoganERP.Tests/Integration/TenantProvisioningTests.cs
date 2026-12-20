using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Inbox;
using BuildingBlocks.Infrastructure.Outbox;
using Microsoft.Extensions.Hosting;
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

        // The outbox message's Id is preserved as the MassTransit MessageId and recorded per consumer in the inbox.
        var outboxId = await ScalarAsync<Guid>($"""
            SELECT "Id" FROM master.outbox_messages WHERE "Payload"->>'TenantId' = '{tenantId}'
            """);
        Assert.Equal(1L, await ScalarAsync<long>($"""
            SELECT count(*) FROM master.inbox_messages
            WHERE "MessageId" = '{outboxId}' AND "Consumer" = 'TenantCreatedConsumer'
            """));
        Assert.Equal(1L, await ScalarAsync<long>($"""
            SELECT count(*) FROM master.inbox_messages
            WHERE "MessageId" = '{outboxId}' AND "Consumer" = 'TenantStorageProvisioningConsumer'
            """));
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

    [Fact]
    public async Task ScheduleDeleteAsync_RoutesThroughOutboxAndInbox_AndDeletesObject()
    {
        var tenantId = Guid.Parse(await CreateTenantAsync(Unique()));
        var companyId = await ScalarAsync<Guid>($"""SELECT "Id" FROM master.companies WHERE "TenantId" = '{tenantId}' LIMIT 1""");

        string objectKey;
        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            tenantContext.SetTenant(tenantId);
            tenantContext.SetCompany(companyId);

            var storage = scope.ServiceProvider.GetRequiredService<IFileStorageService>();
            await using var content = new MemoryStream(Encoding.UTF8.GetBytes("outbox-delete-test"));
            var uploaded = await storage.UploadAsync(new FileUploadRequest(
                StorageArea.Products,
                content,
                "outbox-test.txt",
                "text/plain",
                content.Length));
            objectKey = uploaded.ObjectKey;

            Assert.True(await storage.ExistsAsync(objectKey));
            await storage.ScheduleDeleteAsync(objectKey);
        }

        await PostgresFixture.WaitUntilAsync(
            async () => await ScalarAsync<long>($"""
                SELECT count(*) FROM master.outbox_messages
                WHERE "Payload"->>'ObjectKey' = '{objectKey}' AND "ProcessedOn" IS NOT NULL
                """) == 1,
            "file deletion outbox processed");

        var outboxId = await ScalarAsync<Guid>($"""
            SELECT "Id" FROM master.outbox_messages WHERE "Payload"->>'ObjectKey' = '{objectKey}'
            """);

        await PostgresFixture.WaitUntilAsync(
            async () => await ScalarAsync<long>($"""
                SELECT count(*) FROM master.inbox_messages
                WHERE "MessageId" = '{outboxId}' AND "Consumer" = 'FileDeletionConsumer'
                """) == 1,
            "file deletion inbox recorded");

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            tenantContext.SetTenant(tenantId);
            tenantContext.SetCompany(companyId);
            var storage = scope.ServiceProvider.GetRequiredService<IFileStorageService>();
            Assert.False(await storage.ExistsAsync(objectKey));
        }
    }

    [Fact]
    public async Task RetentionCleanup_PurgesExpiredProcessedRows_AndPreservesRecentAndFailedRows()
    {
        var oldProcessedId = Guid.NewGuid();
        var recentProcessedId = Guid.NewGuid();
        var oldFailedId = Guid.NewGuid();
        var oldInboxId = Guid.NewGuid();
        var recentInboxId = Guid.NewGuid();

        await PostgresFixture.ExecuteAsync(_fixture.MasterAdminConnection, $"""
            INSERT INTO master.outbox_messages ("Id", "EventType", "Payload", "OccurredOn", "ProcessedOn", "FailedOn", "RetryCount")
            VALUES
                ('{oldProcessedId}', 'Test.Old', '{"{}"}', now() - interval '35 days', now() - interval '31 days', NULL, 0),
                ('{recentProcessedId}', 'Test.Recent', '{"{}"}', now() - interval '6 days', now() - interval '5 days', NULL, 0),
                ('{oldFailedId}', 'Test.Failed', '{"{}"}', now() - interval '65 days', NULL, now() - interval '60 days', 5);
            INSERT INTO master.inbox_messages ("MessageId", "Consumer", "ProcessedOn")
            VALUES
                ('{oldInboxId}', 'RetentionTestConsumer', now() - interval '31 days'),
                ('{recentInboxId}', 'RetentionTestConsumer', now() - interval '5 days');
            """);

        var hostedServices = _fixture.Factory.Services.GetServices<IHostedService>().ToList();
        var outboxCleanup = hostedServices.OfType<OutboxCleanupService<TenantManagement.Infrastructure.Data.MasterDbContext>>().Single();
        var inboxCleanup = hostedServices.OfType<InboxCleanupService<TenantManagement.Infrastructure.Data.MasterDbContext>>().Single();

        await outboxCleanup.CleanupOnceAsync(DateTime.UtcNow);
        await inboxCleanup.CleanupOnceAsync(DateTime.UtcNow);

        Assert.Equal(0L, await ScalarAsync<long>($"""SELECT count(*) FROM master.outbox_messages WHERE "Id" = '{oldProcessedId}'"""));
        Assert.Equal(1L, await ScalarAsync<long>($"""SELECT count(*) FROM master.outbox_messages WHERE "Id" = '{recentProcessedId}'"""));
        Assert.Equal(1L, await ScalarAsync<long>($"""SELECT count(*) FROM master.outbox_messages WHERE "Id" = '{oldFailedId}'"""));

        Assert.Equal(0L, await ScalarAsync<long>($"""SELECT count(*) FROM master.inbox_messages WHERE "MessageId" = '{oldInboxId}'"""));
        Assert.Equal(1L, await ScalarAsync<long>($"""SELECT count(*) FROM master.inbox_messages WHERE "MessageId" = '{recentInboxId}'"""));
    }

    [Fact]
    public async Task OutboxLease_SkipsActiveLocks_AndReclaimsExpiredLocks()
    {
        var activeLockId = Guid.NewGuid();
        var expiredLockId = Guid.NewGuid();
        var payload = System.Text.Json.JsonSerializer.Serialize(
            new BuildingBlocks.Application.Common.Storage.FileDeletionRequestedEvent("tenants/00000000-0000-0000-0000-000000000001/users/missing.txt"));
        var eventType = typeof(BuildingBlocks.Application.Common.Storage.FileDeletionRequestedEvent).AssemblyQualifiedName!;

        await PostgresFixture.ExecuteAsync(_fixture.MasterAdminConnection, $"""
            INSERT INTO master.outbox_messages ("Id", "EventType", "Payload", "OccurredOn", "LockedUntil", "RetryCount")
            VALUES
                ('{activeLockId}', '{eventType}', '{payload}', now() - interval '5 minutes', now() + interval '10 minutes', 0),
                ('{expiredLockId}', '{eventType}', '{payload}', now() - interval '5 minutes', now() - interval '1 minute', 0);
            """);

        await PostgresFixture.WaitUntilAsync(
            async () => await ScalarAsync<long>($"""
                SELECT count(*) FROM master.outbox_messages
                WHERE "Id" = '{expiredLockId}' AND "ProcessedOn" IS NOT NULL AND "LockedUntil" IS NULL
                """) == 1,
            "expired lease reclaimed");

        // The message with an active future lease must remain untouched.
        Assert.Equal(1L, await ScalarAsync<long>($"""
            SELECT count(*) FROM master.outbox_messages
            WHERE "Id" = '{activeLockId}' AND "ProcessedOn" IS NULL AND "LockedUntil" > now()
            """));
    }

    [Fact]
    public async Task DeadLetterAdminEndpoints_ListSummary_AndRequeueFailedMessage()
    {
        // Unauthenticated requests are rejected.
        var unauth = await _client.GetAsync("/api/admin/outbox/dead-letters");
        Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);

        // Insert a dead-lettered valid message (e.g., failed after max attempts) so requeuing succeeds on retry.
        var deadLetterId = Guid.NewGuid();
        var payload = System.Text.Json.JsonSerializer.Serialize(
            new BuildingBlocks.Application.Common.Storage.FileDeletionRequestedEvent("tenants/00000000-0000-0000-0000-000000000001/users/requeue-test.txt"));
        var eventType = typeof(BuildingBlocks.Application.Common.Storage.FileDeletionRequestedEvent).AssemblyQualifiedName!;

        await PostgresFixture.ExecuteAsync(_fixture.MasterAdminConnection, $"""
            INSERT INTO master.outbox_messages ("Id", "EventType", "Payload", "OccurredOn", "FailedOn", "RetryCount", "Error")
            VALUES ('{deadLetterId}', '{eventType}', '{payload}', now() - interval '10 minutes', now() - interval '5 minutes', 5, 'Simulated failure')
            """);

        var login = await _client.PostAsJsonAsync("/api/identity/login",
            new { email = PostgresFixture.SuperAdminEmail, password = PostgresFixture.SuperAdminPassword });
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("userToken").GetString()!;

        using var summaryReq = new HttpRequestMessage(HttpMethod.Get, "/api/admin/outbox/summary");
        summaryReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var summaryRes = await _client.SendAsync(summaryReq);
        Assert.Equal(HttpStatusCode.OK, summaryRes.StatusCode);
        var summaryJson = await summaryRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(summaryJson.GetProperty("totalFailed").GetInt64() >= 1);

        using var listReq = new HttpRequestMessage(HttpMethod.Get, "/api/admin/outbox/dead-letters?source=master");
        listReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var listRes = await _client.SendAsync(listReq);
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
        var items = (await listRes.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
        Assert.Contains(items, item => item.GetProperty("id").GetGuid() == deadLetterId);

        using var requeueReq = new HttpRequestMessage(HttpMethod.Post, $"/api/admin/outbox/dead-letters/master/{deadLetterId}/requeue");
        requeueReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var requeueRes = await _client.SendAsync(requeueReq);
        Assert.Equal(HttpStatusCode.OK, requeueRes.StatusCode);

        // Once requeued, OutboxProcessor picks it up and marks it processed.
        await PostgresFixture.WaitUntilAsync(
            async () => await ScalarAsync<long>($"""
                SELECT count(*) FROM master.outbox_messages
                WHERE "Id" = '{deadLetterId}' AND "ProcessedOn" IS NOT NULL AND "FailedOn" IS NULL
                """) == 1,
            "requeued dead-letter processed");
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
