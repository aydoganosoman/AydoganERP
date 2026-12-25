using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AydoganERP.Tests.Integration;

/// <summary>
/// End-to-end integration tests for Phase 1–4 Warehouse Management & Inventory against real PostgreSQL (RLS) and RabbitMQ.
/// </summary>
[Collection(PostgresCollection.Name)]
public class WarehouseAndInventoryApiTests
{
    private readonly TestAccounts _accounts;
    private readonly PostgresFixture _fixture;

    public WarehouseAndInventoryApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _accounts = new TestAccounts(fixture.Factory.CreateClient());
    }

    [Fact]
    public async Task Warehouses_CrudDefaultActiveGuards_AndRlsIsolation()
    {
        var account = await ReadyAccountAsync();
        var other = await ReadyAccountAsync();

        var ist = await CreateWarehouseAsync(account.Token, "IST-01", "İstanbul Şube Deposu");
        var ank = await CreateWarehouseAsync(account.Token, "ANK-01", "Ankara Depo");

        // First warehouse created is automatically default.
        Assert.True(ist.GetProperty("isDefault").GetBoolean());
        Assert.False(ank.GetProperty("isDefault").GetBoolean());

        // Default warehouse cannot be deactivated.
        var deactivateDefault = await _accounts.SendAsync(
            HttpMethod.Post, $"/api/warehouses/{ist.GetProperty("id").GetGuid()}/toggle-active",
            account.Token, new { isActive = false });
        Assert.Equal(HttpStatusCode.BadRequest, deactivateDefault.StatusCode);

        // Switching default to ANK-01 succeeds.
        var setDefault = await _accounts.SendAsync(
            HttpMethod.Post, $"/api/warehouses/{ank.GetProperty("id").GetGuid()}/set-default",
            account.Token);
        Assert.Equal(HttpStatusCode.OK, setDefault.StatusCode);
        Assert.True((await setDefault.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isDefault").GetBoolean());

        // Opening stock into IST-01 blocks deactivation until balance is zero.
        var istId = ist.GetProperty("id").GetGuid();
        var productId = await CreateProductAsync(account.Token, "WH-P1", stock: 5m, warehouseId: istId);
        var deactivateWithStock = await _accounts.SendAsync(
            HttpMethod.Post, $"/api/warehouses/{istId}/toggle-active",
            account.Token, new { isActive = false });
        Assert.Equal(HttpStatusCode.BadRequest, deactivateWithStock.StatusCode);

        // Clear stock from IST-01 then deactivate successfully.
        var outMove = await _accounts.SendAsync(HttpMethod.Post, "/api/stock-movements", account.Token, new
        {
            productId, quantity = 5m, movementType = 1, warehouseId = istId
        });
        Assert.Equal(HttpStatusCode.Created, outMove.StatusCode);

        var deactivateClean = await _accounts.SendAsync(
            HttpMethod.Post, $"/api/warehouses/{istId}/toggle-active",
            account.Token, new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateClean.StatusCode);
        Assert.False((await deactivateClean.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isActive").GetBoolean());

        // PostgreSQL RLS: the other tenant cannot see any of the first tenant's warehouses or stocks.
        var otherWarehouses = await _accounts.GetJsonAsync("/api/warehouses", other.Token);
        Assert.Empty(otherWarehouses.EnumerateArray());
        var otherGet = await _accounts.SendAsync(HttpMethod.Get, $"/api/warehouses/{istId}", other.Token);
        Assert.Equal(HttpStatusCode.NotFound, otherGet.StatusCode);
    }

    [Fact]
    public async Task StockVouchers_OneStepAndTwoStepTransfer_CostingCancellation_AndIdempotency()
    {
        var account = await ReadyAccountAsync();
        var wh1 = (await CreateWarehouseAsync(account.Token, "MERKEZ", "Ana Depo")).GetProperty("id").GetGuid();
        var wh2 = (await CreateWarehouseAsync(account.Token, "IST-01", "İstanbul Depo")).GetProperty("id").GetGuid();
        var productId = await CreateProductAsync(account.Token, "COST-1", stock: 0m);

        // Missing Idempotency-Key returns 400.
        var missingKey = await _accounts.SendAsync(HttpMethod.Post, "/api/stock-vouchers", account.Token, new
        {
            voucherType = 0,
            warehouseId = wh1,
            voucherDate = DateTime.UtcNow,
            lines = new[] { new { productId, quantity = 10m, unitCost = 100m } }
        });
        Assert.Equal(HttpStatusCode.BadRequest, missingKey.StatusCode);

        // Same Idempotency-Key + same payload replays the original response.
        var idempKey = Guid.NewGuid().ToString();
        var receipt1Payload = new
        {
            voucherType = 0,
            warehouseId = wh1,
            voucherDate = DateTime.UtcNow,
            lines = new[] { new { productId, quantity = 10m, unitCost = 100m } }
        };
        var first = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-vouchers", account.Token, receipt1Payload, idempKey);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var receipt1Id = (await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var replay = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-vouchers", account.Token, receipt1Payload, idempKey);
        Assert.Equal(HttpStatusCode.Created, replay.StatusCode);
        Assert.True(replay.Headers.Contains("Idempotency-Replayed"));
        Assert.Equal(receipt1Id, (await replay.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());

        Assert.Equal(HttpStatusCode.OK, (await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-vouchers/{receipt1Id}/post", account.Token)).StatusCode);

        // Second receipt at 140 => weighted average cost in MERKEZ becomes (10*100 + 10*140)/20 = 120.
        var r2 = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-vouchers", account.Token, new
        {
            voucherType = 0,
            warehouseId = wh1,
            voucherDate = DateTime.UtcNow,
            lines = new[] { new { productId, quantity = 10m, unitCost = 140m } }
        });
        var receipt2Id = (await r2.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-vouchers/{receipt2Id}/post", account.Token)).StatusCode);

        var valuation = await _accounts.GetJsonAsync($"/api/inventory/reports/valuation?warehouseId={wh1}", account.Token);
        var valItem = Assert.Single(valuation.GetProperty("items").EnumerateArray());
        Assert.Equal(120m, valItem.GetProperty("averageUnitCost").GetDecimal());
        Assert.Equal(2400m, valItem.GetProperty("totalValue").GetDecimal());

        // One-step transfer (autoReceive: true): 6 units MERKEZ -> IST-01 carries average cost 120.
        var tr1Res = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-vouchers", account.Token, new
        {
            voucherType = 2,
            warehouseId = wh1,
            targetWarehouseId = wh2,
            autoReceive = true,
            voucherDate = DateTime.UtcNow,
            lines = new[] { new { productId, quantity = 6m } }
        });
        var tr1Id = (await tr1Res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-vouchers/{tr1Id}/post", account.Token)).StatusCode);

        Assert.Equal(20m, await ProductStockAsync(account.Token, productId));
        var wh2Stock = await WarehouseStockAsync(account.Token, wh2, productId);
        Assert.Equal(6m, wh2Stock.GetProperty("onHandQuantity").GetDecimal());
        Assert.Equal(120m, wh2Stock.GetProperty("averageUnitCost").GetDecimal());

        // Cancel one-step transfer => both legs reverse cleanly.
        Assert.Equal(HttpStatusCode.OK, (await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-vouchers/{tr1Id}/cancel", account.Token, new { reason = "Test iptal" })).StatusCode);
        Assert.Equal(20m, (await WarehouseStockAsync(account.Token, wh1, productId)).GetProperty("onHandQuantity").GetDecimal());
        Assert.Equal(0m, (await WarehouseStockAsync(account.Token, wh2, productId)).GetProperty("onHandQuantity").GetDecimal());

        // Two-step transfer (autoReceive: false): dispatch -> InTransit -> receive -> Posted.
        var tr2Res = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-vouchers", account.Token, new
        {
            voucherType = 2,
            warehouseId = wh1,
            targetWarehouseId = wh2,
            autoReceive = false,
            voucherDate = DateTime.UtcNow,
            lines = new[] { new { productId, quantity = 5m } }
        });
        var tr2Id = (await tr2Res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var dispatched = await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-vouchers/{tr2Id}/dispatch", account.Token);
        Assert.Equal(HttpStatusCode.OK, dispatched.StatusCode);
        Assert.Equal(1, (await dispatched.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetInt32()); // InTransit
        Assert.Equal(15m, (await WarehouseStockAsync(account.Token, wh1, productId)).GetProperty("onHandQuantity").GetDecimal());
        Assert.Equal(5m, (await WarehouseStockAsync(account.Token, wh2, productId)).GetProperty("inTransitInQuantity").GetDecimal());

        var received = await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-vouchers/{tr2Id}/receive", account.Token);
        Assert.Equal(HttpStatusCode.OK, received.StatusCode);
        Assert.Equal(2, (await received.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetInt32()); // Posted
        Assert.Equal(5m, (await WarehouseStockAsync(account.Token, wh2, productId)).GetProperty("onHandQuantity").GetDecimal());
        Assert.Equal(0m, (await WarehouseStockAsync(account.Token, wh2, productId)).GetProperty("inTransitInQuantity").GetDecimal());

        // In-transit cancellation returns source stock and clears target in-transit expectation.
        var tr3Res = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-vouchers", account.Token, new
        {
            voucherType = 2,
            warehouseId = wh1,
            targetWarehouseId = wh2,
            autoReceive = false,
            voucherDate = DateTime.UtcNow,
            lines = new[] { new { productId, quantity = 4m } }
        });
        var tr3Id = (await tr3Res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-vouchers/{tr3Id}/dispatch", account.Token)).StatusCode);
        Assert.Equal(11m, (await WarehouseStockAsync(account.Token, wh1, productId)).GetProperty("onHandQuantity").GetDecimal());
        Assert.Equal(4m, (await WarehouseStockAsync(account.Token, wh2, productId)).GetProperty("inTransitInQuantity").GetDecimal());

        Assert.Equal(HttpStatusCode.OK, (await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-vouchers/{tr3Id}/cancel", account.Token, new { reason = "Yolda iptal" })).StatusCode);
        Assert.Equal(15m, (await WarehouseStockAsync(account.Token, wh1, productId)).GetProperty("onHandQuantity").GetDecimal());
        Assert.Equal(0m, (await WarehouseStockAsync(account.Token, wh2, productId)).GetProperty("inTransitInQuantity").GetDecimal());
    }

    [Fact]
    public async Task FinanceDocuments_HeaderAndLineWarehouseOverride_AndNegativeStockBlockPolicy()
    {
        var account = await ReadyAccountAsync();
        var wh1 = (await CreateWarehouseAsync(account.Token, "MERKEZ", "Ana Depo")).GetProperty("id").GetGuid();
        var wh2 = (await CreateWarehouseAsync(account.Token, "IST-01", "İstanbul Depo")).GetProperty("id").GetGuid();
        var productId = await CreateProductAsync(account.Token, "OVR-1", stock: 10m, warehouseId: wh1);

        // Add 8 units to IST-01.
        Assert.Equal(HttpStatusCode.Created, (await _accounts.SendAsync(HttpMethod.Post, "/api/stock-movements", account.Token, new
        {
            productId, quantity = 8m, movementType = 0, warehouseId = wh2
        })).StatusCode);

        // Create incoming purchase invoice with header = MERKEZ, line 2 overridden to IST-01 (can be cancelled via DELETE).
        var invoiceRes = await _accounts.SendAsync(HttpMethod.Post, "/api/finance/invoices", account.Token, new
        {
            invoiceType = 1,
            kind = 1,
            invoiceDate = "2026-12-25T09:00:00Z",
            documentType = 0,
            warehouseId = wh1,
            party = new { taxNumber = "1234567890", name = "Tedarikçi A.Ş.", taxOffice = "Kadıköy", city = "İstanbul", district = "Kadıköy", addressLine = "Moda 1" },
            lines = new object[]
            {
                new { productId, description = "Merkeze", quantity = 3m, unitPrice = 10m, vatRate = 20m, unitCode = "C62" },
                new { productId, description = "İstanbula", quantity = 2m, unitPrice = 10m, vatRate = 20m, unitCode = "C62", warehouseId = wh2 }
            }
        });
        Assert.True(invoiceRes.StatusCode == HttpStatusCode.Created, await invoiceRes.Content.ReadAsStringAsync());
        var invoiceId = (await invoiceRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var issueRes = await _accounts.SendAsync(HttpMethod.Post, $"/api/finance/invoices/{invoiceId}/issue", account.Token,
            new { documentNumber = "TED2026000000010" });
        Assert.True(issueRes.StatusCode == HttpStatusCode.OK, await issueRes.Content.ReadAsStringAsync());
        await _accounts.ForStockAsync(account.Token, "Invoice", invoiceId, "Posted");

        var byWarehouse = (await _accounts.GetJsonAsync($"/api/products/{productId}/stocks", account.Token)).EnumerateArray().ToList();
        Assert.Equal(13m, byWarehouse.Single(w => w.GetProperty("warehouseId").GetGuid() == wh1).GetProperty("onHandQuantity").GetDecimal());
        Assert.Equal(10m, byWarehouse.Single(w => w.GetProperty("warehouseId").GetGuid() == wh2).GetProperty("onHandQuantity").GetDecimal());

        // Cancel invoice => both warehouses restore their exact balances.
        Assert.Equal(HttpStatusCode.NoContent,
            (await _accounts.SendAsync(HttpMethod.Delete, $"/api/finance/invoices/{invoiceId}", account.Token)).StatusCode);
        await _accounts.ForStockAsync(account.Token, "Invoice", invoiceId, "Cancelled");

        byWarehouse = (await _accounts.GetJsonAsync($"/api/products/{productId}/stocks", account.Token)).EnumerateArray().ToList();
        Assert.Equal(10m, byWarehouse.Single(w => w.GetProperty("warehouseId").GetGuid() == wh1).GetProperty("onHandQuantity").GetDecimal());
        Assert.Equal(8m, byWarehouse.Single(w => w.GetProperty("warehouseId").GetGuid() == wh2).GetProperty("onHandQuantity").GetDecimal());

        // NegativeStockPolicy.Block (2) refuses manual outbound exceeding warehouse balance.
        Assert.Equal(HttpStatusCode.OK, (await _accounts.SendAsync(HttpMethod.Put, "/api/company-settings/defaults/", account.Token,
            new { defaultUnitCode = "C62", stockFollowsDocuments = true, negativeStockPolicy = 2 })).StatusCode);

        var blockedMove = await _accounts.SendAsync(HttpMethod.Post, "/api/stock-movements", account.Token, new
        {
            productId, quantity = 15m, movementType = 1, warehouseId = wh1
        });
        Assert.Equal(HttpStatusCode.BadRequest, blockedMove.StatusCode);
    }

    [Fact]
    public async Task StockReservations_StockCounts_ReportsCsv_AndInventoryOutbox()
    {
        var account = await ReadyAccountAsync();
        var wh1 = (await CreateWarehouseAsync(account.Token, "MERKEZ", "Ana Depo")).GetProperty("id").GetGuid();
        var productId = await CreateProductAsync(account.Token, "CNT-1", stock: 10m, warehouseId: wh1);

        // Reservation reduces available balance and blocks over-reservation.
        var resCreate = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-reservations", account.Token, new
        {
            warehouseId = wh1, productId, quantity = 6m, referenceType = "Order", referenceNumber = "SIP-1"
        });
        Assert.Equal(HttpStatusCode.Created, resCreate.StatusCode);
        var resId = (await resCreate.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var stockAfterRes = await WarehouseStockAsync(account.Token, wh1, productId);
        Assert.Equal(6m, stockAfterRes.GetProperty("reservedQuantity").GetDecimal());
        Assert.Equal(4m, stockAfterRes.GetProperty("availableQuantity").GetDecimal());

        var overReserve = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-reservations", account.Token, new
        {
            warehouseId = wh1, productId, quantity = 5m
        });
        Assert.Equal(HttpStatusCode.BadRequest, overReserve.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-reservations/{resId}/release", account.Token, new { notes = "İptal" })).StatusCode);
        Assert.Equal(10m, (await WarehouseStockAsync(account.Token, wh1, productId)).GetProperty("availableQuantity").GetDecimal());

        // Create and consume another reservation.
        var res2 = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-reservations", account.Token, new
        {
            warehouseId = wh1, productId, quantity = 2m
        });
        var res2Id = (await res2.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-reservations/{res2Id}/consume", account.Token)).StatusCode);
        Assert.Equal(0m, (await WarehouseStockAsync(account.Token, wh1, productId)).GetProperty("reservedQuantity").GetDecimal());

        // Stock count adjusts warehouse balance and emits inventory outbox event.
        var countRes = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-counts", account.Token, new
        {
            warehouseId = wh1, countDate = DateTime.UtcNow, notes = "Yıl sonu sayım"
        });
        Assert.Equal(HttpStatusCode.Created, countRes.StatusCode);
        var countId = (await countRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var recordLines = await _accounts.SendAsync(HttpMethod.Put, $"/api/stock-counts/{countId}/lines", account.Token, new
        {
            lines = new[] { new { productId, countedQuantity = 13m, notes = "3 fazla" } }
        });
        Assert.Equal(HttpStatusCode.OK, recordLines.StatusCode);

        var postedCount = await SendIdempotentAsync(HttpMethod.Post, $"/api/stock-counts/{countId}/post", account.Token);
        Assert.Equal(HttpStatusCode.OK, postedCount.StatusCode);
        var countBody = await postedCount.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(countBody.GetProperty("adjustmentVoucherId").GetGuid() != Guid.Empty);
        Assert.Equal(13m, (await WarehouseStockAsync(account.Token, wh1, productId)).GetProperty("onHandQuantity").GetDecimal());

        var outboxCount = await PostgresFixture.ScalarAsync<long>(_fixture.AppAdminConnection, $"""
            SELECT count(*) FROM inventory.outbox_messages
            WHERE "Payload"->>'ProductId' = '{productId}'
            """);
        Assert.True(outboxCount >= 1);

        // CSV exports return 200 OK with text/csv and UTF-8 BOM.
        foreach (var path in new[]
                 {
                     $"/api/inventory/reports/valuation/export?warehouseId={wh1}",
                     $"/api/inventory/reports/movements/export?warehouseId={wh1}&productId={productId}"
                 })
        {
            var csvRes = await _accounts.SendAsync(HttpMethod.Get, path, account.Token);
            Assert.Equal(HttpStatusCode.OK, csvRes.StatusCode);
            Assert.StartsWith("text/csv", csvRes.Content.Headers.ContentType?.MediaType);
            var bytes = await csvRes.Content.ReadAsByteArrayAsync();
            Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
        }
    }

    [Fact]
    public async Task WmsLocations_LotsFefoFifo_AndSerialTwoStepTransferTraceability()
    {
        var account = await ReadyAccountAsync();
        var token = await EnableSerialTrackingAndRefreshTokenAsync(account);
        var wh1 = (await CreateWarehouseAsync(token, "MERKEZ", "Ana Depo")).GetProperty("id").GetGuid();
        var wh2 = (await CreateWarehouseAsync(token, "IST-01", "İstanbul Depo")).GetProperty("id").GetGuid();

        // Hierarchical locations in MERKEZ and a target location in IST-01.
        var zoneRes = await _accounts.SendAsync(HttpMethod.Post, $"/api/warehouses/{wh1}/locations", token, new
        {
            code = "A-01", name = "A Bölgesi", type = 0
        });
        Assert.Equal(HttpStatusCode.Created, zoneRes.StatusCode);
        var zoneId = (await zoneRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var binRes = await _accounts.SendAsync(HttpMethod.Post, $"/api/warehouses/{wh1}/locations", token, new
        {
            code = "A-01/R1", name = "Raf 1", type = 0, parentLocationId = zoneId
        });
        Assert.Equal(HttpStatusCode.Created, binRes.StatusCode);
        var binId = (await binRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var targetLocRes = await _accounts.SendAsync(HttpMethod.Post, $"/api/warehouses/{wh2}/locations", token, new
        {
            code = "B-01", name = "İstanbul Raf B1", type = 0
        });
        Assert.Equal(HttpStatusCode.Created, targetLocRes.StatusCode);
        var targetLocId = (await targetLocRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // Lot-tracked product with two lots (LATE entered first, SOON entered second with closer expiry).
        var lotProductId = await CreateProductAsync(token, "LOT-P1", stock: 0m, trackLot: true);

        var lot1Voucher = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-vouchers", token, new
        {
            voucherType = 0, warehouseId = wh1, voucherDate = DateTime.UtcNow,
            lines = new[] { new { productId = lotProductId, quantity = 6m, locationId = binId, lotNumber = "LOT-LATE", expiryDate = "2027-12-31" } }
        });
        Assert.Equal(HttpStatusCode.OK, (await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-vouchers/{(await lot1Voucher.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid()}/post", token)).StatusCode);

        var lot2Voucher = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-vouchers", token, new
        {
            voucherType = 0, warehouseId = wh1, voucherDate = DateTime.UtcNow,
            lines = new[] { new { productId = lotProductId, quantity = 5m, locationId = binId, lotNumber = "LOT-SOON", expiryDate = "2027-02-15" } }
        });
        Assert.Equal(HttpStatusCode.OK, (await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-vouchers/{(await lot2Voucher.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid()}/post", token)).StatusCode);

        var fefo = await _accounts.GetJsonAsync(
            $"/api/stock-lots/suggest-allocation?warehouseId={wh1}&productId={lotProductId}&quantity=8&strategy=0", token);
        Assert.Equal(["LOT-SOON", "LOT-LATE"], fefo.GetProperty("picks").EnumerateArray().Select(p => p.GetProperty("lotNumber").GetString()).ToArray());

        var fifo = await _accounts.GetJsonAsync(
            $"/api/stock-lots/suggest-allocation?warehouseId={wh1}&productId={lotProductId}&quantity=8&strategy=1", token);
        Assert.Equal(["LOT-LATE", "LOT-SOON"], fifo.GetProperty("picks").EnumerateArray().Select(p => p.GetProperty("lotNumber").GetString()).ToArray());

        // Serial-tracked product received with serials, dispatched (Reserved), then received (moved to IST-01 / B-01 & Available).
        var serialProductId = await CreateProductAsync(token, "SER-P1", stock: 0m, trackSerial: true);
        var srVoucher = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-vouchers", token, new
        {
            voucherType = 0, warehouseId = wh1, voucherDate = DateTime.UtcNow,
            lines = new[] { new { productId = serialProductId, quantity = 2m, locationId = binId, serialNumbers = new[] { "SN-100", "SN-101" } } }
        });
        Assert.Equal(HttpStatusCode.OK, (await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-vouchers/{(await srVoucher.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid()}/post", token)).StatusCode);

        var trRes = await SendIdempotentAsync(HttpMethod.Post, "/api/stock-vouchers", token, new
        {
            voucherType = 2, warehouseId = wh1, targetWarehouseId = wh2, autoReceive = false, voucherDate = DateTime.UtcNow,
            lines = new[] { new { productId = serialProductId, quantity = 2m, locationId = binId, targetLocationId = targetLocId, serialNumbers = new[] { "SN-100", "SN-101" } } }
        });
        var trId = (await trRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.OK, (await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-vouchers/{trId}/dispatch", token)).StatusCode);

        var serialsInTransit = (await _accounts.GetJsonAsync($"/api/serial-inventory?productId={serialProductId}", token)).EnumerateArray().ToList();
        Assert.All(serialsInTransit, s => Assert.Equal(1, s.GetProperty("status").GetInt32())); // Reserved

        Assert.Equal(HttpStatusCode.OK, (await SendIdempotentAsync(
            HttpMethod.Post, $"/api/stock-vouchers/{trId}/receive", token)).StatusCode);

        var serialsAfter = (await _accounts.GetJsonAsync($"/api/serial-inventory?productId={serialProductId}", token)).EnumerateArray().ToList();
        Assert.All(serialsAfter, s =>
        {
            Assert.Equal(0, s.GetProperty("status").GetInt32()); // Available
            Assert.Equal(wh2, s.GetProperty("warehouseId").GetGuid());
            Assert.Equal(targetLocId, s.GetProperty("locationId").GetGuid());
        });
    }

    // --- Helpers -------------------------------------------------------------------------------------------

    private async Task<TestAccounts.Account> ReadyAccountAsync()
    {
        var account = await _accounts.RegisterAsync();
        foreach (var (type, prefix) in new[] { (0, "EFA"), (1, "ARS"), (2, "IRS") })
        {
            var series = await _accounts.SendAsync(HttpMethod.Post, "/api/company-settings/document-series/", account.Token,
                new { documentType = type, prefix, isDefault = true });
            Assert.Equal(HttpStatusCode.Created, series.StatusCode);
        }

        return account;
    }

    private async Task<JsonElement> CreateWarehouseAsync(string token, string code, string name)
    {
        var res = await _accounts.SendAsync(HttpMethod.Post, "/api/warehouses", token, new { code, name });
        Assert.True(res.StatusCode == HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<Guid> CreateProductAsync(
        string token, string sku, decimal stock, Guid? warehouseId = null, bool trackSerial = false, bool trackLot = false)
    {
        var res = await _accounts.SendAsync(HttpMethod.Post, "/api/products", token, new
        {
            name = sku, sku, salesPrice = 10m, purchasePrice = 5m, unitCode = "C62",
            stockQuantity = stock, productType = 0, trackSerial, trackLot, warehouseId
        });
        Assert.True(res.StatusCode == HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<decimal> ProductStockAsync(string token, Guid productId) =>
        (await _accounts.GetJsonAsync($"/api/products/{productId}", token)).GetProperty("stockQuantity").GetDecimal();

    private async Task<JsonElement> WarehouseStockAsync(string token, Guid warehouseId, Guid productId)
    {
        var body = await _accounts.GetJsonAsync($"/api/warehouses/{warehouseId}/stocks?productId={productId}", token);
        return Assert.Single(body.GetProperty("items").EnumerateArray());
    }

    private async Task<string> EnableSerialTrackingAndRefreshTokenAsync(TestAccounts.Account account)
    {
        await PostgresFixture.ExecuteAsync(_fixture.MasterAdminConnection, $"""
            INSERT INTO master.tenant_features ("TenantId", "FeatureKey", "IsEnabled", "UpdatedAt", "UpdatedBy")
            VALUES ('{account.TenantId}', 'module.inventory.serial_tracking', true, NOW(), 'integration-test')
            ON CONFLICT ("TenantId", "FeatureKey") DO UPDATE SET "IsEnabled" = true, "UpdatedAt" = NOW();
            """);

        var exchange = await (
            await _accounts.SendAsync(HttpMethod.Post, "/api/identity/token", account.UserToken, new { tenantId = account.TenantId })
        ).Content.ReadFromJsonAsync<JsonElement>();
        return exchange.GetProperty("accessToken").GetString()!;
    }

    private Task<HttpResponseMessage> SendIdempotentAsync(
        HttpMethod method, string path, string token, object? body = null, string? idempotencyKey = null)
    {
        var client = _fixture.Factory.CreateClient();
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("Idempotency-Key", idempotencyKey ?? Guid.NewGuid().ToString());
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return client.SendAsync(request);
    }
}
