using System.Net;
using EInvoice.Abstractions;
using EInvoice.Abstractions.Enums;
using EInvoice.Integrators.AydoganGateway;
using EInvoice.Integrators.AydoganGateway.Enums;
using Finance.Contracts;
using Finance.Contracts.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TenantManagement.Application.Features.Companies.Commands.SaveEInvoiceSettings;
using TenantManagement.Contracts;
using TenantManagement.Domain.Enums;
using static AydoganERP.Tests.EInvoice.EDocumentSamples;

namespace AydoganERP.Tests.EInvoice.AydoganGateway;

public class AydoganGatewayIntegratorTests
{
    private readonly FakeAydoganGatewayServer _server = new();
    private readonly AydoganGatewayIntegrator _integrator;

    public AydoganGatewayIntegratorTests()
    {
        var options = Options.Create(new AydoganGatewayOptions
        {
            ProductionUrl = "https://prod.gateway.test/",
            TestUrl = "https://test.gateway.test/"
        });
        _integrator = new AydoganGatewayIntegrator(new FakeHttpClientFactory(_server), options, TimeProvider.System);
    }

    private static EInvoiceCredentials Account(bool testMode = true, string apiKey = FakeAydoganGatewayServer.ValidApiKey) =>
        new("aydogangateway", "api-key", apiKey, null, testMode);

