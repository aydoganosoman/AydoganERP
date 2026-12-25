using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Xml.Linq;
using AydoganERP.Tests.EInvoice;
using AydoganERP.Tests.EInvoice.Bien;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class EInvoiceApiTests
{
    // Values of EInvoice.Domain.Enums.SubmissionStatus.
    private const int Queued = 1, Processing = 2, Delivered = 3, Failed = 6, Cancelled = 7;

    // Values of TenantManagement.Domain.Enums.EInvoiceProvider.
    private const int MySoftProvider = 1, BienProvider = 2;

    private readonly PostgresFixture _fixture;
    private readonly HttpClient _client;

    public EInvoiceApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task IssuedEArchive_IsSentInTheBackground_AndFollowedToDelivery()
    {
        var account = await ReadyAccountAsync();
        var invoice = await IssueAsync(account.Token, "Alıcı A.Ş.");

        var queued = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);
        Assert.Equal(HttpStatusCode.Accepted, queued.StatusCode);
        Assert.Equal(Queued, (await queued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetInt32());

        var sent = await WaitForStatusAsync(account.Token, invoice.Id, Processing);
        Assert.Equal(invoice.Ettn, sent.GetProperty("ettn").GetGuid());
        var document = _fixture.MySoft.SentDocuments.Single(d => d["Ettn"]!.GetValue<string>() == invoice.Ettn.ToString());
        Assert.Equal("EARSIVFATURA", document["EDocumentType"]!.GetValue<string>());
        Assert.Equal(invoice.Number, document["DocNo"]!.GetValue<string>());

        // Asking again changes nothing.
        var again = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);
        Assert.Equal(sent.GetProperty("id").GetGuid(), (await again.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());
        Assert.Equal(1, _fixture.MySoft.SendCount(invoice.Ettn));

        _fixture.MySoft.SetStatus(invoice.Ettn, "ONAYLANDI");
        var refreshed = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/refresh", account.Token);
        var body = await refreshed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Delivered, body.GetProperty("status").GetInt32());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("nextAttemptAt").ValueKind);

        var pdf = await SendAsync(HttpMethod.Get, $"/api/einvoice/invoices/{invoice.Id}/pdf", account.Token);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        Assert.Equal(FakeMySoftServer.Pdf(invoice.Ettn.ToString()), await pdf.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Bien_ReceivesUbl_WithTheCompanyAsSeller()
    {
        var account = await RegisterAsync();
        await CreateSeriesAsync(account.Token);
        await SaveSettingsAsync(account.Token, FakeBienServer.Password, BienProvider);
        var (city, district) = await FillInCompanyAsync(account.Token);
        var invoice = await IssueAsync(account.Token, "Alıcı A.Ş.");

        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);
        await WaitForStatusAsync(account.Token, invoice.Id, Processing);

        XNamespace cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        XNamespace cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
        var ubl = FakeBienServer.Ubl(_fixture.Bien.SentInvoices.Single(i =>
            i.Descendants(cbc + "UUID").First().Value == invoice.Ettn.ToString()));
        Assert.Equal(invoice.Number, ubl.Element(cbc + "ID")!.Value);
        Assert.Equal("EARSIVFATURA", ubl.Element(cbc + "ProfileID")!.Value);
        var seller = ubl.Element(cac + "AccountingSupplierParty")!.Element(cac + "Party")!;
        Assert.Equal("9876543210", seller.Element(cac + "PartyIdentification")!.Element(cbc + "ID")!.Value);
        Assert.Equal(city, seller.Element(cac + "PostalAddress")!.Element(cbc + "CityName")!.Value);
        Assert.Equal(district, seller.Element(cac + "PostalAddress")!.Element(cbc + "CitySubdivisionName")!.Value);
        Assert.Empty(_fixture.Bien.SchemaErrors);

        _fixture.Bien.SetStatus(invoice.Ettn, "SentToGib");
        var refreshed = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/refresh", account.Token);
        Assert.Equal(Delivered, (await refreshed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetInt32());

        var pdf = await SendAsync(HttpMethod.Get, $"/api/einvoice/invoices/{invoice.Id}/pdf", account.Token);
        Assert.Equal(FakeBienServer.Pdf(invoice.Ettn), await pdf.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Bien_ExportInvoice_GoesToCustoms_NamingTheBuyerAbroad()
    {
        var account = await RegisterAsync();
        await CreateSeriesAsync(account.Token);
        await SaveSettingsAsync(account.Token, FakeBienServer.Password, BienProvider);
        await FillInCompanyAsync(account.Token);

        // An export is an e-invoice, which numbers from its own series.
        await SendAsync(HttpMethod.Post, "/api/company-settings/document-series/", account.Token,
            new { documentType = 0, prefix = "IHR", isDefault = true });

        var created = await SendAsync(HttpMethod.Post, "/api/finance/invoices", account.Token, new
        {
            invoiceType = 0, invoiceDate = DateTime.UtcNow, documentType = 1, scenario = 4, kind = 4, currency = 1,
            exchangeRate = 35, incotermsCode = "FOB", transportModeCode = "1",
            party = new { taxNumber = "DE123456789", name = "Acme GmbH", country = "Almanya", city = "Berlin", addressLine = "Hauptstr. 1" },
            lines = new[]
            {
                new
                {
                    description = "Laptop", quantity = 2, unitPrice = 500, vatRate = 0, vatExemptionCode = "301",
                    customsCode = "847130000000"
                }
            }
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var issued = await (await SendAsync(HttpMethod.Post, $"/api/finance/invoices/{id}/issue", account.Token, new { }))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(issued.TryGetProperty("ettn", out var issuedEttn), issued.ToString());
        var ettn = issuedEttn.GetGuid();

        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{id}/send", account.Token);
        await WaitForStatusAsync(account.Token, id, Processing);

        XNamespace cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        XNamespace cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
        var envelope = _fixture.Bien.SentInvoices.Single(i => i.Descendants(cbc + "UUID").First().Value == ettn.ToString());
        Assert.Contains(envelope.DescendantsAndSelf().Attributes(), a => a.Value == "urn:mail:ihracatpk@gtb.gov.tr");
        var ubl = FakeBienServer.Ubl(envelope);
        Assert.Equal("1460415308", ubl.Element(cac + "AccountingCustomerParty")!.Descendants(cbc + "ID").First().Value);
        var buyer = ubl.Element(cac + "BuyerCustomerParty")!;
        Assert.Equal("EXPORT", buyer.Descendants(cbc + "ID").First().Value);
        Assert.Equal("DE123456789", buyer.Descendants(cbc + "CompanyID").Single().Value);
        Assert.NotNull(ubl.Element(cac + "InvoiceLine")!.Element(cac + "Delivery"));
        Assert.Empty(_fixture.Bien.SchemaErrors);
    }

    [Fact]
    public async Task Bien_CompanyWithoutTaxNumber_FailsWithWhatToFillIn()
    {
        var account = await RegisterAsync();
        await CreateSeriesAsync(account.Token);
        await SaveSettingsAsync(account.Token, FakeBienServer.Password, BienProvider);
        var invoice = await IssueAsync(account.Token, "Alıcı A.Ş.");

        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);

        var failed = await WaitForStatusAsync(account.Token, invoice.Id, Failed);
        Assert.Contains("vergi numarası", failed.GetProperty("detail").GetString());
        Assert.True(failed.GetProperty("canRetry").GetBoolean());
        Assert.Equal(0, _fixture.Bien.SendCount(invoice.Ettn));
    }

    [Fact]
    public async Task Bien_DocumentThatFailedThereAfterSending_IsSentAgain_WithTheSameNumber()
    {
        var account = await RegisterAsync();
        await CreateSeriesAsync(account.Token);
        await SaveSettingsAsync(account.Token, FakeBienServer.Password, BienProvider);
        await FillInCompanyAsync(account.Token);
        var invoice = await IssueAsync(account.Token, "Alıcı A.Ş.");
        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);
        await WaitForStatusAsync(account.Token, invoice.Id, Processing);

        _fixture.Bien.SetStatus(invoice.Ettn, "Error");
        var refreshed = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/refresh", account.Token);
        var failed = await refreshed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Failed, failed.GetProperty("status").GetInt32());
        Assert.True(failed.GetProperty("canRetry").GetBoolean());

        var retried = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/retry", account.Token);
        Assert.Equal(HttpStatusCode.OK, retried.StatusCode);
        // Bien holds the failed one under the same ETTN, so it is moved to draft and replaced.
        await WaitForStatusAsync(account.Token, invoice.Id, Processing);
        Assert.Equal(2, _fixture.Bien.SendCount(invoice.Ettn));
        Assert.Empty(_fixture.Bien.SchemaErrors);
    }

    [Fact]
    public async Task RefusedDocument_FailsWithTheReason_AndCanBeRetried()
    {
        var account = await ReadyAccountAsync();
        var invoice = await IssueAsync(account.Token, "REDDET Ltd.");
        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);

        var failed = await WaitForStatusAsync(account.Token, invoice.Id, Failed);
        Assert.Equal("Alıcı adresi hatalı. (E101)", failed.GetProperty("detail").GetString());
        Assert.True(failed.GetProperty("canRetry").GetBoolean());

        var retried = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/retry", account.Token);
        Assert.Equal(HttpStatusCode.OK, retried.StatusCode);
        Assert.Equal(Queued, (await retried.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task UnavailableIntegrator_KeepsTheDocumentQueued_ForALaterAttempt()
    {
        var account = await ReadyAccountAsync();
        var invoice = await IssueAsync(account.Token, "MESGUL Ltd.");
        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);

        var waiting = default(JsonElement);
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            waiting = await GetSubmissionAsync(account.Token, invoice.Id);
            return waiting.GetProperty("sendAttempts").GetInt32() > 0;
        }, "a failed attempt");

        Assert.Equal(Queued, waiting.GetProperty("status").GetInt32());
        Assert.True(waiting.GetProperty("nextAttemptAt").GetDateTime() > DateTime.UtcNow);
    }

    [Fact]
    public async Task LostAnswer_IsRecognisedByTheEttn_AndNotSentTwice()
    {
        var account = await ReadyAccountAsync();
        var invoice = await IssueAsync(account.Token, "KAYIP Ltd.");
        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);
        await PostgresFixture.WaitUntilAsync(async () =>
            (await GetSubmissionAsync(account.Token, invoice.Id)).GetProperty("sendAttempts").GetInt32() > 0, "a lost answer");

        // Bring the next attempt forward instead of waiting for the back-off.
        await PostgresFixture.ExecuteAsync(_fixture.AppAdminConnection,
            $"""UPDATE einvoice.submissions SET "NextAttemptAt" = now() WHERE "InvoiceId" = '{invoice.Id}'""");

        await WaitForStatusAsync(account.Token, invoice.Id, Processing);
        Assert.Equal(1, _fixture.MySoft.SendCount(invoice.Ettn));
    }

    [Fact]
    public async Task OnlyIssuedEDocuments_OfACompanyWithAnAccount_CanBeSent()
    {
        var withoutAccount = await RegisterAsync();
        await CreateSeriesAsync(withoutAccount.Token);
        var issued = await IssueAsync(withoutAccount.Token, "Alıcı A.Ş.");
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{issued.Id}/send", withoutAccount.Token)).StatusCode);

        var account = await ReadyAccountAsync();
        var draft = await CreateInvoiceAsync(account.Token, "Alıcı A.Ş.");
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{draft}/send", account.Token)).StatusCode);
    }

    [Fact]
    public async Task Submissions_AreIsolatedBetweenTenants()
    {
        var owner = await ReadyAccountAsync();
        var other = await ReadyAccountAsync();
        var invoice = await IssueAsync(owner.Token, "Alıcı A.Ş.");
        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", owner.Token);

        Assert.Equal(HttpStatusCode.NoContent,
            (await SendAsync(HttpMethod.Get, $"/api/einvoice/invoices/{invoice.Id}", other.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", other.Token)).StatusCode);
        var list = await (await SendAsync(HttpMethod.Get, "/api/einvoice/submissions", other.Token)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, list.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Taxpayer_CanBeLookedUp()
    {
        var account = await ReadyAccountAsync();

        var found = await SendAsync(HttpMethod.Get, $"/api/einvoice/taxpayers/{FakeMySoftServer.KnownTaxpayer}", account.Token);
        var body = await found.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("urn:mail:defaultpk@kayitli.com", body.GetProperty("aliases")[0].GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Get, "/api/einvoice/taxpayers/2222222222", account.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Get, "/api/einvoice/taxpayers/12AB", account.Token)).StatusCode);
    }

    [Fact]
    public async Task WrongIntegratorPassword_IsReportedAsARefusal()
    {
        var account = await RegisterAsync();
        await SaveSettingsAsync(account.Token, "Yanlis-Sifre-9");

        var response = await SendAsync(HttpMethod.Get, $"/api/einvoice/taxpayers/{FakeMySoftServer.KnownTaxpayer}", account.Token);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.DoesNotContain("Yanlis-Sifre-9", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CancellingAnEArchiveAtGib_GivesBackTheStockItsInvoiceTook()
    {
        var account = await RegisterAsync();
        await CreateSeriesAsync(account.Token);
        await SaveSettingsAsync(account.Token, FakeBienServer.Password, BienProvider);
        await FillInCompanyAsync(account.Token);

        var product = await SendAsync(HttpMethod.Post, "/api/products", account.Token, new { name = "Vida", sku = "V-9", salesPrice = 10m, stockQuantity = 10m });
        Assert.Equal(HttpStatusCode.Created, product.StatusCode);
        var productId = (await product.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var created = await SendAsync(HttpMethod.Post, "/api/finance/invoices", account.Token, new
        {
            invoiceType = 0,
            invoiceDate = "2026-12-17T09:00:00Z",
            documentType = 2,
            party = new { taxNumber = "1234567890", name = "Alıcı A.Ş.", taxOffice = "Kadıköy", city = "İstanbul", district = "Kadıköy" },
            lines = new[] { new { productId = (Guid?)productId, description = "Vida", quantity = 3m, unitPrice = 100m, vatRate = 20m } }
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var invoiceId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Post, $"/api/finance/invoices/{invoiceId}/issue", account.Token)).StatusCode);

        async Task<decimal> StockAsync() =>
            (await (await SendAsync(HttpMethod.Get, $"/api/products/{productId}", account.Token)).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("stockQuantity").GetDecimal();
        var accounts = new TestAccounts(_fixture.Factory.CreateClient());
        await accounts.ForStockAsync(account.Token, "Invoice", invoiceId, "Posted");
        Assert.Equal(7m, await StockAsync());

        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoiceId}/send", account.Token);
        await WaitForStatusAsync(account.Token, invoiceId, Processing);
        var cancelled = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoiceId}/cancel", account.Token, new { reason = "Yanlış tutar" });
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);

        await accounts.ForStockAsync(account.Token, "Invoice", invoiceId, "Cancelled");
        Assert.Equal(10m, await StockAsync());
    }

    [Fact]
    public async Task Bien_SentEArchive_IsCancelledAtGib_AndTheInvoiceWithIt()
    {
        var account = await RegisterAsync();
        await CreateSeriesAsync(account.Token);
        await SaveSettingsAsync(account.Token, FakeBienServer.Password, BienProvider);
        await FillInCompanyAsync(account.Token);
        var invoice = await IssueAsync(account.Token, "Alıcı A.Ş.");

        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);
        var sent = await WaitForStatusAsync(account.Token, invoice.Id, Processing);
        Assert.True(sent.GetProperty("canCancel").GetBoolean());

        // Finance's own cancel would leave the invoice standing at GİB, so it is refused.
        var financeCancel = await SendAsync(HttpMethod.Delete, $"/api/finance/invoices/{invoice.Id}", account.Token);
        Assert.Equal(HttpStatusCode.BadRequest, financeCancel.StatusCode);
        Assert.Contains("e-belge iptali", await financeCancel.Content.ReadAsStringAsync());

        var cancelled = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/cancel", account.Token,
            new { reason = "Yanlış tutar" });
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);
        var body = await cancelled.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Cancelled, body.GetProperty("status").GetInt32());
        Assert.Equal("Yanlış tutar", body.GetProperty("detail").GetString());
        Assert.False(body.GetProperty("canCancel").GetBoolean());
        Assert.Contains(_fixture.Bien.Cancellations, c => c.InvoiceId == invoice.Ettn.ToString());
        Assert.Empty(_fixture.Bien.SchemaErrors);

        var financeInvoice = await (await SendAsync(HttpMethod.Get, $"/api/finance/invoices/{invoice.Id}", account.Token))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, financeInvoice.GetProperty("status").GetInt32());

        // Asking again changes nothing and does not go to Bien twice.
        var calls = _fixture.Bien.Cancellations.Count(c => c.InvoiceId == invoice.Ettn.ToString());
        var again = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/cancel", account.Token);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal(calls, _fixture.Bien.Cancellations.Count(c => c.InvoiceId == invoice.Ettn.ToString()));
    }

    [Fact]
    public async Task Cancel_ThroughMySoft_IsRefusedWithTheReason_AndTheInvoiceStands()
    {
        var account = await ReadyAccountAsync();
        var invoice = await IssueAsync(account.Token, "Alıcı A.Ş.");
        await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/send", account.Token);
        await WaitForStatusAsync(account.Token, invoice.Id, Processing);

        var refused = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/cancel", account.Token);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Contains("desteklenmiyor", await refused.Content.ReadAsStringAsync());
        Assert.Equal(Processing, (await GetSubmissionAsync(account.Token, invoice.Id)).GetProperty("status").GetInt32());
        var financeInvoice = await (await SendAsync(HttpMethod.Get, $"/api/finance/invoices/{invoice.Id}", account.Token))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, financeInvoice.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task UnsentDocument_CannotBeCancelled()
    {
        var account = await ReadyAccountAsync();
        var invoice = await IssueAsync(account.Token, "Alıcı A.Ş.");

        var notFound = await SendAsync(HttpMethod.Post, $"/api/einvoice/invoices/{invoice.Id}/cancel", account.Token);

        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);

        // Issued, it holds its number in the series; Finance cannot cancel it either.
        var financeCancel = await SendAsync(HttpMethod.Delete, $"/api/finance/invoices/{invoice.Id}", account.Token);
        Assert.Equal(HttpStatusCode.BadRequest, financeCancel.StatusCode);
        var stillIssued = await (await SendAsync(HttpMethod.Get, $"/api/finance/invoices/{invoice.Id}", account.Token))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEqual(2, stillIssued.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task PublicSectorInvoice_NeedsAValidIban_ToBeIssued()
    {
        var account = await RegisterAsync();
        var draft = new
        {
            invoiceType = 0,
            invoiceDate = "2026-12-17T09:00:00Z",
            documentType = 1,
            scenario = 6,
            party = new { taxNumber = "1234567890", name = "Kamu Kurumu", taxOffice = "Çankaya", city = "Ankara", district = "Çankaya", pkAlias = "urn:mail:defaultpk@kamu.gov.tr" },
            lines = new[] { new { description = "Hizmet", quantity = 1m, unitPrice = 100m, vatRate = 20m } },
            paymentIban = (string?)null
        };

        var created = await SendAsync(HttpMethod.Post, "/api/finance/invoices", account.Token, draft);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(body.GetProperty("issueProblems").EnumerateArray(), p => p.GetString()!.Contains("IBAN"));

        var invalid = await SendAsync(HttpMethod.Post, "/api/finance/invoices", account.Token,
            draft with { paymentIban = "TR330006100519786457841327" });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        var valid = await SendAsync(HttpMethod.Post, "/api/finance/invoices", account.Token,
            draft with { paymentIban = "TR33 0006 1005 1978 6457 8413 26" });
        var validBody = await valid.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("TR330006100519786457841326", validBody.GetProperty("paymentIban").GetString());
        Assert.DoesNotContain(validBody.GetProperty("issueProblems").EnumerateArray(), p => p.GetString()!.Contains("IBAN"));
    }

    [Theory]
    [InlineData(BienProvider)]
    [InlineData(MySoftProvider)]
    public async Task IssuedDespatch_IsSentInTheBackground_AndItsStatusAndPdfAreRead(int provider)
    {
        var account = await RegisterAsync();
        var series = await SendAsync(HttpMethod.Post, "/api/company-settings/document-series/", account.Token,
            new { documentType = 2, prefix = "IRS", isDefault = true });
        Assert.Equal(HttpStatusCode.Created, series.StatusCode);
        await SaveSettingsAsync(account.Token, provider == BienProvider ? FakeBienServer.Password : FakeMySoftServer.Password, provider);
        await FillInCompanyAsync(account.Token);

        var created = await SendAsync(HttpMethod.Post, "/api/finance/despatches", account.Token, Despatch());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var draft = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Empty(draft.GetProperty("issueProblems").EnumerateArray());
        var id = draft.GetProperty("id").GetGuid();

        var issued = await (await SendAsync(HttpMethod.Post, $"/api/finance/despatches/{id}/issue", account.Token))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, issued.GetProperty("status").GetInt32());
        Assert.Matches("^IRS\\d{13}$", issued.GetProperty("documentNumber").GetString());
        var ettn = issued.GetProperty("ettn").GetGuid();

        var queued = await SendAsync(HttpMethod.Post, $"/api/einvoice/despatches/{id}/send", account.Token);
        Assert.Equal(HttpStatusCode.Accepted, queued.StatusCode);
        Assert.Equal(3, (await queued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("documentKind").GetInt32());

        await PostgresFixture.WaitUntilAsync(async () =>
            (await (await SendAsync(HttpMethod.Get, $"/api/einvoice/despatches/{id}", account.Token)).Content
                .ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetInt32() is Processing or Delivered, "despatch sent");

        if (provider == BienProvider)
        {
            Assert.Contains(_fixture.Bien.SentDespatches, d => FakeBienServer.DespatchUbl(d).Element(
                XNamespace.Get("urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2") + "UUID")!.Value == ettn.ToString());
            Assert.Empty(_fixture.Bien.SchemaErrors);
            _fixture.Bien.SetStatus(ettn, "Approved");
        }
        else
        {
            Assert.Contains(_fixture.MySoft.SentDespatches, d => d["Ettn"]!.GetValue<string>() == ettn.ToString());
            _fixture.MySoft.SetStatus(ettn, "YANITLANDI");
        }

        var refreshed = await (await SendAsync(HttpMethod.Post, $"/api/einvoice/despatches/{id}/refresh", account.Token))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(4, refreshed.GetProperty("status").GetInt32()); // accepted by its receiver

        var pdf = await SendAsync(HttpMethod.Get, $"/api/einvoice/despatches/{id}/pdf", account.Token);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);

        var delete = await SendAsync(HttpMethod.Delete, $"/api/finance/despatches/{id}", account.Token);
        Assert.Equal(HttpStatusCode.BadRequest, delete.StatusCode);
    }

    [Theory]
    [InlineData(BienProvider)]
    [InlineData(MySoftProvider)]
    public async Task ReceiverAnswer_IsReadFromBien_AndKept_ButMySoftOnlyGivesTheStatus(int provider)
    {
        var account = await RegisterAsync();
        await SendAsync(HttpMethod.Post, "/api/company-settings/document-series/", account.Token,
            new { documentType = 2, prefix = "IRS", isDefault = true });
        await SaveSettingsAsync(account.Token, provider == BienProvider ? FakeBienServer.Password : FakeMySoftServer.Password, provider);
        await FillInCompanyAsync(account.Token);

        var draft = await (await SendAsync(HttpMethod.Post, "/api/finance/despatches", account.Token, Despatch()))
            .Content.ReadFromJsonAsync<JsonElement>();
        var id = draft.GetProperty("id").GetGuid();

        // Not sent: nothing to read.
        var notSent = await (await SendAsync(HttpMethod.Get, $"/api/einvoice/despatches/{id}/answers", account.Token))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(notSent.GetProperty("sent").GetBoolean());
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendAsync(HttpMethod.Post, $"/api/einvoice/despatches/{id}/answers/refresh", account.Token)).StatusCode);

        var issued = await (await SendAsync(HttpMethod.Post, $"/api/finance/despatches/{id}/issue", account.Token))
            .Content.ReadFromJsonAsync<JsonElement>();
        var ettn = issued.GetProperty("ettn").GetGuid();
        await SendAsync(HttpMethod.Post, $"/api/einvoice/despatches/{id}/send", account.Token);
        await PostgresFixture.WaitUntilAsync(async () =>
            (await (await SendAsync(HttpMethod.Get, $"/api/einvoice/despatches/{id}", account.Token)).Content
                .ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetInt32() is Processing or Delivered, "despatch sent");

        if (provider == BienProvider)
        {
            var none = await (await SendAsync(HttpMethod.Post, $"/api/einvoice/despatches/{id}/answers/refresh", account.Token))
                .Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(none.GetProperty("canRead").GetBoolean());
            Assert.Equal(0, none.GetProperty("answers").GetArrayLength());

            _fixture.Bien.DespatchAnswers[ettn] = EDocumentSamples.ReceiptAdviceUbl(ettn, issued.GetProperty("documentNumber").GetString()!);
            var refreshed = await SendAsync(HttpMethod.Post, $"/api/einvoice/despatches/{id}/answers/refresh", account.Token);
            Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
            Assert.DoesNotContain(_fixture.Bien.SchemaErrors, e => e.StartsWith("GetInboxReceiptAdvicesData"));

            // Kept: shown again without asking Bien.
            _fixture.Bien.DespatchAnswers.TryRemove(ettn, out _);
            var kept = await (await SendAsync(HttpMethod.Get, $"/api/einvoice/despatches/{id}/answers", account.Token))
                .Content.ReadFromJsonAsync<JsonElement>();
            var answer = Assert.Single(kept.GetProperty("answers").EnumerateArray());
            Assert.Equal("ALC2026000000007", answer.GetProperty("number").GetString());
            Assert.Equal("Bir koli hasarlı geldi.", answer.GetProperty("note").GetString());
            var lines = answer.GetProperty("lines");
            Assert.Equal(2, lines.GetArrayLength());
            Assert.Equal(1m, lines[0].GetProperty("rejectedQuantity").GetDecimal());
            Assert.Equal("Hasarlı", lines[0].GetProperty("rejectReason").GetString());
            Assert.Equal(1m, lines[1].GetProperty("shortQuantity").GetDecimal());
        }
        else
        {
            var answers = await (await SendAsync(HttpMethod.Post, $"/api/einvoice/despatches/{id}/answers/refresh", account.Token))
                .Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(answers.GetProperty("sent").GetBoolean());
            Assert.False(answers.GetProperty("canRead").GetBoolean());
            Assert.Equal(0, answers.GetProperty("answers").GetArrayLength());
            Assert.Contains("yalnızca durumu", answers.GetProperty("message").GetString());
        }
    }

    [Fact]
    public async Task Despatch_WithoutTransport_ListsWhy_AndIsNotIssued_AndADraftIsDeleted()
    {
        var account = await RegisterAsync();
        var created = await (await SendAsync(HttpMethod.Post, "/api/finance/despatches", account.Token,
            Despatch(transport: new { }))).Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();
        Assert.Contains(created.GetProperty("issueProblems").EnumerateArray(), p => p.GetString()!.Contains("şoför"));

        var issue = await SendAsync(HttpMethod.Post, $"/api/finance/despatches/{id}/issue", account.Token);
        Assert.Equal(HttpStatusCode.BadRequest, issue.StatusCode);

        var badDriver = await SendAsync(HttpMethod.Post, "/api/finance/despatches", account.Token,
            Despatch(transport: new { driverName = "Ali", driverSurname = "Yılmaz", driverIdNumber = "12", vehiclePlate = "34ABC123" }));
        Assert.Equal(HttpStatusCode.BadRequest, badDriver.StatusCode);

        var list = await (await SendAsync(HttpMethod.Get, "/api/finance/despatches?search=al%C4%B1c%C4%B1", account.Token))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, list.GetProperty("totalCount").GetInt32());

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Delete, $"/api/finance/despatches/{id}", account.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, $"/api/finance/despatches/{id}", account.Token)).StatusCode);

        // A draft is not sent.
        var send = await SendAsync(HttpMethod.Post, $"/api/einvoice/despatches/{id}/send", account.Token);
        Assert.Equal(HttpStatusCode.BadRequest, send.StatusCode);
    }

    private static object Despatch(object? transport = null) => new
    {
        despatchDate = "2026-12-17T09:00:00Z",
        shipmentDate = "2026-12-17T10:00:00Z",
        party = new { taxNumber = "1234567890", name = "Alıcı A.Ş.", taxOffice = "Kadıköy", city = "İstanbul", district = "Kadıköy",
            addressLine = "Moda Cd. 1", pkAlias = "urn:mail:irsaliyepk@alici.com" },
        transport = transport ?? new { driverName = "Ali", driverSurname = "Yılmaz", driverIdNumber = "12345678901", vehiclePlate = "34 abc 123" },
        deliveryAddress = new { city = "Ankara", district = "Çankaya", addressLine = "Depo 3" },
        deliveryPostalCode = "06690",
        lines = new[] { new { description = "Ürün", quantity = 2m, unitCode = "C62", unitPrice = (decimal?)15m } }
    };

    private async Task<JsonElement> WaitForStatusAsync(string token, Guid invoiceId, int status)
    {
        var submission = default(JsonElement);
        await PostgresFixture.WaitUntilAsync(async () =>
        {
            submission = await GetSubmissionAsync(token, invoiceId);
            return submission.GetProperty("status").GetInt32() == status;
        }, $"submission status {status}");
        return submission;
    }

    private async Task<JsonElement> GetSubmissionAsync(string token, Guid invoiceId)
    {
        var response = await SendAsync(HttpMethod.Get, $"/api/einvoice/invoices/{invoiceId}", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<IssuedInvoice> IssueAsync(string token, string buyerName)
    {
        var id = await CreateInvoiceAsync(token, buyerName);
        var response = await SendAsync(HttpMethod.Post, $"/api/finance/invoices/{id}/issue", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return new IssuedInvoice(id, body.GetProperty("documentNumber").GetString()!, body.GetProperty("ettn").GetGuid());
    }

    private async Task<Guid> CreateInvoiceAsync(string token, string buyerName)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/finance/invoices", token, new
        {
            invoiceType = 0,
            invoiceDate = "2026-12-17T09:00:00Z",
            documentType = 2,
            party = new { taxNumber = "1234567890", name = buyerName, taxOffice = "Kadıköy", city = "İstanbul", district = "Kadıköy" },
            lines = new[] { new { description = "Ürün", quantity = 1m, unitPrice = 100m, vatRate = 20m } }
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    /// <summary>A company with an e-archive series and a MySoft test account.</summary>
    private async Task<Account> ReadyAccountAsync()
    {
        var account = await RegisterAsync();
        await CreateSeriesAsync(account.Token);
        await SaveSettingsAsync(account.Token, FakeMySoftServer.Password);
        return account;
    }

    private async Task CreateSeriesAsync(string token)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/company-settings/document-series/", token,
            new { documentType = 1, prefix = "ARS", isDefault = true });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private async Task SaveSettingsAsync(string token, string password, int provider = MySoftProvider)
    {
        var response = await SendAsync(HttpMethod.Put, "/api/company-settings/einvoice/", token,
            new { provider, username = "entegrator", password, isTestMode = true });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>Gives the company what GİB prints for a seller; returns the city and district names chosen.</summary>
    private async Task<(string City, string District)> FillInCompanyAsync(string token)
    {
        var company = (await (await SendAsync(HttpMethod.Get, "/api/companies/", token)).Content.ReadFromJsonAsync<JsonElement>())[0];
        var city = (await (await SendAsync(HttpMethod.Get, "/api/system-reference/cities", token)).Content.ReadFromJsonAsync<JsonElement>())
            .EnumerateArray().First(c => c.GetProperty("name").GetString() == "İstanbul");
        var district = (await (await SendAsync(HttpMethod.Get, $"/api/system-reference/cities/{city.GetProperty("id").GetGuid()}/districts", token))
            .Content.ReadFromJsonAsync<JsonElement>())[0];

        var response = await SendAsync(HttpMethod.Put, $"/api/companies/{company.GetProperty("id").GetGuid()}", token, new
        {
            name = company.GetProperty("name").GetString(), taxNumber = "9876543210", taxOffice = "Beşiktaş",
            cityId = city.GetProperty("id").GetGuid(), districtId = district.GetProperty("id").GetGuid(), addressLine = "Barbaros Blv. 10"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (city.GetProperty("name").GetString()!, district.GetProperty("name").GetString()!);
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
        return new Account(exchange.GetProperty("accessToken").GetString()!);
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

    private sealed record Account(string Token);

    private sealed record IssuedInvoice(Guid Id, string Number, Guid Ettn);
}
