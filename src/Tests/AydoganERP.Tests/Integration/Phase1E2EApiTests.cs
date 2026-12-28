using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AydoganERP.Tests.Integration;

/// <summary>
/// End-to-end integration tests for Phase 1 requirements plus CORS, compression, and Cache-Control
/// against real PostgreSQL (RLS) and RabbitMQ via <see cref="PostgresFixture"/>.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class Phase1E2EApiTests
{
    private readonly PostgresFixture _fixture;
    private readonly HttpClient _client;
    private readonly TestAccounts _accounts;

    public Phase1E2EApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
        _accounts = new TestAccounts(_client);
    }

    // ── 1. Products filtering & server-side sorting ───────────────────────────────────────────────

    [Fact]
    public async Task Products_FilteringAndServerSideSorting_UsesExactPostgresOrder()
    {
        var account = await ReadyAccountAsync();
        var whId = await CreateWarehouseIdAsync(account.Token, "P1-WH", "Ana Depo");

        // Create 4 distinct products spanning ProductType, Brand, UnitCode, TrackLot, StockQuantity, SalesPrice, SKU.
        await CreateProductAsync(account.Token, new
        {
            name = "Çelik Cıvata",
            sku = "SKU-B",
            productType = 0, // Goods
            brand = "Bosch",
            unitCode = "C62",
            trackLot = true,
            stockQuantity = 25m,
            salesPrice = 150m,
            warehouseId = whId
        });
        await CreateProductAsync(account.Token, new
        {
            name = "Alüminyum Somun",
            sku = "SKU-A",
            productType = 0, // Goods
            brand = "Makita",
            unitCode = "KGM",
            trackLot = false,
            stockQuantity = 0m,
            salesPrice = 300m
        });
        await CreateProductAsync(account.Token, new
        {
            name = "Montaj Hizmeti",
            sku = "SKU-C",
            productType = 1, // Service
            brand = "Bosch",
            unitCode = "HUR",
            trackLot = false,
            stockQuantity = 0m,
            salesPrice = 75m
        });
        await CreateProductAsync(account.Token, new
        {
            name = "Bakır Kablo",
            sku = "SKU-D",
            productType = 0, // Goods
            brand = "Bosch",
            unitCode = "MTR",
            trackLot = true,
            stockQuantity = 10m,
            salesPrice = 500m,
            warehouseId = whId
        });

        // productType filter
        var services = await GetProductItemsAsync(account.Token, "productType=1&pageSize=50");
        Assert.Equal(["SKU-C"], services.Select(x => x.GetProperty("sku").GetString()));

        var goods = await GetProductItemsAsync(account.Token, "productType=0&pageSize=50");
        Assert.Equal(3, goods.Count);

        // brand filter
        var makita = await GetProductItemsAsync(account.Token, "brand=Makita&pageSize=50");
        Assert.Equal(["SKU-A"], makita.Select(x => x.GetProperty("sku").GetString()));

        // unitCode filter
        var meters = await GetProductItemsAsync(account.Token, "unitCode=MTR&pageSize=50");
        Assert.Equal(["SKU-D"], meters.Select(x => x.GetProperty("sku").GetString()));

        // trackLot filter
        var lotTracked = await GetProductItemsAsync(account.Token, "trackLot=true&sortBy=sku&sortDesc=false&pageSize=50");
        Assert.Equal(["SKU-B", "SKU-D"], lotTracked.Select(x => x.GetProperty("sku").GetString()));

        // stockState filter
        var inStock = await GetProductItemsAsync(account.Token, "stockState=instock&sortBy=stockQuantity&sortDesc=true&pageSize=50");
        Assert.Equal(["SKU-B", "SKU-D"], inStock.Select(x => x.GetProperty("sku").GetString()));

        var outOfStock = await GetProductItemsAsync(account.Token, "stockState=outstock&sortBy=sku&sortDesc=false&pageSize=50");
        Assert.Equal(["SKU-A", "SKU-C"], outOfStock.Select(x => x.GetProperty("sku").GetString()));

        // Server-side sorting by salesPrice
        var priceAsc = await GetProductItemsAsync(account.Token, "sortBy=salesPrice&sortDesc=false&pageSize=50");
        Assert.Equal(["SKU-C", "SKU-B", "SKU-A", "SKU-D"], priceAsc.Select(x => x.GetProperty("sku").GetString()));

        var priceDesc = await GetProductItemsAsync(account.Token, "sortBy=salesPrice&sortDesc=true&pageSize=50");
        Assert.Equal(["SKU-D", "SKU-A", "SKU-B", "SKU-C"], priceDesc.Select(x => x.GetProperty("sku").GetString()));

        // Server-side sorting by stockQuantity
        var qtyDesc = await GetProductItemsAsync(account.Token, "sortBy=stockQuantity&sortDesc=true&pageSize=50");
        Assert.Equal([25m, 10m], qtyDesc.Take(2).Select(x => x.GetProperty("stockQuantity").GetDecimal()));

        // Server-side sorting by sku
        var skuDesc = await GetProductItemsAsync(account.Token, "sortBy=sku&sortDesc=true&pageSize=50");
        Assert.Equal(["SKU-D", "SKU-C", "SKU-B", "SKU-A"], skuDesc.Select(x => x.GetProperty("sku").GetString()));
    }

    // ── 2. Stock movements enrichment ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task StockMovements_EnrichesWarehouseLocationAndCounterWarehouse()
    {
        var account = await ReadyAccountAsync();
        var srcWhId = await CreateWarehouseIdAsync(account.Token, "DEP-A", "Merkez Depo");
        var dstWhId = await CreateWarehouseIdAsync(account.Token, "DEP-B", "Şube Deposu");

        var locRes = await _accounts.SendAsync(
            HttpMethod.Post,
            $"/api/warehouses/{srcWhId}/locations",
            account.Token,
            new { code = "RAF-01", name = "Birinci Raf" });
        Assert.Equal(HttpStatusCode.Created, locRes.StatusCode);
        var locId = (await locRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var product = await CreateProductAsync(account.Token, new
        {
            name = "Hareket Ürünü",
            sku = "MOV-E2E-1",
            productType = 0,
            stockQuantity = 0m
        });
        var productId = product.GetProperty("id").GetGuid();

        // Direct movement referencing warehouse + location
        var moveRes = await _accounts.SendAsync(HttpMethod.Post, "/api/stock-movements", account.Token, new
        {
            productId,
            quantity = 20m,
            movementType = 0, // Purchase
            warehouseId = srcWhId,
            locationId = locId,
            referenceDocument = "E2E-LOC-1"
        });
        Assert.True(moveRes.StatusCode == HttpStatusCode.Created, await moveRes.Content.ReadAsStringAsync());

        // One-step transfer voucher between DEP-A (RAF-01) and DEP-B
        var voucherRes = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-vouchers", account.Token, new
        {
            voucherType = 2, // Transfer
            warehouseId = srcWhId,
            targetWarehouseId = dstWhId,
            autoReceive = true,
            voucherDate = DateTime.UtcNow,
            lines = new[] { new { productId, quantity = 6m, locationId = locId } }
        });
        Assert.True(voucherRes.StatusCode == HttpStatusCode.Created, await voucherRes.Content.ReadAsStringAsync());
        var voucherId = (await voucherRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var postRes = await SendIdempotentAsync(HttpMethod.Post, $"/api/stock-vouchers/{voucherId}/post", account.Token);
        Assert.True(postRes.StatusCode == HttpStatusCode.OK, await postRes.Content.ReadAsStringAsync());

        // Verify enrichment on GET /api/stock-movements
        var movements = (await _accounts.GetJsonAsync($"/api/stock-movements?productId={productId}&pageSize=20", account.Token))
            .EnumerateArray()
            .ToList();
        Assert.True(movements.Count >= 3);

        var purchaseMove = movements.Single(m => m.GetProperty("referenceDocument").GetString() == "E2E-LOC-1");
        Assert.Equal("DEP-A", purchaseMove.GetProperty("warehouseCode").GetString());
        Assert.Equal("Merkez Depo", purchaseMove.GetProperty("warehouseName").GetString());
        Assert.Equal("RAF-01", purchaseMove.GetProperty("locationCode").GetString());
        Assert.Equal("Birinci Raf", purchaseMove.GetProperty("locationName").GetString());

        var transferOut = movements.First(m =>
            m.GetProperty("voucherId").ValueKind != JsonValueKind.Null
            && m.GetProperty("voucherId").GetGuid() == voucherId
            && m.GetProperty("warehouseId").GetGuid() == srcWhId);
        Assert.Equal("DEP-A", transferOut.GetProperty("warehouseCode").GetString());
        Assert.Equal("Merkez Depo", transferOut.GetProperty("warehouseName").GetString());
        Assert.Equal("DEP-B", transferOut.GetProperty("counterWarehouseCode").GetString());
        Assert.Equal("Şube Deposu", transferOut.GetProperty("counterWarehouseName").GetString());

        var transferIn = movements.First(m =>
            m.GetProperty("voucherId").ValueKind != JsonValueKind.Null
            && m.GetProperty("voucherId").GetGuid() == voucherId
            && m.GetProperty("warehouseId").GetGuid() == dstWhId);
        Assert.Equal("DEP-B", transferIn.GetProperty("warehouseCode").GetString());
        Assert.Equal("Şube Deposu", transferIn.GetProperty("warehouseName").GetString());
        Assert.Equal("DEP-A", transferIn.GetProperty("counterWarehouseCode").GetString());
        Assert.Equal("Merkez Depo", transferIn.GetProperty("counterWarehouseName").GetString());
    }

    // ── 3. Financial accounts IBAN/branch enrichment + Check account types + batch & filters ──────

    [Fact]
    public async Task FinancialAccountsAndChecks_EnrichmentAccountTypesFiltersAndAtomicBatch()
    {
        var account = await ReadyAccountAsync();

        // Create company bank account
        const string iban = "TR330006100519786457841326";
        var companyBankRes = await _accounts.SendAsync(HttpMethod.Post, "/api/company-settings/bank-accounts", account.Token, new
        {
            bankName = "Garanti BBVA",
            iban,
            currency = "TRY",
            branchName = "Kadıköy Ticari"
        });
        Assert.True(companyBankRes.StatusCode == HttpStatusCode.Created, await companyBankRes.Content.ReadAsStringAsync());
        var companyBankId = (await companyBankRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // Create linked Bank financial account (1)
        var bankFinRes = await SendIdempotentAsync(HttpMethod.Post, "/api/finance/accounts", account.Token, new
        {
            name = "Garanti TL Hesabı",
            accountType = 1, // Bank
            currency = "TRY",
            companyBankAccountId = companyBankId,
            bankCode = "0062"
        });
        Assert.True(bankFinRes.StatusCode == HttpStatusCode.Created, await bankFinRes.Content.ReadAsStringAsync());
        var bankFinId = (await bankFinRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // Create CheckCollection (5) and CheckCollateral (6) accounts
        var collRes = await SendIdempotentAsync(HttpMethod.Post, "/api/finance/accounts", account.Token, new
        {
            name = "Garanti Çek Tahsil",
            accountType = 5, // CheckCollection
            currency = "TRY",
            bankCode = "0062"
        });
        Assert.True(collRes.StatusCode == HttpStatusCode.Created, await collRes.Content.ReadAsStringAsync());

        var colatRes = await SendIdempotentAsync(HttpMethod.Post, "/api/finance/accounts", account.Token, new
        {
            name = "Garanti Çek Teminat",
            accountType = 6, // CheckCollateral
            currency = "TRY",
            bankCode = "0062"
        });
        Assert.True(colatRes.StatusCode == HttpStatusCode.Created, await colatRes.Content.ReadAsStringAsync());

        // Verify IBAN & branch enrichment on GET /api/finance/accounts
        var allAccounts = (await _accounts.GetJsonAsync("/api/finance/accounts", account.Token)).EnumerateArray().ToList();
        var linkedBank = allAccounts.Single(a => a.GetProperty("id").GetGuid() == bankFinId);
        Assert.Equal(iban, linkedBank.GetProperty("companyBankAccountIban").GetString());
        Assert.Equal("Kadıköy Ticari", linkedBank.GetProperty("companyBankAccountBranchName").GetString());

        // Verify accountType=5 and accountType=6 filters
        var checkCollection = (await _accounts.GetJsonAsync("/api/finance/accounts?accountType=5", account.Token)).EnumerateArray().ToList();
        Assert.Single(checkCollection);
        Assert.Equal("Garanti Çek Tahsil", checkCollection[0].GetProperty("name").GetString());

        var checkCollateral = (await _accounts.GetJsonAsync("/api/finance/accounts?accountType=6", account.Token)).EnumerateArray().ToList();
        Assert.Single(checkCollateral);
        Assert.Equal("Garanti Çek Teminat", checkCollateral[0].GetProperty("name").GetString());

        // Create a customer and atomically create 3 checks via POST /api/finance/checks/batch
        var customerId = await CreateCustomerIdAsync(account.Token, "Çek Müşterisi A.Ş.");
        var issueDate = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var batchPayload = new
        {
            kind = 1, // Check
            direction = 1, // Received
            customerId,
            issueDate,
            currency = "TRY",
            bankCode = "0062",
            bankName = "Garanti BBVA",
            branchName = "Kadıköy",
            drawerName = "Keşideci Ltd.",
            items = new[]
            {
                new { documentNumber = "CHK-E2E-001", dueDate = issueDate.AddDays(30), amount = 10000m },
                new { documentNumber = "CHK-E2E-002", dueDate = issueDate.AddDays(60), amount = 15000m },
                new { documentNumber = "CHK-E2E-003", dueDate = issueDate.AddDays(90), amount = 20000m }
            }
        };

        var idempKey = Guid.NewGuid().ToString();
        var batch1 = await SendIdempotentAsync(HttpMethod.Post, "/api/finance/checks/batch", account.Token, batchPayload, idempKey);
        Assert.True(batch1.StatusCode == HttpStatusCode.Created, await batch1.Content.ReadAsStringAsync());
        var createdChecks = (await batch1.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
        Assert.Equal(3, createdChecks.Count);
        var firstCheckId = createdChecks[0].GetProperty("id").GetGuid();

        // Idempotent replay with same key must not duplicate records
        var batchReplay = await SendIdempotentAsync(HttpMethod.Post, "/api/finance/checks/batch", account.Token, batchPayload, idempKey);
        Assert.Equal(HttpStatusCode.Created, batchReplay.StatusCode);
        Assert.True(batchReplay.Headers.Contains("Idempotency-Replayed"));
        var replayedChecks = (await batchReplay.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
        Assert.Equal(createdChecks.Select(c => c.GetProperty("id").GetGuid()), replayedChecks.Select(c => c.GetProperty("id").GetGuid()));

        var byBankCode = await _accounts.GetJsonAsync("/api/finance/checks?bankCode=0062", account.Token);
        Assert.Equal(3, byBankCode.GetProperty("totalCount").GetInt32());

        // Deposit the first check into bankFinId so bankAccountId filter can be verified
        var depositRes = await SendIdempotentAsync(HttpMethod.Post, $"/api/finance/checks/{firstCheckId}/deposit", account.Token, new
        {
            bankAccountId = bankFinId,
            eventDate = issueDate.AddDays(2),
            notes = "Tahsile verildi"
        });
        Assert.True(depositRes.StatusCode == HttpStatusCode.OK, await depositRes.Content.ReadAsStringAsync());

        var byBankAccount = await _accounts.GetJsonAsync($"/api/finance/checks?bankCode=0062&bankAccountId={bankFinId}", account.Token);
        Assert.Equal(1, byBankAccount.GetProperty("totalCount").GetInt32());
        Assert.Equal("CHK-E2E-001", byBankAccount.GetProperty("items")[0].GetProperty("documentNumber").GetString());
    }

    // ── 4. Manual free document numbers on Invoices & Commercial Receipts ─────────────────────────

    [Fact]
    public async Task ManualDocumentNumbers_OutgoingNoneInvoiceIncomingInvoiceAndCommercialReceipt()
    {
        var account = await ReadyAccountAsync();
        var party = new
        {
            taxNumber = "1234567890",
            name = "Manuel Müşteri A.Ş.",
            taxOffice = "Kadıköy",
            city = "İstanbul",
            district = "Kadıköy",
            addressLine = "Bağdat Cd. 10"
        };

        // Outgoing EDocumentType.None invoice with manual documentNumber (create -> update -> issue)
        var createOutRes = await _accounts.SendAsync(HttpMethod.Post, "/api/finance/invoices", account.Token, new
        {
            invoiceType = 0, // Outgoing
            invoiceDate = "2026-12-17T09:00:00Z",
            documentType = 0, // None
            documentNumber = "ELDEN-TMP-001",
            party,
            lines = new[] { new { description = "Danışmanlık", quantity = 1m, unitPrice = 500m, vatRate = 20m } }
        });
        Assert.True(createOutRes.StatusCode == HttpStatusCode.Created, await createOutRes.Content.ReadAsStringAsync());
        var outId = (await createOutRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var updateOutRes = await _accounts.SendAsync(HttpMethod.Put, $"/api/finance/invoices/{outId}", account.Token, new
        {
            invoiceDate = "2026-12-17T09:00:00Z",
            documentType = 0,
            documentNumber = "ELDEN-E2E-001",
            party,
            lines = new[] { new { description = "Danışmanlık", quantity = 1m, unitPrice = 600m, vatRate = 20m } }
        });
        Assert.True(updateOutRes.StatusCode == HttpStatusCode.OK, await updateOutRes.Content.ReadAsStringAsync());

        var issueOutRes = await _accounts.SendAsync(HttpMethod.Post, $"/api/finance/invoices/{outId}/issue", account.Token);
        Assert.True(issueOutRes.StatusCode == HttpStatusCode.OK, await issueOutRes.Content.ReadAsStringAsync());
        var issuedOut = await issueOutRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, issuedOut.GetProperty("status").GetInt32()); // Issued
        Assert.Equal("ELDEN-E2E-001", issuedOut.GetProperty("documentNumber").GetString());
        Assert.Equal(JsonValueKind.Null, issuedOut.GetProperty("ettn").ValueKind);

        // Duplicate outgoing manual documentNumber must return 400 or 409
        var dupCreateRes = await _accounts.SendAsync(HttpMethod.Post, "/api/finance/invoices", account.Token, new
        {
            invoiceType = 0,
            invoiceDate = "2026-12-18T09:00:00Z",
            documentType = 0,
            documentNumber = "ELDEN-E2E-001",
            party,
            lines = new[] { new { description = "Tekrar", quantity = 1m, unitPrice = 100m, vatRate = 20m } }
        });
        if (dupCreateRes.StatusCode == HttpStatusCode.Created)
        {
            var dupId = (await dupCreateRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            var dupIssueRes = await _accounts.SendAsync(HttpMethod.Post, $"/api/finance/invoices/{dupId}/issue", account.Token);
            Assert.Contains(dupIssueRes.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.Conflict });
        }
        else
        {
            Assert.Contains(dupCreateRes.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.Conflict });
        }

        // Incoming purchase invoice with supplier free documentNumber
        var inCreateRes = await _accounts.SendAsync(HttpMethod.Post, "/api/finance/invoices", account.Token, new
        {
            invoiceType = 1, // Incoming
            invoiceDate = "2026-12-17T09:00:00Z",
            documentType = 0,
            documentNumber = "SUP-FREE-2026-77",
            party = new { taxNumber = "9876543210", name = "Tedarikçi Ltd." },
            lines = new[] { new { description = "Hizmet", quantity = 1m, unitPrice = 200m, vatRate = 20m } }
        });
        Assert.True(inCreateRes.StatusCode == HttpStatusCode.Created, await inCreateRes.Content.ReadAsStringAsync());
        var inId = (await inCreateRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var inIssueRes = await _accounts.SendAsync(HttpMethod.Post, $"/api/finance/invoices/{inId}/issue", account.Token);
        Assert.True(inIssueRes.StatusCode == HttpStatusCode.OK, await inIssueRes.Content.ReadAsStringAsync());
        var inIssued = await inIssueRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("SUP-FREE-2026-77", inIssued.GetProperty("documentNumber").GetString());

        // Commercial receipt with manual receiptNumber preserved on post
        var customerId = await CreateCustomerIdAsync(account.Token, "Fiş Müşterisi");
        var receiptCreateRes = await SendIdempotentAsync(HttpMethod.Post, "/api/finance/receipts", account.Token, new
        {
            receiptType = 1, // Sales
            receiptDate = "2026-12-17T10:00:00Z",
            customerId,
            currency = "TRY",
            receiptNumber = "MAN-FIS-E2E-1",
            lines = new[] { new { description = "Perakende Ürün", quantity = 2m, unitPrice = 50m, vatRate = 20m } }
        });
        Assert.True(receiptCreateRes.StatusCode == HttpStatusCode.Created, await receiptCreateRes.Content.ReadAsStringAsync());
        var receiptId = (await receiptCreateRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var receiptPostRes = await SendIdempotentAsync(HttpMethod.Post, $"/api/finance/receipts/{receiptId}/post", account.Token, new { });
        Assert.True(receiptPostRes.StatusCode == HttpStatusCode.OK, await receiptPostRes.Content.ReadAsStringAsync());
        var postedReceipt = await receiptPostRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("MAN-FIS-E2E-1", postedReceipt.GetProperty("receiptNumber").GetString());
    }

    // ── 5. Atomic tokenless invitation approval ───────────────────────────────────────────────────

    [Fact]
    public async Task Invitations_TokenlessApprove_CreatesNewUserAndAttachesExistingUser()
    {
        var tenantA = await ReadyAccountAsync();
        var tenantB = await ReadyAccountAsync();

        var roleARes = await _accounts.SendAsync(HttpMethod.Post, "/api/roles/", tenantA.Token, new
        {
            name = "Rol A " + Guid.NewGuid().ToString("N"),
            permissions = new[] { "product.read" }
        });
        Assert.Equal(HttpStatusCode.Created, roleARes.StatusCode);
        var roleAId = (await roleARes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // 5a. New user invited and approved without token (with password)
        var newEmail = "inv_" + Guid.NewGuid().ToString("N") + "@test.local";
        var invARes = await _accounts.SendAsync(HttpMethod.Post, "/api/invitations/", tenantA.Token, new
        {
            email = newEmail,
            assignments = new[] { new { roleId = roleAId, companyId = (Guid?)null } }
        });
        Assert.Equal(HttpStatusCode.Created, invARes.StatusCode);
        var invAId = (await invARes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var approveARes = await _accounts.SendAsync(HttpMethod.Post, $"/api/invitations/{invAId}/approve", tenantA.Token, new
        {
            password = "Approved-User-1!"
        });
        Assert.True(approveARes.StatusCode == HttpStatusCode.OK, await approveARes.Content.ReadAsStringAsync());

        // User can immediately log in
        var loginRes = await _client.PostAsJsonAsync("/api/identity/login", new
        {
            email = newEmail,
            password = "Approved-User-1!"
        });
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        var loginJson = await loginRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(
            loginJson.GetProperty("tenantMemberships").EnumerateArray(),
            m => m.GetProperty("tenantId").GetString() == tenantA.TenantId);

        // 5b. Existing user invited into tenant B and approved without password
        var roleBRes = await _accounts.SendAsync(HttpMethod.Post, "/api/roles/", tenantB.Token, new
        {
            name = "Rol B " + Guid.NewGuid().ToString("N"),
            permissions = new[] { "product.read" }
        });
        Assert.Equal(HttpStatusCode.Created, roleBRes.StatusCode);
        var roleBId = (await roleBRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var invBRes = await _accounts.SendAsync(HttpMethod.Post, "/api/invitations/", tenantB.Token, new
        {
            email = newEmail,
            assignments = new[] { new { roleId = roleBId, companyId = (Guid?)null } }
        });
        Assert.Equal(HttpStatusCode.Created, invBRes.StatusCode);
        var invBId = (await invBRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var approveBRes = await _accounts.SendAsync(HttpMethod.Post, $"/api/invitations/{invBId}/approve", tenantB.Token);
        Assert.True(approveBRes.StatusCode == HttpStatusCode.OK, await approveBRes.Content.ReadAsStringAsync());

        var loginAfterB = await (await _client.PostAsJsonAsync("/api/identity/login", new
        {
            email = newEmail,
            password = "Approved-User-1!"
        })).Content.ReadFromJsonAsync<JsonElement>();
        var tenantIds = loginAfterB.GetProperty("tenantMemberships").EnumerateArray()
            .Select(m => m.GetProperty("tenantId").GetString())
            .ToList();
        Assert.Contains(tenantA.TenantId, tenantIds);
        Assert.Contains(tenantB.TenantId, tenantIds);
    }

    // ── 6. allBranches=true opening balance & stock voucher ───────────────────────────────────────

    [Fact]
    public async Task AllBranchesToken_ResolvesDefaultBranchForOpeningBalanceAndWarehouseBranchForStockVoucher()
    {
        var account = await ReadyAccountAsync();

        // Exchange token with allBranches=true
        var exchangeRes = await _accounts.SendAsync(HttpMethod.Post, "/api/identity/token", account.UserToken, new
        {
            tenantId = Guid.Parse(account.TenantId),
            companyId = Guid.Parse(account.CompanyId),
            allBranches = true
        });
        Assert.True(exchangeRes.StatusCode == HttpStatusCode.OK, await exchangeRes.Content.ReadAsStringAsync());
        var allBranchesToken = (await exchangeRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;

        var customerId = await CreateCustomerIdAsync(allBranchesToken, "Devir Müşterisi");
        var openingRes = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/finance/customers/{customerId}/opening-balance",
            allBranchesToken,
            new
            {
                entryDate = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
                direction = 1, // Debit
                amount = 1250m,
                currency = "TRY",
                description = "Tüm şubeler açılış bakiyesi"
            });
        Assert.True(openingRes.StatusCode == HttpStatusCode.OK, await openingRes.Content.ReadAsStringAsync());
        var balance = await openingRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1250m, balance.GetProperty("balance").GetDecimal());

        // Warehouse creation requires an explicit branch under allBranches=true, so create it under the default branch token first.
        var whId = await CreateWarehouseIdAsync(account.Token, "ALL-WH", "Merkez Depo");
        var productId = (await CreateProductAsync(allBranchesToken, new
        {
            name = "Tüm Şube Ürünü",
            sku = "ALLBR-1",
            productType = 0,
            stockQuantity = 0m
        })).GetProperty("id").GetGuid();

        var voucherRes = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-vouchers", allBranchesToken, new
        {
            voucherType = 4, // Opening
            warehouseId = whId,
            voucherDate = DateTime.UtcNow,
            lines = new[] { new { productId, quantity = 12m, unitCost = 50m } }
        });
        Assert.True(voucherRes.StatusCode == HttpStatusCode.Created, await voucherRes.Content.ReadAsStringAsync());
        var voucher = await voucherRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEqual(JsonValueKind.Null, voucher.GetProperty("branchId").ValueKind);
    }

    // ── 7. CORS, Compression & Cache-Control ──────────────────────────────────────────────────────

    [Theory]
    [InlineData("https://bulutpars.com")]
    [InlineData("https://admin.bulutpars.com")]
    public async Task Cors_AllowedOrigins_EchoesOriginWithoutCredentials(string origin)
    {
        var req = new HttpRequestMessage(HttpMethod.Options, "/api/system-reference/cities");
        req.Headers.Add("Origin", origin);
        req.Headers.Add("Access-Control-Request-Method", "GET");

        var res = await _client.SendAsync(req);

        Assert.True(res.Headers.TryGetValues("Access-Control-Allow-Origin", out var allowed));
        Assert.Equal(origin, Assert.Single(allowed));
        Assert.False(res.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task Cors_DisallowedOrigin_OmitsAllowOriginHeader()
    {
        var req = new HttpRequestMessage(HttpMethod.Options, "/api/system-reference/cities");
        req.Headers.Add("Origin", "https://evil.example.com");
        req.Headers.Add("Access-Control-Request-Method", "GET");

        var res = await _client.SendAsync(req);

        Assert.False(res.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task SystemReference_SetsExpectedCacheControlAndSupportsGzip()
    {
        var account = await ReadyAccountAsync();

        var citiesReq = new HttpRequestMessage(HttpMethod.Get, "/api/system-reference/cities");
        citiesReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", account.Token);
        citiesReq.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("gzip"));
        var citiesRes = await _client.SendAsync(citiesReq);
        Assert.Equal(HttpStatusCode.OK, citiesRes.StatusCode);
        Assert.Contains("max-age=1800", citiesRes.Headers.CacheControl?.ToString() ?? string.Empty);

        string citiesJson;
        if (citiesRes.Content.Headers.ContentEncoding.Contains("gzip"))
        {
            await using var stream = await citiesRes.Content.ReadAsStreamAsync();
            await using var gzip = new GZipStream(stream, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip);
            citiesJson = await reader.ReadToEndAsync();
        }
        else
        {
            citiesJson = await citiesRes.Content.ReadAsStringAsync();
        }

        using var citiesDoc = JsonDocument.Parse(citiesJson);
        Assert.Equal(JsonValueKind.Array, citiesDoc.RootElement.ValueKind);

        var taxReq = new HttpRequestMessage(HttpMethod.Get, "/api/system-reference/tax-offices");
        taxReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", account.Token);
        var taxRes = await _client.SendAsync(taxReq);
        Assert.Equal(HttpStatusCode.OK, taxRes.StatusCode);
        Assert.Contains("max-age=300", taxRes.Headers.CacheControl?.ToString() ?? string.Empty);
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

    private async Task<Guid> CreateWarehouseIdAsync(string token, string code, string name)
    {
        var res = await _accounts.SendAsync(HttpMethod.Post, "/api/warehouses", token, new { code, name });
        Assert.True(res.StatusCode == HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<JsonElement> CreateProductAsync(string token, object body)
    {
        var res = await _accounts.SendAsync(HttpMethod.Post, "/api/products", token, body);
        Assert.True(res.StatusCode == HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<List<JsonElement>> GetProductItemsAsync(string token, string query)
    {
        var json = await _accounts.GetJsonAsync($"/api/products?{query}", token);
        return json.GetProperty("items").EnumerateArray().ToList();
    }

    private async Task<Guid> CreateCustomerIdAsync(string token, string customerName)
    {
        var res = await _accounts.SendAsync(HttpMethod.Post, "/api/customers", token, new
        {
            code = (string?)null,
            customerName,
            name = (string?)null,
            surName = (string?)null,
            type = 2, // Both
            partyType = 2, // Entity
            taxNumber = "1234567890",
            taxOffice = "Kadıköy",
            email = (string?)null,
            phone = (string?)null,
            fax = (string?)null,
            website = (string?)null,
            cityId = (Guid?)null,
            districtId = (Guid?)null,
            addressLine = "Test Mah. 1"
        });
        Assert.True(res.StatusCode == HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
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
