using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class DashboardApiTests
{
    private const string Path = "/api/dashboard/summary";

    private readonly PostgresFixture _fixture;
    private readonly TestAccounts _accounts;

    public DashboardApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _accounts = new TestAccounts(fixture.Factory.CreateClient());
    }

    private static DateTime TurkeyToday => (DateTime.UtcNow + TimeSpan.FromHours(3)).Date;

    [Fact]
    public async Task Summary_CountsTheCompanysDocuments()
    {
        var account = await _accounts.RegisterAsync();
        await SeedAsync(account);

        var summary = await _accounts.GetJsonAsync(Path, account.Token);

        var awaiting = summary.GetProperty("incomingInvoicesAwaitingAnswer");
        Assert.Equal(2, awaiting.GetProperty("count").GetInt32());
        Assert.Equal(1, awaiting.GetProperty("expiringSoon").GetInt32());
        Assert.Equal(1, summary.GetProperty("incomingDespatchesAwaitingAnswer").GetInt32());
        Assert.Equal(2, summary.GetProperty("failedSubmissions").GetInt32());
        Assert.Equal(1, summary.GetProperty("draftInvoices").GetInt32());

        var sales = summary.GetProperty("thisMonthSales");
        Assert.Equal(1, sales.GetProperty("count").GetInt32());
        Assert.Equal(107.99m, sales.GetProperty("totalTry").GetDecimal());
        Assert.Equal("TRY", sales.GetProperty("byCurrency")[0].GetProperty("currency").GetString());
        var purchases = summary.GetProperty("thisMonthPurchases");
        Assert.Equal(1, purchases.GetProperty("count").GetInt32());
        Assert.Equal(120m, purchases.GetProperty("totalTry").GetDecimal());

        var monthly = summary.GetProperty("monthly").EnumerateArray().ToList();
        Assert.Equal(TurkeyToday.Month, monthly.Count);
        var thisMonth = monthly[^1];
        Assert.Equal(TurkeyToday.Month, thisMonth.GetProperty("month").GetInt32());
        Assert.Equal(1, thisMonth.GetProperty("salesInvoices").GetInt32());
        Assert.Equal(1, thisMonth.GetProperty("purchaseInvoices").GetInt32());
        Assert.Equal(0, thisMonth.GetProperty("outgoingDespatches").GetInt32());

        var recent = summary.GetProperty("recent").EnumerateArray().ToList();
        Assert.Equal(2, recent.Count(d => d.GetProperty("kind").GetString() == "outgoingInvoice"));
        Assert.Equal(3, recent.Count(d => d.GetProperty("kind").GetString() == "incomingInvoice"));
        Assert.Equal(2, recent.Count(d => d.GetProperty("kind").GetString() == "incomingDespatch"));
        Assert.Contains(recent, d => d.GetProperty("documentNumber").GetString() == "ARS" + TurkeyToday.Year + "000000001");
        Assert.Equal(
            recent.OrderByDescending(d => d.GetProperty("date").GetDateTime()).Select(d => d.GetProperty("id").GetString()),
            recent.Select(d => d.GetProperty("id").GetString())
        );

        // Another company of another tenant sees none of it.
        var other = await _accounts.RegisterAsync();
        var empty = await _accounts.GetJsonAsync(Path, other.Token);
        Assert.Equal(0, empty.GetProperty("incomingInvoicesAwaitingAnswer").GetProperty("count").GetInt32());
        Assert.Equal(0, empty.GetProperty("draftInvoices").GetInt32());
        Assert.Empty(empty.GetProperty("recent").EnumerateArray());
    }

    [Fact]
    public async Task Summary_CountsADespatchInTheMonthItIsInTurkey()
    {
        var account = await _accounts.RegisterAsync();
        Assert.Equal(HttpStatusCode.Created, (await _accounts.SendAsync(HttpMethod.Post, "/api/company-settings/document-series/",
            account.Token, new { documentType = 2, prefix = "IRS", isDefault = true })).StatusCode);

        // Half past midnight on the first of this month in Turkey, which in UTC is still last month.
        var date = new DateTime(TurkeyToday.Year, TurkeyToday.Month, 1, 0, 30, 0, DateTimeKind.Utc) - TimeSpan.FromHours(3);
        var created = await _accounts.SendAsync(HttpMethod.Post, "/api/finance/despatches", account.Token, new
        {
            despatchDate = date,
            shipmentDate = date,
            party = new
            {
                taxNumber = "1234567890", name = "Alıcı A.Ş.", taxOffice = "Kadıköy", city = "İstanbul", district = "Kadıköy",
                addressLine = "Moda Cd. 1", pkAlias = "urn:mail:irsaliyepk@alici.com"
            },
            transport = new { driverName = "Ali", driverSurname = "Yılmaz", driverIdNumber = "10000000146", vehiclePlate = "34 abc 123" },
            deliveryPostalCode = "34710",
            lines = new[] { new { productId = (Guid?)null, description = "Ürün", quantity = 1m, unitCode = "C62" } }
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var issued = await _accounts.SendAsync(HttpMethod.Post, $"/api/finance/despatches/{id}/issue", account.Token);
        Assert.True(issued.StatusCode == HttpStatusCode.OK, await issued.Content.ReadAsStringAsync());

        var monthly = (await _accounts.GetJsonAsync(Path, account.Token)).GetProperty("monthly").EnumerateArray().ToList();

        Assert.Equal(1, monthly[^1].GetProperty("outgoingDespatches").GetInt32());
    }

    [Fact]
    public async Task Summary_LeavesOutWhatTheUserMayNotSee()
    {
        var account = await _accounts.RegisterAsync();
        await SeedAsync(account);

        var financeOnly = await _accounts.GetJsonAsync(Path, await _accounts.MemberTokenAsync(account, "finance.read"));
        Assert.Equal(JsonValueKind.Null, financeOnly.GetProperty("incomingInvoicesAwaitingAnswer").ValueKind);
        Assert.Equal(JsonValueKind.Null, financeOnly.GetProperty("failedSubmissions").ValueKind);
        Assert.Equal(1, financeOnly.GetProperty("draftInvoices").GetInt32());
        Assert.All(
            financeOnly.GetProperty("recent").EnumerateArray(),
            d => Assert.StartsWith("outgoing", d.GetProperty("kind").GetString())
        );

        var eDocumentsOnly = await _accounts.GetJsonAsync(Path, await _accounts.MemberTokenAsync(account, "einvoice.read"));
        Assert.Equal(JsonValueKind.Null, eDocumentsOnly.GetProperty("draftInvoices").ValueKind);
        Assert.Equal(JsonValueKind.Null, eDocumentsOnly.GetProperty("thisMonthSales").ValueKind);
        Assert.Empty(eDocumentsOnly.GetProperty("monthly").EnumerateArray());
        Assert.Equal(2, eDocumentsOnly.GetProperty("failedSubmissions").GetInt32());
        Assert.All(
            eDocumentsOnly.GetProperty("recent").EnumerateArray(),
            d => Assert.StartsWith("incoming", d.GetProperty("kind").GetString())
        );

        var neither = await _accounts.MemberTokenAsync(account, "customer.read");
        Assert.Equal(HttpStatusCode.Forbidden, (await _accounts.SendAsync(HttpMethod.Get, Path, neither)).StatusCode);
    }

    /// <summary>Each card opens a list with these filters; the list must find as many as the card shows.</summary>
    [Fact]
    public async Task Counters_MatchTheListsTheirCardsOpen()
    {
        var account = await _accounts.RegisterAsync();
        await SeedAsync(account);
        var summary = await _accounts.GetJsonAsync(Path, account.Token);

        async Task<int> CountAsync(string url) =>
            (await _accounts.GetJsonAsync(url, account.Token)).GetProperty("totalCount").GetInt32();
        int Counter(string name) => summary.GetProperty(name).GetInt32();
        int Nested(string name) => summary.GetProperty(name).GetProperty("count").GetInt32();

        Assert.Equal(Nested("incomingInvoicesAwaitingAnswer"), await CountAsync("/api/einvoice/inbox?status=2"));
        Assert.Equal(Counter("incomingDespatchesAwaitingAnswer"), await CountAsync("/api/einvoice/despatch-inbox?status=1"));
        Assert.Equal(Counter("failedSubmissions"), await CountAsync("/api/einvoice/submissions?status=5,6"));
        Assert.Equal(Counter("draftInvoices"), await CountAsync("/api/finance/invoices?invoiceType=0&status=0"));

        var first = new DateTime(TurkeyToday.Year, TurkeyToday.Month, 1);
        var month = string.Create(
            CultureInfo.InvariantCulture,
            $"from={first:yyyy-MM-dd}&to={first.AddMonths(1).AddDays(-1):yyyy-MM-dd}"
        );
        Assert.Equal(Nested("thisMonthSales"), await CountAsync($"/api/finance/invoices?invoiceType=0&status=1&{month}"));
        Assert.Equal(Nested("thisMonthPurchases"), await CountAsync($"/api/finance/invoices?invoiceType=1&status=1&{month}"));
    }

    /// <summary>
    /// One issued and one draft sale, one issued purchase, three incoming invoices (two awaiting an answer, one of
    /// them near its deadline), two incoming despatches (one awaiting receipt) and three submissions (two failed).
    /// </summary>
    private async Task SeedAsync(TestAccounts.Account account)
    {
        var token = account.Token;
        var date = TurkeyToday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Assert.Equal(
            HttpStatusCode.Created,
            (
                await _accounts.SendAsync(
                    HttpMethod.Post,
                    "/api/company-settings/document-series/",
                    token,
                    new
                    {
                        documentType = 1,
                        prefix = "ARS",
                        isDefault = true
                    }
                )
            ).StatusCode
        );

        var issued = await CreateInvoiceAsync(token, Sale(date));
        Assert.Equal(
            HttpStatusCode.OK,
            (await _accounts.SendAsync(HttpMethod.Post, $"/api/finance/invoices/{issued}/issue", token)).StatusCode
        );
        await CreateInvoiceAsync(token, Sale(date));
        var purchase = await CreateInvoiceAsync(
            token,
            new
            {
                invoiceType = 1,
                invoiceDate = date,
                documentType = 0,
                party = Party(),
                lines = new[]
                {
                    new
                    {
                        description = "Malzeme",
                        quantity = 1m,
                        unitPrice = 100m,
                        vatRate = 20m
                    }
                },
            }
        );
        Assert.Equal(
            HttpStatusCode.OK,
            (
                await _accounts.SendAsync(
                    HttpMethod.Post,
                    $"/api/finance/invoices/{purchase}/issue",
                    token,
                    new { documentNumber = "TED2026000000001" }
                )
            ).StatusCode
        );

        var now = DateTime.UtcNow;
        var ids = $"'{account.TenantId}', '{account.CompanyId}'";
        await PostgresFixture.ExecuteAsync(
            _fixture.AppAdminConnection,
            $"""
            INSERT INTO einvoice.incoming_invoices ("Id", "TenantId", "CompanyId", "ProviderKey", "Ettn", "DocumentNumber",
                "Profile", "IssueDate", "ReceivedAt", "SenderTaxNumber", "SenderName", "Currency", "TaxExclusiveAmount",
                "TaxTotal", "PayableAmount", "Status", "FirstSeenAt", "LastSyncedAt")
            VALUES
                ('{Guid.NewGuid()}', {ids}, 'mysoft', '{Guid.NewGuid()}', 'GLN2026000000001', 'TICARIFATURA', '{date}',
                 '{Sql(now.AddDays(-7))}', '1111111111', 'Tedarikçi A', 'TRY', 100, 20, 120, 2, '{Sql(now)}', '{Sql(now)}'),
                ('{Guid.NewGuid()}', {ids}, 'mysoft', '{Guid.NewGuid()}', 'GLN2026000000002', 'TICARIFATURA', '{date}',
                 '{Sql(now.AddHours(-1))}', '1111111111', 'Tedarikçi A', 'TRY', 100, 20, 120, 2, '{Sql(now)}', '{Sql(now)}'),
                ('{Guid.NewGuid()}', {ids}, 'mysoft', '{Guid.NewGuid()}', 'GLN2026000000003', 'TEMELFATURA', '{date}',
                 '{Sql(now.AddDays(-1))}', '2222222222', 'Tedarikçi B', 'TRY', 100, 20, 120, 1, '{Sql(now)}', '{Sql(now)}');
            INSERT INTO einvoice.incoming_despatches ("Id", "TenantId", "CompanyId", "ProviderKey", "Ettn", "DocumentNumber",
                "IssueDate", "ReceivedAt", "SenderTaxNumber", "SenderName", "Status", "FirstSeenAt", "LastSyncedAt")
            VALUES
                ('{Guid.NewGuid()}', {ids}, 'mysoft', '{Guid.NewGuid()}', 'IRS2026000000001', '{date}', '{Sql(now.AddHours(-2))}',
                 '1111111111', 'Tedarikçi A', 1, '{Sql(now)}', '{Sql(now)}'),
                ('{Guid.NewGuid()}', {ids}, 'mysoft', '{Guid.NewGuid()}', 'IRS2026000000002', '{date}', '{Sql(now.AddHours(-3))}',
                 '1111111111', 'Tedarikçi A', 2, '{Sql(now)}', '{Sql(now)}');
            INSERT INTO einvoice.submissions ("Id", "TenantId", "CompanyId", "InvoiceId", "ProviderKey", "Ettn", "DocumentNumber",
                "DocumentKind", "AwaitsBuyerAnswer", "Status", "SendAttempts", "StatusChecks", "QueuedAt")
            VALUES
                ('{Guid.NewGuid()}', {ids}, '{Guid.NewGuid()}', 'mysoft', '{Guid.NewGuid()}', 'X1', 2, false, 6, 3, 0, '{Sql(
                now
            )}'),
                ('{Guid.NewGuid()}', {ids}, '{Guid.NewGuid()}', 'mysoft', '{Guid.NewGuid()}', 'X2', 1, true, 5, 1, 1, '{Sql(
                now
            )}'),
                ('{Guid.NewGuid()}', {ids}, '{Guid.NewGuid()}', 'mysoft', '{Guid.NewGuid()}', 'X3', 1, true, 4, 1, 1, '{Sql(
                now
            )}');
            """
        );
    }

    private static string Sql(DateTime utc) => utc.ToString("yyyy-MM-dd HH:mm:ss'+00'", CultureInfo.InvariantCulture);

    private static object Party() =>
        new
        {
            taxNumber = "1234567890",
            name = "Alıcı A.Ş.",
            taxOffice = "Kadıköy",
            city = "İstanbul",
            district = "Kadıköy",
            addressLine = "Moda Cd. 1",
        };

    private static object Sale(string date) =>
        new
        {
            invoiceType = 0,
            invoiceDate = date,
            documentType = 2,
            party = Party(),
            lines = new[]
            {
                new
                {
                    description = "Ürün",
                    quantity = 3m,
                    unitPrice = 33.33m,
                    vatRate = 20m,
                    discountRate = 10m
                }
            },
        };

    private async Task<string> CreateInvoiceAsync(string token, object invoice)
    {
        var response = await _accounts.SendAsync(HttpMethod.Post, "/api/finance/invoices", token, invoice);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }
}
