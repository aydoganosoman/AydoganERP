using System.Text.Json;
using CompanySettings.Domain.Entities;
using CompanySettings.Domain.Enums;

namespace CompanySettings.Infrastructure.Data.Seed;

public static class SystemReportTemplateSeed
{
    public static readonly Guid SalesInvoiceA4Id = Guid.Parse("a1000001-0000-4000-8000-000000000001");
    public static readonly Guid DespatchA4Id = Guid.Parse("a1000001-0000-4000-8000-000000000002");
    public static readonly Guid CollectionReceiptA5Id = Guid.Parse("a1000001-0000-4000-8000-000000000003");
    public static readonly Guid CustomerStatementA4Id = Guid.Parse("a1000001-0000-4000-8000-000000000004");
    public static readonly Guid ProductBarcode60x40Id = Guid.Parse("a1000001-0000-4000-8000-000000000005");
    public static readonly Guid ShelfLabel80x40Id = Guid.Parse("a1000001-0000-4000-8000-000000000006");

    private static readonly DateTime SeedTimestampUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static IReadOnlyList<SystemReportTemplate> All() =>
    [
        SystemReportTemplate.Create(
            SalesInvoiceA4Id,
            "STD_SALES_INVOICE_A4",
            "Standart Satış Faturası (A4)",
            "A4 dikey satış faturası standart baskı tasarımı.",
            ReportDocumentType.SalesInvoice,
            BuildDocumentJson(SalesInvoiceA4Id, "Standart Satış Faturası (A4)", "A4", 210, 297, "portrait", "SATIŞ FATURASI"),
            schemaVersion: 1,
            isDefaultForType: true,
            seedOnTenantCreate: true,
            isActive: true,
            sortOrder: 10,
            nowUtc: SeedTimestampUtc),
        SystemReportTemplate.Create(
            DespatchA4Id,
            "STD_DESPATCH_A4",
            "Standart Sevk İrsaliyesi (A4)",
            "A4 dikey sevk irsaliyesi standart baskı tasarımı.",
            ReportDocumentType.Despatch,
            BuildDocumentJson(DespatchA4Id, "Standart Sevk İrsaliyesi (A4)", "A4", 210, 297, "portrait", "SEVK İRSALİYESİ"),
            schemaVersion: 1,
            isDefaultForType: true,
            seedOnTenantCreate: true,
            isActive: true,
            sortOrder: 20,
            nowUtc: SeedTimestampUtc),
        SystemReportTemplate.Create(
            CollectionReceiptA5Id,
            "STD_COLLECTION_RECEIPT_A5",
            "Standart Tahsilat Makbuzu (A5)",
            "A5 yatay tahsilat makbuzu standart baskı tasarımı.",
            ReportDocumentType.CollectionReceipt,
            BuildDocumentJson(CollectionReceiptA5Id, "Standart Tahsilat Makbuzu (A5)", "A5", 210, 148, "landscape", "TAHSİLAT MAKBUZU"),
            schemaVersion: 1,
            isDefaultForType: true,
            seedOnTenantCreate: true,
            isActive: true,
            sortOrder: 30,
            nowUtc: SeedTimestampUtc),
        SystemReportTemplate.Create(
            CustomerStatementA4Id,
            "STD_CUSTOMER_STATEMENT_A4",
            "Standart Cari Ekstre (A4)",
            "A4 dikey cari hesap ekstresi standart baskı tasarımı.",
            ReportDocumentType.CustomerStatement,
            BuildDocumentJson(CustomerStatementA4Id, "Standart Cari Ekstre (A4)", "A4", 210, 297, "portrait", "CARİ HESAP EKSTRESİ"),
            schemaVersion: 1,
            isDefaultForType: true,
            seedOnTenantCreate: true,
            isActive: true,
            sortOrder: 40,
            nowUtc: SeedTimestampUtc),
        SystemReportTemplate.Create(
            ProductBarcode60x40Id,
            "STD_PRODUCT_BARCODE_60X40",
            "Standart Ürün Barkod Etiketi (60x40)",
            "60x40 mm yatay termal ürün barkod etiketi tasarımı.",
            ReportDocumentType.ProductBarcodeLabel,
            BuildBarcodeLabelJson(ProductBarcode60x40Id, "Standart Ürün Barkod Etiketi (60x40)", 60, 40),
            schemaVersion: 1,
            isDefaultForType: true,
            seedOnTenantCreate: true,
            isActive: true,
            sortOrder: 50,
            nowUtc: SeedTimestampUtc),
        SystemReportTemplate.Create(
            ShelfLabel80x40Id,
            "STD_SHELF_LABEL_80X40",
            "Standart Raf Etiketi (80x40)",
            "80x40 mm yatay raf fiyat etiketi tasarımı.",
            ReportDocumentType.ShelfLabel,
            BuildShelfLabelJson(ShelfLabel80x40Id, "Standart Raf Etiketi (80x40)", 80, 40),
            schemaVersion: 1,
            isDefaultForType: true,
            seedOnTenantCreate: true,
            isActive: true,
            sortOrder: 60,
            nowUtc: SeedTimestampUtc)
    ];

