using BuildingBlocks.Domain.Common;

namespace TenantManagement.Domain.Entities;

/// <summary>
/// Canonical default ERP navigation groups and sub-modules seeded into master.navigation_groups and
/// master.navigation_modules when the catalog is empty.
/// </summary>
public static class NavigationCatalogDefaults
{
    public static IReadOnlyList<NavigationGroup> CreateDefaultGroups() =>
    [
        NavigationGroup.Create("overview", "Genel Bakış", "layout-dashboard", 10, true, "system"),
        NavigationGroup.Create("customers", "Cari Hesaplar", "users", 20, true, "system"),
        NavigationGroup.Create("sales_documents", "Satış & Belgeler", "file-text", 30, true, "system"),
        NavigationGroup.Create("inventory", "Stok & Depo", "package", 40, true, "system"),
        NavigationGroup.Create("finance", "Finans", "wallet", 50, true, "system"),
        NavigationGroup.Create("einvoice", "E-Belge", "send", 60, true, "system"),
        NavigationGroup.Create("settings", "Ayarlar & Yönetim", "settings", 70, true, "system")
    ];

    public static IReadOnlyList<NavigationModule> CreateDefaultModules() =>
    [
        // Genel Bakış
        NavigationModule.Create("dashboard", "overview", "Kontrol Paneli", "/app", "layout-dashboard", 10, true, null, null, "system"),

        // Cari Hesaplar
        NavigationModule.Create("customers.list", "customers", "Cari Kartlar", "/app/customers", "users", 10, true, null, "customer.read", "system"),

        // Satış & Belgeler (İrsaliyeler dahil)
        NavigationModule.Create("documents.invoices", "sales_documents", "Faturalar", "/app/invoices", "file-text", 10, true, FeatureKeys.Finance, "finance.read", "system"),
        NavigationModule.Create("documents.receipts", "sales_documents", "Alış / Satış Fişleri", "/app/receipts", "receipt", 20, true, FeatureKeys.Finance, "finance.receipts.read", "system"),
        NavigationModule.Create("documents.despatches", "sales_documents", "İrsaliyeler", "/app/despatches", "truck", 30, true, FeatureKeys.Finance, "finance.read", "system"),

        // Stok & Depo
        NavigationModule.Create("inventory.products", "inventory", "Ürünler & Hizmetler", "/app/products", "box", 10, true, FeatureKeys.Inventory, "product.read", "system"),
        NavigationModule.Create("inventory.warehouses", "inventory", "Depolar & Lokasyonlar", "/app/warehouses", "warehouse", 20, true, FeatureKeys.Inventory, "inventory.warehouses.read", "system"),
        NavigationModule.Create("inventory.vouchers", "inventory", "Stok Fişleri", "/app/stock-vouchers", "clipboard-list", 30, true, FeatureKeys.Inventory, "inventory.movements.read", "system"),
        NavigationModule.Create("inventory.movements", "inventory", "Stok Hareketleri", "/app/stock-movements", "arrow-left-right", 40, true, FeatureKeys.Inventory, "inventory.movements.read", "system"),
        NavigationModule.Create("inventory.counts", "inventory", "Stok Sayımları", "/app/stock-counts", "list-checks", 50, true, FeatureKeys.Inventory, "inventory.counts.manage", "system"),
        NavigationModule.Create("inventory.price_lists", "inventory", "Fiyat Listeleri", "/app/price-lists", "tags", 60, true, FeatureKeys.Inventory, "product.read", "system"),

        // Finans
        NavigationModule.Create("finance.accounts", "finance", "Kasa, Banka & POS", "/app/finance/accounts", "landmark", 10, true, FeatureKeys.Finance, "finance.accounts.read", "system"),
        NavigationModule.Create("finance.banks", "finance", "Bankalar", "/app/finance/banks", "building-2", 20, true, FeatureKeys.Finance, "finance.accounts.read", "system"),
        NavigationModule.Create("finance.transactions", "finance", "Tahsilat & Ödemeler", "/app/finance/transactions", "arrow-up-down", 30, true, FeatureKeys.Finance, "finance.transactions.read", "system"),
        NavigationModule.Create("finance.checks", "finance", "Çek & Senet", "/app/finance/checks", "file-check", 40, true, FeatureKeys.Finance, "finance.checks.read", "system"),
        NavigationModule.Create("finance.reports", "finance", "Finans Raporları", "/app/finance/reports", "bar-chart-3", 50, true, FeatureKeys.Finance, "finance.reports.read", "system"),

        // E-Belge
        NavigationModule.Create("einvoice.outgoing", "einvoice", "Giden E-Belgeler", "/app/einvoice/outgoing", "send", 10, true, FeatureKeys.EInvoice, "einvoice.read", "system"),
        NavigationModule.Create("einvoice.incoming", "einvoice", "Gelen E-Faturalar", "/app/einvoice/incoming", "inbox", 20, true, FeatureKeys.EInvoice, "einvoice.read", "system"),
        NavigationModule.Create("einvoice.settings", "einvoice", "E-Belge Ayarları", "/app/einvoice/settings", "sliders", 30, true, FeatureKeys.EInvoice, "einvoice.settings.manage", "system"),

        // Ayarlar & Yönetim
        NavigationModule.Create("settings.company", "settings", "Firma Ayarları", "/app/settings/company", "building", 10, true, null, "company.read", "system"),
        NavigationModule.Create("settings.branches", "settings", "Şubeler", "/app/settings/branches", "git-branch", 20, true, FeatureKeys.MultiBranch, "branch.read", "system"),
        NavigationModule.Create("settings.users", "settings", "Kullanıcılar & Roller", "/app/settings/users", "shield", 30, true, null, "user.read", "system"),
        NavigationModule.Create("settings.report_templates", "settings", "Baskı & Rapor Tasarımları", "/app/settings/report-templates", "printer", 40, true, null, "reports.templates.read", "system")
    ];
}
