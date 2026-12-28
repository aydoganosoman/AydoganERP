using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AydoganERP.Tests.Integration;

/// <summary>
/// End-to-end integration tests for Phase 3 requirements (customer balance snapshots via RabbitMQ,
/// company main bank cards with sub-account counts, branch-cash default pairing, and customer
/// product breakdown / profitability reports) against real PostgreSQL (RLS) and RabbitMQ via
/// <see cref="PostgresFixture"/>.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class Phase3E2EApiTests
{
    private readonly HttpClient _client;
    private readonly TestAccounts _accounts;

    public Phase3E2EApiTests(PostgresFixture fixture)
    {
        _client = fixture.Factory.CreateClient();
        _accounts = new TestAccounts(_client);
    }

    // ── 1. Customer Balance Snapshot via Real RabbitMQ Outbox -> Inbox + Filters & Sorting ───────

    [Fact]
    public async Task Customers_BalanceSnapshotSyncViaRabbitMq_FiltersAndSortsOnPostgres()
    {
        var account = await ReadyAccountAsync();

        var cities = (await _accounts.GetJsonAsync("/api/system-reference/cities", account.Token))
            .EnumerateArray()
            .ToList();
        Assert.True(cities.Count >= 2);
        var cityA = cities[0].GetProperty("id").GetGuid();
        var cityB = cities[1].GetProperty("id").GetGuid();

        var c1Id = await CreateCustomerIdAsync(account.Token, "Alfa Ticaret A.Ş.", partyType: 2, cityId: cityA, taxNumber: "1234567890");
        var c2Id = await CreateCustomerIdAsync(account.Token, "Bora Yılmaz", partyType: 1, cityId: cityB, taxNumber: "12345678901", name: "Bora", surName: "Yılmaz");
        var c3Id = await CreateCustomerIdAsync(account.Token, "Cemre Lojistik Ltd.", partyType: 2, cityId: cityA, taxNumber: "2234567890");

        var entryDate = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc);

        // C1: Debit opening balance 1000 TRY -> balance = +1000
        var c1OpenRes = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/finance/customers/{c1Id}/opening-balance",
            account.Token,
            new
            {
                entryDate,
                direction = 1, // Debit
                amount = 1000m,
                currency = "TRY",
                description = "C1 açılış borç"
            });
        Assert.True(c1OpenRes.StatusCode == HttpStatusCode.OK, await c1OpenRes.Content.ReadAsStringAsync());

        // C2: Credit opening balance 600 TRY -> balance = -600
        var c2OpenRes = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/finance/customers/{c2Id}/opening-balance",
            account.Token,
            new
            {
                entryDate,
                direction = 2, // Credit
                amount = 600m,
                currency = "TRY",
                description = "C2 açılış alacak"
            });
        Assert.True(c2OpenRes.StatusCode == HttpStatusCode.OK, await c2OpenRes.Content.ReadAsStringAsync());

        // Poll until RabbitMQ delivers CustomerBalanceChangedIntegrationEvent for both C1 and C2
        List<JsonElement> debitItems = [];
        List<JsonElement> creditItems = [];
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            var debitRes = await _accounts.SendAsync(HttpMethod.Get, "/api/customers?balanceStatus=debit", account.Token);
            var creditRes = await _accounts.SendAsync(HttpMethod.Get, "/api/customers?balanceStatus=credit", account.Token);
            if (debitRes.StatusCode != HttpStatusCode.OK || creditRes.StatusCode != HttpStatusCode.OK)
            {
                return false;
            }

            debitItems = (await debitRes.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("items").EnumerateArray().ToList();
            creditItems = (await creditRes.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("items").EnumerateArray().ToList();

            return debitItems.Any(x => x.GetProperty("id").GetGuid() == c1Id)
                && creditItems.Any(x => x.GetProperty("id").GetGuid() == c2Id);
        }, "customer balance snapshots synced via RabbitMQ");

        // balanceStatus=debit -> C1 with debitTotal=1000, creditTotal=0, balance=1000, currencyBalances populated
        var c1Debit = Assert.Single(debitItems);
        Assert.Equal(c1Id, c1Debit.GetProperty("id").GetGuid());
        Assert.Equal(1000m, c1Debit.GetProperty("debitTotal").GetDecimal());
        Assert.Equal(0m, c1Debit.GetProperty("creditTotal").GetDecimal());
        Assert.Equal(1000m, c1Debit.GetProperty("balance").GetDecimal());
        var c1Currencies = c1Debit.GetProperty("currencyBalances").EnumerateArray().ToList();
        Assert.NotEmpty(c1Currencies);
        Assert.Contains(c1Currencies, cb =>
            cb.GetProperty("currency").GetString() == "TRY"
            && cb.GetProperty("balance").GetDecimal() == 1000m);

        // balanceStatus=credit -> C2 with balance=-600
        var c2Credit = Assert.Single(creditItems);
        Assert.Equal(c2Id, c2Credit.GetProperty("id").GetGuid());
        Assert.Equal(-600m, c2Credit.GetProperty("balance").GetDecimal());

        // balanceStatus=zero -> C3 with balance=0
        var zeroItems = (await _accounts.GetJsonAsync("/api/customers?balanceStatus=zero", account.Token))
            .GetProperty("items").EnumerateArray().ToList();
        var c3Zero = Assert.Single(zeroItems);
        Assert.Equal(c3Id, c3Zero.GetProperty("id").GetGuid());
        Assert.Equal(0m, c3Zero.GetProperty("balance").GetDecimal());

        // cityId={cityA}&partyType=2&sortBy=balance&sortDesc=true -> [C1, C3]
        var filteredSorted = (await _accounts.GetJsonAsync(
                $"/api/customers?cityId={cityA}&partyType=2&sortBy=balance&sortDesc=true",
                account.Token))
            .GetProperty("items").EnumerateArray().ToList();
        Assert.Equal([c1Id, c3Id], filteredSorted.Select(x => x.GetProperty("id").GetGuid()));

        // sortBy=cityName&sortDesc=false executes cleanly and returns all 3
        var byCityName = (await _accounts.GetJsonAsync("/api/customers?sortBy=cityName&sortDesc=false", account.Token))
            .GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(3, byCityName.Count);
        Assert.All(byCityName, x => Assert.False(string.IsNullOrWhiteSpace(x.GetProperty("cityName").GetString())));

        // sortBy=customerName&sortDesc=false -> [Alfa, Bora, Cemre]
        var byCustomerName = (await _accounts.GetJsonAsync("/api/customers?sortBy=customerName&sortDesc=false", account.Token))
            .GetProperty("items").EnumerateArray().ToList();
        Assert.Equal([c1Id, c2Id, c3Id], byCustomerName.Select(x => x.GetProperty("id").GetGuid()));
    }

    // ── 2. Main Bank Card (CompanyBank) + Sub-Account Counts ──────────────────────────────────────

    [Fact]
    public async Task CompanyBanks_CrudDuplicateRejectionSubAccountCountsAndFilters()
    {
        var account = await ReadyAccountAsync();

        // Create Akbank (0046, active)
        var akbankRes = await SendIdempotentAsync(HttpMethod.Post, "/api/finance/banks", account.Token, new
        {
            bankCode = "0046",
            bankName = "Akbank",
            branchName = "Beşiktaş",
            branchCode = "101",
            officerName = "Ayşe Demir",
            phone = "02121112233",
            email = "ayse@akbank.example",
            creditLimit = 500000m,
            posLimit = 250000m,
            notes = "Ana çalışma bankası",
            isActive = true
        });
        Assert.True(akbankRes.StatusCode == HttpStatusCode.Created, await akbankRes.Content.ReadAsStringAsync());
        var akbankId = (await akbankRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // Create Ziraat (0010, inactive)
        var ziraatRes = await SendIdempotentAsync(HttpMethod.Post, "/api/finance/banks", account.Token, new
        {
            bankCode = "0010",
            bankName = "Ziraat Bankası",
            branchName = "Ulus",
            isActive = false
        });
        Assert.True(ziraatRes.StatusCode == HttpStatusCode.Created, await ziraatRes.Content.ReadAsStringAsync());
        var ziraatId = (await ziraatRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // Duplicate bankCode rejected with 400
        var dupRes = await SendIdempotentAsync(HttpMethod.Post, "/api/finance/banks", account.Token, new
        {
            bankCode = "0046",
            bankName = "Akbank Kopya",
            isActive = true
        });
        Assert.Equal(HttpStatusCode.BadRequest, dupRes.StatusCode);

        // Update Akbank
        var updateRes = await _accounts.SendAsync(HttpMethod.Put, $"/api/finance/banks/{akbankId}", account.Token, new
        {
            bankName = "Akbank T.A.Ş.",
            branchName = "Beşiktaş Ticari",
            branchCode = "102",
            officerName = "Mehmet Kaya",
            phone = "02129998877",
            email = "mehmet@akbank.example",
            creditLimit = 750000m,
            posLimit = 300000m,
            notes = "Güncellendi",
            isActive = true
        });
        Assert.True(updateRes.StatusCode == HttpStatusCode.OK, await updateRes.Content.ReadAsStringAsync());
        var updatedAkbank = await updateRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Akbank T.A.Ş.", updatedAkbank.GetProperty("bankName").GetString());
        Assert.Equal("Beşiktaş Ticari", updatedAkbank.GetProperty("branchName").GetString());
        Assert.Equal(750000m, updatedAkbank.GetProperty("creditLimit").GetDecimal());

        // Create 5 sub-accounts: 3 linked via bankProfileId, 2 via fallback bankCode="0046"
        await CreateFinancialAccountAsync(account.Token, new
        {
            name = "Akbank TL Vadesiz",
            accountType = 1, // Bank
            currency = "TRY",
            bankProfileId = akbankId
        });
        await CreateFinancialAccountAsync(account.Token, new
        {
            name = "Akbank Sanal POS",
            accountType = 2, // Pos
            currency = "TRY",
            bankProfileId = akbankId
        });
        await CreateFinancialAccountAsync(account.Token, new
        {
            name = "Akbank Kurumsal KK",
            accountType = 3, // CreditCard
            currency = "TRY",
            bankProfileId = akbankId
        });
        await CreateFinancialAccountAsync(account.Token, new
        {
            name = "Akbank Çek Tahsil",
            accountType = 5, // CheckCollection
            currency = "TRY",
            bankCode = "0046"
        });
        await CreateFinancialAccountAsync(account.Token, new
        {
            name = "Akbank Çek Teminat",
            accountType = 6, // CheckCollateral
            currency = "TRY",
            bankCode = "0046"
        });

        // Verify sub-account counts on GET /api/finance/banks/{id}
        var akbankDetail = await _accounts.GetJsonAsync($"/api/finance/banks/{akbankId}", account.Token);
        Assert.Equal(1, akbankDetail.GetProperty("bankAccountCount").GetInt32());
        Assert.Equal(1, akbankDetail.GetProperty("posCount").GetInt32());
        Assert.Equal(1, akbankDetail.GetProperty("creditCardCount").GetInt32());
        Assert.Equal(2, akbankDetail.GetProperty("checkAccountCount").GetInt32());
        Assert.Equal(5, akbankDetail.GetProperty("totalSubAccountCount").GetInt32());

        // Verify filters & sorting on GET /api/finance/banks
        var activeOnly = (await _accounts.GetJsonAsync("/api/finance/banks?isActive=true", account.Token))
            .EnumerateArray().ToList();
        Assert.Equal([akbankId], activeOnly.Select(x => x.GetProperty("id").GetGuid()));

        var searchZiraat = (await _accounts.GetJsonAsync("/api/finance/banks?q=ziraat", account.Token))
            .EnumerateArray().ToList();
        Assert.Equal([ziraatId], searchZiraat.Select(x => x.GetProperty("id").GetGuid()));

        var sortCodeAsc = (await _accounts.GetJsonAsync("/api/finance/banks?sortBy=bankCode&sortDesc=false", account.Token))
            .EnumerateArray().ToList();
        Assert.Equal(["0010", "0046"], sortCodeAsc.Select(x => x.GetProperty("bankCode").GetString()));

        var sortNameDesc = (await _accounts.GetJsonAsync("/api/finance/banks?sortBy=bankName&sortDesc=true", account.Token))
            .EnumerateArray().ToList();
        Assert.Equal([ziraatId, akbankId], sortNameDesc.Select(x => x.GetProperty("id").GetGuid()));
    }

    // ── 3. Branch-Cash Account Pairing & Default Enforcement ──────────────────────────────────────

    [Fact]
    public async Task BranchCashPairing_DefaultEnforcementMoveBranchAndBranchDefaultCashAccount()
    {
        var account = await ReadyAccountAsync();

        var initialBranches = (await _accounts.GetJsonAsync("/api/branches", account.Token))
            .EnumerateArray().ToList();
        var defaultBranch = initialBranches.Single(b => b.GetProperty("isDefault").GetBoolean());
        var defaultBranchId = defaultBranch.GetProperty("id").GetGuid();

        // Create second branch
        var branch2Res = await _accounts.SendAsync(HttpMethod.Post, "/api/branches", account.Token, new
        {
            code = "SUB-02",
            name = "Anadolu Şubesi",
            type = 1 // Branch
        });
        Assert.True(branch2Res.StatusCode == HttpStatusCode.Created, await branch2Res.Content.ReadAsStringAsync());
        var branch2 = await branch2Res.Content.ReadFromJsonAsync<JsonElement>();
        var branch2Id = branch2.GetProperty("id").GetGuid();

        // Create two Cash accounts in default branch
        var cash1 = await CreateFinancialAccountAsync(account.Token, new
        {
            name = "Merkez Kasa 1",
            accountType = 0, // Cash
            currency = "TRY",
            branchId = defaultBranchId
        });
        var cash1Id = cash1.GetProperty("id").GetGuid();

        var cash2 = await CreateFinancialAccountAsync(account.Token, new
        {
            name = "Merkez Kasa 2",
            accountType = 0, // Cash
            currency = "TRY",
            branchId = defaultBranchId
        });
        var cash2Id = cash2.GetProperty("id").GetGuid();

        // Wait until default branch snapshot is synced to Finance via RabbitMQ
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            var res = await _accounts.SendAsync(HttpMethod.Get, $"/api/finance/accounts/{cash1Id}", account.Token);
            if (res.StatusCode != HttpStatusCode.OK)
            {
                return false;
            }

            var dto = await res.Content.ReadFromJsonAsync<JsonElement>();
            return dto.GetProperty("branchCode").ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(dto.GetProperty("branchCode").GetString());
        }, "default branch snapshot synced to Finance");

        // Set cash1 as default -> verify isDefault=true and branchCode/branchName populated
        var setDefault1Res = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/finance/accounts/{cash1Id}/set-default",
            account.Token);
        Assert.True(setDefault1Res.StatusCode == HttpStatusCode.OK, await setDefault1Res.Content.ReadAsStringAsync());
        var cash1Default = await setDefault1Res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(cash1Default.GetProperty("isDefault").GetBoolean());
        Assert.Equal(defaultBranch.GetProperty("code").GetString(), cash1Default.GetProperty("branchCode").GetString());
        Assert.Equal(defaultBranch.GetProperty("name").GetString(), cash1Default.GetProperty("branchName").GetString());

        // Set cash2 as default -> cash2.isDefault=true, cash1.isDefault=false (partial unique index)
        var setDefault2Res = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/finance/accounts/{cash2Id}/set-default",
            account.Token);
        Assert.True(setDefault2Res.StatusCode == HttpStatusCode.OK, await setDefault2Res.Content.ReadAsStringAsync());
        var cash2Default = await setDefault2Res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(cash2Default.GetProperty("isDefault").GetBoolean());

        var cash1After = await _accounts.GetJsonAsync($"/api/finance/accounts/{cash1Id}", account.Token);
        Assert.False(cash1After.GetProperty("isDefault").GetBoolean());

        // Exchange token with allBranches=true to inspect accounts across both branches after moving cash1
        var exchangeRes = await _accounts.SendAsync(HttpMethod.Post, "/api/identity/token", account.UserToken, new
        {
            tenantId = Guid.Parse(account.TenantId),
            companyId = Guid.Parse(account.CompanyId),
            allBranches = true
        });
        Assert.True(exchangeRes.StatusCode == HttpStatusCode.OK, await exchangeRes.Content.ReadAsStringAsync());
        var allBranchesToken = (await exchangeRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;

        // Move cash1 to branch2 (wait until branch2 snapshot has synced via RabbitMQ)
        var moveRes = await _accounts.SendAsync(HttpMethod.Put, $"/api/finance/accounts/{cash1Id}", account.Token, new
        {
            name = "Anadolu Kasa 1",
            branchId = branch2Id
        });
        Assert.True(moveRes.StatusCode == HttpStatusCode.OK, await moveRes.Content.ReadAsStringAsync());

        JsonElement cash1Moved = default;
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            var res = await _accounts.SendAsync(HttpMethod.Get, $"/api/finance/accounts/{cash1Id}", allBranchesToken);
            if (res.StatusCode != HttpStatusCode.OK)
            {
                return false;
            }

            cash1Moved = await res.Content.ReadFromJsonAsync<JsonElement>();
            return cash1Moved.GetProperty("branchId").ValueKind != JsonValueKind.Null
                && cash1Moved.GetProperty("branchId").GetGuid() == branch2Id
                && cash1Moved.GetProperty("branchCode").ValueKind == JsonValueKind.String
                && cash1Moved.GetProperty("branchCode").GetString() == "SUB-02";
        }, "second branch snapshot synced to Finance");

        Assert.Equal("Anadolu Şubesi", cash1Moved.GetProperty("branchName").GetString());

        // Filter isDefault=true with sortBy=branchName
        var defaultAccounts = (await _accounts.GetJsonAsync(
                "/api/finance/accounts?isDefault=true&sortBy=branchName&sortDesc=false",
                account.Token))
            .EnumerateArray().ToList();
        Assert.Single(defaultAccounts);
        Assert.Equal(cash2Id, defaultAccounts[0].GetProperty("id").GetGuid());

        // Update default branch with defaultCashAccountId = cash2 -> verify on GET by id and list
        var updateBranchRes = await _accounts.SendAsync(
            HttpMethod.Put,
            $"/api/branches/{defaultBranchId}",
            account.Token,
            new
            {
                name = defaultBranch.GetProperty("name").GetString(),
                type = defaultBranch.GetProperty("type").GetInt32(),
                defaultCashAccountId = cash2Id
            });
        Assert.True(updateBranchRes.StatusCode == HttpStatusCode.OK, await updateBranchRes.Content.ReadAsStringAsync());

        var branchDetail = await _accounts.GetJsonAsync($"/api/branches/{defaultBranchId}", account.Token);
        Assert.Equal(cash2Id, branchDetail.GetProperty("defaultCashAccountId").GetGuid());

        var branchList = (await _accounts.GetJsonAsync("/api/branches", account.Token))
            .EnumerateArray().ToList();
        var listedDefault = branchList.Single(b => b.GetProperty("id").GetGuid() == defaultBranchId);
        Assert.Equal(cash2Id, listedDefault.GetProperty("defaultCashAccountId").GetGuid());
    }

    // ── 4. Customer Product Breakdown & Profitability Reports ─────────────────────────────────────

    [Fact]
    public async Task CustomerReports_ProductBreakdownAndProfitability_ComputesExactCogsAndMargins()
    {
        var account = await ReadyAccountAsync();

        var whRes = await _accounts.SendAsync(HttpMethod.Post, "/api/warehouses", account.Token, new
        {
            code = "P3-RPT-WH",
            name = "Rapor Deposu"
        });
        Assert.True(whRes.StatusCode == HttpStatusCode.Created, await whRes.Content.ReadAsStringAsync());
        var whId = (await whRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var prodARes = await _accounts.SendAsync(HttpMethod.Post, "/api/products", account.Token, new
        {
            name = "Ürün A",
            sku = "RPT-A",
            productType = 0,
            unitCode = "C62",
            purchasePrice = 50m,
            salesPrice = 100m,
            stockQuantity = 0m
        });
        Assert.True(prodARes.StatusCode == HttpStatusCode.Created, await prodARes.Content.ReadAsStringAsync());
        var prodAId = (await prodARes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var prodBRes = await _accounts.SendAsync(HttpMethod.Post, "/api/products", account.Token, new
        {
            name = "Ürün B",
            sku = "RPT-B",
            productType = 0,
            unitCode = "C62",
            purchasePrice = 60m,
            salesPrice = 100m,
            stockQuantity = 0m
        });
        Assert.True(prodBRes.StatusCode == HttpStatusCode.Created, await prodBRes.Content.ReadAsStringAsync());
        var prodBId = (await prodBRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // Opening stock for prodA with unitCost=50
        var openingVoucherRes = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-vouchers", account.Token, new
        {
            voucherType = 4, // Opening
            warehouseId = whId,
            voucherDate = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc),
            lines = new[] { new { productId = prodAId, quantity = 50m, unitCost = 50m } }
        });
        Assert.True(openingVoucherRes.StatusCode == HttpStatusCode.Created, await openingVoucherRes.Content.ReadAsStringAsync());
        var openingVoucherId = (await openingVoucherRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var postVoucherRes = await SendIdempotentAsync(HttpMethod.Post, $"/api/stock-vouchers/{openingVoucherId}/post", account.Token);
        Assert.True(postVoucherRes.StatusCode == HttpStatusCode.OK, await postVoucherRes.Content.ReadAsStringAsync());

        var customerId = await CreateCustomerIdAsync(account.Token, "Rapor Müşterisi A.Ş.", partyType: 2, cityId: null, taxNumber: "3234567890");
        var party = new { taxNumber = "3234567890", name = "Rapor Müşterisi A.Ş." };

        // Outgoing sales invoice: 10 * prodA @ 100 TRY (net 1000 TRY)
        var salesInvCreateRes = await _accounts.SendAsync(HttpMethod.Post, "/api/finance/invoices", account.Token, new
        {
            invoiceType = 0, // Outgoing
            invoiceDate = "2026-12-10T09:00:00Z",
            customerId,
            party,
            documentType = 0, // None
            documentNumber = "SAT-P3-001",
            kind = 1, // Sale
            currency = "TRY",
            warehouseId = whId,
            lines = new[]
            {
                new
                {
                    productId = prodAId,
                    productCode = "RPT-A",
                    description = "Ürün A",
                    unitCode = "C62",
                    quantity = 10m,
                    unitPrice = 100m,
                    vatRate = 20m,
                    warehouseId = whId
                }
            }
        });
        Assert.True(salesInvCreateRes.StatusCode == HttpStatusCode.Created, await salesInvCreateRes.Content.ReadAsStringAsync());
        var salesInvId = (await salesInvCreateRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var salesInvIssueRes = await _accounts.SendAsync(HttpMethod.Post, $"/api/finance/invoices/{salesInvId}/issue", account.Token);
        Assert.True(salesInvIssueRes.StatusCode == HttpStatusCode.OK, await salesInvIssueRes.Content.ReadAsStringAsync());

        // Incoming sales return invoice: 2 * prodA @ 100 TRY (net 200 TRY)
        var returnInvCreateRes = await _accounts.SendAsync(HttpMethod.Post, "/api/finance/invoices", account.Token, new
        {
            invoiceType = 1, // Incoming
            invoiceDate = "2026-12-11T09:00:00Z",
            customerId,
            party,
            documentType = 0, // None
            documentNumber = "IADE-P3-001",
            kind = 2, // Return
            returnInvoiceNumber = "SAT-P3-001",
            returnInvoiceDate = "2026-12-10T09:00:00Z",
            currency = "TRY",
            warehouseId = whId,
            lines = new[]
            {
                new
                {
                    productId = prodAId,
                    productCode = "RPT-A",
                    description = "Ürün A",
                    unitCode = "C62",
                    quantity = 2m,
                    unitPrice = 100m,
                    vatRate = 20m,
                    warehouseId = whId
                }
            }
        });
        Assert.True(returnInvCreateRes.StatusCode == HttpStatusCode.Created, await returnInvCreateRes.Content.ReadAsStringAsync());
        var returnInvId = (await returnInvCreateRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var returnInvIssueRes = await _accounts.SendAsync(HttpMethod.Post, $"/api/finance/invoices/{returnInvId}/issue", account.Token);
        Assert.True(returnInvIssueRes.StatusCode == HttpStatusCode.OK, await returnInvIssueRes.Content.ReadAsStringAsync());

        // Unconverted sales commercial receipt: 5 * prodB @ 100 TRY (net 500 TRY)
        var receiptCreateRes = await SendIdempotentAsync(HttpMethod.Post, "/api/finance/receipts", account.Token, new
        {
            receiptType = 1, // Sales
            receiptDate = "2026-12-12T10:00:00Z",
            customerId,
            currency = "TRY",
            warehouseId = whId,
            receiptNumber = "FIS-P3-001",
            lines = new[]
            {
                new
                {
                    productId = prodBId,
                    productCode = "RPT-B",
                    description = "Ürün B",
                    unitCode = "C62",
                    quantity = 5m,
                    unitPrice = 100m,
                    vatRate = 20m,
                    warehouseId = whId
                }
            }
        });
        Assert.True(receiptCreateRes.StatusCode == HttpStatusCode.Created, await receiptCreateRes.Content.ReadAsStringAsync());
        var receiptId = (await receiptCreateRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var receiptPostRes = await SendIdempotentAsync(HttpMethod.Post, $"/api/finance/receipts/{receiptId}/post", account.Token, new { });
        Assert.True(receiptPostRes.StatusCode == HttpStatusCode.OK, await receiptPostRes.Content.ReadAsStringAsync());

        // Wait briefly for stock movements created by invoice issue (if async via RabbitMQ)
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            var res = await _accounts.SendAsync(HttpMethod.Get, $"/api/stock-movements?productId={prodAId}&pageSize=20", account.Token);
            if (res.StatusCode != HttpStatusCode.OK)
            {
                return false;
            }

            var movements = (await res.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
            return movements.Count >= 2;
        }, "invoice stock movements recorded");

        // Product breakdown: Sold (reportType=0)
        var soldReport = await _accounts.GetJsonAsync(
            $"/api/finance/customers/{customerId}/reports/products?reportType=0",
            account.Token);
        var soldItems = soldReport.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, soldItems.Count);
        var soldA = soldItems.Single(x => x.GetProperty("productId").GetGuid() == prodAId);
        Assert.Equal(10m, soldA.GetProperty("totalQuantity").GetDecimal());
        Assert.Equal(1000m, soldA.GetProperty("netTotal").GetDecimal());
        var soldB = soldItems.Single(x => x.GetProperty("productId").GetGuid() == prodBId);
        Assert.Equal(5m, soldB.GetProperty("totalQuantity").GetDecimal());
        Assert.Equal(500m, soldB.GetProperty("netTotal").GetDecimal());

        // Product breakdown: SalesReturn (reportType=3)
        var returnReport = await _accounts.GetJsonAsync(
            $"/api/finance/customers/{customerId}/reports/products?reportType=3",
            account.Token);
        var returnItems = returnReport.GetProperty("items").EnumerateArray().ToList();
        var returnedA = Assert.Single(returnItems);
        Assert.Equal(prodAId, returnedA.GetProperty("productId").GetGuid());
        Assert.Equal(2m, returnedA.GetProperty("totalQuantity").GetDecimal());

        // Profitability grouped by currency
        var profByCurrency = (await _accounts.GetJsonAsync(
                $"/api/finance/customers/{customerId}/reports/profitability?groupBy=currency",
                account.Token))
            .EnumerateArray().ToList();
        var tryRow = Assert.Single(profByCurrency);
        Assert.Equal("TRY", tryRow.GetProperty("currency").GetString());
        Assert.Equal(1500m, tryRow.GetProperty("grossSales").GetDecimal());
        Assert.Equal(200m, tryRow.GetProperty("salesReturns").GetDecimal());
        Assert.Equal(1300m, tryRow.GetProperty("netSales").GetDecimal());
        Assert.Equal(700m, tryRow.GetProperty("costOfGoodsSold").GetDecimal());
        Assert.Equal(600m, tryRow.GetProperty("grossProfit").GetDecimal());
        Assert.Equal(46.15m, tryRow.GetProperty("grossMarginPercent").GetDecimal());

        // Profitability grouped by product
        var profByProduct = (await _accounts.GetJsonAsync(
                $"/api/finance/customers/{customerId}/reports/profitability?groupBy=product",
                account.Token))
            .EnumerateArray().ToList();
        Assert.Equal(2, profByProduct.Count);

        var profA = profByProduct.Single(x => x.GetProperty("productId").GetGuid() == prodAId);
        Assert.Equal(1000m, profA.GetProperty("grossSales").GetDecimal());
        Assert.Equal(200m, profA.GetProperty("salesReturns").GetDecimal());
        Assert.Equal(800m, profA.GetProperty("netSales").GetDecimal());
        Assert.Equal(400m, profA.GetProperty("costOfGoodsSold").GetDecimal());
        Assert.Equal(400m, profA.GetProperty("grossProfit").GetDecimal());
        Assert.Equal(50m, profA.GetProperty("grossMarginPercent").GetDecimal());

        var profB = profByProduct.Single(x => x.GetProperty("productId").GetGuid() == prodBId);
        Assert.Equal(500m, profB.GetProperty("grossSales").GetDecimal());
        Assert.Equal(0m, profB.GetProperty("salesReturns").GetDecimal());
        Assert.Equal(500m, profB.GetProperty("netSales").GetDecimal());
        Assert.Equal(300m, profB.GetProperty("costOfGoodsSold").GetDecimal());
        Assert.Equal(200m, profB.GetProperty("grossProfit").GetDecimal());
        Assert.Equal(40m, profB.GetProperty("grossMarginPercent").GetDecimal());
    }

    // ── Helpers ───────────────────────────────────────────────────────────────────────────────────

    private async Task<TestAccounts.Account> ReadyAccountAsync()
    {
        var account = await _accounts.RegisterAsync();
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            var res = await _accounts.SendAsync(HttpMethod.Get, "/api/warehouses", account.Token);
            return res.StatusCode == HttpStatusCode.OK;
        }, "account provisioning ready");
        return account;
    }

    private async Task<Guid> CreateCustomerIdAsync(
        string token,
        string customerName,
        int partyType,
        Guid? cityId,
        string taxNumber,
        string? name = null,
        string? surName = null)
    {
        var res = await _accounts.SendAsync(HttpMethod.Post, "/api/customers", token, new
        {
            code = (string?)null,
            customerName,
            name,
            surName,
            type = 2, // Both
            partyType,
            taxNumber,
            taxOffice = "Kadıköy",
            email = (string?)null,
            phone = (string?)null,
            fax = (string?)null,
            website = (string?)null,
            cityId,
            districtId = (Guid?)null,
            addressLine = "Test Mah. 1"
        });
        Assert.True(res.StatusCode == HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<JsonElement> CreateFinancialAccountAsync(string token, object body)
    {
        var res = await SendIdempotentAsync(HttpMethod.Post, "/api/finance/accounts", token, body);
        Assert.True(res.StatusCode == HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private Task<HttpResponseMessage> SendIdempotentAsync(
        HttpMethod method,
        string path,
        string token,
        object? body = null,
        string? key = null)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("Idempotency-Key", key ?? Guid.NewGuid().ToString());
        if (body != null)
        {
            request.Content = JsonContent.Create(body);
        }

        return _client.SendAsync(request);
    }
}