    private static string BuildDocumentJson(
        Guid id,
        string name,
        string size,
        int widthMm,
        int heightMm,
        string orientation,
        string title) =>
        JsonSerializer.Serialize(new
        {
            id = id.ToString(),
            name,
            version = 1,
            pageSettings = new
            {
                size,
                widthMm,
                heightMm,
                orientation,
                marginsMm = new { top = 10, right = 10, bottom = 10, left = 10 }
            },
            dataSources = Array.Empty<object>(),
            parameters = Array.Empty<object>(),
            bands = new object[]
            {
                new
                {
                    id = "pageHeader",
                    type = "pageHeader",
                    heightMm = 28,
                    elements = new object[]
                    {
                        new
                        {
                            id = "title",
                            type = "text",
                            xMm = 0,
                            yMm = 4,
                            widthMm = widthMm - 20,
                            heightMm = 10,
                            content = title,
                            style = new { fontSize = 14, fontWeight = "bold" }
                        }
                    }
                },
                new { id = "detail", type = "detail", heightMm = 10, elements = Array.Empty<object>() },
                new { id = "pageFooter", type = "pageFooter", heightMm = 14, elements = Array.Empty<object>() }
            }
        });

    private static string BuildBarcodeLabelJson(Guid id, string name, int widthMm, int heightMm) =>
        JsonSerializer.Serialize(new
        {
            id = id.ToString(),
            name,
            version = 1,
            pageSettings = new
            {
                size = "Custom",
                widthMm,
                heightMm,
                orientation = "landscape",
                marginsMm = new { top = 2, right = 2, bottom = 2, left = 2 }
            },
            dataSources = Array.Empty<object>(),
            parameters = Array.Empty<object>(),
            bands = new object[]
            {
                new
                {
                    id = "detail",
                    type = "detail",
                    heightMm = 36,
                    elements = new object[]
                    {
                        new
                        {
                            id = "productName",
                            type = "text",
                            xMm = 2,
                            yMm = 2,
                            widthMm = 52,
                            heightMm = 8,
                            content = "{{product.name}}",
                            style = new { fontSize = 9, fontWeight = "bold" }
                        },
                        new
                        {
                            id = "barcode",
                            type = "barcode",
                            xMm = 2,
                            yMm = 12,
                            widthMm = 52,
                            heightMm = 16,
                            content = "{{product.barcode}}",
                            barcodeType = "EAN13"
                        },
                        new
                        {
                            id = "price",
                            type = "text",
                            xMm = 2,
                            yMm = 29,
                            widthMm = 52,
                            heightMm = 6,
                            content = "{{product.price}}",
                            style = new { fontSize = 10, fontWeight = "bold", align = "right" }
                        }
                    }
                }
            }
        });

    private static string BuildShelfLabelJson(Guid id, string name, int widthMm, int heightMm) =>
        JsonSerializer.Serialize(new
        {
            id = id.ToString(),
            name,
            version = 1,
            pageSettings = new
            {
                size = "Custom",
                widthMm,
                heightMm,
                orientation = "landscape",
                marginsMm = new { top = 2, right = 2, bottom = 2, left = 2 }
            },
            dataSources = Array.Empty<object>(),
            parameters = Array.Empty<object>(),
            bands = new object[]
            {
                new
                {
                    id = "detail",
                    type = "detail",
                    heightMm = 36,
                    elements = new object[]
                    {
                        new
                        {
                            id = "productName",
                            type = "text",
                            xMm = 2,
                            yMm = 2,
                            widthMm = 72,
                            heightMm = 10,
                            content = "{{product.name}}",
                            style = new { fontSize = 11, fontWeight = "bold" }
                        },
                        new
                        {
                            id = "price",
                            type = "text",
                            xMm = 2,
                            yMm = 14,
                            widthMm = 72,
                            heightMm = 12,
                            content = "{{product.price}}",
                            style = new { fontSize = 18, fontWeight = "bold", align = "right" }
                        },
                        new
                        {
                            id = "barcode",
                            type = "barcode",
                            xMm = 2,
                            yMm = 27,
                            widthMm = 46,
                            heightMm = 8,
                            content = "{{product.barcode}}",
                            barcodeType = "EAN13"
                        }
                    }
                }
            }
        });
}
