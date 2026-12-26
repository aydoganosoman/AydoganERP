using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;
using CompanySettings.Infrastructure.Services;
using CompanySettings.Infrastructure.Data;
using CompanySettings.Contracts;
using BuildingBlocks.Domain.Interfaces;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using TenantManagement.Contracts;
using CompanySettings.Contracts.Enums;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class CompanySettingsApiTests
{
    private const string Iban1 = "TR330006100519786457841326";
    private const string Iban2 = "DE89370400440532013000";

    private readonly PostgresFixture _fixture;
    private readonly HttpClient _client;

    public CompanySettingsApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Theory]
    [InlineData("bank_accounts")]
    [InlineData("document_series")]
    [InlineData("document_series_counters")]
    [InlineData("company_defaults")]
    public async Task EveryTable_HasForcedCompanyRls(string table)
    {
        Assert.True(await PostgresFixture.ScalarAsync<bool>(_fixture.AppAdminConnection,
            $"SELECT relrowsecurity AND relforcerowsecurity FROM pg_class WHERE oid = 'company_settings.{table}'::regclass"));
        Assert.Contains("app.current_company_id", await PostgresFixture.ScalarAsync<string>(_fixture.AppAdminConnection,
            $"SELECT pg_get_expr(polqual, polrelid) FROM pg_policy WHERE polrelid = 'company_settings.{table}'::regclass"));
    }

    // --- Bank accounts ---

    [Fact]
    public async Task BankAccount_CanBeCreatedUpdatedAndDeleted()
    {
        var account = await RegisterAsync();

        var created = await SendAsync(HttpMethod.Post, "/api/company-settings/bank-accounts/", account.Token,
            new { bankName = "Banka", iban = "tr33 0006 1005 1978 6457 8413 26", currency = 3, swiftCode = "abcdtrisxxx" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Iban1, body.GetProperty("iban").GetString());
        Assert.Equal("ABCDTRISXXX", body.GetProperty("swiftCode").GetString());
        var id = body.GetProperty("id").GetString();

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Put, $"/api/company-settings/bank-accounts/{id}", account.Token,
            new { bankName = "Yeni Banka", iban = Iban1, isActive = false })).StatusCode);
        var list = await GetJsonAsync("/api/company-settings/bank-accounts/", account.Token);
        Assert.Equal("Yeni Banka", list[0].GetProperty("bankName").GetString());
        Assert.False(list[0].GetProperty("isActive").GetBoolean());

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Delete, $"/api/company-settings/bank-accounts/{id}", account.Token)).StatusCode);
        Assert.Empty(await GetJsonAsync("/api/company-settings/bank-accounts/", account.Token));
    }

    [Theory]
    [InlineData("TR330006100519786457841327", null)]
    [InlineData(Iban1, "ABC")]
    public async Task BankAccount_WithInvalidIbanOrSwift_IsRejected(string iban, string? swiftCode)
    {
        var account = await RegisterAsync();

        var response = await SendAsync(HttpMethod.Post, "/api/company-settings/bank-accounts/", account.Token,
            new { bankName = "Banka", iban, swiftCode });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DuplicateIban_InCompany_ReturnsConflict()
    {
        var account = await RegisterAsync();
        await SendAsync(HttpMethod.Post, "/api/company-settings/bank-accounts/", account.Token, new { bankName = "A", iban = Iban2 });

        var response = await SendAsync(HttpMethod.Post, "/api/company-settings/bank-accounts/", account.Token, new { bankName = "B", iban = Iban2 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task BankAccounts_AreIsolatedBetweenCompanies()
    {
        var account = await RegisterAsync();
        var secondToken = await SecondCompanyTokenAsync(account);
        var created = await SendAsync(HttpMethod.Post, "/api/company-settings/bank-accounts/", account.Token, new { bankName = "A", iban = Iban1 });
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        Assert.Empty(await GetJsonAsync("/api/company-settings/bank-accounts/", secondToken));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Put, $"/api/company-settings/bank-accounts/{id}", secondToken, new { bankName = "X", iban = Iban1 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Delete, $"/api/company-settings/bank-accounts/{id}", secondToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(HttpMethod.Post, "/api/company-settings/bank-accounts/", secondToken, new { bankName = "B", iban = Iban1 })).StatusCode);
    }

    // --- Document series ---

    [Fact]
    public async Task NewDefaultSeries_ReplacesPreviousDefault()
    {
        var account = await RegisterAsync();
        var first = await CreateSeriesAsync(account.Token, "abc", isDefault: true);
        var second = await CreateSeriesAsync(account.Token, "DEF", isDefault: true);

        var list = await GetJsonAsync("/api/company-settings/document-series/", account.Token);

        Assert.False(list.Single(s => s.GetProperty("id").GetString() == first).GetProperty("isDefault").GetBoolean());
        Assert.True(list.Single(s => s.GetProperty("id").GetString() == second).GetProperty("isDefault").GetBoolean());
        Assert.Contains(list, s => s.GetProperty("prefix").GetString() == "ABC");
    }

    [Theory]
    [InlineData("AB")]
    [InlineData("ABCD")]
    [InlineData("A-C")]
    public async Task InvalidPrefix_IsRejected(string prefix)
    {
        var account = await RegisterAsync();

        var response = await SendAsync(HttpMethod.Post, "/api/company-settings/document-series/", account.Token,
            new { documentType = 0, prefix, isDefault = true });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UsedSeries_KeepsItsPrefix_AndCannotBeDeleted()
    {
        var account = await RegisterAsync();
        var id = await CreateSeriesAsync(account.Token, "KUL", isDefault: true);
        await MarkUsedAsync(account, id);

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Put, $"/api/company-settings/document-series/{id}", account.Token,
            new { prefix = "YEN", isDefault = true, isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Delete, $"/api/company-settings/document-series/{id}", account.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Put, $"/api/company-settings/document-series/{id}", account.Token,
            new { prefix = "KUL", isDefault = false, isActive = false })).StatusCode);
    }

    [Fact]
    public async Task UnusedSeries_CanBeDeleted()
    {
        var account = await RegisterAsync();
        var id = await CreateSeriesAsync(account.Token, "SIL", isDefault: false);

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Delete, $"/api/company-settings/document-series/{id}", account.Token)).StatusCode);
    }

    [Fact]
    public async Task StartingNumber_IsWhatTheSeriesGivesFirst_AndDoesNotCountAsUse()
    {
        var account = await RegisterAsync();
        var id = await CreateSeriesAsync(account.Token, "BAS", isDefault: true);

        Assert.Equal(HttpStatusCode.OK, (await SetNextAsync(account, id, 500)).StatusCode);
        // Nothing has been issued, so a typo can still be corrected downwards.
        Assert.Equal(HttpStatusCode.OK, (await SetNextAsync(account, id, 101)).StatusCode);

        var series = Assert.Single(await GetJsonAsync("/api/company-settings/document-series/", account.Token));
        Assert.False(series.GetProperty("isUsed").GetBoolean());
        Assert.Equal(101, series.GetProperty("years")[0].GetProperty("nextNumber").GetInt64());
        Assert.Equal("BAS2026000000101", await AllocateAsync(account, 2026));
        Assert.Equal("BAS2027000000001", await AllocateAsync(account, 2027));
    }

    [Fact]
    public async Task AfterADocument_TheNextNumberOnlyMovesForward()
    {
        var account = await RegisterAsync();
        var id = await CreateSeriesAsync(account.Token, "ILR", isDefault: true);
        await SetNextAsync(account, id, 10);
        await AllocateAsync(account, 2026);

        Assert.Equal(HttpStatusCode.BadRequest, (await SetNextAsync(account, id, 10)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SetNextAsync(account, id, 50)).StatusCode);

        // Moving forward does not reopen the numbers below: the series stays used.
        Assert.Equal(HttpStatusCode.BadRequest, (await SetNextAsync(account, id, 20)).StatusCode);
        Assert.Equal("ILR2026000000050", await AllocateAsync(account, 2026));
    }

    [Fact]
    public async Task SeriesWithOnlyAStartingNumber_CanStillBeDeleted()
    {
        var account = await RegisterAsync();
        var id = await CreateSeriesAsync(account.Token, "SIL", isDefault: false);
        await SetNextAsync(account, id, 7);

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Delete, $"/api/company-settings/document-series/{id}", account.Token)).StatusCode);
    }

    [Fact]
    public async Task InactiveDefault_IsRejected()
    {
        var account = await RegisterAsync();
        var id = await CreateSeriesAsync(account.Token, "PAS", isDefault: true);

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Put, $"/api/company-settings/document-series/{id}", account.Token,
            new { prefix = "PAS", isDefault = true, isActive = false })).StatusCode);
    }

    [Fact]
    public async Task FirstSeriesOfAType_BecomesDefault_EvenWhenNotRequested()
    {
        var account = await RegisterAsync();
        var first = await CreateSeriesAsync(account.Token, "AAA", isDefault: false);
        var second = await CreateSeriesAsync(account.Token, "BBB", isDefault: false);
        var otherType = await SendAsync(HttpMethod.Post, "/api/company-settings/document-series/", account.Token,
            new { documentType = 1, prefix = "CCC", isDefault = false });
        Assert.Equal(HttpStatusCode.Created, otherType.StatusCode);

        var list = await GetJsonAsync("/api/company-settings/document-series/", account.Token);

        bool IsDefault(string id) => list.Single(s => s.GetProperty("id").GetString() == id).GetProperty("isDefault").GetBoolean();
        Assert.True(IsDefault(first));
        Assert.False(IsDefault(second));
        Assert.Contains(list, s => s.GetProperty("prefix").GetString() == "CCC" && s.GetProperty("isDefault").GetBoolean());
    }

    [Fact]
    public async Task ReactivatedSeries_BecomesDefault_WhenTheTypeHasNone()
    {
        var account = await RegisterAsync();
        var id = await CreateSeriesAsync(account.Token, "REA", isDefault: true);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Put, $"/api/company-settings/document-series/{id}", account.Token,
            new { prefix = "REA", isDefault = false, isActive = false })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Put, $"/api/company-settings/document-series/{id}", account.Token,
            new { prefix = "REA", isDefault = false, isActive = true })).StatusCode);

        var list = await GetJsonAsync("/api/company-settings/document-series/", account.Token);
        Assert.True(list.Single().GetProperty("isDefault").GetBoolean());
    }

    // --- E-invoice settings ---

    [Fact]
    public async Task EInvoicePassword_IsNeverReturned_AndStoredEncrypted()
    {
        var account = await RegisterAsync();

        var saved = await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", account.Token,
            new { provider = 1, username = "entegrator", password = "Cok-Gizli-123", isTestMode = true });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        var raw = await (await SendAsync(HttpMethod.Get, "/api/company-settings/einvoice/", account.Token)).Content.ReadAsStringAsync();
        Assert.DoesNotContain("Cok-Gizli-123", raw);
        Assert.DoesNotContain("encryptedPassword", raw, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"hasPassword\":true", raw);

        var stored = await PostgresFixture.ScalarAsync<string>(_fixture.MasterAdminConnection,
            $"""SELECT "EncryptedPassword" FROM master.company_einvoice_settings WHERE "CompanyId" = '{account.CompanyId}'""");
        Assert.DoesNotContain("Cok-Gizli-123", stored);
        Assert.StartsWith("v1.", stored);
    }

    [Fact]
    public async Task CredentialStore_ReturnsDecryptedPassword_AndUpdateKeepsIt()
    {
        var account = await RegisterAsync();
        await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", account.Token,
            new { provider = 2, username = "kullanici", password = "Ilk-Parola-1", isTestMode = false });

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", account.Token,
            new { provider = 2, username = "yeni-kullanici", isTestMode = true })).StatusCode);

        var credentials = await GetCredentialsAsync(account);
        Assert.NotNull(credentials);
        Assert.Equal("bien", credentials!.ProviderKey);
        Assert.Equal("yeni-kullanici", credentials.Username);
        Assert.Equal("Ilk-Parola-1", credentials.Password);
        Assert.True(credentials.IsTestMode);
        Assert.DoesNotContain("Ilk-Parola-1", credentials.ToString());
    }

    [Fact]
    public async Task NewPassword_ReplacesStoredOne()
    {
        var account = await RegisterAsync();
        await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", account.Token,
            new { provider = 1, username = "kullanici", password = "Eski-Parola-1" });

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", account.Token,
            new { provider = 1, username = "kullanici", password = "Yeni-Parola-2" })).StatusCode);

        Assert.Equal("Yeni-Parola-2", (await GetCredentialsAsync(account))!.Password);
    }

    [Fact]
    public async Task NewSettings_RequireAPassword()
    {
        var account = await RegisterAsync();

        var response = await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", account.Token,
            new { provider = 1, username = "kullanici", isTestMode = true });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task EncryptedPassword_CopiedToAnotherCompany_CannotBeDecrypted()
    {
        var victim = await RegisterAsync();
        var attacker = await RegisterAsync();
        await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", victim.Token, new { provider = 1, username = "v", password = "Kurban-Parola-1" });
        await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", attacker.Token, new { provider = 1, username = "a", password = "Saldirgan-1" });

        await PostgresFixture.ExecuteAsync(_fixture.MasterAdminConnection, $"""
            UPDATE master.company_einvoice_settings
            SET "EncryptedPassword" = (SELECT "EncryptedPassword" FROM master.company_einvoice_settings WHERE "CompanyId" = '{victim.CompanyId}')
            WHERE "CompanyId" = '{attacker.CompanyId}'
            """);

        await Assert.ThrowsAnyAsync<CryptographicException>(() => GetCredentialsAsync(attacker));
    }

    [Fact]
    public async Task EInvoiceSettings_ArePerCompany_AndCanBeDeleted()
    {
        var account = await RegisterAsync();
        var secondToken = await SecondCompanyTokenAsync(account);
        await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", account.Token, new { provider = 1, username = "a", password = "Parola-123" });

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Get, "/api/company-settings/einvoice/", secondToken)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Delete, "/api/company-settings/einvoice/", account.Token)).StatusCode);
        Assert.Null(await GetCredentialsAsync(account));
    }

    [Fact]
    public async Task InactiveSettings_AreNotHandedOut()
    {
        var account = await RegisterAsync();
        await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", account.Token,
            new { provider = 1, username = "a", password = "Parola-123", isActive = false });

        Assert.Null(await GetCredentialsAsync(account));
    }

    [Fact]
    public async Task Endpoints_RequirePermissions()
    {
        var account = await RegisterAsync();
        var token = await MemberTokenAsync(account, "customer.read");

        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, "/api/company-settings/einvoice/", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Get, "/api/company-settings/einvoice/", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Get, "/api/company-settings/bank-accounts/", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Post, "/api/company-settings/document-series/", token,
            new { documentType = 0, prefix = "XYZ" })).StatusCode);
    }

    [Fact]
    public async Task CompanyReader_CannotSeeEInvoiceSettings()
    {
        var account = await RegisterAsync();
        await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", account.Token, new { provider = 1, username = "a", password = "Parola-123" });
        var token = await MemberTokenAsync(account, "company.read", "company.update");

        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Get, "/api/company-settings/einvoice/", token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/company-settings/bank-accounts/", token)).StatusCode);
    }

    // --- Helpers ---

    private async Task<EInvoiceCredentials?> GetCredentialsAsync(Account account)
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IEInvoiceCredentialStore>()
            .GetActiveAsync(Guid.Parse(account.TenantId), Guid.Parse(account.CompanyId));
    }

    private Task MarkUsedAsync(Account account, string seriesId) =>
        PostgresFixture.ExecuteAsync(_fixture.AppAdminConnection, $"""
            INSERT INTO company_settings.document_series_counters ("SeriesId", "Year", "LastNumber", "TenantId", "CompanyId")
            VALUES ('{seriesId}', 2026, 1, '{account.TenantId}', '{account.CompanyId}')
            """);

    private async Task<string> AllocateAsync(Account account, int year)
    {
        var options = new DbContextOptionsBuilder<CompanySettingsDbContext>().UseNpgsql(_fixture.AppConnection).Options;
        await using var db = new CompanySettingsDbContext(options, new FixedContext(Guid.Parse(account.TenantId), Guid.Parse(account.CompanyId)));
        await using var transaction = await db.Database.BeginTransactionAsync();
        var number = await new DocumentNumberAllocator().AllocateAsync(DocumentType.EInvoice, year, transaction.GetDbTransaction());
        await transaction.CommitAsync();
        return number;
    }

    private sealed record FixedContext(Guid Tenant, Guid Company) : ITenantContext
    {
        public Guid? TenantId => Tenant;
        public Guid? CompanyId => Company;
        public Guid? BranchId => null;
        public bool IsAllBranchesScope => true;
        public void SetTenant(Guid tenantId) => throw new NotSupportedException();
        public void SetCompany(Guid companyId) => throw new NotSupportedException();
        public void SetBranch(Guid branchId) => throw new NotSupportedException();
        public void SetAllBranchesScope() { }
    }

    private Task<HttpResponseMessage> SetNextAsync(Account account, string seriesId, long nextNumber) =>
        SendAsync(HttpMethod.Put, $"/api/company-settings/document-series/{seriesId}/next-number", account.Token, new { year = 2026, nextNumber });

    private async Task<string> CreateSeriesAsync(string token, string prefix, bool isDefault)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/company-settings/document-series/", token, new { documentType = 0, prefix, isDefault });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    private async Task<List<JsonElement>> GetJsonAsync(string path, string token)
    {
        var response = await SendAsync(HttpMethod.Get, path, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
    }

    private async Task<string> SecondCompanyTokenAsync(Account account)
    {
        var created = await SendAsync(HttpMethod.Post, "/api/companies/", account.Token, new { name = "Ikinci" });
        var companyId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        var response = await SendAsync(HttpMethod.Post, "/api/identity/token", account.UserToken, new { tenantId = account.TenantId, companyId });
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
    }

    private async Task<string> MemberTokenAsync(Account account, params string[] permissions)
    {
        var role = await SendAsync(HttpMethod.Post, "/api/roles/", account.Token, new { name = "Rol " + Guid.NewGuid().ToString("N"), permissions });
        var roleId = (await role.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        var email = "u" + Guid.NewGuid().ToString("N") + "@test.local";
        var invitation = await SendAsync(HttpMethod.Post, "/api/invitations/", account.Token,
            new { email, assignments = new[] { new { roleId, companyId = (string?)null } } });
        var token = (await invitation.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        await _client.PostAsJsonAsync("/api/invitations/accept", new { token, password = "Test-Pass-1" });

        var login = await (await _client.PostAsJsonAsync("/api/identity/login", new { email, password = "Test-Pass-1" })).Content.ReadFromJsonAsync<JsonElement>();
        var exchange = await SendAsync(HttpMethod.Post, "/api/identity/token", login.GetProperty("userToken").GetString(), new { tenantId = account.TenantId });
        return (await exchange.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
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
            login = await (await _client.PostAsJsonAsync("/api/identity/login", new { email, password = "Test-Pass-1" })).Content.ReadFromJsonAsync<JsonElement>();
            return login.GetProperty("tenantMemberships").GetArrayLength() > 0;
        }, "tenant membership");

        var userToken = login.GetProperty("userToken").GetString()!;
        var tenantId = login.GetProperty("tenantMemberships")[0].GetProperty("tenantId").GetString()!;
        var exchange = await (await SendAsync(HttpMethod.Post, "/api/identity/token", userToken, new { tenantId })).Content.ReadFromJsonAsync<JsonElement>();
        return new Account(userToken, tenantId, exchange.GetProperty("companyId").GetString()!, exchange.GetProperty("accessToken").GetString()!);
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

    private sealed record Account(string UserToken, string TenantId, string CompanyId, string Token);
}
