using System.Net;
using System.Text.Json;
using AydoganERP.WebAPI.Extensions;
using AydoganERP.WebAPI.Middleware;
using AydoganERP.WebAPI.Observability;
using AydoganERP.WebAPI.OpenApi;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Carter;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using TenantManagement.Contracts;

namespace AydoganERP.Tests;

public class OpenApiGuideTests
{
    [Fact]
    public void ApiGuideHtmlProvider_LoadsEmbeddedHtml_WithoutExternalCdns()
    {
        var html = ApiGuideHtmlProvider.GetHtml();

        Assert.False(string.IsNullOrWhiteSpace(html));
        Assert.Contains("<!DOCTYPE html>", html);
        Assert.Contains("<html lang=\"tr\">", html);
        Assert.Contains("AydoganERP API", html);
        Assert.Contains("/openapi/v1.json", html);
        Assert.Contains("/health", html);
        Assert.Contains("/api/identity/login", html);
        Assert.Contains("/api/identity/token", html);
        Assert.Contains("Idempotency-Key", html);
        Assert.Contains("Idempotency-Replayed", html);
        Assert.Contains("sessionStorage", html);
        Assert.Contains("Authorization", html);
        Assert.DoesNotContain("<script src=\"http", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<link rel=\"stylesheet\" href=\"http", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ConfigureDocument_PopulatesApiInfoAndBearerSecurityScheme()
    {
        var document = new OpenApiDocument();

        OpenApiExtensions.ConfigureDocument(document);

        Assert.Equal("AydoganERP API", document.Info.Title);
        Assert.Equal("v1", document.Info.Version);
        Assert.Contains("JWT Bearer", document.Info.Description);
        Assert.Contains("TenantResolutionMiddleware", document.Info.Description);

        Assert.NotNull(document.Components);
        Assert.True(document.Components.SecuritySchemes.TryGetValue(OpenApiExtensions.BearerSchemeId, out var scheme));
        Assert.Equal(SecuritySchemeType.Http, scheme.Type);
        Assert.Equal("bearer", scheme.Scheme);
        Assert.Equal("JWT", scheme.BearerFormat);
        Assert.Equal(ParameterLocation.Header, scheme.In);
        Assert.Equal("Authorization", scheme.Name);

        Assert.Contains(
            document.SecurityRequirements,
            req => req.Keys.Any(k => k.Reference?.Id == OpenApiExtensions.BearerSchemeId));
    }

    [Fact]
    public void ConfigureDocument_PopulatesSortedTagsAndXTagGroups()
    {
        var document = new OpenApiDocument
        {
            Paths = new OpenApiPaths
            {
                ["/health"] = new OpenApiPathItem
                {
                    Operations = new Dictionary<OperationType, OpenApiOperation>
                    {
                        [OperationType.Get] = new() { Tags = [new OpenApiTag { Name = "System - Health" }] }
                    }
                },
                ["/api/finance/invoices"] = new OpenApiPathItem
                {
                    Operations = new Dictionary<OperationType, OpenApiOperation>
                    {
                        [OperationType.Get] = new() { Tags = [new OpenApiTag { Name = "Finance - Invoices" }] }
                    }
                },
                ["/api/finance/despatches"] = new OpenApiPathItem
                {
                    Operations = new Dictionary<OperationType, OpenApiOperation>
                    {
                        [OperationType.Get] = new() { Tags = [new OpenApiTag { Name = "Finance - Despatches" }] }
                    }
                },
                ["/api/customers"] = new OpenApiPathItem
                {
                    Operations = new Dictionary<OperationType, OpenApiOperation>
                    {
                        [OperationType.Get] = new() { Tags = [new OpenApiTag { Name = "Customers - Customers" }] }
                    }
                }
            }
        };

        OpenApiExtensions.ConfigureDocument(document);

        Assert.Equal(
            ["Customers - Customers", "Finance - Despatches", "Finance - Invoices", "System - Health"],
            document.Tags.Select(t => t.Name).ToArray());

        Assert.True(document.Extensions.TryGetValue("x-tagGroups", out var rawGroups));
        var tagGroups = Assert.IsType<OpenApiArray>(rawGroups);
        Assert.Equal(3, tagGroups.Count);

        var customersGroup = Assert.IsType<OpenApiObject>(tagGroups[0]);
        Assert.Equal("Customers", ((OpenApiString)customersGroup["name"]).Value);
        Assert.Equal(["Customers - Customers"], ((OpenApiArray)customersGroup["tags"]).Cast<OpenApiString>().Select(s => s.Value));

        var financeGroup = Assert.IsType<OpenApiObject>(tagGroups[1]);
        Assert.Equal("Finance", ((OpenApiString)financeGroup["name"]).Value);
        Assert.Equal(
            ["Finance - Despatches", "Finance - Invoices"],
            ((OpenApiArray)financeGroup["tags"]).Cast<OpenApiString>().Select(s => s.Value));

        var systemGroup = Assert.IsType<OpenApiObject>(tagGroups[2]);
        Assert.Equal("System", ((OpenApiString)systemGroup["name"]).Value);
        Assert.Equal(["System - Health"], ((OpenApiArray)systemGroup["tags"]).Cast<OpenApiString>().Select(s => s.Value));
    }

    [Fact]
    public async Task OpenApiSpec_AllCarterModulesHaveModuleAndResourceTags_NeverDefaultHostTag()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAydoganOpenApi();
        builder.Services.AddRequestPipeline();
        builder.Services.AddHealthChecks();
        builder.Services.Configure<OpenTelemetryOptions>(_ => { });
        builder.Services.AddSingleton<SystemInfoProvider>();
        builder.Services.AddSingleton<TelemetrySnapshotStore>();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        builder.Services.AddAuthorization();
        builder.Services.AddCarter();

        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapAydoganOpenApi();
        app.MapAydoganHealthEndpoints();
        app.MapCarter();

        await app.StartAsync();
        var client = app.GetTestClient();

        var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var jsonDoc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = jsonDoc.RootElement;
        var paths = root.GetProperty("paths");
        Assert.True(paths.EnumerateObject().Count() > 50, "Expected more than 50 OpenAPI paths from Carter modules.");

        var usedTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var hostAppName = builder.Environment.ApplicationName;

        foreach (var pathProp in paths.EnumerateObject())
        {
            foreach (var opProp in pathProp.Value.EnumerateObject())
            {
                if (!opProp.Value.TryGetProperty("tags", out var tagsProp))
                {
                    Assert.Fail($"Operation {opProp.Name.ToUpperInvariant()} {pathProp.Name} has no tags.");
                }

                var tags = tagsProp.EnumerateArray().Select(t => t.GetString()).Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
                Assert.NotEmpty(tags);

                foreach (var tag in tags)
                {
                    Assert.NotEqual("AydoganERP.WebAPI", tag);
                    Assert.NotEqual(hostAppName, tag);
                    Assert.Contains(" - ", tag!);
                    usedTags.Add(tag!);
                }
            }
        }

        var docTags = root.GetProperty("tags")
            .EnumerateArray()
            .Select(t => t.GetProperty("name").GetString()!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.True(usedTags.SetEquals(docTags), "Document tags must match the exact set of operation tags.");

        var tagGroups = root.GetProperty("x-tagGroups").EnumerateArray().ToList();
        var moduleNames = tagGroups
            .Select(g => g.GetProperty("name").GetString()!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        string[] expectedModules =
        [
            "CompanySettings",
            "Customers",
            "EInvoice",
            "Finance",
            "Identity",
            "Inventory",
            "Shared",
            "SystemReference",
            "TenantManagement",
            "System"
        ];

        foreach (var expectedModule in expectedModules)
        {
            Assert.Contains(expectedModule, moduleNames);
        }

        var groupedTags = tagGroups
            .SelectMany(g => g.GetProperty("tags").EnumerateArray().Select(t => t.GetString()!))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.True(usedTags.SetEquals(groupedTags), "Every operation tag must appear in x-tagGroups.");
    }

    [Fact]
    public async Task OpenApiGuide_AllowsAnonymousAccessUnderFallbackPolicy_AndExcludesHomepageFromSpec()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAydoganOpenApi();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        builder.Services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapAydoganOpenApi();
        app.MapGet("/health", () => Results.Ok(new { Status = "Healthy" })).AllowAnonymous();
        app.MapGet("/api/protected-sample", () => Results.Ok());
        app.MapPost("/api/protected-sample", () => Results.Ok());

        await app.StartAsync();
        var client = app.GetTestClient();

        var homeResponse = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, homeResponse.StatusCode);
        Assert.Equal("text/html", homeResponse.Content.Headers.ContentType?.MediaType);
        var homeBody = await homeResponse.Content.ReadAsStringAsync();
        Assert.Contains("AydoganERP API", homeBody);

        var openApiResponse = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, openApiResponse.StatusCode);
        Assert.Equal("application/json", openApiResponse.Content.Headers.ContentType?.MediaType);

        using var jsonDoc = JsonDocument.Parse(await openApiResponse.Content.ReadAsStringAsync());
        var root = jsonDoc.RootElement;
        Assert.Equal("AydoganERP API", root.GetProperty("info").GetProperty("title").GetString());
        Assert.Equal("v1", root.GetProperty("info").GetProperty("version").GetString());

        var bearerScheme = root.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", bearerScheme.GetProperty("type").GetString());
        Assert.Equal("bearer", bearerScheme.GetProperty("scheme").GetString());
        Assert.Equal("JWT", bearerScheme.GetProperty("bearerFormat").GetString());

        var paths = root.GetProperty("paths");
        Assert.False(paths.TryGetProperty("/", out _));
        Assert.True(paths.TryGetProperty("/health", out var healthPath));
        Assert.True(healthPath.GetProperty("get").GetProperty("x-anonymous").GetBoolean());
        Assert.True(paths.TryGetProperty("/api/protected-sample", out var protectedPath));
        Assert.True(protectedPath.GetProperty("get").TryGetProperty("security", out _));
        Assert.False(protectedPath.GetProperty("get").TryGetProperty("parameters", out _));
        Assert.True(protectedPath.GetProperty("post").TryGetProperty("parameters", out var postParams));
        Assert.Contains(postParams.EnumerateArray(), p =>
            p.GetProperty("name").GetString() == "Idempotency-Key"
            && p.GetProperty("in").GetString() == "header");

        var protectedResponse = await client.GetAsync("/api/protected-sample");
        Assert.Equal(HttpStatusCode.Unauthorized, protectedResponse.StatusCode);
    }

