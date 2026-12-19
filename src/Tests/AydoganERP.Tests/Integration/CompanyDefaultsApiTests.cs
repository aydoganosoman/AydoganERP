using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class CompanyDefaultsApiTests
{
    private const string Path = "/api/company-settings/defaults/";

    private readonly PostgresFixture _fixture;
    private readonly TestAccounts _accounts;

    public CompanyDefaultsApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _accounts = new TestAccounts(fixture.Factory.CreateClient());
    }

    [Fact]
    public async Task StockFollowsDocuments_IsOnUntilTheCompanyTurnsItOff()
    {
        var account = await _accounts.RegisterAsync();
        Assert.True((await _accounts.GetJsonAsync(Path, account.Token)).GetProperty("stockFollowsDocuments").GetBoolean());

        await _accounts.SendAsync(HttpMethod.Put, Path, account.Token, new { defaultUnitCode = "C62", stockFollowsDocuments = false });
        Assert.False((await _accounts.GetJsonAsync(Path, account.Token)).GetProperty("stockFollowsDocuments").GetBoolean());

        await _accounts.SendAsync(HttpMethod.Put, Path, account.Token, new { defaultUnitCode = "C62", stockFollowsDocuments = true });
        Assert.True((await _accounts.GetJsonAsync(Path, account.Token)).GetProperty("stockFollowsDocuments").GetBoolean());
    }

    [Fact]
    public async Task Defaults_AreStandardUntilSaved_ThenKeptPerCompany()
    {
        var account = await _accounts.RegisterAsync();

        var standard = await _accounts.GetJsonAsync(Path, account.Token);
        Assert.Equal(20m, standard.GetProperty("defaultVatRate").GetDecimal());
        Assert.Equal("C62", standard.GetProperty("defaultUnitCode").GetString());
        Assert.Equal(0, standard.GetProperty("defaultCurrency").GetInt32());
        Assert.Equal(1, standard.GetProperty("defaultInvoiceScenario").GetInt32());
        Assert.Equal(JsonValueKind.Null, standard.GetProperty("defaultSalesDueDays").ValueKind);

        var saved = await _accounts.SendAsync(
            HttpMethod.Put,
            Path,
            account.Token,
            new
            {
                defaultVatRate = 10m,
                defaultPriceIncludesVat = true,
                defaultUnitCode = "kgm",
                defaultCurrency = 2,
                defaultInvoiceScenario = 2,
                defaultSalesDueDays = 30,
            }
        );
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        var read = await _accounts.GetJsonAsync(Path, account.Token);
        Assert.Equal(10m, read.GetProperty("defaultVatRate").GetDecimal());
        Assert.True(read.GetProperty("defaultPriceIncludesVat").GetBoolean());
        Assert.Equal("KGM", read.GetProperty("defaultUnitCode").GetString());
        Assert.Equal(2, read.GetProperty("defaultCurrency").GetInt32());
        Assert.Equal(2, read.GetProperty("defaultInvoiceScenario").GetInt32());
        Assert.Equal(30, read.GetProperty("defaultSalesDueDays").GetInt32());

        // Saving again updates the one row of the company.
        await _accounts.SendAsync(HttpMethod.Put, Path, account.Token, new { defaultVatRate = 1m, defaultUnitCode = "C62" });
        Assert.Equal(1m, (await _accounts.GetJsonAsync(Path, account.Token)).GetProperty("defaultVatRate").GetDecimal());
        Assert.Equal(
            1L,
            await PostgresFixture.ScalarAsync<long>(
                _fixture.AppAdminConnection,
                $"SELECT count(*) FROM company_settings.company_defaults WHERE \"TenantId\" = '{account.TenantId}'"
            )
        );

        // Another tenant still sees the standard defaults.
        var other = await _accounts.RegisterAsync();
        Assert.Equal(20m, (await _accounts.GetJsonAsync(Path, other.Token)).GetProperty("defaultVatRate").GetDecimal());
    }

    [Theory]
    [InlineData(101, "C62", 0, 1, null)]
    [InlineData(-1, "C62", 0, 1, null)]
    [InlineData(20, "", 0, 1, null)]
    [InlineData(20, "C62", 9, 1, null)]
    [InlineData(20, "C62", 0, 6, null)]
    [InlineData(20, "C62", 0, 1, 366)]
    [InlineData(20, "C62", 0, 1, -1)]
    public async Task OutOfRangeDefaults_AreRejected(int vatRate, string unitCode, int currency, int scenario, int? dueDays)
    {
        var account = await _accounts.RegisterAsync();

        var response = await _accounts.SendAsync(
            HttpMethod.Put,
            Path,
            account.Token,
            new
            {
                defaultVatRate = (decimal)vatRate,
                defaultUnitCode = unitCode,
                defaultCurrency = currency,
                defaultInvoiceScenario = scenario,
                defaultSalesDueDays = dueDays,
            }
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task InvoiceWriters_CanReadTheDefaults_ButOnlyCompanyEditorsChangeThem()
    {
        var account = await _accounts.RegisterAsync();
        var writer = await _accounts.MemberTokenAsync(account, "finance.create");
        var stranger = await _accounts.MemberTokenAsync(account, "customer.read");

        Assert.Equal(HttpStatusCode.OK, (await _accounts.SendAsync(HttpMethod.Get, Path, writer)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await _accounts.SendAsync(HttpMethod.Put, Path, writer, new { defaultVatRate = 1m, defaultUnitCode = "C62" })
            ).StatusCode
        );
        Assert.Equal(HttpStatusCode.Forbidden, (await _accounts.SendAsync(HttpMethod.Get, Path, stranger)).StatusCode);
    }
}
