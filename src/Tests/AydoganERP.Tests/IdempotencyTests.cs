using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using AydoganERP.WebAPI.Middleware;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Idempotency;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AydoganERP.Tests;

public class IdempotencyTests
{
    [Fact]
    public async Task FirstPost_ExecutesHandler_AndReplayReturnsCachedResponseWithoutReExecuting()
    {
        var store = new InMemoryIdempotencyStore();
        var calls = 0;

        await using var app = await CreateAppAsync(store, endpoints =>
        {
            endpoints.MapPost("/api/test/orders", async (HttpContext ctx) =>
            {
                var n = Interlocked.Increment(ref calls);
                using var reader = new StreamReader(ctx.Request.Body);
                var body = await reader.ReadToEndAsync();
                return Results.Created($"/api/test/orders/{n}", new { Call = n, Body = body });
            });
        });

        var client = app.GetTestClient();
        const string key = "550e8400-e29b-41d4-a716-446655440001";

        var first = await SendJsonAsync(client, HttpMethod.Post, "/api/test/orders", "{\"amount\":100}", key);
        var firstBody = await first.Content.ReadAsStringAsync();

        var second = await SendJsonAsync(client, HttpMethod.Post, "/api/test/orders", "{\"amount\":100}", key);
        var secondBody = await second.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.False(first.Headers.Contains(IdempotencyHeaders.Replayed));
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal("true", second.Headers.GetValues(IdempotencyHeaders.Replayed).Single());
        Assert.Equal(firstBody, secondBody);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task SameKeyWithDifferentPayload_Returns422UnprocessableEntity()
    {
        var store = new InMemoryIdempotencyStore();
        var calls = 0;

        await using var app = await CreateAppAsync(store, endpoints =>
        {
            endpoints.MapPost("/api/test/payments", () =>
            {
                Interlocked.Increment(ref calls);
                return Results.Ok(new { Ok = true });
            });
        });

        var client = app.GetTestClient();
        const string key = "550e8400-e29b-41d4-a716-446655440002";

        var first = await SendJsonAsync(client, HttpMethod.Post, "/api/test/payments", "{\"amount\":100}", key);
        var second = await SendJsonAsync(client, HttpMethod.Post, "/api/test/payments", "{\"amount\":200}", key);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, second.StatusCode);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task ConcurrentInProgress_Returns409ConflictWithRetryAfter()
    {
        var store = new InMemoryIdempotencyStore();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        await using var app = await CreateAppAsync(store, endpoints =>
        {
            endpoints.MapPost("/api/test/transfers", async () =>
            {
                entered.SetResult();
                await release.Task;
                return Results.Ok(new { Done = true });
            });
        });

        var client = app.GetTestClient();
        const string key = "550e8400-e29b-41d4-a716-446655440003";

        var firstTask = SendJsonAsync(client, HttpMethod.Post, "/api/test/transfers", "{\"amount\":50}", key);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));

        var duplicate = await SendJsonAsync(client, HttpMethod.Post, "/api/test/transfers", "{\"amount\":50}", key);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("1", duplicate.Headers.GetValues("Retry-After").Single());

