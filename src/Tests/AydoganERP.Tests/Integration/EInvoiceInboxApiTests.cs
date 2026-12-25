using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Xml.Linq;
using AydoganERP.Tests.EInvoice;
using AydoganERP.Tests.EInvoice.Bien;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class EInvoiceInboxApiTests
{
    // Values of EInvoice.Domain.Enums.IncomingInvoiceStatus.
    private const int Received = 1, AwaitingAnswer = 2, Accepted = 3, Rejected = 4, Cancelled = 5;

    // Values of TenantManagement.Domain.Enums.EInvoiceProvider.
    private const int MySoftProvider = 1, BienProvider = 2;

    private readonly PostgresFixture _fixture;
    private readonly HttpClient _client;

    public EInvoiceInboxApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task Worker_ReadsANewCompanysInbox_AndMarksItTaken()
    {
        var username = NewUsername();
        var invoice = _fixture.MySoft.Inbox.Add(username, new FakeInboxInvoice
        {
            Status = "ALICIYA_ULASTI", Profile = "TEMELFATURA", Number = "MSF2026000000007", SenderName = "Tedarikçi Ltd.",
            SenderTaxNumber = "4440001112", PayableAmount = 120m, TaxExclusiveAmount = 100m, TaxTotal = 20m
        });

        // Nobody asks for a sync: the worker finds the company on its own.
        var token = await AccountAsync(username, MySoftProvider);
        var listed = await WaitForInboxAsync(token, 1, sync: false);

        var item = listed[0];
        Assert.Equal(invoice.Ettn, item.GetProperty("ettn").GetGuid());
        Assert.Equal("MSF2026000000007", item.GetProperty("documentNumber").GetString());
        Assert.Equal("TEMELFATURA", item.GetProperty("profile").GetString());
        Assert.Equal("Tedarikçi Ltd.", item.GetProperty("senderName").GetString());
        Assert.Equal(120m, item.GetProperty("payableAmount").GetDecimal());
        Assert.Equal(Received, item.GetProperty("status").GetInt32());
        Assert.False(item.GetProperty("canAnswer").GetBoolean());
        await PostgresFixture.WaitUntilAsync(() => Task.FromResult(invoice.Taken), "the invoice marked taken");

        var sync = await GetJsonAsync("/api/einvoice/inbox/sync", token);
        Assert.Equal(JsonValueKind.String, sync.GetProperty("lastSyncedAt").ValueKind);
        Assert.Equal(0, sync.GetProperty("failures").GetInt32());
    }

    [Fact]
    public async Task Bien_CommercialInvoice_IsAccepted_AndReadingAgainAddsNothing()
    {
        var username = NewUsername();
        var commercial = _fixture.Bien.Inbox.Add(username, new FakeInboxInvoice { Status = "WaitingForAprovement", Number = "TSS2026000000156" });
        var basic = _fixture.Bien.Inbox.Add(username, new FakeInboxInvoice { Status = "SentToGib", Profile = "TEMELFATURA" });
        var token = await AccountAsync(username, BienProvider);

        var listed = await WaitForInboxAsync(token, 2);
        await SyncAsync(token);
        Assert.Equal(2, (await ListAsync(token)).Count);
        Assert.Empty(_fixture.Bien.SchemaErrors);

        var waiting = listed.Single(i => i.GetProperty("ettn").GetGuid() == commercial.Ettn);
        Assert.Equal(AwaitingAnswer, waiting.GetProperty("status").GetInt32());
        Assert.True(waiting.GetProperty("canAnswer").GetBoolean());
        Assert.Equal(JsonValueKind.String, waiting.GetProperty("answerDeadline").ValueKind);
        var id = waiting.GetProperty("id").GetGuid();

        var accepted = await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/accept", token);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        var body = await accepted.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Accepted, body.GetProperty("status").GetInt32());
        Assert.False(body.GetProperty("canAnswer").GetBoolean());
        Assert.Equal("Approved", commercial.Answer);

        // Answered once is answered.
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/accept", token)).StatusCode);

        // A basic invoice takes no answer, and nothing reaches Bien.
        var basicId = listed.Single(i => i.GetProperty("ettn").GetGuid() == basic.Ettn).GetProperty("id").GetGuid();
        var refused = await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{basicId}/accept", token);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Null(basic.Answer);
    }

    [Fact]
    public async Task MySoft_Rejection_NeedsAReason_AndCarriesIt()
    {
        var username = NewUsername();
        var invoice = _fixture.MySoft.Inbox.Add(username, new FakeInboxInvoice { Status = "YANIT_BEKLENIYOR" });
        var token = await AccountAsync(username, MySoftProvider);
        var id = (await WaitForInboxAsync(token, 1))[0].GetProperty("id").GetGuid();

        var withoutReason = await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/reject", token, new { reason = " " });
        Assert.Equal(HttpStatusCode.BadRequest, withoutReason.StatusCode);
        Assert.Null(invoice.Answer);

        var rejected = await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/reject", token, new { reason = "Miktar eksik" });
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        var body = await rejected.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Rejected, body.GetProperty("status").GetInt32());
        Assert.Equal("Miktar eksik", body.GetProperty("answerReason").GetString());
        Assert.Equal(("RED", "Miktar eksik"), (invoice.Answer, invoice.Reason));

        // MySoft still shows the answer queued; the sync keeps the answer.
        await SyncAsync(token);
        Assert.Equal(Rejected, (await GetJsonAsync($"/api/einvoice/inbox/{id}", token)).GetProperty("status").GetInt32());
    }

    [Theory]
    [InlineData(BienProvider)]
    [InlineData(MySoftProvider)]
    public async Task ReceivedInvoice_IsRecordedAsAnIssuedPurchaseInvoice_Once(int provider)
    {
        var username = NewUsername();
        var inbox = provider == BienProvider ? _fixture.Bien.Inbox : _fixture.MySoft.Inbox;
        var received = new FakeInboxInvoice { Status = provider == BienProvider ? "SentToGib" : "ALICIYA_ULASTI", Profile = "TEMELFATURA" };
        received.Xml = UblInvoiceReaderTests.Xml(EDocumentSamples.Document() with { Ettn = received.Ettn, DocumentNumber = "SAT2026000000077" });
        inbox.Add(username, received);
        var token = await AccountAsync(username, provider);
        var id = (await WaitForInboxAsync(token, 1))[0].GetProperty("id").GetGuid();

        var xml = await SendAsync(HttpMethod.Get, $"/api/einvoice/inbox/{id}/xml", token);
        Assert.Equal("application/xml", xml.Content.Headers.ContentType?.MediaType);
        Assert.Equal(received.Xml, await xml.Content.ReadAsByteArrayAsync());

        var recorded = await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/purchase", token,
            new { lines = new[] { new { lineNumber = 1, noProduct = true } } });
        Assert.Equal(HttpStatusCode.OK, recorded.StatusCode);
        var result = await recorded.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(result.GetProperty("issued").GetBoolean(), result.ToString());
        var purchaseId = result.GetProperty("purchaseInvoiceId").GetGuid();
        Assert.Equal(purchaseId, result.GetProperty("invoice").GetProperty("purchaseInvoiceId").GetGuid());

        var purchase = await GetJsonAsync($"/api/finance/invoices/{purchaseId}", token);
        Assert.Equal(1, purchase.GetProperty("invoiceType").GetInt32()); // incoming
        Assert.Equal(1, purchase.GetProperty("status").GetInt32()); // issued
        Assert.Equal("SAT2026000000077", purchase.GetProperty("documentNumber").GetString());
        Assert.Equal(received.Ettn, purchase.GetProperty("ettn").GetGuid());
        Assert.Equal(107.99m, purchase.GetProperty("payableTotal").GetDecimal());
        Assert.Equal("9876543210", purchase.GetProperty("party").GetProperty("taxNumber").GetString());
        Assert.Single(purchase.GetProperty("lines").EnumerateArray());

        // Again: the same invoice, not a second one.
        var again = await (await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/purchase", token))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(purchaseId, again.GetProperty("purchaseInvoiceId").GetGuid());
        var incoming = await GetJsonAsync("/api/finance/invoices?type=1", token);
        Assert.Equal(1, incoming.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task ReceivedInvoice_WithAnUnmatchedLine_IsKeptAsADraft_AndTheProductPickedIsRemembered()
    {
        var username = NewUsername();
        var first = Received("SAT2026000000081");
        var token = await AccountAsync(username, BienProvider);
        _fixture.Bien.Inbox.Add(username, first);
        var id = (await WaitForInboxAsync(token, 1))[0].GetProperty("id").GetGuid();

        var draft = await (await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/purchase", token))
            .Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(draft.GetProperty("issued").GetBoolean());
        Assert.Contains(draft.GetProperty("problems").EnumerateArray(), p => p.GetString()!.Contains("eşleştirilmedi"));

        // The product is linked on the draft and the invoice issued; the supplier's next one comes matched.
        var purchase = await GetJsonAsync($"/api/finance/invoices/{draft.GetProperty("purchaseInvoiceId").GetGuid()}", token);
        var created = await SendAsync(HttpMethod.Post, "/api/products/", token,
            new { name = "Konteyner", sku = Guid.NewGuid().ToString("N"), salesPrice = 10m });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var productId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var line = purchase.GetProperty("lines")[0];
        var update = await SendAsync(HttpMethod.Put, $"/api/finance/invoices/{purchase.GetProperty("id").GetGuid()}", token, new
        {
            invoiceDate = purchase.GetProperty("invoiceDate").GetDateTime(),
            party = purchase.GetProperty("party"),
            documentType = purchase.GetProperty("documentType").GetInt32(),
            scenario = purchase.GetProperty("scenario").GetInt32(),
            kind = purchase.GetProperty("kind").GetInt32(),
            lines = new[]
            {
                new
                {
                    productId,
                    productCode = line.GetProperty("productCode").GetString(),
                    description = line.GetProperty("description").GetString(),
                    unitCode = line.GetProperty("unitCode").GetString(),
                    quantity = line.GetProperty("quantity").GetDecimal(),
                    unitPrice = line.GetProperty("unitPrice").GetDecimal(),
                    discountRate = line.GetProperty("discountRate").GetDecimal(),
                    vatRate = line.GetProperty("vatRate").GetDecimal()
                }
            }
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var issued = await SendAsync(HttpMethod.Post, $"/api/finance/invoices/{purchase.GetProperty("id").GetGuid()}/issue", token,
            new { documentNumber = "SAT2026000000081" });
        Assert.Equal(HttpStatusCode.OK, issued.StatusCode);

        var second = Received("SAT2026000000082");
        _fixture.Bien.Inbox.Add(username, second);
        await SendAsync(HttpMethod.Post, "/api/einvoice/inbox/sync", token);
        var secondId = (await WaitForInboxAsync(token, 2)).Single(i => i.GetProperty("ettn").GetGuid() == second.Ettn)
            .GetProperty("id").GetGuid();
        var preview = await GetJsonAsync($"/api/einvoice/inbox/{secondId}/purchase", token);
        Assert.Equal(productId, preview.GetProperty("lines")[0].GetProperty("productId").GetGuid());

        static FakeInboxInvoice Received(string number)
        {
            var received = new FakeInboxInvoice { Status = "SentToGib", Profile = "TEMELFATURA", Number = number };
            received.Xml = UblInvoiceReaderTests.Xml(EDocumentSamples.Document() with { Ettn = received.Ettn, DocumentNumber = number });
            return received;
        }
    }

    [Fact]
    public async Task ReceivedInvoice_WhoseLinesDoNotComeToItsTotals_IsKeptAsADraftWithTheReason()
    {
        var username = NewUsername();
        var received = new FakeInboxInvoice { Status = "SentToGib", Profile = "TEMELFATURA" };
        var document = EDocumentSamples.Document() with { Ettn = received.Ettn, PayableTotal = 120m };
        received.Xml = UblInvoiceReaderTests.Xml(document);
        _fixture.Bien.Inbox.Add(username, received);
        var token = await AccountAsync(username, BienProvider);
        var id = (await WaitForInboxAsync(token, 1))[0].GetProperty("id").GetGuid();

        var result = await (await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/purchase", token))
            .Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(result.GetProperty("issued").GetBoolean());
        Assert.Contains(result.GetProperty("problems").EnumerateArray(), p => p.GetString()!.Contains("120.00"));
        var purchase = await GetJsonAsync($"/api/finance/invoices/{result.GetProperty("purchaseInvoiceId").GetGuid()}", token);
        Assert.Equal(0, purchase.GetProperty("status").GetInt32()); // draft
    }

    [Fact]
    public async Task RejectedInvoice_IsNotRecorded_AndOneWithoutXmlSaysSo()
    {
        var username = NewUsername();
        var rejected = _fixture.Bien.Inbox.Add(username, new FakeInboxInvoice { Status = "Declined", Number = "RED2026000000001" });
        var withoutXml = _fixture.Bien.Inbox.Add(username, new FakeInboxInvoice { Status = "SentToGib", Profile = "TEMELFATURA", Number = "YOK2026000000001" });
        var token = await AccountAsync(username, BienProvider);
        var rows = await WaitForInboxAsync(token, 2);
        Guid IdOf(string number) => rows.First(r => r.GetProperty("documentNumber").GetString() == number).GetProperty("id").GetGuid();

        var refused = await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{IdOf("RED2026000000001")}/purchase", token);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);

        var noXml = await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{IdOf("YOK2026000000001")}/purchase", token);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noXml.StatusCode);
        Assert.DoesNotContain(username.ToUpperInvariant(), await noXml.Content.ReadAsStringAsync());
        Assert.Equal(0, (await GetJsonAsync("/api/finance/invoices?type=1", token)).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Pdf_IsFetchedFromTheIntegrator_AndRefreshReadsTheLatestStatus()
    {
        var username = NewUsername();
        var invoice = _fixture.Bien.Inbox.Add(username, new FakeInboxInvoice { Status = "WaitingForAprovement", Number = "TSS2026000000200" });
        var token = await AccountAsync(username, BienProvider);
        var id = (await WaitForInboxAsync(token, 1))[0].GetProperty("id").GetGuid();

        var pdf = await SendAsync(HttpMethod.Get, $"/api/einvoice/inbox/{id}/pdf", token);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        Assert.Equal("TSS2026000000200.pdf", pdf.Content.Headers.ContentDisposition?.FileName);
        Assert.Equal(FakeBienServer.Pdf(invoice.Ettn), await pdf.Content.ReadAsByteArrayAsync());

        invoice.Status = "Canceled";
        var refreshed = await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/refresh", token);
        Assert.Equal(Cancelled, (await refreshed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task List_FiltersByStatusAndSearch()
    {
        var username = NewUsername();
        _fixture.MySoft.Inbox.Add(username, new FakeInboxInvoice { Status = "YANIT_BEKLENIYOR", SenderName = "Kırtasiye Dünyası A.Ş." });
        _fixture.MySoft.Inbox.Add(username, new FakeInboxInvoice { Status = "ALICIYA_ULASTI", Profile = "TEMELFATURA", SenderName = "Yakıt Ltd." });
        var token = await AccountAsync(username, MySoftProvider);
        await WaitForInboxAsync(token, 2);

        var waiting = await GetJsonAsync($"/api/einvoice/inbox?status={AwaitingAnswer}", token);
        Assert.Equal(1, waiting.GetProperty("totalCount").GetInt32());
        var found = await GetJsonAsync("/api/einvoice/inbox?search=yakıt", token);
        Assert.Equal("Yakıt Ltd.", found.GetProperty("items")[0].GetProperty("senderName").GetString());
        Assert.Equal(0, (await GetJsonAsync("/api/einvoice/inbox?search=%25", token)).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task IncomingInvoices_AreIsolatedBetweenTenants()
    {
        var username = NewUsername();
        _fixture.MySoft.Inbox.Add(username, new FakeInboxInvoice { Status = "YANIT_BEKLENIYOR" });
        var owner = await AccountAsync(username, MySoftProvider);
        var id = (await WaitForInboxAsync(owner, 1))[0].GetProperty("id").GetGuid();

        var other = await AccountAsync(NewUsername(), MySoftProvider);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, $"/api/einvoice/inbox/{id}", other)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Post, $"/api/einvoice/inbox/{id}/accept", other)).StatusCode);
        Assert.Equal(0, (await GetJsonAsync("/api/einvoice/inbox", other)).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Sync_WithoutAnAccount_IsABusinessError()
    {
        var token = await RegisterAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, "/api/einvoice/inbox/sync", token)).StatusCode);
    }

    [Theory]
    [InlineData(BienProvider)]
    [InlineData(MySoftProvider)]
    public async Task ReceivedDespatch_IsReadWithTheInvoices_AndAnsweredLineByLine_Once(int provider)
    {
        var username = NewUsername();
        var despatches = provider == BienProvider ? _fixture.Bien.Despatches : _fixture.MySoft.Despatches;
        var received = new FakeInboxInvoice { Status = provider == BienProvider ? "WaitingForApprovement" : "YANIT_BEKLENIYOR", Number = "SVK2026000000012" };
        var document = EDespatchTests.Document() with { Ettn = received.Ettn, DocumentNumber = "SVK2026000000012" };
        document = document with
        {
            Lines = [.. document.Lines, new Finance.Contracts.DespatchDocumentLine(2, "P-2", "Koli", "C62", 5, null, null)]
        };
        received.Xml = System.Text.Encoding.UTF8.GetBytes(global::EInvoice.Ubl.UblDespatchWriter.Write(document, EDocumentSamples.Seller).ToString());
        despatches.Add(username, received);
        var token = await AccountAsync(username, provider);

        var listed = default(JsonElement);
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            var sync = await SendAsync(HttpMethod.Post, "/api/einvoice/inbox/sync", token);
            Assert.True(sync.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict, $"sync answered {sync.StatusCode}");
            listed = await GetJsonAsync("/api/einvoice/despatch-inbox", token);
            return listed.GetProperty("totalCount").GetInt32() == 1;
        }, "despatch listed");
        var item = listed.GetProperty("items")[0];
        Assert.Equal("SVK2026000000012", item.GetProperty("documentNumber").GetString());
        Assert.Equal(1, item.GetProperty("status").GetInt32()); // awaiting receipt
        Assert.True(item.GetProperty("canAnswer").GetBoolean());
        var id = item.GetProperty("id").GetGuid();
        Assert.Null((await GetJsonAsync("/api/einvoice/inbox/sync", token)).GetProperty("despatchError").GetString());

        var lines = await GetJsonAsync($"/api/einvoice/despatch-inbox/{id}/lines", token);
        Assert.Equal(2, lines.GetArrayLength());
        Assert.Equal("1", lines[0].GetProperty("lineId").GetString());
        Assert.Equal(3m, lines[0].GetProperty("quantity").GetDecimal());

        var noReason = await SendAsync(HttpMethod.Post, $"/api/einvoice/despatch-inbox/{id}/receipt", token, new
        {
            deliveredAt = DateTime.UtcNow.AddMinutes(-10),
            lines = new[] { new { lineId = "1", receivedQuantity = 2m, rejectedQuantity = 1m } }
        });
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);

        var answered = await SendAsync(HttpMethod.Post, $"/api/einvoice/despatch-inbox/{id}/receipt", token, new
        {
            deliveredAt = DateTime.UtcNow.AddMinutes(-10),
            note = "Bir ürün kırık geldi.",
            lines = new[] { new { lineId = "1", receivedQuantity = 2m, rejectedQuantity = 1m, rejectReason = "Kırık" } }
        });
        Assert.Equal(HttpStatusCode.OK, answered.StatusCode);
        var body = await answered.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, body.GetProperty("status").GetInt32());
        Assert.False(body.GetProperty("canAnswer").GetBoolean());

        if (provider == BienProvider)
        {
            Assert.Empty(_fixture.Bien.SchemaErrors);
            XNamespace tns = "http://tempuri.org/";
            var advice = Assert.Single(_fixture.Bien.ReceiptAdvices, a => a.Element(tns + "InboxDespatchId")!.Value == received.Ettn.ToString());
            var adviceLines = advice.Elements(tns + "ReceiptAdviceLineInfos").ToList();
            Assert.Equal(2, adviceLines.Count);
            Assert.Equal(("2", "1", "Kırık"), (adviceLines[0].Element(tns + "ReceivedQuantity")!.Value,
                adviceLines[0].Element(tns + "RejectedQuantity")!.Value, adviceLines[0].Element(tns + "RejectReason")!.Value));
            Assert.Equal("5", adviceLines[1].Element(tns + "ReceivedQuantity")!.Value); // left out: received in full
        }
        else
        {
            var advice = Assert.Single(_fixture.MySoft.ReceiptAdvices, a => a["DespatchEttn"]!.GetValue<string>() == received.Ettn.ToString());
            var adviceLines = advice["DetailList"]!.AsArray();
            Assert.Equal(2, adviceLines.Count);
            Assert.Equal(1m, adviceLines[0]!["RejectedQuantity"]!.GetValue<decimal>());
            Assert.Equal("Koli", adviceLines[1]!["ItemName"]!.GetValue<string>());
            Assert.Equal(5m, adviceLines[1]!["ReceivedQuantity"]!.GetValue<decimal>());
        }

        var again = await SendAsync(HttpMethod.Post, $"/api/einvoice/despatch-inbox/{id}/receipt", token,
            new { deliveredAt = DateTime.UtcNow.AddMinutes(-10) });
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);

        var pdf = await SendAsync(HttpMethod.Get, $"/api/einvoice/despatch-inbox/{id}/pdf", token);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task UnknownDespatchLine_IsRefused_AndNothingIsSent()
    {
        var username = NewUsername();
        var received = new FakeInboxInvoice { Status = "WaitingForApprovement", Number = "SVK2026000000013" };
        received.Xml = System.Text.Encoding.UTF8.GetBytes(global::EInvoice.Ubl.UblDespatchWriter.Write(
            EDespatchTests.Document() with { Ettn = received.Ettn }, EDocumentSamples.Seller).ToString());
        _fixture.Bien.Despatches.Add(username, received);
        var token = await AccountAsync(username, BienProvider);
        var id = default(Guid);
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            await SendAsync(HttpMethod.Post, "/api/einvoice/inbox/sync", token);
            var listed = await GetJsonAsync("/api/einvoice/despatch-inbox", token);
            if (listed.GetProperty("totalCount").GetInt32() == 0) return false;
            id = listed.GetProperty("items")[0].GetProperty("id").GetGuid();
            return true;
        }, "despatch listed");

        var response = await SendAsync(HttpMethod.Post, $"/api/einvoice/despatch-inbox/{id}/receipt", token, new
        {
            deliveredAt = DateTime.UtcNow.AddMinutes(-10),
            lines = new[] { new { lineId = "9", receivedQuantity = 1m } }
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(received.Answer);
    }

    private static string NewUsername() => "u" + Guid.NewGuid().ToString("N")[..12];

    /// <summary>
    /// Reads the inbox until it lists <paramref name="count"/> invoices. The worker may be reading it at the same
    /// time, in which case the sync answers 409 and the next round sees the worker's result.
    /// </summary>
    private async Task<List<JsonElement>> WaitForInboxAsync(string token, int count, bool sync = true)
    {
        var items = new List<JsonElement>();
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            if (sync)
            {
                var response = await SendAsync(HttpMethod.Post, "/api/einvoice/inbox/sync", token);
                Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict, $"sync answered {response.StatusCode}");
            }

            items = await ListAsync(token);
            return items.Count >= count;
        }, $"{count} received invoices");
        return items;
    }

    private async Task SyncAsync(string token)
    {
        await PostgresFixture.WaitUntilAsync(async () =>
            (await SendAsync(HttpMethod.Post, "/api/einvoice/inbox/sync", token)).StatusCode == HttpStatusCode.OK, "a sync");
    }

    private async Task<List<JsonElement>> ListAsync(string token) =>
        (await GetJsonAsync("/api/einvoice/inbox?pageSize=100", token)).GetProperty("items").EnumerateArray().ToList();

    private async Task<JsonElement> GetJsonAsync(string path, string token)
    {
        var response = await SendAsync(HttpMethod.Get, path, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>A company whose integrator account has its own username, and so its own inbox at the fake.</summary>
    private async Task<string> AccountAsync(string username, int provider)
    {
        var token = await RegisterAsync();
        var password = provider == BienProvider ? FakeBienServer.Password : FakeMySoftServer.Password;
        var response = await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", token,
            new { provider, username, password, isTestMode = true });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return token;
    }

    private async Task<string> RegisterAsync()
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
        return exchange.GetProperty("accessToken").GetString()!;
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
}
