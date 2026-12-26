using System.Net;
using System.Text.Json;
using AydoganERP.WebAPI.Extensions;
using AydoganERP.WebAPI.Middleware;
using AydoganERP.WebAPI.Observability;
using AydoganERP.WebAPI.OpenApi;
using BuildingBlocks.Application.Enums;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.OpenApi;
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
        Assert.Contains("x-sortable", document.Info.Description);
        Assert.Contains("x-source-module", document.Info.Description);

        Assert.NotNull(document.Components);
        Assert.True(document.Components.SecuritySchemes.TryGetValue(OpenApiExtensions.BearerSchemeId, out var scheme));
        Assert.Equal(SecuritySchemeType.Http, scheme.Type);
        Assert.Equal("bearer", scheme.Scheme);
        Assert.Equal("JWT", scheme.BearerFormat);
        Assert.Equal(ParameterLocation.Header, scheme.In);
        Assert.Equal("Authorization", scheme.Name);

        Assert.Contains(
            document.SecurityRequirements,
            req => req.Keys.Any(k => k.Reference?.Id == OpenApiExtensions.BearerSchemeId)
        );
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
            document.Tags.Select(t => t.Name).ToArray()
        );

        Assert.True(document.Extensions.TryGetValue("x-tagGroups", out var rawGroups));
        var tagGroups = Assert.IsType<OpenApiArray>(rawGroups);
        Assert.Equal(3, tagGroups.Count);

        var customersGroup = Assert.IsType<OpenApiObject>(tagGroups[0]);
        Assert.Equal("Customers", ((OpenApiString)customersGroup["name"]).Value);
        Assert.Equal(
            ["Customers - Customers"],
            ((OpenApiArray)customersGroup["tags"]).Cast<OpenApiString>().Select(s => s.Value)
        );

        var financeGroup = Assert.IsType<OpenApiObject>(tagGroups[1]);
        Assert.Equal("Finance", ((OpenApiString)financeGroup["name"]).Value);
        Assert.Equal(
            ["Finance - Despatches", "Finance - Invoices"],
            ((OpenApiArray)financeGroup["tags"]).Cast<OpenApiString>().Select(s => s.Value)
        );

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

                var tags = tagsProp
                    .EnumerateArray()
                    .Select(t => t.GetString())
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .ToList();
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
        var moduleNames = tagGroups.Select(g => g.GetProperty("name").GetString()!).ToHashSet(StringComparer.OrdinalIgnoreCase);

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
    public async Task OpenApiSpec_AllOperationsHaveSummaryAndDescription()
    {
        await using var app = await CreateFullCarterTestAppAsync();
        var client = app.GetTestClient();

        var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var jsonDoc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = jsonDoc.RootElement.GetProperty("paths");
        var issues = new List<string>();
        var totalOperations = 0;

        foreach (var pathProp in paths.EnumerateObject())
        {
            foreach (var opProp in pathProp.Value.EnumerateObject())
            {
                totalOperations++;
                var opKey = $"{opProp.Name.ToUpperInvariant()} {pathProp.Name}";
                var summary = opProp.Value.TryGetProperty("summary", out var sProp) ? sProp.GetString() : null;
                var description = opProp.Value.TryGetProperty("description", out var dProp) ? dProp.GetString() : null;

                if (string.IsNullOrWhiteSpace(summary))
                {
                    issues.Add($"{opKey}: missing summary");
                }

                if (string.IsNullOrWhiteSpace(description))
                {
                    issues.Add($"{opKey}: missing description");
                }
                else if (string.Equals(summary?.Trim(), description.Trim(), StringComparison.Ordinal))
                {
                    issues.Add($"{opKey}: description duplicates summary");
                }
            }
        }

        Assert.True(totalOperations >= 280, $"Expected at least 280 operations, found {totalOperations}.");
        Assert.True(issues.Count == 0, $"Operations missing summary/description ({issues.Count}):\n" + string.Join("\n", issues));
    }

    [Fact]
    public async Task OpenApiSpec_ExposesRichDtoAndEnumSchemas_WithValidRefsAndStandardErrors()
    {
        await using var app = await CreateFullCarterTestAppAsync();
        var client = app.GetTestClient();

        var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var rawJson = await response.Content.ReadAsStringAsync();
        using var jsonDoc = JsonDocument.Parse(rawJson);
        var root = jsonDoc.RootElement;
        var schemas = root.GetProperty("components").GetProperty("schemas");
        var schemaMap = schemas.EnumerateObject().ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);

        Assert.True(schemaMap.Count > 100, $"Expected more than 100 schemas, found {schemaMap.Count}.");

        foreach (var schemaName in schemaMap.Keys)
        {
            Assert.DoesNotContain("AnonymousType", schemaName, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("<", schemaName, StringComparison.Ordinal);
            Assert.DoesNotContain(">", schemaName, StringComparison.Ordinal);
            Assert.DoesNotContain("`", schemaName, StringComparison.Ordinal);
        }

        string[] expectedDtoSchemas =
        [
            "CustomerDto",
            "CustomerSummaryDto",
            "PagedResultOfCustomerSummaryDto",
            "InvoiceDto",
            "ProductDto",
            "ProblemDetails",
            "ValidationProblemDetails"
        ];

        foreach (var dtoName in expectedDtoSchemas)
        {
            Assert.True(schemaMap.ContainsKey(dtoName), $"Expected schema '{dtoName}' to exist in components.schemas.");
        }

        Type[] expectedEnums =
        [
            typeof(Customers.Domain.Enums.CustomerType),
            typeof(Customers.Domain.Enums.CustomerStatus),
            typeof(Finance.Domain.Enums.InvoiceType),
            typeof(Finance.Domain.Enums.InvoiceStatus),
            typeof(Finance.Domain.Enums.EDocumentType),
            typeof(Inventory.Domain.Enums.StockMovementType),
            typeof(TenantManagement.Domain.Enums.LicenseStatus),
            typeof(SystemReference.Domain.Enums.BankKind),
            typeof(Inventory.Barcodes.Enums.BarcodeType),
            typeof(global::EInvoice.Domain.Enums.SubmissionStatus),
            typeof(global::EInvoice.Domain.Enums.IncomingInvoiceStatus)
        ];

        foreach (var enumType in expectedEnums)
        {
            Assert.True(schemaMap.TryGetValue(enumType.Name, out var enumSchema), $"Missing enum schema '{enumType.Name}'.");
            Assert.Equal("integer", enumSchema.GetProperty("type").GetString());

            var expectedEntries = Enum.GetNames(enumType)
                .Select(n => (Name: n, Value: Convert.ToInt64(Enum.Parse(enumType, n))))
                .OrderBy(e => e.Value)
                .ThenBy(e => e.Name, StringComparer.Ordinal)
                .ToList();

            var actualValues = enumSchema.GetProperty("enum").EnumerateArray().Select(v => v.GetInt64()).ToList();
            Assert.Equal(expectedEntries.Select(e => e.Value).ToList(), actualValues);

            var expectedNames = expectedEntries.Select(e => e.Name).ToList();
            var actualEnumNames = enumSchema.GetProperty("x-enumNames").EnumerateArray().Select(v => v.GetString()!).ToList();
            var actualVarNames = enumSchema.GetProperty("x-enum-varnames").EnumerateArray().Select(v => v.GetString()!).ToList();
            Assert.Equal(expectedNames, actualEnumNames);
            Assert.Equal(expectedNames, actualVarNames);

            var description = enumSchema.GetProperty("description").GetString() ?? string.Empty;
            foreach (var name in expectedNames)
            {
                Assert.Contains(name, description, StringComparison.Ordinal);
            }
        }

        // Nullable enum query parameter must reference CustomerType via allOf + nullable: true.
        var customersGetParams = root.GetProperty("paths")
            .GetProperty("/api/customers")
            .GetProperty("get")
            .GetProperty("parameters")
            .EnumerateArray()
            .ToList();

        var typeParam = customersGetParams.FirstOrDefault(p => p.GetProperty("name").GetString() == "type");
        Assert.Equal(JsonValueKind.Object, typeParam.ValueKind);
        var typeSchema = typeParam.GetProperty("schema");
        Assert.True(typeSchema.TryGetProperty("nullable", out var nullableProp) && nullableProp.GetBoolean());
        Assert.Contains(
            typeSchema.GetProperty("allOf").EnumerateArray(),
            item => item.TryGetProperty("$ref", out var r) && r.GetString() == "#/components/schemas/CustomerType"
        );

        // Every $ref to #/components/schemas/* must resolve.
        var allRefs = new List<string>();
        CollectSchemaRefs(root, allRefs);
        Assert.NotEmpty(allRefs);
        var brokenRefs = new List<string>();
        foreach (var refTarget in allRefs.Distinct(StringComparer.Ordinal))
        {
            const string prefix = "#/components/schemas/";
            if (refTarget.StartsWith(prefix, StringComparison.Ordinal))
            {
                var targetName = refTarget[prefix.Length..];
                if (!schemaMap.ContainsKey(targetName))
                {
                    brokenRefs.Add(refTarget);
                }
            }
        }
        Assert.True(brokenRefs.Count == 0, $"Broken $ref targets ({brokenRefs.Count}):\n" + string.Join("\n", brokenRefs));

        // Zero untyped 200/201/202 responses and standard ProblemDetails responses on operations.
        var paths = root.GetProperty("paths");
        foreach (var pathProp in paths.EnumerateObject())
        {
            foreach (var opProp in pathProp.Value.EnumerateObject())
            {
                var method = opProp.Name.ToUpperInvariant();
                var op = opProp.Value;
                var responses = op.GetProperty("responses");

                foreach (var code in new[] { "200", "201", "202" })
                {
                    if (responses.TryGetProperty(code, out var okResp))
                    {
                        Assert.True(
                            okResp.TryGetProperty("content", out var content) && content.EnumerateObject().Any(),
                            $"Operation {method} {pathProp.Name} response {code} is missing typed content schema."
                        );
                    }
                }

                Assert.True(
                    responses.TryGetProperty("500", out var err500) && ReferencesSchema(err500, "ProblemDetails"),
                    $"Operation {method} {pathProp.Name} missing 500 ProblemDetails response."
                );

                var isAnonymous = op.TryGetProperty("x-anonymous", out var anonProp) && anonProp.GetBoolean();
                if (!isAnonymous)
                {
                    Assert.True(
                        responses.TryGetProperty("401", out var err401) && ReferencesSchema(err401, "ProblemDetails"),
                        $"Operation {method} {pathProp.Name} missing 401 ProblemDetails response."
                    );
                    Assert.True(
                        responses.TryGetProperty("403", out var err403) && ReferencesSchema(err403, "ProblemDetails"),
                        $"Operation {method} {pathProp.Name} missing 403 ProblemDetails response."
                    );
                }

                if (method == "POST")
                {
                    var hasBody = op.TryGetProperty("requestBody", out _);
                    var hasNonHeaderParams =
                        op.TryGetProperty("parameters", out var opParams)
                        && opParams.EnumerateArray().Any(p => p.GetProperty("in").GetString() != "header");
                    if (hasBody || hasNonHeaderParams)
                    {
                        Assert.True(
                            responses.TryGetProperty("400", out var err400)
                                && err400.TryGetProperty("content", out var err400Content)
                                && err400Content.EnumerateObject().Any(),
                            $"Operation {method} {pathProp.Name} missing typed 400 error response."
                        );
                    }
                    Assert.True(
                        responses.TryGetProperty("409", out var err409)
                            && err409.TryGetProperty("content", out var err409Content)
                            && err409Content.EnumerateObject().Any(),
                        $"Operation {method} {pathProp.Name} missing typed 409 error response."
                    );
                    Assert.True(
                        responses.TryGetProperty("422", out var err422) && ReferencesSchema(err422, "ProblemDetails"),
                        $"Operation {method} {pathProp.Name} missing 422 ProblemDetails response."
                    );
                }
            }
        }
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
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        });

        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapAydoganOpenApi();
        app.MapGet("/health", () => TypedResults.Ok(new { Status = "Healthy" })).AllowAnonymous();
        app.MapGet("/api/protected-sample", () => TypedResults.Ok());
        app.MapPost("/api/protected-sample", () => TypedResults.Ok());

        await app.StartAsync();
        var client = app.GetTestClient();

        var rootRedirect = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.Found, rootRedirect.StatusCode);
        Assert.Equal("/docs/", rootRedirect.Headers.Location?.OriginalString);

        var docsResponse = await client.GetAsync("/docs/");
        Assert.Equal(HttpStatusCode.OK, docsResponse.StatusCode);
        Assert.Equal("text/html", docsResponse.Content.Headers.ContentType?.MediaType);
        var docsBody = await docsResponse.Content.ReadAsStringAsync();
        Assert.Contains("deepSpace", docsBody, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("openapi/v1.json", docsBody, StringComparison.OrdinalIgnoreCase);

        var scalarJsResponse = await client.GetAsync("/docs/scalar.js");
        Assert.Equal(HttpStatusCode.OK, scalarJsResponse.StatusCode);

        var guideResponse = await client.GetAsync("/guide");
        Assert.Equal(HttpStatusCode.OK, guideResponse.StatusCode);
        Assert.Equal("text/html", guideResponse.Content.Headers.ContentType?.MediaType);
        var guideBody = await guideResponse.Content.ReadAsStringAsync();
        Assert.Contains("AydoganERP API", guideBody);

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
        Assert.False(paths.TryGetProperty("/docs", out _));
        Assert.False(paths.TryGetProperty("/guide", out _));
        Assert.True(paths.TryGetProperty("/health", out var healthPath));
        Assert.True(healthPath.GetProperty("get").GetProperty("x-anonymous").GetBoolean());
        Assert.True(paths.TryGetProperty("/api/protected-sample", out var protectedPath));
        Assert.True(protectedPath.GetProperty("get").TryGetProperty("security", out _));
        Assert.True(protectedPath.GetProperty("post").TryGetProperty("parameters", out var postParams));
        Assert.Contains(
            postParams.EnumerateArray(),
            p => p.GetProperty("name").GetString() == "Idempotency-Key" && p.GetProperty("in").GetString() == "header"
        );

        var protectedResponse = await client.GetAsync("/api/protected-sample");
        Assert.Equal(HttpStatusCode.Unauthorized, protectedResponse.StatusCode);
    }

    [Fact]
    public async Task OpenApiDocument_EmitsApiFieldExtensions_OnlyForAnnotatedProperties()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAydoganOpenApi();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        builder.Services.AddAuthorization();

        await using var app = builder.Build();
        app.MapAydoganOpenApi();
        app.MapGet("/api/test-api-fields", () => Results.Ok(new ApiFieldSampleDto(Guid.NewGuid(), "C-001", 125.50m, "Active")))
            .Produces<ApiFieldSampleDto>()
            .AllowAnonymous();

        await app.StartAsync();
        var client = app.GetTestClient();

        var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var jsonDoc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var schemas = jsonDoc.RootElement.GetProperty("components").GetProperty("schemas");
        Assert.True(schemas.TryGetProperty(nameof(ApiFieldSampleDto), out var dtoSchema));

        var props = dtoSchema.GetProperty("properties");

        // Plain property has no x-* ApiField extensions.
        var idProp = props.GetProperty("id");
        Assert.False(idProp.TryGetProperty("x-source-module", out _));
        Assert.False(idProp.TryGetProperty("x-freshness", out _));
        Assert.False(idProp.TryGetProperty("x-sortable", out _));
        Assert.False(idProp.TryGetProperty("x-sort-key", out _));
        Assert.False(idProp.TryGetProperty("x-filterable", out _));

        // Sortable & filterable property emits only those flags.
        var codeProp = props.GetProperty("code");
        Assert.True(codeProp.GetProperty("x-sortable").GetBoolean());
        Assert.True(codeProp.GetProperty("x-filterable").GetBoolean());
        Assert.False(codeProp.TryGetProperty("x-source-module", out _));
        Assert.False(codeProp.TryGetProperty("x-freshness", out _));
        Assert.False(codeProp.TryGetProperty("x-sort-key", out _));

        // Cross-module eventual property emits all configured metadata.
        var balanceProp = props.GetProperty("balance");
        Assert.Equal("Finance", balanceProp.GetProperty("x-source-module").GetString());
        Assert.Equal("eventual", balanceProp.GetProperty("x-freshness").GetString());
        Assert.True(balanceProp.GetProperty("x-sortable").GetBoolean());
        Assert.Equal("currentBalance", balanceProp.GetProperty("x-sort-key").GetString());
        Assert.False(balanceProp.TryGetProperty("x-filterable", out _));

        // Record primary-constructor parameter without "property:" target is resolved via constructor fallback.
        var statusLabelProp = props.GetProperty("statusLabel");
        Assert.True(statusLabelProp.GetProperty("x-filterable").GetBoolean());
        Assert.False(statusLabelProp.TryGetProperty("x-sortable", out _));
        Assert.False(statusLabelProp.TryGetProperty("x-source-module", out _));
        Assert.False(statusLabelProp.TryGetProperty("x-freshness", out _));
    }

    [Fact]
    public async Task OpenApiSpec_ApiFieldOnEnumProperties_DoesNotMutateSharedEnumComponentSchemas()
    {
        await using var app = await CreateFullCarterTestAppAsync();
        var client = app.GetTestClient();

        var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var jsonDoc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var schemas = jsonDoc.RootElement.GetProperty("components").GetProperty("schemas");
        var schemaMap = schemas.EnumerateObject().ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);

        string[] apiFieldExtensions = ["x-filterable", "x-sortable", "x-source-module", "x-freshness", "x-sort-key"];
        var pollutedEnums = new List<string>();

        foreach (var (name, schema) in schemaMap)
        {
            if (!schema.TryGetProperty("enum", out _))
            {
                continue;
            }

            foreach (var ext in apiFieldExtensions)
            {
                if (schema.TryGetProperty(ext, out _))
                {
                    pollutedEnums.Add($"{name} has {ext}");
                }
            }
        }

        Assert.True(
            pollutedEnums.Count == 0,
            "Shared component enum schemas must not carry ApiField x-* extensions:\n" + string.Join("\n", pollutedEnums)
        );

        var duplicateEnumSchemas = schemaMap
            .Where(kvp => kvp.Value.TryGetProperty("enum", out _) && char.IsDigit(kvp.Key[^1]))
            .Select(kvp => kvp.Key)
            .OrderBy(k => k, StringComparer.Ordinal)
            .ToList();
        Assert.True(
            duplicateEnumSchemas.Count == 0,
            "Duplicate numbered enum schemas found:\n" + string.Join("\n", duplicateEnumSchemas)
        );

        var receiptSummary = schemaMap["CommercialReceiptSummaryDto"].GetProperty("properties");
        (string PropName, string EnumName)[] expectedEnumProps =
        [
            ("receiptType", "CommercialReceiptType"),
            ("channel", "CommercialReceiptChannel"),
            ("status", "CommercialReceiptStatus"),
            ("paymentStatus", "InvoicePaymentStatus")
        ];

        foreach (var (propName, enumName) in expectedEnumProps)
        {
            Assert.True(schemaMap.ContainsKey(enumName), $"Expected clean component schema '{enumName}'.");
            var propSchema = receiptSummary.GetProperty(propName);
            Assert.True(
                propSchema.TryGetProperty("x-filterable", out var filterable) && filterable.GetBoolean(),
                $"CommercialReceiptSummaryDto.{propName} must emit x-filterable: true."
            );
            Assert.True(
                propSchema.TryGetProperty("allOf", out var allOf)
                    && allOf
                        .EnumerateArray()
                        .Any(item =>
                            item.TryGetProperty("$ref", out var r) && r.GetString() == $"#/components/schemas/{enumName}"
                        ),
                $"CommercialReceiptSummaryDto.{propName} must reference #/components/schemas/{enumName} via allOf."
            );
            Assert.False(
                propSchema.TryGetProperty("enum", out _),
                $"CommercialReceiptSummaryDto.{propName} must not inline enum values on the property wrapper."
            );
        }
    }

    private sealed record ApiFieldSampleDto(
        Guid Id,
        [property: ApiField(Sortable = true, Filterable = true)] string Code,
        [property: ApiField(
            SourceModule = "Finance",
            Freshness = DataFreshness.Eventual,
            Sortable = true,
            SortKey = "currentBalance"
        )]
            decimal Balance,
        [ApiField(Filterable = true)] string StatusLabel
    );

    private static async Task<WebApplication> CreateFullCarterTestAppAsync()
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

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapAydoganOpenApi();
        app.MapAydoganHealthEndpoints();
        app.MapCarter();

        await app.StartAsync();
        return app;
    }

    private static void CollectSchemaRefs(JsonElement element, List<string> refs)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var prop in element.EnumerateObject())
                {
                    if (prop.Name == "$ref" && prop.Value.ValueKind == JsonValueKind.String)
                    {
                        var val = prop.Value.GetString();
                        if (!string.IsNullOrWhiteSpace(val))
                        {
                            refs.Add(val);
                        }
                    }
                    else
                    {
                        CollectSchemaRefs(prop.Value, refs);
                    }
                }
                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    CollectSchemaRefs(item, refs);
                }
                break;
        }
    }

    private static bool ReferencesSchema(JsonElement responseElement, string schemaId)
    {
        if (!responseElement.TryGetProperty("content", out var content))
        {
            return false;
        }

        foreach (var media in content.EnumerateObject())
        {
            if (
                media.Value.TryGetProperty("schema", out var schema)
                && schema.TryGetProperty("$ref", out var refProp)
                && refProp.GetString() == $"#/components/schemas/{schemaId}"
            )
            {
                return true;
            }
        }

        return false;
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
        public Guid? BranchId { get; private set; }
        public bool IsAllBranchesScope { get; private set; } = true;

        public void SetTenant(Guid tenantId) => TenantId = tenantId;

        public void SetCompany(Guid companyId) => CompanyId = companyId;

        public void SetBranch(Guid branchId) { BranchId = branchId; IsAllBranchesScope = false; }

        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }

    private sealed class ThrowingTenantDirectory : ITenantDirectory
    {
        public Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Should not be called for anonymous requests.");

        public Task<TenantLicenseAccess?> GetLicenseAccessAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Should not be called for anonymous requests.");

        public Task<int?> GetUserLimitAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Should not be called.");

        public Task<int?> GetCompanyLimitAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Should not be called.");

        public Task<int?> GetStorageQuotaMbAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Should not be called.");

        public Task<int?> GetMonthlyEInvoiceLimitAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Should not be called.");

        public Task<IReadOnlyList<string>> GetEnabledFeaturesAsync(
            Guid tenantId,
            CancellationToken cancellationToken = default
        ) => throw new InvalidOperationException("Should not be called.");

        public Task<IReadOnlyList<CompanyInfo>> GetActiveCompaniesAsync(
            Guid tenantId,
            CancellationToken cancellationToken = default
        ) => throw new InvalidOperationException("Should not be called.");

        public Task<CompanyProfile?> GetCompanyProfileAsync(
            Guid tenantId,
            Guid companyId,
            CancellationToken cancellationToken = default
        ) => throw new InvalidOperationException("Should not be called.");
    }
}
