using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AydoganERP.Tests.Integration;

/// <summary>
/// Categories, folders and tags of the shared module on invoices and despatches; the groups' usage area and the shared
/// lists' active filter.
/// </summary>
[Collection(PostgresCollection.Name)]
public class DocumentClassificationApiTests
{
    // Values of Shared.Domain.Entities.UsageArea.
    private const int Customer = 1,
        Stock = 2,
        Document = 4;

    private readonly TestAccounts _accounts;

    public DocumentClassificationApiTests(PostgresFixture fixture) =>
        _accounts = new TestAccounts(fixture.Factory.CreateClient());

    [Fact]
    public async Task Groups_KeepTheirUsageArea_AndListsFilterByItAndByState()
    {
        var token = (await _accounts.RegisterAsync()).Token;
        var documents = await CreateAsync(token, "/api/shared/groups/", new { name = "Belge grupları", usageArea = Document });
        var stock = await CreateAsync(token, "/api/shared/groups/", new { name = "Stok grupları", usageArea = Stock | Customer });
        var everywhere = await CreateAsync(token, "/api/shared/groups/", new { name = "Eski grup" });
        var passive = await CreateAsync(token, "/api/shared/groups/", new { name = "Pasif grup", isActive = false });

        var group = await _accounts.GetJsonAsync($"/api/shared/groups/{stock}", token);
        Assert.Equal(Stock | Customer, group.GetProperty("usageArea").GetInt32());
        Assert.True(group.GetProperty("isActive").GetBoolean());

        Assert.Equal(
            Sorted(documents, everywhere, passive),
            (await IdsAsync(token, "/api/shared/groups/?usage=Document")).Order().ToList()
        );
        Assert.Equal(Sorted(stock, everywhere, passive), (await IdsAsync(token, "/api/shared/groups/?usage=2")).Order().ToList());
        Assert.Equal([passive], await IdsAsync(token, "/api/shared/groups/?active=false"));
        Assert.Equal(3, (await IdsAsync(token, "/api/shared/groups/?active=true")).Count);

        var unknown = await _accounts.SendAsync(
            HttpMethod.Post,
            "/api/shared/groups/",
            token,
            new { name = "Hatalı", usageArea = 64 }
        );
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);

        // Categories follow their group; one without a group, or in an unmarked group, is offered everywhere.
        var sales = await CreateAsync(token, "/api/shared/categories/", new { name = "Satış", groupId = documents });
        var domestic = await CreateAsync(
            token,
            "/api/shared/categories/",
            new
            {
                name = "Yurt içi",
                parentId = sales,
                groupId = documents
            }
        );
        var raw = await CreateAsync(token, "/api/shared/categories/", new { name = "Hammadde", groupId = stock });
        var loose = await CreateAsync(token, "/api/shared/categories/", new { name = "Genel" });
        var old = await CreateAsync(
            token,
            "/api/shared/categories/",
            new
            {
                name = "Eski",
                groupId = everywhere,
                isActive = false
            }
        );

        Assert.Equal(
            Sorted(sales, domestic, loose, old),
            (await IdsAsync(token, "/api/shared/categories/?usage=Document")).Order().ToList()
        );
        Assert.Equal(Sorted(raw, loose, old), (await IdsAsync(token, "/api/shared/categories/?usage=Stock")).Order().ToList());
        Assert.Equal([old], await IdsAsync(token, "/api/shared/categories/?active=false"));

        var missingGroup = await _accounts.SendAsync(
            HttpMethod.Post,
            "/api/shared/categories/",
            token,
            new { name = "Yetim", groupId = Guid.NewGuid() }
        );
        Assert.Equal(HttpStatusCode.BadRequest, missingGroup.StatusCode);

