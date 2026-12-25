using System.Net;
using System.Text.Json;
using AydoganERP.WebAPI.Extensions;
using AydoganERP.WebAPI.Middleware;
using AydoganERP.WebAPI.OpenApi;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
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