        release.SetResult();
        var first = await firstTask;
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
    }

    [Fact]
    public async Task StaleInProgressLock_IsReclaimedAndExecuted()
    {
        var store = new InMemoryIdempotencyStore();
        var calls = 0;

        // Pre-seed an expired InProgress record.
        const string key = "550e8400-e29b-41d4-a716-446655440004";
        var seedBody = "{\"amount\":75}";
        var hash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(seedBody)));
        var stale = IdempotencyRecord.CreateInProgress(
            "-:-:-",
            "POST",
            "/api/test/reclaim",
            key,
            hash,
            DateTime.UtcNow.AddMinutes(-10),
            TimeSpan.FromSeconds(30),
            TimeSpan.FromHours(24));
        store.Seed(stale);

        await using var app = await CreateAppAsync(store, endpoints =>
        {
            endpoints.MapPost("/api/test/reclaim", () =>
            {
                var n = Interlocked.Increment(ref calls);
                return Results.Ok(new { Call = n });
            });
        });

        var client = app.GetTestClient();
        var response = await SendJsonAsync(client, HttpMethod.Post, "/api/test/reclaim", seedBody, key);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task ServerErrorAndException_ReleaseLockSoRetrySucceeds()
    {
        var store = new InMemoryIdempotencyStore();
        var attempts = 0;

        await using var app = await CreateAppAsync(store, endpoints =>
        {
            endpoints.MapPost("/api/test/retry-500", () =>
            {
                var n = Interlocked.Increment(ref attempts);
                return n == 1
                    ? Results.StatusCode(StatusCodes.Status500InternalServerError)
                    : Results.Ok(new { Attempt = n });
            });

            endpoints.MapPost("/api/test/retry-throw", () =>
            {
                var n = Interlocked.Increment(ref attempts);
                if (n == 3)
                {
                    throw new InvalidOperationException("Boom");
                }
                return Results.Ok(new { Attempt = n });
            });
        });

        var client = app.GetTestClient();

        var first500 = await SendJsonAsync(client, HttpMethod.Post, "/api/test/retry-500", "{}", "key-500");
        var retry500 = await SendJsonAsync(client, HttpMethod.Post, "/api/test/retry-500", "{}", "key-500");
        Assert.Equal(HttpStatusCode.InternalServerError, first500.StatusCode);
        Assert.Equal(HttpStatusCode.OK, retry500.StatusCode);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            SendJsonAsync(client, HttpMethod.Post, "/api/test/retry-throw", "{}", "key-throw"));
        var retryThrow = await SendJsonAsync(client, HttpMethod.Post, "/api/test/retry-throw", "{}", "key-throw");
        Assert.Equal(HttpStatusCode.OK, retryThrow.StatusCode);
    }

    [Fact]
    public async Task DifferentScopesWithSameKey_AreIsolated()
    {
        var store = new InMemoryIdempotencyStore();
        var tenantId = Guid.NewGuid();
        var calls = 0;

        await using var app = await CreateAppAsync(store, endpoints =>
        {
            endpoints.MapPost("/api/test/scoped", () =>
            {
                var n = Interlocked.Increment(ref calls);
                return Results.Ok(new { Call = n });
            });
        }, ctx =>
        {
            var tenant = ctx.RequestServices.GetRequiredService<ITenantContext>();
            if (ctx.Request.Headers.TryGetValue("X-Test-Tenant", out var t) && Guid.TryParse(t, out var parsed))
            {
                tenant.SetTenant(parsed);
            }
        });

        var client = app.GetTestClient();
        const string key = "shared-key-001";

        using var req1 = CreateJsonRequest(HttpMethod.Post, "/api/test/scoped", "{}", key);
        req1.Headers.Add("X-Test-Tenant", tenantId.ToString());
        var res1 = await client.SendAsync(req1);

        using var req2 = CreateJsonRequest(HttpMethod.Post, "/api/test/scoped", "{}", key);
        req2.Headers.Add("X-Test-Tenant", Guid.NewGuid().ToString());
        var res2 = await client.SendAsync(req2);

        Assert.Equal(HttpStatusCode.OK, res1.StatusCode);
        Assert.Equal(HttpStatusCode.OK, res2.StatusCode);
        Assert.Equal(2, calls);
        Assert.NotEqual(await res1.Content.ReadAsStringAsync(), await res2.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task FullBranchContextScopeKey_FitsWithinDbMaxLength_AndIsolatesBranches()
    {
        var store = new InMemoryIdempotencyStore();
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var branchB = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var calls = 0;

        await using var app = await CreateAppAsync(store, endpoints =>
        {
            endpoints.MapPost("/api/test/branch-scoped", () =>
            {
                var n = Interlocked.Increment(ref calls);
                return Results.Ok(new { Call = n });
            });
        }, ctx =>
        {
            var tenant = ctx.RequestServices.GetRequiredService<ITenantContext>();
            tenant.SetTenant(tenantId);
            tenant.SetCompany(companyId);
            if (ctx.Request.Headers.TryGetValue("X-Test-Branch", out var b) && Guid.TryParse(b, out var branchId))
            {
                tenant.SetBranch(branchId);
            }
            var user = (FakeCurrentUserService)ctx.RequestServices.GetRequiredService<ICurrentUserService>();
            user.UserId = userId;
        });

        var client = app.GetTestClient();
        const string key = "shared-branch-key-001";

        using var reqA = CreateJsonRequest(HttpMethod.Post, "/api/test/branch-scoped", "{}", key);
        reqA.Headers.Add("X-Test-Branch", branchA.ToString());
        var resA = await client.SendAsync(reqA);

        using var reqB = CreateJsonRequest(HttpMethod.Post, "/api/test/branch-scoped", "{}", key);
        reqB.Headers.Add("X-Test-Branch", branchB.ToString());
        var resB = await client.SendAsync(reqB);

        Assert.Equal(HttpStatusCode.OK, resA.StatusCode);
        Assert.Equal(HttpStatusCode.OK, resB.StatusCode);
        Assert.Equal(2, calls);
        Assert.Equal(2, store.RecordedScopeKeys.Count);
        Assert.NotEqual(store.RecordedScopeKeys[0], store.RecordedScopeKeys[1]);

        var dbOptions = new DbContextOptionsBuilder<IdempotencyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new IdempotencyDbContext(dbOptions);
        var maxLength = db.Model.FindEntityType(typeof(IdempotencyRecord))!
            .FindProperty(nameof(IdempotencyRecord.ScopeKey))!
            .GetMaxLength();

        Assert.Equal(200, maxLength);
        Assert.All(store.RecordedScopeKeys, scopeKey => Assert.True(scopeKey.Length <= maxLength,
            $"ScopeKey length {scopeKey.Length} exceeds maxLength {maxLength}."));
    }

    [Fact]
    public async Task RequireIdempotencyKey_RejectsMissingHeader_AndInvalidFormatReturns400()
    {
        var store = new InMemoryIdempotencyStore();

        await using var app = await CreateAppAsync(store, endpoints =>
        {
            endpoints.MapPost("/api/test/strict", () => Results.Ok()).RequireIdempotencyKey();
            endpoints.MapPost("/api/test/optional", () => Results.Ok());
        });

        var client = app.GetTestClient();

        var missingStrict = await SendJsonAsync(client, HttpMethod.Post, "/api/test/strict", "{}", null);
        Assert.Equal(HttpStatusCode.BadRequest, missingStrict.StatusCode);

        var invalidFormat = await SendJsonAsync(client, HttpMethod.Post, "/api/test/strict", "{}", "bad key with spaces!");
        Assert.Equal(HttpStatusCode.BadRequest, invalidFormat.StatusCode);

        var validStrict = await SendJsonAsync(client, HttpMethod.Post, "/api/test/strict", "{}", "valid-key_1.0:a");
        Assert.Equal(HttpStatusCode.OK, validStrict.StatusCode);

        var missingOptional = await SendJsonAsync(client, HttpMethod.Post, "/api/test/optional", "{}", null);
        Assert.Equal(HttpStatusCode.OK, missingOptional.StatusCode);
    }

    [Fact]
    public async Task GetRequests_BypassMiddlewareEvenWithHeader()
    {
        var store = new InMemoryIdempotencyStore();
        var calls = 0;

        await using var app = await CreateAppAsync(store, endpoints =>
        {
            endpoints.MapGet("/api/test/items", () =>
            {
                var n = Interlocked.Increment(ref calls);
                return Results.Ok(new { Call = n });
            });
        });

        var client = app.GetTestClient();

        var first = await SendJsonAsync(client, HttpMethod.Get, "/api/test/items", null, "get-key-1");
        var second = await SendJsonAsync(client, HttpMethod.Get, "/api/test/items", null, "get-key-1");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.False(second.Headers.Contains(IdempotencyHeaders.Replayed));
        Assert.Equal(2, calls);
    }

    private static async Task<WebApplication> CreateAppAsync(
        IIdempotencyStore store,
        Action<IEndpointRouteBuilder> mapEndpoints,
        Action<HttpContext>? prepareScope = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddOptions<IdempotencyOptions>();
        builder.Services.AddSingleton(store);
        builder.Services.AddScoped<ITenantContext, FakeTenantContext>();
        builder.Services.AddScoped<ICurrentUserService, FakeCurrentUserService>();

        var app = builder.Build();
        app.UseRouting();
        if (prepareScope is not null)
        {
            app.Use(async (ctx, next) =>
            {
                prepareScope(ctx);
                await next(ctx);
            });
        }
        app.UseMiddleware<IdempotencyMiddleware>();
        mapEndpoints(app);
        await app.StartAsync();
        return app;
    }

    private static HttpRequestMessage CreateJsonRequest(HttpMethod method, string path, string? json, string? idempotencyKey)
    {
        var request = new HttpRequestMessage(method, path);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }
        if (idempotencyKey is not null)
        {
            request.Headers.Add(IdempotencyHeaders.Key, idempotencyKey);
        }
        return request;
    }

    private static async Task<HttpResponseMessage> SendJsonAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        string? json,
        string? idempotencyKey)
    {
        using var request = CreateJsonRequest(method, path, json, idempotencyKey);
        return await client.SendAsync(request);
    }

    private sealed class FakeTenantContext : ITenantContext
    {
        public Guid? TenantId { get; private set; }
        public Guid? CompanyId { get; private set; }
        public Guid? BranchId { get; private set; }
        public bool IsAllBranchesScope { get; private set; } = true;
        public void SetTenant(Guid tenantId) => TenantId = tenantId;
        public void SetCompany(Guid companyId) => CompanyId = companyId;
        public void SetBranch(Guid branchId) { BranchId = branchId; IsAllBranchesScope = false; }
        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }

    private sealed class FakeCurrentUserService : ICurrentUserService
    {
        public string Ip => "127.0.0.1";
        public string UserEmail => "test@local";
        public Guid? UserId { get; set; }
        public bool IsSuperAdmin => false;
        public IReadOnlySet<string> Permissions { get; } = new HashSet<string>();
        public IReadOnlySet<string> TenantPermissions { get; } = new HashSet<string>();
        public bool CanAccessAllBranches => true;
    }

    private sealed class InMemoryIdempotencyStore : IIdempotencyStore
    {
        private readonly object _lock = new();
        private readonly ConcurrentDictionary<string, IdempotencyRecord> _byKey = new(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<Guid, string> _keyById = new();
        public List<string> RecordedScopeKeys { get; } = [];

        public void Seed(IdempotencyRecord record)
        {
            var composite = CompositeKey(record.ScopeKey, record.Method, record.Path, record.IdempotencyKey);
            _byKey[composite] = record;
            _keyById[record.Id] = composite;
        }

        public Task<IdempotencyClaimResult> TryClaimAsync(
            string scopeKey,
            string method,
            string path,
            string idempotencyKey,
            string requestHash,
            CancellationToken ct = default)
        {
            var normalizedMethod = method.ToUpperInvariant();
            var composite = CompositeKey(scopeKey, normalizedMethod, path, idempotencyKey);
            var now = DateTime.UtcNow;

            lock (_lock)
            {
                RecordedScopeKeys.Add(scopeKey);
                if (_byKey.TryGetValue(composite, out var existing))
                {
                    if (existing.IsExpired(now) || existing.IsLockExpired(now))
                    {
                        _byKey.TryRemove(composite, out _);
                        _keyById.TryRemove(existing.Id, out _);
                    }
                    else if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
                    {
                        return Task.FromResult(new IdempotencyClaimResult(IdempotencyClaimOutcome.RequestMismatch));
                    }
                    else if (existing.Status == IdempotencyStatus.Completed)
                    {
                        return Task.FromResult(new IdempotencyClaimResult(
                            IdempotencyClaimOutcome.Replayed,
                            existing.Id,
                            existing.ResponseStatusCode,
                            existing.ResponseContentType,
                            existing.ResponseBody));
                    }
                    else
                    {
                        return Task.FromResult(new IdempotencyClaimResult(IdempotencyClaimOutcome.InProgress));
                    }
                }

                var record = IdempotencyRecord.CreateInProgress(
                    scopeKey,
                    normalizedMethod,
                    path,
                    idempotencyKey,
                    requestHash,
                    now,
                    TimeSpan.FromSeconds(120),
                    TimeSpan.FromHours(24));
                _byKey[composite] = record;
                _keyById[record.Id] = composite;
                return Task.FromResult(new IdempotencyClaimResult(IdempotencyClaimOutcome.Claimed, record.Id));
            }
        }

        public Task CompleteAsync(Guid recordId, int statusCode, string? contentType, string? body, CancellationToken ct = default)
        {
            lock (_lock)
            {
                if (_keyById.TryGetValue(recordId, out var composite) && _byKey.TryGetValue(composite, out var record))
                {
                    record.MarkCompleted(statusCode, contentType, body);
                }
            }
            return Task.CompletedTask;
        }

        public Task ReleaseAsync(Guid recordId, CancellationToken ct = default)
        {
            lock (_lock)
            {
                if (_keyById.TryRemove(recordId, out var composite))
                {
                    _byKey.TryRemove(composite, out _);
                }
            }
            return Task.CompletedTask;
        }

        public Task<int> CleanupExpiredAsync(int batchSize, CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            var deleted = 0;
            lock (_lock)
            {
                foreach (var (key, record) in _byKey.Where(kv => kv.Value.IsExpired(now)).Take(batchSize).ToList())
                {
                    _byKey.TryRemove(key, out _);
                    _keyById.TryRemove(record.Id, out _);
                    deleted++;
                }
            }
            return Task.FromResult(deleted);
        }

        private static string CompositeKey(string scope, string method, string path, string key) =>
            $"{scope}|{method}|{path}|{key}";
    }
}
