using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AydoganERP.Tests.Integration;

/// <summary>
/// End-to-end integration tests for Phase 4 (brand catalog, price lists, per-unit named prices,
/// customer price list link), Phase 5 (global navigation module catalog, tenant overrides, live
/// ERP sidebar menu), multi-tenant PostgreSQL RLS isolation across all 7 new RLS tables, and live
/// OpenAPI schema verification against real PostgreSQL (RLS) and RabbitMQ via <see cref="PostgresFixture"/>.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class Phase4And5E2EApiTests
{
    private readonly HttpClient _client;
    private readonly TestAccounts _accounts;

    public Phase4And5E2EApiTests(PostgresFixture fixture)
    {
        _client = fixture.Factory.CreateClient();
        _accounts = new TestAccounts(_client);
    }

    // ── 1. Brand Catalog + Product.BrandId ────────────────────────────────────────────────────────

    [Fact]
    public async Task Brands_CrudDuplicateRejectionProductAutoPopulateAndDetachOnDelete()
    {
        var account = await ReadyAccountAsync();

        // Create Bosch (code: bsh -> normalized BSH, active) and Makita (inactive)
        var boschRes = await _accounts.SendAsync(HttpMethod.Post, "/api/brands", account.Token, new
        {
            name = "Bosch",
            code = "bsh",
            isActive = true
        });
        Assert.True(boschRes.StatusCode == HttpStatusCode.Created, await boschRes.Content.ReadAsStringAsync());
        var bosch = await boschRes.Content.ReadFromJsonAsync<JsonElement>();
        var boschId = bosch.GetProperty("id").GetGuid();
        Assert.Equal("Bosch", bosch.GetProperty("name").GetString());
        Assert.Equal("BSH", bosch.GetProperty("code").GetString());
        Assert.True(bosch.GetProperty("isActive").GetBoolean());

        var makitaRes = await _accounts.SendAsync(HttpMethod.Post, "/api/brands", account.Token, new
        {
            name = "Makita",
            code = "mkt",
            isActive = false
        });
        Assert.True(makitaRes.StatusCode == HttpStatusCode.Created, await makitaRes.Content.ReadAsStringAsync());
        var makitaId = (await makitaRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // Duplicate name rejected with 400
        var dupNameRes = await _accounts.SendAsync(HttpMethod.Post, "/api/brands", account.Token, new
        {
            name = "bosch",
            code = "bsh2",
            isActive = true
        });
        Assert.Equal(HttpStatusCode.BadRequest, dupNameRes.StatusCode);

        // Duplicate code rejected with 400
        var dupCodeRes = await _accounts.SendAsync(HttpMethod.Post, "/api/brands", account.Token, new
        {
            name = "Bosch Alternate",
            code = "BSH",
            isActive = true
        });
        Assert.Equal(HttpStatusCode.BadRequest, dupCodeRes.StatusCode);

        // Verify list filter by isActive
        var activeBrands = (await _accounts.GetJsonAsync("/api/brands?isActive=true", account.Token))
            .EnumerateArray().ToList();
        Assert.Equal([boschId], activeBrands.Select(b => b.GetProperty("id").GetGuid()));

        var inactiveBrands = (await _accounts.GetJsonAsync("/api/brands?isActive=false", account.Token))
            .EnumerateArray().ToList();
        Assert.Equal([makitaId], inactiveBrands.Select(b => b.GetProperty("id").GetGuid()));

        // Update Bosch -> Bosch Pro
        var updateRes = await _accounts.SendAsync(HttpMethod.Put, $"/api/brands/{boschId}", account.Token, new
        {
            name = "Bosch Pro",
            code = "bsh",
            isActive = true
        });
        Assert.True(updateRes.StatusCode == HttpStatusCode.OK, await updateRes.Content.ReadAsStringAsync());
        var updatedBosch = await updateRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Bosch Pro", updatedBosch.GetProperty("name").GetString());

        // Create product with brandId and empty brand -> auto-populates to "Bosch Pro"
        var product = await CreateProductAsync(account.Token, new
        {
            name = "Kırıcı Delici",
            sku = "BRD-E2E-1",
            productType = 0,
            brandId = boschId,
            brand = ""
        });
        var productId = product.GetProperty("id").GetGuid();
        Assert.Equal(boschId, product.GetProperty("brandId").GetGuid());
        Assert.Equal("Bosch Pro", product.GetProperty("brand").GetString());

        // Filter products by brandId
        var filtered = (await _accounts.GetJsonAsync($"/api/products?brandId={boschId}&pageSize=50", account.Token))
            .GetProperty("items").EnumerateArray().ToList();
        Assert.Single(filtered);
        Assert.Equal(productId, filtered[0].GetProperty("id").GetGuid());

        // Delete brand -> 204 NoContent, product.brandId cleared while brand text preserved
        var deleteRes = await _accounts.SendAsync(HttpMethod.Delete, $"/api/brands/{boschId}", account.Token);
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        var productAfterDelete = await _accounts.GetJsonAsync($"/api/products/{productId}", account.Token);
        Assert.Equal(JsonValueKind.Null, productAfterDelete.GetProperty("brandId").ValueKind);
        Assert.Equal("Bosch Pro", productAfterDelete.GetProperty("brand").GetString());
    }

    // ── 2. Price Lists, Per-Unit Named Prices on Products & Customer.PriceListId ──────────────────

    [Fact]
    public async Task PriceLists_DefaultExclusivityProductPerUnitPricesLookupScanDetachAndCustomerLink()
    {
        var account = await ReadyAccountAsync();

        // Create Perakende (Sales, TRY, isDefault=true)
        var retailId = await CreatePriceListIdAsync(account.Token, new
        {
            code = "PRK",
            name = "Perakende",
            direction = 0, // Sales
            currency = "TRY",
            priceIncludesVat = true,
            isDefault = true,
            isActive = true,
            sortOrder = 10
        });

        // Create Toptan (Sales, TRY, isDefault=true) -> flips Perakende.isDefault to false
        var wholesaleId = await CreatePriceListIdAsync(account.Token, new
        {
            code = "TPT",
            name = "Toptan",
            direction = 0, // Sales
            currency = "TRY",
            priceIncludesVat = false,
            isDefault = true,
            isActive = true,
            sortOrder = 20
        });

        var retailAfter = await _accounts.GetJsonAsync($"/api/price-lists/{retailId}", account.Token);
        var wholesaleAfter = await _accounts.GetJsonAsync($"/api/price-lists/{wholesaleId}", account.Token);
        Assert.False(retailAfter.GetProperty("isDefault").GetBoolean());
        Assert.True(wholesaleAfter.GetProperty("isDefault").GetBoolean());

        // Create Bayi USD (Sales, USD) and Alış TRY (Purchase, TRY)
        var dealerUsdId = await CreatePriceListIdAsync(account.Token, new
        {
            code = "BYI-USD",
            name = "Bayi USD",
            direction = 0, // Sales
            currency = "USD",
            priceIncludesVat = false,
            isDefault = false,
            isActive = true,
            sortOrder = 30
        });

        var purchaseTryId = await CreatePriceListIdAsync(account.Token, new
        {
            code = "ALS-TRY",
            name = "Alış TRY",
            direction = 1, // Purchase
            currency = "TRY",
            priceIncludesVat = false,
            isDefault = true,
            isActive = true,
            sortOrder = 40
        });

        // Create product with base unit C62, additional unit BX (multiplier 6), barcodes, and 4 named prices
        var boxUnitId = Guid.NewGuid();
        const string boxBarcode = "8690004000063";
        var product = await CreateProductAsync(account.Token, new
        {
            name = "Çoklu Fiyatlı Ürün",
            sku = "PRC-E2E-1",
            productType = 0,
            unitCode = "C62",
            purchasePrice = 40m,
            salesPrice = 100m,
            currency = "TRY",
            units = new[]
            {
                new { id = boxUnitId, unitCode = "BX", multiplier = 6m, salesPrice = 540m, purchasePrice = 220m }
            },
            barcodes = new[]
            {
                new { unitId = (Guid?)null, value = "8690004000018", symbology = 1, isPrimary = true },
                new { unitId = (Guid?)boxUnitId, value = boxBarcode, symbology = 1, isPrimary = true }
            },
            prices = new[]
            {
                new
                {
                    unitId = (Guid?)null,
                    unitCode = "C62",
                    priceListId = (Guid?)retailId,
                    priceName = "Perakende Adet",
                    direction = 0,
                    amount = 100m,
                    currency = "TRY",
                    priceIncludesVat = true,
                    isDefault = false
                },
                new
                {
                    unitId = (Guid?)null,
                    unitCode = "C62",
                    priceListId = (Guid?)wholesaleId,
                    priceName = "Toptan Adet",
                    direction = 0,
                    amount = 85m,
                    currency = "TRY",
                    priceIncludesVat = false,
                    isDefault = true
                },
                new
                {
                    unitId = (Guid?)boxUnitId,
                    unitCode = "BX",
                    priceListId = (Guid?)dealerUsdId,
                    priceName = "Bayi Kutu USD",
                    direction = 0,
                    amount = 18.5m,
                    currency = "USD",
                    priceIncludesVat = false,
                    isDefault = true
                },
                new
                {
                    unitId = (Guid?)boxUnitId,
                    unitCode = "BX",
                    priceListId = (Guid?)purchaseTryId,
                    priceName = "Alış Kutu TRY",
                    direction = 1,
                    amount = 210m,
                    currency = "TRY",
                    priceIncludesVat = false,
                    isDefault = true
                }
            }
        });
        var productId = product.GetProperty("id").GetGuid();

        // Verify GET /api/products/{id} returns all 4 prices and unit-grouped BX prices
        var detail = await _accounts.GetJsonAsync($"/api/products/{productId}", account.Token);
        Assert.Equal(4, detail.GetProperty("prices").GetArrayLength());
        var detailBoxUnit = detail.GetProperty("units").EnumerateArray().Single(u => u.GetProperty("unitCode").GetString() == "BX");
        Assert.Equal(2, detailBoxUnit.GetProperty("prices").GetArrayLength());

        // Verify GET /api/products/lookup?q=... returns unit-grouped prices (base C62 = 2, BX = 2)
        var lookupAll = (await _accounts.GetJsonAsync("/api/products/lookup?q=PRC-E2E-1", account.Token))
            .EnumerateArray().ToList();
        var lookupRow = Assert.Single(lookupAll);
        Assert.Equal(4, lookupRow.GetProperty("prices").GetArrayLength());
        var lookupBase = lookupRow.GetProperty("units").EnumerateArray().Single(u => u.GetProperty("unitCode").GetString() == "C62");
        var lookupBox = lookupRow.GetProperty("units").EnumerateArray().Single(u => u.GetProperty("unitCode").GetString() == "BX");
        Assert.Equal(2, lookupBase.GetProperty("prices").GetArrayLength());
        Assert.Equal(2, lookupBox.GetProperty("prices").GetArrayLength());

        // Verify GET /api/products/lookup?priceListId={dealerUsdId}&direction=0&currency=USD
        var lookupDealer = (await _accounts.GetJsonAsync(
                $"/api/products/lookup?q=PRC-E2E-1&priceListId={dealerUsdId}&direction=0&currency=USD",
                account.Token))
            .EnumerateArray().ToList();
        var dealerRow = Assert.Single(lookupDealer);
        var dealerPrice = Assert.Single(dealerRow.GetProperty("prices").EnumerateArray());
        Assert.Equal("Bayi Kutu USD", dealerPrice.GetProperty("priceName").GetString());
        Assert.Equal(18.5m, dealerPrice.GetProperty("amount").GetDecimal());
        Assert.Equal("USD", dealerPrice.GetProperty("currency").GetString());
        var dealerBox = dealerRow.GetProperty("units").EnumerateArray().Single(u => u.GetProperty("unitCode").GetString() == "BX");
        Assert.Single(dealerBox.GetProperty("prices").EnumerateArray());
        var dealerBase = dealerRow.GetProperty("units").EnumerateArray().Single(u => u.GetProperty("unitCode").GetString() == "C62");
        Assert.Empty(dealerBase.GetProperty("prices").EnumerateArray());

        // Verify GET /api/products/scan?code=... returns unit-grouped prices
        var scanned = await _accounts.GetJsonAsync($"/api/products/scan?code={boxBarcode}", account.Token);
        Assert.Equal("BX", scanned.GetProperty("unitCode").GetString());
        Assert.Equal(4, scanned.GetProperty("prices").GetArrayLength());
        var scanBase = scanned.GetProperty("units").EnumerateArray().Single(u => u.GetProperty("unitCode").GetString() == "C62");
        var scanBox = scanned.GetProperty("units").EnumerateArray().Single(u => u.GetProperty("unitCode").GetString() == "BX");
        Assert.Equal(2, scanBase.GetProperty("prices").GetArrayLength());
        Assert.Equal(2, scanBox.GetProperty("prices").GetArrayLength());

        // Delete Toptan -> product's existing price rows stay intact with priceListId == null
        var deletePlRes = await _accounts.SendAsync(HttpMethod.Delete, $"/api/price-lists/{wholesaleId}", account.Token);
        Assert.Equal(HttpStatusCode.NoContent, deletePlRes.StatusCode);

        var detailAfterPlDelete = await _accounts.GetJsonAsync($"/api/products/{productId}", account.Token);
        var pricesAfterDelete = detailAfterPlDelete.GetProperty("prices").EnumerateArray().ToList();
        Assert.Equal(4, pricesAfterDelete.Count);
        var detachedRow = pricesAfterDelete.Single(p => p.GetProperty("priceName").GetString() == "Toptan Adet");
        Assert.Equal(JsonValueKind.Null, detachedRow.GetProperty("priceListId").ValueKind);
        Assert.Equal(85m, detachedRow.GetProperty("amount").GetDecimal());

        // Create customer with retailId, verify GET by id, list, and lookup
        var customerId = await CreateCustomerIdAsync(account.Token, "Fiyatlı Müşteri A.Ş.", retailId);

        var custDetail = await _accounts.GetJsonAsync($"/api/customers/{customerId}", account.Token);
        Assert.Equal(retailId, custDetail.GetProperty("priceListId").GetGuid());

        var custList = (await _accounts.GetJsonAsync("/api/customers?pageSize=50", account.Token))
            .GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(retailId, custList.Single(c => c.GetProperty("id").GetGuid() == customerId).GetProperty("priceListId").GetGuid());

        var custLookup = (await _accounts.GetJsonAsync($"/api/customers/lookup?id={customerId}", account.Token))
            .EnumerateArray().ToList();
        Assert.Equal(retailId, Assert.Single(custLookup).GetProperty("priceListId").GetGuid());

        // Update customer priceListId -> dealerUsdId
        var updateCustRes = await _accounts.SendAsync(HttpMethod.Put, $"/api/customers/{customerId}", account.Token, new
        {
            customerName = "Fiyatlı Müşteri A.Ş.",
            name = (string?)null,
            surName = (string?)null,
            type = 2,
            partyType = 2,
            taxNumber = "1234567890",
            taxOffice = "Kadıköy",
            email = (string?)null,
            phone = (string?)null,
            fax = (string?)null,
            website = (string?)null,
            cityId = (Guid?)null,
            districtId = (Guid?)null,
            addressLine = "Test Mah. 1",
            priceListId = dealerUsdId
        });
        Assert.True(updateCustRes.StatusCode == HttpStatusCode.OK, await updateCustRes.Content.ReadAsStringAsync());

        var custDetailAfter = await _accounts.GetJsonAsync($"/api/customers/{customerId}", account.Token);
        Assert.Equal(dealerUsdId, custDetailAfter.GetProperty("priceListId").GetGuid());

        var custListAfter = (await _accounts.GetJsonAsync("/api/customers?pageSize=50", account.Token))
            .GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(dealerUsdId, custListAfter.Single(c => c.GetProperty("id").GetGuid() == customerId).GetProperty("priceListId").GetGuid());

        var custLookupAfter = (await _accounts.GetJsonAsync($"/api/customers/lookup?id={customerId}", account.Token))
            .EnumerateArray().ToList();
        Assert.Equal(dealerUsdId, Assert.Single(custLookupAfter).GetProperty("priceListId").GetGuid());
    }

    // ── 3. Admin Navigation Module Catalog, Tenant Overrides & ERP Live Menu ──────────────────────

    [Fact]
    public async Task NavigationCatalog_SuperAdminGuardFiltersLiveMenuPropagationAndTenantOverrides()
    {
        var account = await ReadyAccountAsync();

        // Tenant user must get 403 Forbidden on admin navigation endpoints
        var forbiddenGet = await _accounts.SendAsync(HttpMethod.Get, "/api/admin/navigation/modules", account.Token);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenGet.StatusCode);

        var forbiddenPut = await _accounts.SendAsync(HttpMethod.Put, "/api/admin/navigation/modules", account.Token, new
        {
            groups = Array.Empty<object>(),
            modules = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenPut.StatusCode);

        var superAdminToken = await SuperAdminTokenAsync();

        // Verify seeded 7 groups & 22 modules (including documents.despatches under sales_documents)
        var initialCatalog = await _accounts.GetJsonAsync("/api/admin/navigation/modules", superAdminToken);
        var initialGroups = initialCatalog.GetProperty("groups").EnumerateArray().ToList();
        var initialModules = initialCatalog.GetProperty("modules").EnumerateArray().ToList();
        Assert.Equal(7, initialGroups.Count);
        Assert.Equal(22, initialModules.Count);
        Assert.Contains(initialModules, m =>
            m.GetProperty("key").GetString() == "documents.despatches"
            && m.GetProperty("groupKey").GetString() == "sales_documents");

        // Verify ?isVisible=true and ?parentModuleKey=sales_documents filters
        var visibleOnly = await _accounts.GetJsonAsync("/api/admin/navigation/modules?isVisible=true", superAdminToken);
        Assert.Equal(7, visibleOnly.GetProperty("groups").GetArrayLength());
        Assert.Equal(22, visibleOnly.GetProperty("modules").GetArrayLength());

        var salesDocsOnly = await _accounts.GetJsonAsync(
            "/api/admin/navigation/modules?parentModuleKey=sales_documents",
            superAdminToken);
        var salesDocModules = salesDocsOnly.GetProperty("modules").EnumerateArray().ToList();
        Assert.Equal(3, salesDocModules.Count);
        Assert.All(salesDocModules, m => Assert.Equal("sales_documents", m.GetProperty("groupKey").GetString()));
        Assert.Contains(salesDocModules, m => m.GetProperty("key").GetString() == "documents.despatches");

        var restoreGroupsPayload = initialGroups.Select(g => new
        {
            key = g.GetProperty("key").GetString()!,
            name = g.GetProperty("name").GetString()!,
            icon = g.GetProperty("icon").GetString(),
            displayOrder = g.GetProperty("displayOrder").GetInt32(),
            isVisible = g.GetProperty("isVisible").GetBoolean()
        }).ToList();

        var restoreModulesPayload = initialModules.Select(m => new
        {
            key = m.GetProperty("key").GetString()!,
            groupKey = m.GetProperty("groupKey").GetString()!,
            name = m.GetProperty("name").GetString()!,
            route = m.GetProperty("route").GetString(),
            icon = m.GetProperty("icon").GetString(),
            displayOrder = m.GetProperty("displayOrder").GetInt32(),
            isVisible = m.GetProperty("isVisible").GetBoolean(),
            requiredFeatureKey = m.GetProperty("requiredFeatureKey").GetString(),
            requiredPermission = m.GetProperty("requiredPermission").GetString()
        }).ToList();

        try
        {
            // Mutate global catalog: move sales_documents first (displayOrder=1), rename it, hide inventory.counts
            var mutatedGroups = restoreGroupsPayload.Select(g => g.key == "sales_documents"
                ? g with { name = "Belgeler & Satış", displayOrder = 1 }
                : g).ToList();
            var mutatedModules = restoreModulesPayload.Select(m => m.key == "inventory.counts"
                ? m with { isVisible = false }
                : m).ToList();

            var updateCatalogRes = await _accounts.SendAsync(HttpMethod.Put, "/api/admin/navigation/modules", superAdminToken, new
            {
                groups = mutatedGroups,
                modules = mutatedModules
            });
            Assert.True(updateCatalogRes.StatusCode == HttpStatusCode.OK, await updateCatalogRes.Content.ReadAsStringAsync());

            // Tenant user immediately sees updated group order, renamed group, and hidden module without restart/re-login
            var liveMenu = await _accounts.GetJsonAsync("/api/navigation/menu", account.Token);
            var liveGroups = liveMenu.GetProperty("groups").EnumerateArray().ToList();
            Assert.NotEmpty(liveGroups);
            Assert.Equal("sales_documents", liveGroups[0].GetProperty("key").GetString());
            Assert.Equal("Belgeler & Satış", liveGroups[0].GetProperty("name").GetString());

            var allLiveKeys = liveGroups
                .SelectMany(g => g.GetProperty("items").EnumerateArray())
                .Select(i => i.GetProperty("key").GetString()!)
                .ToList();
            Assert.DoesNotContain("inventory.counts", allLiveKeys);
            Assert.Contains("inventory.price_lists", allLiveKeys);

            // Disable module.einvoice for this tenant
            var disableEinvoiceRes = await _accounts.SendAsync(
                HttpMethod.Put,
                $"/api/tenants/{account.TenantId}/features/module.einvoice",
                superAdminToken,
                new { isEnabled = false });
            Assert.True(disableEinvoiceRes.StatusCode == HttpStatusCode.OK, await disableEinvoiceRes.Content.ReadAsStringAsync());

            // Set per-tenant override hiding inventory.price_lists
            var overrideRes = await _accounts.SendAsync(
                HttpMethod.Put,
                $"/api/admin/navigation/tenants/{account.TenantId}/overrides",
                superAdminToken,
                new
                {
                    overrides = new[]
                    {
                        new { moduleKey = "inventory.price_lists", isVisible = (bool?)false, displayOrder = (int?)null, groupKey = (string?)null }
                    }
                });
            Assert.True(overrideRes.StatusCode == HttpStatusCode.OK, await overrideRes.Content.ReadAsStringAsync());

            // Verify live menu excludes einvoice items and reflects tenant override
            var overriddenMenu = await _accounts.GetJsonAsync("/api/navigation/menu", account.Token);
            var overriddenKeys = overriddenMenu.GetProperty("groups").EnumerateArray()
                .SelectMany(g => g.GetProperty("items").EnumerateArray())
                .Select(i => i.GetProperty("key").GetString()!)
                .ToList();
            Assert.DoesNotContain(overriddenKeys, k => k.StartsWith("einvoice.", StringComparison.Ordinal));
            Assert.DoesNotContain("inventory.price_lists", overriddenKeys);
            Assert.DoesNotContain("inventory.counts", overriddenKeys);
            Assert.Contains("documents.despatches", overriddenKeys);
            Assert.DoesNotContain(
                overriddenMenu.GetProperty("enabledFeatures").EnumerateArray().Select(f => f.GetString()),
                f => string.Equals(f, "module.einvoice", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            // Restore initial global catalog snapshot so sibling tests see the clean catalog
            var restoreRes = await _accounts.SendAsync(HttpMethod.Put, "/api/admin/navigation/modules", superAdminToken, new
            {
                groups = restoreGroupsPayload,
                modules = restoreModulesPayload
            });
            Assert.True(restoreRes.StatusCode == HttpStatusCode.OK, await restoreRes.Content.ReadAsStringAsync());

            await _accounts.SendAsync(
                HttpMethod.Put,
                $"/api/admin/navigation/tenants/{account.TenantId}/overrides",
                superAdminToken,
                new { overrides = Array.Empty<object>() });
            await _accounts.SendAsync(
                HttpMethod.Put,
                $"/api/tenants/{account.TenantId}/features/module.einvoice",
                superAdminToken,
                new { isEnabled = (bool?)null });
        }
    }

    // ── 4. Multi-Tenant RLS Isolation Across All 7 New RLS Tables ─────────────────────────────────

    [Fact]
    public async Task MultiTenantRlsIsolation_CoversAllSevenNewTables()
    {
        var tenantA = await ReadyCompanySettingsAsync();
        var tenantB = await ReadyCompanySettingsAsync();

        // 1) vat_rates
        var vatRes = await _accounts.SendAsync(HttpMethod.Post, "/api/company-settings/vat-rates", tenantA.Token, new
        {
            code = "KDV77",
            name = "Tenant A Özel KDV",
            rate = 17m,
            okcDepartmentNo = 7,
            isDefault = false,
            isActive = true,
            sortOrder = 99
        });
        Assert.True(vatRes.StatusCode == HttpStatusCode.Created, await vatRes.Content.ReadAsStringAsync());
        var vatAId = (await vatRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // 2) code_counters
        var counterRes = await _accounts.SendAsync(HttpMethod.Put, "/api/company-settings/code-counters", tenantA.Token, new
        {
            counters = new[]
            {
                new { counterType = 0, prefix = "RLSA-", digitLength = 5, lastNumber = 99L, autoGenerate = true },
                new { counterType = 1, prefix = "CRLA-", digitLength = 5, lastNumber = 88L, autoGenerate = true }
            }
        });
        Assert.True(counterRes.StatusCode == HttpStatusCode.OK, await counterRes.Content.ReadAsStringAsync());

        // 3) customer_balance_snapshots
        var customerAId = await CreateCustomerIdAsync(tenantA.Token, "RLS İzole Müşteri A");
        var openingRes = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/finance/customers/{customerAId}/opening-balance",
            tenantA.Token,
            new
            {
                entryDate = new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc),
                direction = 1, // Debit
                amount = 4321m,
                currency = "TRY",
                description = "RLS açılış bakiyesi"
            });
        Assert.True(openingRes.StatusCode == HttpStatusCode.OK, await openingRes.Content.ReadAsStringAsync());

        await PostgresFixture.WaitUntilAsync(async () =>
        {
            var res = await _accounts.SendAsync(HttpMethod.Get, "/api/customers?balanceStatus=debit", tenantA.Token);
            if (res.StatusCode != HttpStatusCode.OK)
            {
                return false;
            }

            var items = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray();
            return items.Any(c => c.GetProperty("id").GetGuid() == customerAId);
        }, "Tenant A customer balance snapshot synced");

        // 4) company_banks
        var bankRes = await SendIdempotentAsync(HttpMethod.Post, "/api/finance/banks", tenantA.Token, new
        {
            bankCode = "0064",
            bankName = "İş Bankası RLS A",
            branchName = "Merkez",
            isActive = true
        });
        Assert.True(bankRes.StatusCode == HttpStatusCode.Created, await bankRes.Content.ReadAsStringAsync());
        var bankAId = (await bankRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // 5) brands
        var brandRes = await _accounts.SendAsync(HttpMethod.Post, "/api/brands", tenantA.Token, new
        {
            name = "RLS Brand A",
            code = "RLSB",
            isActive = true
        });
        Assert.True(brandRes.StatusCode == HttpStatusCode.Created, await brandRes.Content.ReadAsStringAsync());
        var brandAId = (await brandRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // 6) price_lists
        var priceListAId = await CreatePriceListIdAsync(tenantA.Token, new
        {
            code = "RLSPL",
            name = "RLS Fiyat Listesi A",
            direction = 0,
            currency = "TRY",
            priceIncludesVat = false,
            isDefault = false,
            isActive = true,
            sortOrder = 1
        });

        // 7) product_prices (on a product owned by Tenant A)
        var productA = await CreateProductAsync(tenantA.Token, new
        {
            name = "RLS Ürün A",
            sku = "RLSP-001",
            productType = 0,
            brandId = brandAId,
            prices = new[]
            {
                new
                {
                    unitId = (Guid?)null,
                    unitCode = "C62",
                    priceListId = (Guid?)priceListAId,
                    priceName = "RLS Özel Fiyat",
                    direction = 0,
                    amount = 777m,
                    currency = "TRY",
                    priceIncludesVat = false,
                    isDefault = true
                }
            }
        });
        var productAId = productA.GetProperty("id").GetGuid();

        // Verify ZERO leakage to Tenant B across all 7 list endpoints
        var bVatRates = (await _accounts.GetJsonAsync("/api/company-settings/vat-rates", tenantB.Token)).EnumerateArray().ToList();
        Assert.DoesNotContain(bVatRates, v => v.GetProperty("id").GetGuid() == vatAId);
        Assert.DoesNotContain(bVatRates, v => v.GetProperty("code").GetString() == "KDV77");

        var bCounters = (await _accounts.GetJsonAsync("/api/company-settings/code-counters", tenantB.Token)).EnumerateArray().ToList();
        Assert.DoesNotContain(bCounters, c => c.GetProperty("prefix").GetString() == "RLSA-");
        Assert.DoesNotContain(bCounters, c => c.GetProperty("prefix").GetString() == "CRLA-");

        var bCustomers = (await _accounts.GetJsonAsync("/api/customers?pageSize=50", tenantB.Token))
            .GetProperty("items").EnumerateArray().ToList();
        Assert.DoesNotContain(bCustomers, c => c.GetProperty("id").GetGuid() == customerAId);

        var bBanks = (await _accounts.GetJsonAsync("/api/finance/banks", tenantB.Token)).EnumerateArray().ToList();
        Assert.DoesNotContain(bBanks, b => b.GetProperty("id").GetGuid() == bankAId);

        var bBrands = (await _accounts.GetJsonAsync("/api/brands", tenantB.Token)).EnumerateArray().ToList();
        Assert.DoesNotContain(bBrands, b => b.GetProperty("id").GetGuid() == brandAId);

        var bPriceLists = (await _accounts.GetJsonAsync("/api/price-lists", tenantB.Token)).EnumerateArray().ToList();
        Assert.DoesNotContain(bPriceLists, p => p.GetProperty("id").GetGuid() == priceListAId);

        var bProducts = (await _accounts.GetJsonAsync("/api/products?pageSize=50", tenantB.Token))
            .GetProperty("items").EnumerateArray().ToList();
        Assert.DoesNotContain(bProducts, p => p.GetProperty("id").GetGuid() == productAId);

        // Verify direct GET by id returns 404 NotFound for Tenant B
        Assert.Equal(HttpStatusCode.NotFound, (await _accounts.SendAsync(HttpMethod.Get, $"/api/brands/{brandAId}", tenantB.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _accounts.SendAsync(HttpMethod.Get, $"/api/price-lists/{priceListAId}", tenantB.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _accounts.SendAsync(HttpMethod.Get, $"/api/finance/banks/{bankAId}", tenantB.Token)).StatusCode);
    }

    // ── 5. Live OpenAPI Schema Verification ───────────────────────────────────────────────────────

    [Fact]
    public async Task OpenApi_V1Json_ContainsAllKeyNewPaths()
    {
        var res = await _client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var json = await res.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var paths = doc.RootElement.GetProperty("paths")
            .EnumerateObject()
            .Select(p => p.Name.TrimEnd('/'))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        string[] expectedPaths =
        [
            "/api/brands",
            "/api/price-lists",
            "/api/finance/banks",
            "/api/finance/accounts/{id}/set-default",
            "/api/finance/checks/batch",
            "/api/finance/customers/{customerId}/reports/products",
            "/api/finance/customers/{customerId}/reports/profitability",
            "/api/company-settings/vat-rates",
            "/api/company-settings/code-counters",
            "/api/products/next-code",
            "/api/invitations/{id}/approve",
            "/api/admin/navigation/modules",
            "/api/navigation/menu"
        ];

        foreach (var expected in expectedPaths)
        {
            Assert.True(paths.Contains(expected), $"Expected OpenAPI path '{expected}' was not found in /openapi/v1.json.");
        }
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

    private async Task<TestAccounts.Account> ReadyCompanySettingsAsync()
    {
        var account = await ReadyAccountAsync();
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            var res = await _accounts.SendAsync(HttpMethod.Get, "/api/company-settings/vat-rates", account.Token);
            if (res.StatusCode != HttpStatusCode.OK)
            {
                return false;
            }

            var items = await res.Content.ReadFromJsonAsync<JsonElement>();
            return items.GetArrayLength() >= 4;
        }, "company settings VAT rates seeded");
        return account;
    }

    private async Task<string> SuperAdminTokenAsync()
    {
        var res = await _client.PostAsJsonAsync("/api/identity/login", new
        {
            email = PostgresFixture.SuperAdminEmail,
            password = PostgresFixture.SuperAdminPassword
        });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("userToken").GetString()!;
    }

    private async Task<Guid> CreatePriceListIdAsync(string token, object body)
    {
        var res = await _accounts.SendAsync(HttpMethod.Post, "/api/price-lists", token, body);
        Assert.True(res.StatusCode == HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<JsonElement> CreateProductAsync(string token, object body)
    {
        var res = await _accounts.SendAsync(HttpMethod.Post, "/api/products", token, body);
        Assert.True(res.StatusCode == HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<Guid> CreateCustomerIdAsync(string token, string customerName, Guid? priceListId = null)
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
            addressLine = "Test Mah. 1",
            priceListId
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
