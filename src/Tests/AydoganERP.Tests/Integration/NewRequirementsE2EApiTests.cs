using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AydoganERP.Tests.Integration;

/// <summary>
/// Live End-to-End integration tests covering GS1/origin countries (Faz 1),
/// Quotes + Central Approvals + Orders + Stock Reservations + Invoice/Despatch conversion (Faz 2A &amp; 2B),
/// and ReportTemplates auto-seed, lifecycle, guards, and SuperAdmin sync/broadcast (Faz 3)
/// against real Docker PostgreSQL (RLS) and RabbitMQ (Outbox/Inbox) via <see cref="PostgresFixture"/>.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class NewRequirementsE2EApiTests
{
    private readonly HttpClient _client;
    private readonly TestAccounts _accounts;

    public NewRequirementsE2EApiTests(PostgresFixture fixture)
    {
        _client = fixture.Factory.CreateClient();
        _accounts = new TestAccounts(_client);
    }

    // ── 1. Faz 1 — GS1 Country Codes & Product Origin Country ─────────────────────────────────────

    [Fact]
    public async Task Gs1AndProductOriginCountry_EndToEnd()
    {
        var account = await ReadyAccountAsync();

        // Countries list returns >= 130 countries with TR first ("Türkiye")
        var countries = (await _accounts.GetJsonAsync("/api/system-reference/countries", account.Token))
            .EnumerateArray()
            .ToList();
        Assert.True(countries.Count >= 130, $"Expected >= 130 countries, got {countries.Count}.");
        Assert.Equal("TR", countries[0].GetProperty("code").GetString());
        Assert.Equal("Türkiye", countries[0].GetProperty("nameTr").GetString());

        // GS1 prefix resolution checks
        var trResolved = await _accounts.GetJsonAsync(
            "/api/system-reference/gs1/resolve?barcode=8690000000012",
            account.Token);
        Assert.True(trResolved.GetProperty("matched").GetBoolean());
        Assert.Equal("TR", trResolved.GetProperty("countryCode").GetString());
        Assert.Equal("Türkiye", trResolved.GetProperty("countryNameTr").GetString());

        var deResolved = await _accounts.GetJsonAsync(
            "/api/system-reference/gs1/resolve?barcode=4006381333931",
            account.Token);
        Assert.True(deResolved.GetProperty("matched").GetBoolean());
        Assert.Equal("DE", deResolved.GetProperty("countryCode").GetString());

        var unmatchedResolved = await _accounts.GetJsonAsync(
            "/api/system-reference/gs1/resolve?barcode=2001234567890",
            account.Token);
        Assert.False(unmatchedResolved.GetProperty("matched").GetBoolean());

        // Goods + 869... barcode, no originCountryCode -> auto-assigned TR / Türkiye
        var trProduct = await CreateProductAsync(account.Token, new
        {
            name = "E2E Türk Malı Ürün",
            sku = "E2E-TR-" + UniqueSuffix(),
            productType = 0, // Goods
            unitCode = "C62",
            barcode = "8690000000012",
            salesPrice = 100m,
            purchasePrice = 60m,
            currency = "TRY"
        });
        var trProductId = trProduct.GetProperty("id").GetGuid();
        Assert.Equal("TR", trProduct.GetProperty("originCountryCode").GetString());
        Assert.Equal("Türkiye", trProduct.GetProperty("originCountryName").GetString());

        // Goods + 400... barcode + explicit originCountryCode: "CN" -> manual override preserved
        var cnProduct = await CreateProductAsync(account.Token, new
        {
            name = "E2E Çin Menşeli Ürün",
            sku = "E2E-CN-" + UniqueSuffix(),
            productType = 0, // Goods
            unitCode = "C62",
            barcode = "4006381333931",
            originCountryCode = "CN",
            salesPrice = 120m,
            purchasePrice = 70m,
            currency = "TRY"
        });
        var cnProductId = cnProduct.GetProperty("id").GetGuid();
        Assert.Equal("CN", cnProduct.GetProperty("originCountryCode").GetString());
        Assert.Equal("Çin", cnProduct.GetProperty("originCountryName").GetString());

        // Goods + no barcode + no originCountryCode -> 400 Bad Request
        var missingOriginRes = await SendIdempotentAsync(HttpMethod.Post, "/api/products", account.Token, new
        {
            name = "E2E Menşesiz Mal",
            sku = "E2E-NOORIG-" + UniqueSuffix(),
            productType = 0, // Goods
            unitCode = "C62",
            salesPrice = 50m,
            purchasePrice = 25m,
            currency = "TRY"
        });
        Assert.Equal(HttpStatusCode.BadRequest, missingOriginRes.StatusCode);

        // Service + no originCountryCode -> 201 Created, originCountryCode == null
        var serviceProduct = await CreateProductAsync(account.Token, new
        {
            name = "E2E Danışmanlık Hizmeti",
            sku = "E2E-SRV-" + UniqueSuffix(),
            productType = 1, // Service
            unitCode = "C62",
            salesPrice = 500m,
            purchasePrice = 0m,
            currency = "TRY"
        });
        Assert.Equal(JsonValueKind.Null, serviceProduct.GetProperty("originCountryCode").ValueKind);

        // GET /api/products?originCountryCode=TR includes TR product and excludes CN product
        var trList = await _accounts.GetJsonAsync("/api/products?originCountryCode=TR&pageSize=100", account.Token);
        var trIds = trList.GetProperty("items")
            .EnumerateArray()
            .Select(p => p.GetProperty("id").GetGuid())
            .ToHashSet();
        Assert.Contains(trProductId, trIds);
        Assert.DoesNotContain(cnProductId, trIds);
    }

    // ── 2. Faz 2A — Quote → Central Approvals (RabbitMQ) → Order ─────────────────────────────────

    [Fact]
    public async Task QuoteApprovalAndOrderConversion_EndToEnd()
    {
        var account = await ReadyAccountAsync();

        var product = await CreateProductAsync(account.Token, new
        {
            name = "E2E Teklif Kataloğu Ürünü",
            sku = "E2E-QP-" + UniqueSuffix(),
            productType = 0,
            unitCode = "C62",
            barcode = "8690000000029",
            salesPrice = 250m,
            purchasePrice = 150m,
            currency = "TRY"
        });
        var productId = product.GetProperty("id").GetGuid();

        // Create Sales Quote with free-text prospect and a free-text line + catalog product line
        var quoteNumber = "TEK-E2E-" + UniqueSuffix();
        var createQuoteRes = await SendIdempotentAsync(HttpMethod.Post, "/api/quotes", account.Token, new
        {
            documentNumber = quoteNumber,
            direction = 0, // Sales
            quoteDate = DateTime.UtcNow,
            validUntil = DateTime.UtcNow.AddDays(15),
            customerId = (Guid?)null,
            prospectName = "Serbest Müşteri A.Ş.",
            prospectTaxNumber = "9876543210",
            prospectPhone = "02125550000",
            prospectEmail = "teklif@serbest.local",
            prospectAddress = "İstanbul / Kadıköy",
            currency = "TRY",
            exchangeRate = 1m,
            notes = "Faz 2A E2E teklif testi",
            lines = new object[]
            {
                new
                {
                    productId = (Guid?)null,
                    productCode = (string?)null,
                    description = "Serbest kalem: Özel kurulum hizmeti",
                    unitCode = "C62",
                    quantity = 1m,
                    unitPrice = 500m,
                    discountRate = 0m,
                    vatRate = 20m
                },
                new
                {
                    productId,
                    productCode = product.GetProperty("sku").GetString(),
                    description = product.GetProperty("name").GetString(),
                    unitCode = "C62",
                    quantity = 2m,
                    unitPrice = 250m,
                    discountRate = 0m,
                    vatRate = 20m
                }
            }
        });
        Assert.True(createQuoteRes.StatusCode == HttpStatusCode.Created, await createQuoteRes.Content.ReadAsStringAsync());
        var quote = await createQuoteRes.Content.ReadFromJsonAsync<JsonElement>();
        var quoteId = quote.GetProperty("id").GetGuid();
        Assert.Equal("Serbest Müşteri A.Ş.", quote.GetProperty("prospectName").GetString());
        Assert.Equal(2, quote.GetProperty("lines").GetArrayLength());

        // Converting before approval must return 400 Bad Request
        var prematureConvertRes = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/quotes/{quoteId}/convert-to-order",
            account.Token,
            new { });
        Assert.Equal(HttpStatusCode.BadRequest, prematureConvertRes.StatusCode);

        // Submit Quote for approval
        var submitRes = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/quotes/{quoteId}/submit-approval",
            account.Token,
            new { summary = "E2E teklif onayı" });
        Assert.True(submitRes.StatusCode == HttpStatusCode.OK, await submitRes.Content.ReadAsStringAsync());
        var submittedQuote = await submitRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, submittedQuote.GetProperty("status").GetInt32()); // PendingApproval
        Assert.True(submittedQuote.TryGetProperty("approvalRequestId", out var reqIdProp)
                    && reqIdProp.ValueKind == JsonValueKind.String);
        var approvalRequestId = reqIdProp.GetGuid();

        // Verify it appears in GET /api/approvals/requests?status=0 (Pending)
        var pendingRequests = (await _accounts.GetJsonAsync("/api/approvals/requests?status=0", account.Token))
            .EnumerateArray()
            .ToList();
        Assert.Contains(pendingRequests, r => r.GetProperty("id").GetGuid() == approvalRequestId);

        // Approve the request
        var approveRes = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/approvals/requests/{approvalRequestId}/approve",
            account.Token,
            new { comment = "Teklif uygun görüldü" });
        Assert.True(approveRes.StatusCode == HttpStatusCode.OK, await approveRes.Content.ReadAsStringAsync());

        // Poll GET /api/quotes/{id} up to 10s for RabbitMQ Outbox/Inbox ApprovalCompletedConsumer
        await WaitForAsync(async () =>
        {
            var q = await _accounts.GetJsonAsync($"/api/quotes/{quoteId}", account.Token);
            return q.GetProperty("status").GetInt32() == 2; // Approved
        }, TimeSpan.FromSeconds(10), $"quote {quoteId} to become Approved via RabbitMQ");

        // Convert approved Quote to Order
        var convertRes = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/quotes/{quoteId}/convert-to-order",
            account.Token,
            new { });
        Assert.True(
            convertRes.StatusCode is HttpStatusCode.Created or HttpStatusCode.OK,
            await convertRes.Content.ReadAsStringAsync());
        var convertedOrder = await convertRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(quoteId, convertedOrder.GetProperty("sourceQuoteId").GetGuid());
        Assert.Equal(1, convertedOrder.GetProperty("sourceChannel").GetInt32()); // QuoteConversion

        // Quote must now be Converted (7)
        var quoteAfter = await _accounts.GetJsonAsync($"/api/quotes/{quoteId}", account.Token);
        Assert.Equal(7, quoteAfter.GetProperty("status").GetInt32()); // Converted
        Assert.Equal(convertedOrder.GetProperty("id").GetGuid(), quoteAfter.GetProperty("convertedOrderId").GetGuid());
    }

    // ── 3. Faz 2B — Multi-Step Approval Policy + Stock Reservation + Multi-Order Conversion ───────

    [Fact]
    public async Task MultiStepApprovalOrderReservationAndInvoiceConversion_EndToEnd()
    {
        var account = await ReadyAccountAsync();

        // Create Warehouse
        var createWhRes = await SendIdempotentAsync(HttpMethod.Post, "/api/warehouses", account.Token, new
        {
            code = "WH-E2E-" + UniqueSuffix(),
            name = "E2E Sipariş Deposu"
        });
        Assert.True(createWhRes.StatusCode == HttpStatusCode.Created, await createWhRes.Content.ReadAsStringAsync());
        var warehouseId = (await createWhRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // Create Goods product with opening stock 100 and 869... barcode (auto origin TR)
        var product = await CreateProductAsync(account.Token, new
        {
            name = "E2E Rezerve Ürün",
            sku = "E2E-RSV-" + UniqueSuffix(),
            productType = 0, // Goods
            unitCode = "C62",
            barcode = "8690000000036",
            salesPrice = 100m,
            purchasePrice = 50m,
            currency = "TRY",
            stockQuantity = 100m,
            warehouseId
        });
        var productId = product.GetProperty("id").GetGuid();
        Assert.Equal("TR", product.GetProperty("originCountryCode").GetString());

        // Ensure opening stock is visible in WarehouseStocks before starting order reservation assertions
        await WaitForAsync(async () =>
        {
            var stock = await TryGetWarehouseStockAsync(account.Token, warehouseId, productId);
            return stock.HasValue && stock.Value.GetProperty("onHandQuantity").GetDecimal() == 100m;
        }, TimeSpan.FromSeconds(10), "opening stock 100 in warehouse");

        // Create Customer for consolidated invoicing
        var customer = await CreateCustomerAsync(account.Token, "E2E Sipariş Müşteri Ltd.", "1234567890");
        var customerId = customer.GetProperty("id").GetGuid();

        // Create 2-step ApprovalPolicy for SalesOrder (documentType = 2, minAmount = 100)
        var policyRes = await SendIdempotentAsync(HttpMethod.Post, "/api/approvals/policies", account.Token, new
        {
            name = "E2E 2 Adımlı Sipariş Politikası",
            documentType = 2, // SalesOrder
            minAmount = 100m,
            maxAmount = (decimal?)null,
            currency = "TRY",
            branchId = (Guid?)null,
            isActive = true,
            priority = 1,
            steps = new object[]
            {
                new { name = "Satış Müdürü Onayı", approverRoleName = (string?)null, approverUserId = (Guid?)null, requireAll = false },
                new { name = "Finans Onayı", approverRoleName = (string?)null, approverUserId = (Guid?)null, requireAll = false }
            }
        });
        Assert.True(policyRes.StatusCode == HttpStatusCode.Created, await policyRes.Content.ReadAsStringAsync());

        // Create Order 1 (Trendyol, qty 10) and Order 2 (Manual, qty 5)
        var order1DocNo = "SIP-TY-" + UniqueSuffix();
        var order1 = await CreateOrderAsync(account.Token, new
        {
            documentNumber = order1DocNo,
            direction = 0, // Sales
            orderDate = DateTime.UtcNow,
            expectedDeliveryDate = DateTime.UtcNow.AddDays(3),
            sourceQuoteId = (Guid?)null,
            customerId,
            prospectName = (string?)null,
            prospectTaxNumber = (string?)null,
            prospectPhone = (string?)null,
            prospectEmail = (string?)null,
            prospectAddress = (string?)null,
            currency = "TRY",
            exchangeRate = 1m,
            warehouseId,
            reserveStockOnApproval = true,
            sourceChannel = 2, // Trendyol
            externalOrderId = "TY-E2E-" + UniqueSuffix(),
            externalOrderNumber = "TY-NO-" + UniqueSuffix(),
            integrationConnectionId = (Guid?)null,
            cargoCompany = "Yurtiçi Kargo",
            cargoTrackingNumber = (string?)null,
            shippingAddress = "İstanbul",
            notes = "Trendyol E2E Sipariş 1",
            lines = new object[]
            {
                new { productId, productCode = product.GetProperty("sku").GetString(), description = product.GetProperty("name").GetString(), unitCode = "C62", quantity = 10m, unitPrice = 100m, discountRate = 0m, vatRate = 20m }
            }
        });
        var order1Id = order1.GetProperty("id").GetGuid();

        var order2DocNo = "SIP-MAN-" + UniqueSuffix();
        var order2 = await CreateOrderAsync(account.Token, new
        {
            documentNumber = order2DocNo,
            direction = 0, // Sales
            orderDate = DateTime.UtcNow,
            expectedDeliveryDate = DateTime.UtcNow.AddDays(4),
            sourceQuoteId = (Guid?)null,
            customerId,
            prospectName = (string?)null,
            prospectTaxNumber = (string?)null,
            prospectPhone = (string?)null,
            prospectEmail = (string?)null,
            prospectAddress = (string?)null,
            currency = "TRY",
            exchangeRate = 1m,
            warehouseId,
            reserveStockOnApproval = true,
            sourceChannel = 0, // Manual
            externalOrderId = (string?)null,
            externalOrderNumber = (string?)null,
            integrationConnectionId = (Guid?)null,
            cargoCompany = (string?)null,
            cargoTrackingNumber = (string?)null,
            shippingAddress = "İstanbul",
            notes = "Manuel E2E Sipariş 2",
            lines = new object[]
            {
                new { productId, productCode = product.GetProperty("sku").GetString(), description = product.GetProperty("name").GetString(), unitCode = "C62", quantity = 5m, unitPrice = 100m, discountRate = 0m, vatRate = 20m }
            }
        });
        var order2Id = order2.GetProperty("id").GetGuid();

        // Converting unapproved Order 1 to Invoice must fail with 400 Bad Request
        var unapprovedConvertRes = await SendIdempotentAsync(
            HttpMethod.Post,
            "/api/orders/convert-to-invoice",
            account.Token,
            new { orderIds = new[] { order1Id } });
        Assert.Equal(HttpStatusCode.BadRequest, unapprovedConvertRes.StatusCode);

        // Submit BOTH orders for approval
        var order1ReqId = await SubmitOrderForApprovalAsync(account.Token, order1Id);
        var order2ReqId = await SubmitOrderForApprovalAsync(account.Token, order2Id);

        // Order 1 Step 1 approve -> stays Pending (currentStepOrder == 2), Order stays PendingApproval (1)
        var step1Res = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/approvals/requests/{order1ReqId}/approve",
            account.Token,
            new { comment = "1. adım onay" });
        Assert.True(step1Res.StatusCode == HttpStatusCode.OK, await step1Res.Content.ReadAsStringAsync());
        var step1Dto = await step1Res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, step1Dto.GetProperty("status").GetInt32()); // Pending
        Assert.Equal(2, step1Dto.GetProperty("currentStepOrder").GetInt32());
        Assert.Equal(2, step1Dto.GetProperty("totalSteps").GetInt32());

        var order1Mid = await _accounts.GetJsonAsync($"/api/orders/{order1Id}", account.Token);
        Assert.Equal(1, order1Mid.GetProperty("status").GetInt32()); // PendingApproval

        // Order 1 Step 2 approve -> triggers RabbitMQ ApprovalCompletedConsumer -> Approved + stock reserved
        var step2Res = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/approvals/requests/{order1ReqId}/approve",
            account.Token,
            new { comment = "2. adım final onay" });
        Assert.True(step2Res.StatusCode == HttpStatusCode.OK, await step2Res.Content.ReadAsStringAsync());
        var step2Dto = await step2Res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, step2Dto.GetProperty("status").GetInt32()); // Approved

        await WaitForAsync(async () =>
        {
            var o = await _accounts.GetJsonAsync($"/api/orders/{order1Id}", account.Token);
            return o.GetProperty("status").GetInt32() == 2 && o.GetProperty("isStockReserved").GetBoolean();
        }, TimeSpan.FromSeconds(10), $"order1 {order1Id} Approved and stock reserved");

        var stockAfterO1 = await GetWarehouseStockAsync(account.Token, warehouseId, productId);
        Assert.Equal(100m, stockAfterO1.GetProperty("onHandQuantity").GetDecimal());
        Assert.Equal(10m, stockAfterO1.GetProperty("reservedQuantity").GetDecimal());
        Assert.Equal(90m, stockAfterO1.GetProperty("availableQuantity").GetDecimal());

        // Approve Order 2 through both steps -> reservedQuantity becomes 15, availableQuantity becomes 85
        await ApproveOrderAllStepsAsync(account.Token, order2ReqId, order2Id);

        var stockAfterO2 = await GetWarehouseStockAsync(account.Token, warehouseId, productId);
        Assert.Equal(100m, stockAfterO2.GetProperty("onHandQuantity").GetDecimal());
        Assert.Equal(15m, stockAfterO2.GetProperty("reservedQuantity").GetDecimal());
        Assert.Equal(85m, stockAfterO2.GetProperty("availableQuantity").GetDecimal());

        // Convert BOTH approved orders into 1 Draft Invoice
        var convertInvRes = await SendIdempotentAsync(
            HttpMethod.Post,
            "/api/orders/convert-to-invoice",
            account.Token,
            new { orderIds = new[] { order1Id, order2Id }, notes = "Konsolide E2E Fatura" });
        Assert.True(
            convertInvRes.StatusCode is HttpStatusCode.OK or HttpStatusCode.Created,
            await convertInvRes.Content.ReadAsStringAsync());
        var convertInvResult = await convertInvRes.Content.ReadFromJsonAsync<JsonElement>();
        var invoiceId = convertInvResult.GetProperty("invoiceId").GetGuid();
        Assert.Equal(2, convertInvResult.GetProperty("linkedOrderCount").GetInt32());

        // GET /api/finance/invoices/{invoiceId} -> linkedOrders contains BOTH order1 and order2 with order numbers
        var invoice = await _accounts.GetJsonAsync($"/api/finance/invoices/{invoiceId}", account.Token);
        var linkedInvoiceOrders = invoice.GetProperty("linkedOrders").EnumerateArray().ToList();
        Assert.Equal(2, linkedInvoiceOrders.Count);
        Assert.Contains(linkedInvoiceOrders, lo =>
            lo.GetProperty("orderId").GetGuid() == order1Id && lo.GetProperty("orderNumber").GetString() == order1DocNo);
        Assert.Contains(linkedInvoiceOrders, lo =>
            lo.GetProperty("orderId").GetGuid() == order2Id && lo.GetProperty("orderNumber").GetString() == order2DocNo);

        // Both orders are now Completed (5) and reservations consumed
        var order1Final = await _accounts.GetJsonAsync($"/api/orders/{order1Id}", account.Token);
        var order2Final = await _accounts.GetJsonAsync($"/api/orders/{order2Id}", account.Token);
        Assert.Equal(5, order1Final.GetProperty("status").GetInt32()); // Completed
        Assert.Equal(5, order2Final.GetProperty("status").GetInt32()); // Completed

        var stockAfterInvoice = await GetWarehouseStockAsync(account.Token, warehouseId, productId);
        Assert.Equal(100m, stockAfterInvoice.GetProperty("onHandQuantity").GetDecimal());
        Assert.Equal(0m, stockAfterInvoice.GetProperty("reservedQuantity").GetDecimal());
        Assert.Equal(100m, stockAfterInvoice.GetProperty("availableQuantity").GetDecimal());

        // 3rd order: Partial despatch conversion (qty 10, despatch 4 -> PartiallyFulfilled)
        var order3DocNo = "SIP-DSP-" + UniqueSuffix();
        var order3 = await CreateOrderAsync(account.Token, new
        {
            documentNumber = order3DocNo,
            direction = 0,
            orderDate = DateTime.UtcNow,
            expectedDeliveryDate = DateTime.UtcNow.AddDays(5),
            sourceQuoteId = (Guid?)null,
            customerId,
            prospectName = (string?)null,
            prospectTaxNumber = (string?)null,
            prospectPhone = (string?)null,
            prospectEmail = (string?)null,
            prospectAddress = (string?)null,
            currency = "TRY",
            exchangeRate = 1m,
            warehouseId,
            reserveStockOnApproval = true,
            sourceChannel = 0,
            externalOrderId = (string?)null,
            externalOrderNumber = (string?)null,
            integrationConnectionId = (Guid?)null,
            cargoCompany = (string?)null,
            cargoTrackingNumber = (string?)null,
            shippingAddress = "Ankara",
            notes = "Kısmi irsaliye E2E sipariş 3",
            lines = new object[]
            {
                new { productId, productCode = product.GetProperty("sku").GetString(), description = product.GetProperty("name").GetString(), unitCode = "C62", quantity = 10m, unitPrice = 100m, discountRate = 0m, vatRate = 20m }
            }
        });
        var order3Id = order3.GetProperty("id").GetGuid();
        var order3LineId = order3.GetProperty("lines")[0].GetProperty("id").GetGuid();
        var order3ReqId = await SubmitOrderForApprovalAsync(account.Token, order3Id);
        await ApproveOrderAllStepsAsync(account.Token, order3ReqId, order3Id);

        var convertDespRes = await SendIdempotentAsync(
            HttpMethod.Post,
            "/api/orders/convert-to-despatch",
            account.Token,
            new
            {
                orderIds = new[] { order3Id },
                lineQuantities = new[] { new { orderLineId = order3LineId, quantity = 4m } },
                notes = "Kısmi E2E İrsaliye"
            });
        Assert.True(
            convertDespRes.StatusCode is HttpStatusCode.OK or HttpStatusCode.Created,
            await convertDespRes.Content.ReadAsStringAsync());
        var convertDespResult = await convertDespRes.Content.ReadFromJsonAsync<JsonElement>();
        var despatchId = convertDespResult.GetProperty("despatchId").GetGuid();

        var order3AfterDesp = await _accounts.GetJsonAsync($"/api/orders/{order3Id}", account.Token);
        Assert.Equal(4, order3AfterDesp.GetProperty("status").GetInt32()); // PartiallyFulfilled

        var despatch = await _accounts.GetJsonAsync($"/api/finance/despatches/{despatchId}", account.Token);
        var linkedDespOrders = despatch.GetProperty("linkedOrders").EnumerateArray().ToList();
        Assert.Contains(linkedDespOrders, lo =>
            lo.GetProperty("orderId").GetGuid() == order3Id && lo.GetProperty("orderNumber").GetString() == order3DocNo);

        var stockAfterPartialDesp = await GetWarehouseStockAsync(account.Token, warehouseId, productId);
        Assert.Equal(6m, stockAfterPartialDesp.GetProperty("reservedQuantity").GetDecimal());
        Assert.Equal(94m, stockAfterPartialDesp.GetProperty("availableQuantity").GetDecimal());

        // 4th order: Cancel reserved order -> releases reservation
        var order4DocNo = "SIP-CNC-" + UniqueSuffix();
        var order4 = await CreateOrderAsync(account.Token, new
        {
            documentNumber = order4DocNo,
            direction = 0,
            orderDate = DateTime.UtcNow,
            expectedDeliveryDate = DateTime.UtcNow.AddDays(5),
            sourceQuoteId = (Guid?)null,
            customerId,
            prospectName = (string?)null,
            prospectTaxNumber = (string?)null,
            prospectPhone = (string?)null,
            prospectEmail = (string?)null,
            prospectAddress = (string?)null,
            currency = "TRY",
            exchangeRate = 1m,
            warehouseId,
            reserveStockOnApproval = true,
            sourceChannel = 0,
            externalOrderId = (string?)null,
            externalOrderNumber = (string?)null,
            integrationConnectionId = (Guid?)null,
            cargoCompany = (string?)null,
            cargoTrackingNumber = (string?)null,
            shippingAddress = "İzmir",
            notes = "İptal E2E sipariş 4",
            lines = new object[]
            {
                new { productId, productCode = product.GetProperty("sku").GetString(), description = product.GetProperty("name").GetString(), unitCode = "C62", quantity = 8m, unitPrice = 100m, discountRate = 0m, vatRate = 20m }
            }
        });
        var order4Id = order4.GetProperty("id").GetGuid();
        var order4ReqId = await SubmitOrderForApprovalAsync(account.Token, order4Id);
        await ApproveOrderAllStepsAsync(account.Token, order4ReqId, order4Id);

        var stockBeforeCancel = await GetWarehouseStockAsync(account.Token, warehouseId, productId);
        Assert.Equal(14m, stockBeforeCancel.GetProperty("reservedQuantity").GetDecimal()); // 6 + 8

        var cancelRes = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/orders/{order4Id}/cancel",
            account.Token,
            new { reason = "Müşteri vazgeçti" });
        Assert.True(cancelRes.StatusCode == HttpStatusCode.OK, await cancelRes.Content.ReadAsStringAsync());
        var cancelledOrder = await cancelRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(6, cancelledOrder.GetProperty("status").GetInt32()); // Cancelled

        var stockAfterCancel = await GetWarehouseStockAsync(account.Token, warehouseId, productId);
        Assert.Equal(6m, stockAfterCancel.GetProperty("reservedQuantity").GetDecimal()); // 8 released
        Assert.Equal(94m, stockAfterCancel.GetProperty("availableQuantity").GetDecimal());
    }

    // ── 4. Faz 3 — ReportTemplate Auto-Seed, Clone, Default Fallback, Guards, Admin Sync/Broadcast

    [Fact]
    public async Task ReportTemplatesAutoSeedAndLifecycle_EndToEnd()
    {
        var account = await ReadyAccountAsync();

        // Poll GET /api/report-templates until all 6 standard system templates are seeded via RabbitMQ
        List<JsonElement> seededTemplates = [];
        await WaitForAsync(async () =>
        {
            var res = await _accounts.SendAsync(HttpMethod.Get, "/api/report-templates", account.Token);
            if (res.StatusCode != HttpStatusCode.OK)
            {
                return false;
            }

            var items = (await res.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
            if (items.Count >= 6 && items.Count(t => t.GetProperty("isSystem").GetBoolean()) >= 6)
            {
                seededTemplates = items;
                return true;
            }

            return false;
        }, TimeSpan.FromSeconds(10), "6 system report templates auto-seeded via RabbitMQ");

        Assert.All(seededTemplates.Where(t => t.GetProperty("isSystem").GetBoolean()), t =>
        {
            Assert.Equal(JsonValueKind.Null, t.GetProperty("templateJson").ValueKind);
        });

        // GET /api/report-templates/default?documentType=6 -> STD_PRODUCT_BARCODE_60X40 (60x40)
        var defaultBarcode = await _accounts.GetJsonAsync(
            "/api/report-templates/default?documentType=6",
            account.Token);
        var sysBarcodeId = defaultBarcode.GetProperty("id").GetGuid();
        Assert.Equal("STD_PRODUCT_BARCODE_60X40", defaultBarcode.GetProperty("code").GetString());
        Assert.True(defaultBarcode.GetProperty("isSystem").GetBoolean());
        Assert.Equal(JsonValueKind.String, defaultBarcode.GetProperty("templateJson").ValueKind);
        Assert.Equal(60m, defaultBarcode.GetProperty("widthMm").GetDecimal());
        Assert.Equal(40m, defaultBarcode.GetProperty("heightMm").GetDecimal());

        // Guards: PUT and DELETE on system template return 400 Bad Request
        var putSysRes = await _accounts.SendAsync(
            HttpMethod.Put,
            $"/api/report-templates/{sysBarcodeId}",
            account.Token,
            new
            {
                name = "Değiştirilmiş Sistem Şablonu",
                templateJson = defaultBarcode.GetProperty("templateJson").GetString(),
                schemaVersion = 1,
                sortOrder = 50
            });
        Assert.Equal(HttpStatusCode.BadRequest, putSysRes.StatusCode);

        var deleteSysRes = await _accounts.SendAsync(
            HttpMethod.Delete,
            $"/api/report-templates/{sysBarcodeId}",
            account.Token);
        Assert.Equal(HttpStatusCode.BadRequest, deleteSysRes.StatusCode);

        // Clone system template
        var cloneName = "Özel Barkod Etiketi 80x50";
        var cloneRes = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/report-templates/{sysBarcodeId}/clone",
            account.Token,
            new { name = cloneName, description = "Özel barkod tasarımı", setAsDefault = false });
        Assert.True(cloneRes.StatusCode == HttpStatusCode.Created, await cloneRes.Content.ReadAsStringAsync());
        var cloned = await cloneRes.Content.ReadFromJsonAsync<JsonElement>();
        var cloneId = cloned.GetProperty("id").GetGuid();
        Assert.False(cloned.GetProperty("isSystem").GetBoolean());
        Assert.Equal(sysBarcodeId, cloned.GetProperty("clonedFromTemplateId").GetGuid());

        var clonedJsonStr = cloned.GetProperty("templateJson").GetString()!;
        var clonedJsonNode = JsonNode.Parse(clonedJsonStr)!.AsObject();
        Assert.Equal(cloneId.ToString(), clonedJsonNode["id"]!.GetValue<string>());
        Assert.Equal(cloneName, clonedJsonNode["name"]!.GetValue<string>());

        // Update clone changing widthMm to 80 and heightMm to 50 -> version == 2
        clonedJsonNode["pageSettings"]!["widthMm"] = 80;
        clonedJsonNode["pageSettings"]!["heightMm"] = 50;
        var updateCloneRes = await _accounts.SendAsync(
            HttpMethod.Put,
            $"/api/report-templates/{cloneId}",
            account.Token,
            new
            {
                name = cloneName,
                description = "Güncellendi 80x50",
                templateJson = clonedJsonNode.ToJsonString(),
                schemaVersion = 1,
                sortOrder = 55
            });
        Assert.True(updateCloneRes.StatusCode == HttpStatusCode.OK, await updateCloneRes.Content.ReadAsStringAsync());
        var updatedClone = await updateCloneRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, updatedClone.GetProperty("version").GetInt32());
        Assert.Equal(80m, updatedClone.GetProperty("widthMm").GetDecimal());
        Assert.Equal(50m, updatedClone.GetProperty("heightMm").GetDecimal());

        // Set clone as default -> GET /default returns cloneId
        var setDefaultRes = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/report-templates/{cloneId}/set-default",
            account.Token);
        Assert.True(setDefaultRes.StatusCode == HttpStatusCode.OK, await setDefaultRes.Content.ReadAsStringAsync());

        var defaultAfterSet = await _accounts.GetJsonAsync(
            "/api/report-templates/default?documentType=6",
            account.Token);
        Assert.Equal(cloneId, defaultAfterSet.GetProperty("id").GetGuid());

        // Delete clone -> 204 No Content, default falls back to sysBarcodeId
        var deleteCloneRes = await _accounts.SendAsync(
            HttpMethod.Delete,
            $"/api/report-templates/{cloneId}",
            account.Token);
        Assert.Equal(HttpStatusCode.NoContent, deleteCloneRes.StatusCode);

        var defaultAfterDelete = await _accounts.GetJsonAsync(
            "/api/report-templates/default?documentType=6",
            account.Token);
        Assert.Equal(sysBarcodeId, defaultAfterDelete.GetProperty("id").GetGuid());

        // Toggle active false on sole active system template -> 400 Bad Request
        var toggleSoleRes = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/report-templates/{sysBarcodeId}/toggle-active",
            account.Token,
            new { isActive = false });
        Assert.Equal(HttpStatusCode.BadRequest, toggleSoleRes.StatusCode);

        // SuperAdmin catalog, sync-defaults, and broadcast
        var superAdminToken = await SuperAdminTokenAsync();

        var catalog = (await _accounts.GetJsonAsync("/api/admin/report-templates", superAdminToken))
            .EnumerateArray()
            .ToList();
        Assert.True(catalog.Count >= 6, $"Expected >= 6 catalog templates, got {catalog.Count}.");
        var catalogId = catalog.First(c => c.GetProperty("code").GetString() == "STD_PRODUCT_BARCODE_60X40")
            .GetProperty("id").GetGuid();

        var syncRes = await SendIdempotentAsync(
            HttpMethod.Post,
            "/api/admin/report-templates/sync-defaults",
            superAdminToken,
            new { });
        Assert.True(syncRes.StatusCode == HttpStatusCode.OK, await syncRes.Content.ReadAsStringAsync());
        var syncBody = await syncRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(syncBody.GetProperty("companiesProcessed").GetInt32() >= 1);

        var broadcastRes = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/admin/report-templates/{catalogId}/broadcast",
            superAdminToken,
            new { overwriteExistingSystemCopies = false });
        Assert.True(broadcastRes.StatusCode == HttpStatusCode.OK, await broadcastRes.Content.ReadAsStringAsync());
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

    private Task<HttpResponseMessage> SendIdempotentAsync(
        HttpMethod method,
        string path,
        string token,
        object? body = null)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        if (body != null)
        {
            request.Content = JsonContent.Create(body);
        }

        return _client.SendAsync(request);
    }

    private async Task<JsonElement> CreateProductAsync(string token, object body)
    {
        var res = await SendIdempotentAsync(HttpMethod.Post, "/api/products", token, body);
        Assert.True(res.StatusCode == HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<JsonElement> CreateCustomerAsync(string token, string customerName, string taxNumber)
    {
        var res = await SendIdempotentAsync(HttpMethod.Post, "/api/customers", token, new
        {
            code = (string?)null,
            customerName,
            name = (string?)null,
            surName = (string?)null,
            type = 2, // Both
            partyType = 2, // Entity
            taxNumber,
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
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<JsonElement> CreateOrderAsync(string token, object body)
    {
        var res = await SendIdempotentAsync(HttpMethod.Post, "/api/orders", token, body);
        Assert.True(res.StatusCode == HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<Guid> SubmitOrderForApprovalAsync(string token, Guid orderId)
    {
        var res = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/orders/{orderId}/submit-approval",
            token,
            new { summary = "E2E sipariş onayı" });
        Assert.True(res.StatusCode == HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        var dto = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, dto.GetProperty("status").GetInt32()); // PendingApproval
        return dto.GetProperty("approvalRequestId").GetGuid();
    }

    private async Task ApproveOrderAllStepsAsync(string token, Guid approvalRequestId, Guid orderId)
    {
        var s1 = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/approvals/requests/{approvalRequestId}/approve",
            token,
            new { comment = "Adım 1 onay" });
        Assert.True(s1.StatusCode == HttpStatusCode.OK, await s1.Content.ReadAsStringAsync());

        var s2 = await SendIdempotentAsync(
            HttpMethod.Post,
            $"/api/approvals/requests/{approvalRequestId}/approve",
            token,
            new { comment = "Adım 2 onay" });
        Assert.True(s2.StatusCode == HttpStatusCode.OK, await s2.Content.ReadAsStringAsync());

        await WaitForAsync(async () =>
        {
            var o = await _accounts.GetJsonAsync($"/api/orders/{orderId}", token);
            return o.GetProperty("status").GetInt32() == 2 && o.GetProperty("isStockReserved").GetBoolean();
        }, TimeSpan.FromSeconds(10), $"order {orderId} Approved and stock reserved");
    }

    private async Task<JsonElement?> TryGetWarehouseStockAsync(string token, Guid warehouseId, Guid productId)
    {
        var res = await _accounts.GetJsonAsync(
            $"/api/warehouses/{warehouseId}/stocks?productId={productId}",
            token);
        var items = res.GetProperty("items").EnumerateArray().ToList();
        return items.Count > 0 ? items[0] : null;
    }

    private async Task<JsonElement> GetWarehouseStockAsync(string token, Guid warehouseId, Guid productId)
    {
        var stock = await TryGetWarehouseStockAsync(token, warehouseId, productId);
        Assert.NotNull(stock);
        return stock.Value;
    }

    private static async Task WaitForAsync(Func<Task<bool>> condition, TimeSpan timeout, string description)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(150);
        }

        throw new TimeoutException($"Timed out after {timeout.TotalSeconds:0.#}s waiting for: {description}");
    }

    private static string UniqueSuffix() => Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
}