    [Fact]
    public async Task Send_MapsInvoiceInTurkishLocalTime_WithApiKeyHeaderAndNoAmountInWords()
    {
        var document = Document();

        var result = await _integrator.SendAsync(Account(), document, Seller, CancellationToken.None);

        Assert.Equal(document.Ettn.ToString(), result.ProviderReference);
        Assert.Equal("ABC2026000000001", result.Message);

        var req = Assert.Single(_server.Requests);
        Assert.Equal(HttpMethod.Post, req.Method);
        Assert.Equal("test.gateway.test", req.Uri.Host);
        Assert.Equal("/v1/invoices", req.Uri.AbsolutePath);
        Assert.Equal(FakeAydoganGatewayServer.ValidApiKey, req.ApiKey);

        var body = req.Body!;
        Assert.Equal("EFATURA", body["documentType"]!.GetValue<string>());
        Assert.Equal("TEMELFATURA", body["profileCode"]!.GetValue<string>());
        Assert.Equal("SATIS", body["invoiceTypeCode"]!.GetValue<string>());
        Assert.Equal(document.Ettn.ToString(), body["uuid"]!.GetValue<string>());
        Assert.Equal("ABC2026000000001", body["documentNumber"]!.GetValue<string>());
        Assert.Equal("ABC", body["seriesPrefix"]!.GetValue<string>());
        Assert.StartsWith("2027-01-01", body["issueDate"]!.GetValue<string>());
        Assert.Equal("01:30:00", body["issueTime"]!.GetValue<string>());
        Assert.Equal("urn:mail:defaultpk@alici.com", body["buyer"]!["endpointId"]!.GetValue<string>());
        Assert.Equal(99.99m, body["totals"]!["lineExtensionAmount"]!.GetValue<decimal>());
        Assert.Equal(89.99m, body["totals"]!["taxExclusiveAmount"]!.GetValue<decimal>());
        Assert.Equal(107.99m, body["totals"]!["payableAmount"]!.GetValue<decimal>());

        var line = body["lines"]![0]!;
        Assert.Equal(89.99m, line["lineTotalAmount"]!.GetValue<decimal>());
        Assert.Equal(10m, line["allowanceTotalAmount"]!.GetValue<decimal>());
        Assert.Equal(10m, line["allowanceCharges"]![0]!["amount"]!.GetValue<decimal>());
        Assert.Equal(99.99m, line["allowanceCharges"]![0]!["baseAmount"]!.GetValue<decimal>());

        var notes = body["notes"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();
        Assert.Single(notes);
        Assert.Equal("Teşekkürler", notes[0]);
    }

    [Fact]
    public async Task EArchive_AndSpecialScenarios_MapCorrectly()
    {
        // E-Archive with person buyer
        var eArchive = Document("Ayşe Nur Yılmaz", "12345678901", EDocumentKind.EArchive, DocumentScenario.EArchive);
        await _integrator.SendAsync(Account(), eArchive, Seller, CancellationToken.None);

        var eArchiveBody = _server.Requests.Last().Body!;
        Assert.Equal("EARSIVFATURA", eArchiveBody["documentType"]!.GetValue<string>());
        Assert.Null(eArchiveBody["buyer"]!["endpointId"]);
        Assert.Equal("Ayşe Nur", eArchiveBody["buyer"]!["person"]!["firstName"]!.GetValue<string>());
        Assert.Equal("Yılmaz", eArchiveBody["buyer"]!["person"]!["lastName"]!.GetValue<string>());

        // Return + Withholding + Public sector with IBAN
        var publicWithReturn = eArchive with
        {
            DocumentKind = EDocumentKind.EInvoice,
            Scenario = DocumentScenario.Public,
            Kind = DocumentInvoiceKind.Return,
            ReturnInvoiceNumber = "OLD2026000000001",
            ReturnInvoiceDate = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
            PaymentIban = "TR330006100519786457841326",
            Lines =
            [
                new InvoiceDocumentLine(1, "P-1", "Hizmet", "C62", 1, 100m, 0, 100m, 0m, 100m, 20, 20m,
                    null, null, "601", 50m, 10m, 110m)
            ]
        };
        await _integrator.SendAsync(Account(), publicWithReturn, Seller, CancellationToken.None);

        var publicBody = _server.Requests.Last().Body!;
        Assert.Equal("KAMU", publicBody["profileCode"]!.GetValue<string>());
        Assert.Equal("IADE", publicBody["invoiceTypeCode"]!.GetValue<string>());
        Assert.Equal("OLD2026000000001", publicBody["billingReference"]!["id"]!.GetValue<string>());
        Assert.Equal("TR330006100519786457841326", publicBody["paymentMeans"]!["payeeFinancialAccountId"]!.GetValue<string>());
        Assert.NotNull(publicBody["payee"]);
        Assert.Equal("601", publicBody["lines"]![0]!["taxes"]![1]!["withholdingCode"]!.GetValue<string>());

        // Public sector without IBAN fails fast
        var publicNoIban = publicWithReturn with { PaymentIban = null };
        await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _integrator.SendAsync(Account(), publicNoIban, Seller, CancellationToken.None));

        // Export with non-numeric foreign tax ID falls back to 2222222222 and includes GTIP + Delivery
        var exportDoc = Document() with
        {
            Scenario = DocumentScenario.Export,
            Kind = DocumentInvoiceKind.Exception,
            Export = new InvoiceDocumentExport(
                new InvoiceDocumentParty("DE123456789", "Acme GmbH", null, "DE", "Berlin", "Mitte", "Str 1", "a@acme.de", null, null),
                "FOB",
                "3"),
            Lines =
            [
                new InvoiceDocumentLine(1, "P-1", "Mal", "C62", 1, 100m, 0, 100m, 0m, 100m, 0, 0m,
                    "301", "İhracat", null, null, 0m, 100m, CustomsCode: "847130000000")
            ]
        };
        await _integrator.SendAsync(Account(), exportDoc, Seller, CancellationToken.None);

        var exportBody = _server.Requests.Last().Body!;
        Assert.Equal("IHRACAT", exportBody["profileCode"]!.GetValue<string>());
        Assert.Equal("2222222222", exportBody["buyer"]!["identifiers"]![0]!["value"]!.GetValue<string>());
        Assert.Equal("FOB", exportBody["delivery"]!["deliveryTermCode"]!.GetValue<string>());
        Assert.Equal("3", exportBody["delivery"]!["transportModeCode"]!.GetValue<string>());
        Assert.Equal("GTIP", exportBody["lines"]![0]!["classifications"]![0]!["listId"]!.GetValue<string>());
        Assert.Equal("847130000000", exportBody["lines"]![0]!["classifications"]![0]!["itemClassificationCode"]!.GetValue<string>());
    }