    [Fact]
    public async Task TenantResolutionMiddleware_AllowsAnonymousRequests_WithoutTouchingDirectory()
    {
        var nextCalled = false;
        var middleware = new TenantResolutionMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        var context = new DefaultHttpContext();
        var tenantContext = new StubTenantContext();
        var directory = new ThrowingTenantDirectory();

        await middleware.InvokeAsync(context, tenantContext, directory);

        Assert.True(nextCalled);
        Assert.Null(tenantContext.TenantId);
        Assert.Null(tenantContext.CompanyId);
    }

    private sealed class StubTenantContext : ITenantContext
    {
        public Guid? TenantId { get; private set; }
        public Guid? CompanyId { get; private set; }
        public void SetTenant(Guid tenantId) => TenantId = tenantId;
        public void SetCompany(Guid companyId) => CompanyId = companyId;
    }

    private sealed class ThrowingTenantDirectory : ITenantDirectory
    {
        public Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Should not be called for anonymous requests.");

        public Task<TenantLicenseAccess?> GetLicenseAccessAsync(Guid tenantId, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Should not be called for anonymous requests.");

        public Task<int?> GetUserLimitAsync(Guid tenantId, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Should not be called.");

        public Task<int?> GetCompanyLimitAsync(Guid tenantId, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Should not be called.");

        public Task<int?> GetStorageQuotaMbAsync(Guid tenantId, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Should not be called.");

        public Task<int?> GetMonthlyEInvoiceLimitAsync(Guid tenantId, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Should not be called.");

        public Task<IReadOnlyList<string>> GetEnabledFeaturesAsync(Guid tenantId, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Should not be called.");

        public Task<IReadOnlyList<CompanyInfo>> GetActiveCompaniesAsync(Guid tenantId, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Should not be called.");

        public Task<CompanyProfile?> GetCompanyProfileAsync(Guid tenantId, Guid companyId, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Should not be called.");
    }
}