        // Deleting a group leaves its categories without one.
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await _accounts.SendAsync(HttpMethod.Delete, $"/api/shared/groups/{stock}", token)).StatusCode
        );
        var orphan = await _accounts.GetJsonAsync($"/api/shared/categories/{raw}", token);
        Assert.Equal(JsonValueKind.Null, orphan.GetProperty("groupId").ValueKind);

        // Folders and tag groups have the active filter too; tag groups a usage area.
        var folder = await CreateAsync(token, "/api/shared/folders/", new { name = "Arşiv", isActive = false });
        Assert.Equal([folder], await IdsAsync(token, "/api/shared/folders/?active=false"));
        var stockTags = await CreateAsync(token, "/api/shared/tag-groups/", new { name = "Depo", usageArea = Stock });
        var docTags = await CreateAsync(token, "/api/shared/tag-groups/", new { name = "Takip", usageArea = Document });
        Assert.Equal([docTags], await IdsAsync(token, "/api/shared/tag-groups/?usage=Document"));
        Assert.Equal([stockTags], await IdsAsync(token, "/api/shared/tag-groups/?usage=Stock"));
    }

    [Fact]
    public async Task ClassificationOptions_OfferDocumentCategoriesAndTags_WithPaths()
    {
        var token = (await _accounts.RegisterAsync()).Token;
        var set = await SeedAsync(token);
        var stockTags = await CreateAsync(token, "/api/shared/tag-groups/", new { name = "Depo", usageArea = Stock });
        await CreateAsync(token, "/api/shared/tags/", new { name = "Raf", tagGroupId = stockTags });
        var stockGroup = await CreateAsync(token, "/api/shared/groups/", new { name = "Stok", usageArea = Stock });
        var raw = await CreateAsync(token, "/api/shared/categories/", new { name = "Hammadde", groupId = stockGroup });

        var options = await _accounts.GetJsonAsync("/api/finance/classification-options", token);

        var categories = options.GetProperty("categories").EnumerateArray().ToList();
        Assert.DoesNotContain(categories, c => c.GetProperty("id").GetGuid() == raw);
        var domestic = categories.Single(c => c.GetProperty("id").GetGuid() == set.Domestic);
        Assert.Equal("Satış / Yurt içi", domestic.GetProperty("path").GetString());
        Assert.Equal(
            "2026 / Aralık",
            options
                .GetProperty("folders")
                .EnumerateArray()
                .Single(f => f.GetProperty("id").GetGuid() == set.Folder)
                .GetProperty("path")
                .GetString()
        );
        var tags = options.GetProperty("tags").EnumerateArray().ToList();
        Assert.Equal(2, tags.Count);
        Assert.All(tags, t => Assert.Equal("Takip", t.GetProperty("tagGroupName").GetString()));
    }

    [Fact]
    public async Task Invoice_KeepsItsClassification_ChangesItWhenIssued_AndListFiltersByIt()
    {
        var token = (await _accounts.RegisterAsync()).Token;
        await AddSeriesAsync(token);
        var set = await SeedAsync(token);

        var classified = await CreateInvoiceAsync(
            token,
            new
            {
                categoryId = set.Domestic,
                folderId = set.Folder,
                tagIds = new[] { set.Urgent, set.Urgent }
            }
        );
        var other = await CreateInvoiceAsync(token, new { tagIds = new[] { set.Later } });
        var plain = await CreateInvoiceAsync(token, new { });

        var invoice = await _accounts.GetJsonAsync($"/api/finance/invoices/{classified}", token);
        Assert.Equal(set.Domestic, invoice.GetProperty("categoryId").GetGuid());
        Assert.Equal(set.Folder, invoice.GetProperty("folderId").GetGuid());
        Assert.Equal([set.Urgent], Guids(invoice.GetProperty("tagIds")));

        // An id the shared module does not have is refused.
        var unknown = await _accounts.SendAsync(
            HttpMethod.Post,
            "/api/finance/invoices",
            token,
            Sale(new { tagIds = new[] { Guid.NewGuid() } })
        );
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);

        // Issued, it can no longer be edited, but its classification still can.
        Assert.Equal(
            HttpStatusCode.OK,
            (await _accounts.SendAsync(HttpMethod.Post, $"/api/finance/invoices/{classified}/issue", token)).StatusCode
        );
        var changed = await _accounts.SendAsync(
            HttpMethod.Put,
            $"/api/finance/invoices/{classified}/classification",
            token,
            new
            {
                categoryId = set.Sales,
                folderId = (Guid?)null,
                tagIds = new[] { set.Urgent, set.Later }
            }
        );
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        invoice = await _accounts.GetJsonAsync($"/api/finance/invoices/{classified}", token);
        Assert.Equal(1, invoice.GetProperty("status").GetInt32());
        Assert.Equal(set.Sales, invoice.GetProperty("categoryId").GetGuid());
        Assert.Equal(JsonValueKind.Null, invoice.GetProperty("folderId").ValueKind);
        Assert.Equal([set.Urgent, set.Later], Guids(invoice.GetProperty("tagIds")));

        Assert.Equal([classified], await IdsAsync(token, $"/api/finance/invoices?categoryId={set.Sales}"));
        Assert.Empty(await IdsAsync(token, $"/api/finance/invoices?folderId={set.Folder}"));
        Assert.Equal(
            Sorted(classified, other),
            (await IdsAsync(token, $"/api/finance/invoices?tagIds={set.Later}")).Order().ToList()
        );
        Assert.Equal([classified], await IdsAsync(token, $"/api/finance/invoices?tagIds={set.Urgent},{Guid.NewGuid()}"));
        Assert.Equal(3, (await IdsAsync(token, "/api/finance/invoices")).Count);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await _accounts.SendAsync(HttpMethod.Get, "/api/finance/invoices?tagIds=abc", token)).StatusCode
        );

        // The list names them.
        var row = (await _accounts.GetJsonAsync($"/api/finance/invoices?categoryId={set.Sales}", token)).GetProperty("items")[0];
        var labels = row.GetProperty("classification");
        Assert.Equal("Satış", labels.GetProperty("category").GetString());
        Assert.Equal(
            ["Acil", "Sonra"],
            labels.GetProperty("tags").EnumerateArray().Select(t => t.GetProperty("name").GetString()!).ToList()
        );
        var plainRow = (await _accounts.GetJsonAsync("/api/finance/invoices", token))
            .GetProperty("items")
            .EnumerateArray()
            .Single(i => i.GetProperty("id").GetGuid() == plain);
        Assert.Equal(JsonValueKind.Null, plainRow.GetProperty("classification").ValueKind);
    }

    [Fact]
    public async Task BulkClassify_SetsCategoryAndFolder_AddsAndRemovesTags()
    {
        var token = (await _accounts.RegisterAsync()).Token;
        var set = await SeedAsync(token);
        var first = await CreateInvoiceAsync(token, new { tagIds = new[] { set.Urgent } });
        var second = await CreateInvoiceAsync(token, new { categoryId = set.Sales, tagIds = new[] { set.Later } });
        var untouched = await CreateInvoiceAsync(token, new { tagIds = new[] { set.Urgent } });

        var response = await _accounts.SendAsync(
            HttpMethod.Post,
            "/api/finance/invoices/classify",
            token,
            new
            {
                ids = new[] { first, second, Guid.NewGuid() },
                setCategory = true,
                categoryId = set.Domestic,
                setFolder = true,
                folderId = set.Folder,
                addTagIds = new[] { set.Later },
                removeTagIds = new[] { set.Urgent }
            }
        );
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, result.GetProperty("updated").GetInt32());
        Assert.Equal(1, result.GetProperty("notFound").GetInt32());

        foreach (var id in new[] { first, second })
        {
            var invoice = await _accounts.GetJsonAsync($"/api/finance/invoices/{id}", token);
            Assert.Equal(set.Domestic, invoice.GetProperty("categoryId").GetGuid());
            Assert.Equal(set.Folder, invoice.GetProperty("folderId").GetGuid());
            Assert.Equal([set.Later], Guids(invoice.GetProperty("tagIds")));
        }

        var kept = await _accounts.GetJsonAsync($"/api/finance/invoices/{untouched}", token);
        Assert.Equal([set.Urgent], Guids(kept.GetProperty("tagIds")));

        // Only tags: the category stays.
        await _accounts.SendAsync(
            HttpMethod.Post,
            "/api/finance/invoices/classify",
            token,
            new { ids = new[] { first }, addTagIds = new[] { set.Urgent } }
        );
        var tagged = await _accounts.GetJsonAsync($"/api/finance/invoices/{first}", token);
        Assert.Equal(set.Domestic, tagged.GetProperty("categoryId").GetGuid());
        Assert.Equal([set.Later, set.Urgent], Guids(tagged.GetProperty("tagIds")));

        // Nothing to change, too many documents or an unknown tag are refused.
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await _accounts.SendAsync(HttpMethod.Post, "/api/finance/invoices/classify", token, new { ids = new[] { first } })
            ).StatusCode
        );
        var tooMany = Enumerable.Range(0, 201).Select(_ => Guid.NewGuid()).ToArray();
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await _accounts.SendAsync(
                    HttpMethod.Post,
                    "/api/finance/invoices/classify",
                    token,
                    new { ids = tooMany, addTagIds = new[] { set.Urgent } }
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await _accounts.SendAsync(
                    HttpMethod.Post,
                    "/api/finance/invoices/classify",
                    token,
                    new { ids = new[] { first }, addTagIds = new[] { Guid.NewGuid() } }
                )
            ).StatusCode
        );
    }

    [Fact]
    public async Task Despatch_IsClassified_FilteredAndBulkClassified()
    {
        var token = (await _accounts.RegisterAsync()).Token;
        var set = await SeedAsync(token);
        var date =
            (DateTime.UtcNow + TimeSpan.FromHours(3)).Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "T09:00:00Z";

        var created = await _accounts.SendAsync(
            HttpMethod.Post,
            "/api/finance/despatches",
            token,
            Despatch(date, set.Folder, set.Urgent)
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var classified = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var plainResponse = await _accounts.SendAsync(
            HttpMethod.Post,
            "/api/finance/despatches",
            token,
            Despatch(date, null, null)
        );
        var plain = (await plainResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var despatch = await _accounts.GetJsonAsync($"/api/finance/despatches/{classified}", token);
        Assert.Equal(set.Folder, despatch.GetProperty("folderId").GetGuid());
        Assert.Equal([set.Urgent], Guids(despatch.GetProperty("tagIds")));

        Assert.Equal([classified], await IdsAsync(token, $"/api/finance/despatches?folderId={set.Folder}"));
        Assert.Equal([classified], await IdsAsync(token, $"/api/finance/despatches?tagIds={set.Urgent}"));
        var row = (await _accounts.GetJsonAsync($"/api/finance/despatches?tagIds={set.Urgent}", token)).GetProperty("items")[0];
        Assert.Equal("2026 / Aralık", row.GetProperty("classification").GetProperty("folder").GetString());

        var single = await _accounts.SendAsync(
            HttpMethod.Put,
            $"/api/finance/despatches/{plain}/classification",
            token,
            new { categoryId = set.Sales, tagIds = new[] { set.Later } }
        );
        Assert.Equal(HttpStatusCode.OK, single.StatusCode);
        Assert.Equal([plain], await IdsAsync(token, $"/api/finance/despatches?categoryId={set.Sales}"));

        var bulk = await _accounts.SendAsync(
            HttpMethod.Post,
            "/api/finance/despatches/classify",
            token,
            new
            {
                ids = new[] { classified, plain },
                setFolder = true,
                folderId = (Guid?)null,
                addTagIds = new[] { set.Later }
            }
        );
        Assert.Equal(HttpStatusCode.OK, bulk.StatusCode);
        Assert.Empty(await IdsAsync(token, $"/api/finance/despatches?folderId={set.Folder}"));
        Assert.Equal(
            Sorted(classified, plain),
            (await IdsAsync(token, $"/api/finance/despatches?tagIds={set.Later}")).Order().ToList()
        );

        // A despatch id is not an invoice.
        var wrongKind = await _accounts.SendAsync(
            HttpMethod.Post,
            "/api/finance/invoices/classify",
            token,
            new { ids = new[] { plain }, addTagIds = new[] { set.Urgent } }
        );
        Assert.Equal(0, (await wrongKind.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("updated").GetInt32());
    }

    private sealed record ClassificationSet(Guid Sales, Guid Domestic, Guid Folder, Guid Urgent, Guid Later);

    /// <summary>Categories "Satış / Yurt içi" (for documents), folder "2026 / Aralık", tags "Acil" and "Sonra".</summary>
    private async Task<ClassificationSet> SeedAsync(string token)
    {
        var group = await CreateAsync(token, "/api/shared/groups/", new { name = "Belgeler", usageArea = Document });
        var sales = await CreateAsync(token, "/api/shared/categories/", new { name = "Satış", groupId = group });
        var domestic = await CreateAsync(
            token,
            "/api/shared/categories/",
            new
            {
                name = "Yurt içi",
                parentId = sales,
                groupId = group
            }
        );
        var year = await CreateAsync(token, "/api/shared/folders/", new { name = "2026" });
        var month = await CreateAsync(token, "/api/shared/folders/", new { name = "Aralık", parentId = year });
        var tagGroup = await CreateAsync(token, "/api/shared/tag-groups/", new { name = "Takip", usageArea = Document });
        var urgent = await CreateAsync(
            token,
            "/api/shared/tags/",
            new
            {
                name = "Acil",
                tagGroupId = tagGroup,
                color = "#ff0000"
            }
        );
        var later = await CreateAsync(token, "/api/shared/tags/", new { name = "Sonra", tagGroupId = tagGroup });
        return new ClassificationSet(sales, domestic, month, urgent, later);
    }

    private async Task AddSeriesAsync(string token)
    {
        var series = await _accounts.SendAsync(
            HttpMethod.Post,
            "/api/company-settings/document-series/",
            token,
            new
            {
                documentType = 1,
                prefix = "ARS",
                isDefault = true
            }
        );
        Assert.Equal(HttpStatusCode.Created, series.StatusCode);
    }

    private async Task<Guid> CreateAsync(string token, string path, object body)
    {
        var response = await _accounts.SendAsync(HttpMethod.Post, path, token, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<Guid> CreateInvoiceAsync(string token, object classification) =>
        await CreateAsync(token, "/api/finance/invoices", Sale(classification));

    /// <summary>An e-archive sale of today, with the classification's fields merged in.</summary>
    private static Dictionary<string, object?> Sale(object classification)
    {
        var body = new Dictionary<string, object?>
        {
            ["invoiceType"] = 0,
            ["invoiceDate"] = (DateTime.UtcNow + TimeSpan.FromHours(3)).Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["documentType"] = 2,
            ["party"] = new
            {
                taxNumber = "1234567890",
                name = "Alıcı A.Ş.",
                taxOffice = "Kadıköy",
                city = "İstanbul",
                district = "Kadıköy"
            },
            ["lines"] = new[]
            {
                new
                {
                    description = "Ürün",
                    quantity = 1m,
                    unitPrice = 100m,
                    vatRate = 20m
                }
            },
        };
        foreach (var property in classification.GetType().GetProperties())
        {
            body[char.ToLowerInvariant(property.Name[0]) + property.Name[1..]] = property.GetValue(classification);
        }

        return body;
    }

    private static object Despatch(string date, Guid? folderId, Guid? tagId) =>
        new
        {
            despatchDate = date,
            shipmentDate = date,
            party = new
            {
                taxNumber = "1234567890",
                name = "Alıcı A.Ş.",
                city = "İstanbul",
                district = "Kadıköy"
            },
            folderId,
            tagIds = tagId is { } t ? new[] { t } : Array.Empty<Guid>(),
            lines = new[] { new { description = "Ürün", quantity = 1m } }
        };

    private async Task<List<Guid>> IdsAsync(string token, string path)
    {
        var json = await _accounts.GetJsonAsync(path, token);
        var items = json.ValueKind == JsonValueKind.Array ? json : json.GetProperty("items");
        return items.EnumerateArray().Select(i => i.GetProperty("id").GetGuid()).ToList();
    }

    private static List<Guid> Guids(JsonElement array) => array.EnumerateArray().Select(e => e.GetGuid()).ToList();

    private static List<Guid> Sorted(params Guid[] ids) => ids.Order().ToList();
}