    [Theory]
    [InlineData((int)GatewayEInvoiceStatus.Draft, DocumentState.Processing)]
    [InlineData((int)GatewayEInvoiceStatus.Queued, DocumentState.Processing)]
    [InlineData((int)GatewayEInvoiceStatus.SentToGib, DocumentState.Delivered)]
    [InlineData((int)GatewayEInvoiceStatus.PendingAnswer, DocumentState.Delivered)]
    [InlineData((int)GatewayEInvoiceStatus.Accepted, DocumentState.Accepted)]
    [InlineData((int)GatewayEInvoiceStatus.Rejected, DocumentState.Rejected)]
    [InlineData((int)GatewayEInvoiceStatus.Returned, DocumentState.Rejected)]
    [InlineData((int)GatewayEInvoiceStatus.Error, DocumentState.Failed)]
    [InlineData((int)GatewayEInvoiceStatus.Cancelled, DocumentState.Cancelled)]
    [InlineData((int)GatewayEInvoiceStatus.EArchiveCancelled, DocumentState.Cancelled)]
    public async Task GetStatus_MapsAllGatewayStatuses(int gatewayStatusValue, DocumentState expected)
    {
        var gatewayStatus = (GatewayEInvoiceStatus)gatewayStatusValue;
        var ettn = Guid.NewGuid();
        _server.StatusesByPath[$"/v1/invoices/{ettn}/status"] = new
        {
            documentId = ettn.ToString(),
            documentNo = "ABC2026000000001",
            status = gatewayStatusValue,
            statusText = gatewayStatus.ToString(),
            envelopeStatusCode = "1200",
            envelopeStatusText = "Detay",
            declineReason = gatewayStatus == GatewayEInvoiceStatus.Rejected ? "Hatalı tutar" : null
        };

        var result = await _integrator.GetStatusAsync(Account(), ettn, EDocumentKind.EInvoice, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(expected, result!.State);
        Assert.Equal($"{gatewayStatus} (1200)", result.ProviderStatus);
        if (gatewayStatus == GatewayEInvoiceStatus.Rejected)
        {
            Assert.Equal("Hatalı tutar", result.Detail);
        }
    }

    [Fact]
    public async Task GetStatus_ReturnsNullOnNotFound()
    {
        var result = await _integrator.GetStatusAsync(Account(), Guid.NewGuid(), EDocumentKind.EInvoice, CancellationToken.None);
        Assert.Null(result);
    }

    [Fact]
    public async Task GetPdf_UsesContentDispositionOrFallback_AndRejectsEmpty()
    {
        var ettn = Guid.NewGuid();

        _server.PdfContentDispositionFileName = "custom-invoice.pdf";
        var withHeader = await _integrator.GetPdfAsync(Account(), ettn, EDocumentKind.EInvoice, CancellationToken.None);
        Assert.Equal(FakeAydoganGatewayServer.SamplePdf, withHeader.Content);
        Assert.Equal("application/pdf", withHeader.ContentType);
        Assert.Equal("custom-invoice.pdf", withHeader.FileName);

        _server.PdfContentDispositionFileName = null;
        var fallback = await _integrator.GetPdfAsync(Account(), ettn, EDocumentKind.EArchive, CancellationToken.None);
        Assert.Equal($"{ettn}.pdf", fallback.FileName);

        _server.ReturnEmptyPdf = true;
        await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _integrator.GetPdfAsync(Account(), ettn, EDocumentKind.EInvoice, CancellationToken.None));
    }

    [Fact]
    public async Task CancelEArchive_PostsCancelRequest()
    {
        var ettn = Guid.NewGuid();
        var cancelUtc = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);

        await _integrator.CancelEArchiveAsync(Account(), ettn, cancelUtc, CancellationToken.None);

