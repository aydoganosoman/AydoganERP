using System.Net;
using AydoganERP.WebAPI.Extensions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AydoganERP.Tests;

public class CorsAndCompressionTests
{
    [Theory]
    [InlineData("https://bulutpars.com")]
    [InlineData("https://admin.bulutpars.com")]
    public async Task Preflight_FromAllowedOrigin_SucceedsWith24hCache_WithoutJwt(string origin)
    {
        await using var app = await CreateTestAppAsync();
        var client = app.GetTestClient();

        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/protected");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "Authorization, Content-Type, Idempotency-Key");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(origin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal("86400", response.Headers.GetValues("Access-Control-Max-Age").Single());
    }

    [Fact]
    public async Task Get_FromAllowedOrigin_ExposesExpectedHeaders()
    {
        await using var app = await CreateTestAppAsync();
        var client = app.GetTestClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/sample");
        request.Headers.Add("Origin", "https://bulutpars.com");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("https://bulutpars.com", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        var exposed = string.Join(",", response.Headers.GetValues("Access-Control-Expose-Headers"));
        Assert.Contains("Idempotency-Replayed", exposed);
        Assert.Contains("Content-Disposition", exposed);
        Assert.Contains("Retry-After", exposed);
    }

    [Fact]
    public async Task Requests_FromUntrustedOrigin_DoNotReceiveAllowOriginHeader()
    {
        await using var app = await CreateTestAppAsync();
        var client = app.GetTestClient();

        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/protected");
        preflight.Headers.Add("Origin", "https://untrusted.example");
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        var preflightResp = await client.SendAsync(preflight);
        Assert.False(preflightResp.Headers.Contains("Access-Control-Allow-Origin"));

        using var get = new HttpRequestMessage(HttpMethod.Get, "/api/sample");
        get.Headers.Add("Origin", "https://untrusted.example");
        var getResp = await client.SendAsync(get);
        Assert.False(getResp.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Theory]
    [InlineData("gzip")]
    [InlineData("br")]
    public async Task Get_JsonPayload_IsCompressedForSupportedEncoding(string encoding)
    {
        await using var app = await CreateTestAppAsync();
        var client = app.GetTestClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/sample");
        request.Headers.Add("Accept-Encoding", encoding);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(encoding, response.Content.Headers.ContentEncoding);
    }

    private static async Task<WebApplication> CreateTestAppAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Cors:AllowedOrigins:0"] = "https://bulutpars.com",
            ["Cors:AllowedOrigins:1"] = "https://admin.bulutpars.com/"
        });
        builder.Services.AddAydoganCors(builder.Configuration);
        builder.Services.AddAydoganCompression();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        builder.Services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        });

        var app = builder.Build();
        app.UseCors(CorsAndCompressionExtensions.PolicyName);
        app.UseResponseCompression();
        app.UseAuthentication();
        app.UseAuthorization();

        var largeJson = Enumerable.Range(1, 50).Select(i => new { Id = i, Name = $"Item-{i}-Payload" }).ToArray();
        app.MapGet("/api/sample", () => TypedResults.Ok(largeJson)).AllowAnonymous();
        app.MapPost("/api/protected", () => TypedResults.Ok());

        await app.StartAsync();
        return app;
    }
}