        var req = Assert.Single(_server.Requests);
        Assert.Equal(HttpMethod.Post, req.Method);
        Assert.Equal($"/v1/invoices/{ettn}/cancel", req.Uri.AbsolutePath);
        Assert.Equal("PORTAL", req.Body!["cancelType"]!.GetValue<string>());
    }

    [Fact]
    public async Task FindTaxpayer_HandlesMySoftTypedAliases_BienUntypedAliases_AndNotFound()
    {
        // MySoft-style typed aliases (AliasType=1 PK, DocumentType=1 invoice / 2 despatch; GB & deleted excluded)
        _server.TaxpayerResponse = new
        {
            identifierNumber = "1111111111",
            title = "Test A.Ş.",
            isEInvoiceUser = true,
            aliases = new object[]
            {
                new { alias = "urn:mail:inv@test.com", aliasType = 1, documentType = 1, deletedAt = (DateTime?)null },
                new { alias = "urn:mail:gb@test.com", aliasType = 2, documentType = 1, deletedAt = (DateTime?)null },
                new { alias = "urn:mail:desp@test.com", aliasType = 1, documentType = 2, deletedAt = (DateTime?)null },
                new { alias = "urn:mail:old@test.com", aliasType = 1, documentType = 1, deletedAt = new DateTime(2020, 1, 1) }
            }
        };

        var mySoftInfo = await _integrator.FindTaxpayerAsync(Account(), "1111111111", CancellationToken.None);
        Assert.NotNull(mySoftInfo);
        Assert.Equal(["urn:mail:inv@test.com"], mySoftInfo!.Aliases);
        Assert.Equal(["urn:mail:desp@test.com"], mySoftInfo.DespatchAliases);

        // Bien-style untyped aliases (DocumentType=0)
        _server.TaxpayerResponse = new
        {
            identifierNumber = "2222222222",
            title = "Bien Mükellef A.Ş.",
            isEInvoiceUser = true,
            aliases = new object[]
            {
                new { alias = "urn:mail:bienpk@test.com", aliasType = 1, documentType = 0, deletedAt = (DateTime?)null }
            }
        };

        var bienInfo = await _integrator.FindTaxpayerAsync(Account(), "2222222222", CancellationToken.None);
        Assert.NotNull(bienInfo);
        Assert.Equal(["urn:mail:bienpk@test.com"], bienInfo!.Aliases);
        Assert.Null(bienInfo.DespatchAliases);

        // Not found
        _server.TaxpayerResponse = null;
        Assert.Null(await _integrator.FindTaxpayerAsync(Account(), "9999999999", CancellationToken.None));
    }

    [Fact]
    public async Task IncomingInvoices_ListStatusFilesAnswerAndMarkReceived()
    {
        var ettn1 = Guid.NewGuid();
        var ettn2 = Guid.NewGuid();
        _server.IncomingInvoicesResponse = new[]
        {
            new
            {
                documentId = ettn1.ToString(),
                ettn = ettn1.ToString(),
                documentNo = "INB2026000000001",
                issueDate = new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc),
                profileCode = "TICARIFATURA",
                invoiceTypeCode = "SATIS",
                status = (int)GatewayEInvoiceStatus.Delivered,
                statusText = "DELIVERED",
                senderTaxNumber = "1111111111",
                senderName = "Tedarikçi A.Ş.",
                currencyCode = "TRY",
                currencyRate = 1m,
                taxExclusiveAmount = 100m,
                taxTotalAmount = 20m,
                payableAmount = 120m
            }
        };
        _server.StatusesByPath[$"/v1/incoming-invoices/{ettn1}/status"] = new
        {
            documentId = ettn1.ToString(),
            documentNo = "INB2026000000001",
            status = (int)GatewayEInvoiceStatus.PendingAnswer,
            statusText = "PENDING"
        };

        var page = await _integrator.ListInboxAsync(
            Account(),
            new InboxQuery(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc), null),
            CancellationToken.None);
        Assert.Null(page.NextCursor);
        var item = Assert.Single(page.Items);
        Assert.Equal(ettn1, item.Ettn);
        Assert.Equal(InboxState.AwaitingAnswer, item.Status.State);

        var status = await _integrator.GetInboxStatusAsync(Account(), ettn1, CancellationToken.None);
        Assert.Equal(InboxState.AwaitingAnswer, status!.State);

        var pdf = await _integrator.GetInboxPdfAsync(Account(), ettn1, CancellationToken.None);
        Assert.Equal(FakeAydoganGatewayServer.SamplePdf, pdf.Content);

        var ubl = await _integrator.GetInboxUblAsync(Account(), ettn1, CancellationToken.None);
        Assert.Equal("application/xml", ubl.ContentType);
        Assert.Equal(FakeAydoganGatewayServer.SampleXml, ubl.Content);

        await _integrator.AnswerInboxAsync(Account(), ettn1, InboxAnswer.Accept, null, CancellationToken.None);
        await _integrator.AnswerInboxAsync(Account(), ettn1, InboxAnswer.Reject, "Yanlış fiyat", CancellationToken.None);
        var rejectReq = _server.Requests.Last();
        Assert.Equal($"/v1/incoming-invoices/{ettn1}/reject", rejectReq.Uri.AbsolutePath);
        Assert.Equal("Yanlış fiyat", rejectReq.Body!["reason"]!.GetValue<string>());

        await _integrator.MarkInboxTakenAsync(Account(), [ettn1, ettn2], CancellationToken.None);
        Assert.Contains(_server.Requests, r => r.Uri.AbsolutePath == $"/v1/incoming-invoices/{ettn1}/received");
        Assert.Contains(_server.Requests, r => r.Uri.AbsolutePath == $"/v1/incoming-invoices/{ettn2}/received");
    }

    [Fact]
    public async Task EDespatch_FullLifecycle_AndReceiptAdviceAndAnswers()
    {
        var despatchEttn = Guid.NewGuid();
        var issueUtc = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
        var shipUtc = new DateTime(2026, 12, 20, 14, 0, 0, DateTimeKind.Utc);
        var receiver = new InvoiceDocumentParty("1234567890", "Alıcı Ltd.", "Kadıköy", "Türkiye", "İstanbul", "Kadıköy",
            "Cadde 1", null, null, "urn:mail:desppk@alici.com");
        var despatch = new DespatchDocument(
            Guid.NewGuid(),
            "IRS2026000000001",
            despatchEttn,
            issueUtc,
            shipUtc,
            receiver,
            receiver,
            new DespatchDocumentTransport(null, null, "Ali", "Veli", "12345678901", "34ABC123", null, null, null),
            "Dikkatli taşıyın",
            [new DespatchDocumentLine(1, "K-1", "Koli", "C62", 5, 10m, 50m, "8690000000001")],
            "34710");

        var sendResult = await _integrator.SendDespatchAsync(Account(), despatch, Seller, CancellationToken.None);
        Assert.Equal(despatchEttn.ToString(), sendResult.ProviderReference);
        var sentBody = _server.Requests.Last().Body!;
        Assert.Equal(issueUtc, sentBody["documentDate"]!.GetValue<DateTime>().ToUniversalTime());
        Assert.Equal(shipUtc, sentBody["actualDespatchDate"]!.GetValue<DateTime>().ToUniversalTime());
        Assert.Equal("34710", sentBody["deliveryAddress"]!["postalCode"]!.GetValue<string>());

        _server.IncomingDespatchPagesByCursor[""] = new
        {
            items = new[]
            {
                new
                {
                    documentId = despatchEttn.ToString(),
                    ettn = despatchEttn.ToString(),
                    documentNo = "INBIRS0001",
                    issueDate = issueUtc,
                    status = (int)GatewayEInvoiceStatus.Delivered,
                    statusText = "DELIVERED",
                    senderTaxNumber = "1111111111",
                    senderName = "Gönderici"
                }
            },
            nextCursor = "page-2"
        };
        var page1 = await _integrator.ListDespatchInboxAsync(
            Account(),
            new InboxQuery(issueUtc.AddDays(-1), issueUtc.AddDays(1), null, "9876543210"),
            CancellationToken.None);
        Assert.Equal("page-2", page1.NextCursor);
        Assert.Equal(DespatchInboxState.AwaitingReceipt, Assert.Single(page1.Items).State);

        var receiptRef = await _integrator.SendReceiptAdviceAsync(
            Account(),
            new ReceiptAdvice(despatchEttn, "IRS2026000000001", Guid.NewGuid(), issueUtc, shipUtc, "Tamam", "9876543210",
                [new ReceiptAdviceLine("1", "Koli", "C62", 5, 0, 0, 0, null)]),
            CancellationToken.None);
        Assert.Equal("REC-2026-0001", receiptRef);

        var answerEttn = Guid.NewGuid();
        _server.DespatchAnswersResponse = new[]
        {
            new
            {
                documentNo = "YANIT-1",
                ettn = answerEttn,
                issuedAtUtc = issueUtc,
                deliveredAtUtc = shipUtc,
                note = "1 eksik",
                lines = new[]
                {
                    new
                    {
                        lineId = "1",
                        itemName = "Koli",
                        unitCode = "C62",
                        receivedQuantity = 4m,
                        rejectedQuantity = 0m,
                        shortQuantity = 1m,
                        oversupplyQuantity = 0m,
                        rejectReason = (string?)null
                    }
                }
            }
        };
        var answers = await _integrator.GetDespatchAnswersAsync(Account(), despatchEttn, CancellationToken.None);
        var answer = Assert.Single(answers);
        Assert.Equal("YANIT-1", answer.Number);
        Assert.Equal(answerEttn, answer.Ettn);
        Assert.Equal(1m, Assert.Single(answer.Lines).ShortQuantity);
    }

    [Fact]
    public async Task ErrorHandling_NeverLeaksApiKey_AndClassifiesPermanentVsTransient()
    {
        const string secretKey = "sg_live_super_secret_do_not_leak";
        var authEx = await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _integrator.SendAsync(Account(apiKey: secretKey), Document(), Seller, CancellationToken.None));
        Assert.DoesNotContain(secretKey, authEx.ToString());

        _server.OverrideHandler = _ => FakeAydoganGatewayServer.Json(
            new { success = false, errorCode = "INTEGRATOR_ERROR", errorMessage = "Belge şema hatası" },
            HttpStatusCode.BadGateway);
        await Assert.ThrowsAsync<IntegratorRejectedException>(() =>
            _integrator.SendAsync(Account(), Document(), Seller, CancellationToken.None));

        _server.OverrideHandler = _ => FakeAydoganGatewayServer.Json(
            new { success = false, errorCode = "QUOTA_EXCEEDED", errorMessage = "Kota aşıldı" },
            HttpStatusCode.TooManyRequests);
        await Assert.ThrowsAsync<IntegratorUnavailableException>(() =>
            _integrator.SendAsync(Account(), Document(), Seller, CancellationToken.None));

        _server.OverrideHandler = _ => FakeAydoganGatewayServer.Json(
            new { success = false, errorCode = "ADAPTER_EXCEPTION", errorMessage = "Zaman aşımı" },
            HttpStatusCode.BadGateway);
        await Assert.ThrowsAsync<IntegratorUnavailableException>(() =>
            _integrator.SendAsync(Account(), Document(), Seller, CancellationToken.None));
    }

    [Fact]
    public void SaveEInvoiceSettingsValidator_AllowsEmptyUsernameOnlyForAydoganGateway()
    {
        var validator = new SaveEInvoiceSettingsCommandValidator();

        var gatewayCmd = new SaveEInvoiceSettingsCommand(EInvoiceProvider.AydoganGateway, null, "sg_key", null, true, true);
        Assert.True(validator.Validate(gatewayCmd).IsValid);

        var mySoftCmd = new SaveEInvoiceSettingsCommand(EInvoiceProvider.MySoft, "", "secret", null, true, true);
        Assert.False(validator.Validate(mySoftCmd).IsValid);

        var bienCmd = new SaveEInvoiceSettingsCommand(EInvoiceProvider.Bien, null, "secret", null, true, true);
        Assert.False(validator.Validate(bienCmd).IsValid);
    }

    [Fact]
    public void DependencyInjection_RegistersAydoganGatewayAsIntegratorAndDespatchAnswerReader()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var services = new ServiceCollection();
        services.AddAydoganGatewayIntegrator(config);

        using var provider = services.BuildServiceProvider();
        var integrator = provider.GetRequiredService<IEInvoiceIntegrator>();

        Assert.Equal("aydogangateway", integrator.ProviderKey);
        Assert.IsAssignableFrom<IDespatchAnswerReader>(integrator);
    }
}
