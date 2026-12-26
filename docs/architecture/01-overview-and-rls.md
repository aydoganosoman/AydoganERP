# Multi-Tenant SaaS Mimarisi & Altyapı Tasarım Dokümanı (v2)

Bu doküman; **.NET (C#)**, **PostgreSQL (RLS)**, **Modular Monolith** ve **Clean Architecture** prensipleri kullanılarak binlerce tenant (kiracı) ölçeği için tasarlanmış uçtan uca mimari kararları ve teknik detayları içerir.

> **Uygulama Notu:** Koddaki örneklerde geçen MediatR kaldırılmıştır. İstek hattı `BuildingBlocks.Application.Messaging` altındaki kendi dispatcher'ımızla çalışır (`ISender`, `IRequestHandler`, `IPipelineBehavior`). Integration event'ler outbox'tan RabbitMQ'ya MassTransit 8.x ile gider; lokal broker kurulumu için `scripts/setup-rabbitmq-dev.sh` çalıştırılır. MassTransit 9 ticari lisanslı olduğundan 8.x sürümünde kalınır.

> **Şirket & Şube Notu:** Bir tenant birden fazla şirket (`master.companies`), her şirket birden fazla şube/işyeri (`master.branches`) içerebilir. İş verileri 4 katmanlı kapsamla izole edilir: `ICompanyEntity` (şirket ortak ana veriler), `IBranchEntity` (sıkı şube verileri), `IOptionalBranchEntity` (şube veya `NULL` şirket ortak kaynaklar) ve `ICrossBranchEntity` (şubeler arası transferler). RLS ve EF filtresi `TenantId` + `CompanyId` + (`app.current_branch_scope = 'all'` veya `BranchId`) düzeyinde çalışır. Aktif şirket ve şube imzalı token'daki `company_id`, `branch_id` ve `branch_scope` claim'lerinden okunur; bağlam değiştirmek için `/api/identity/token` yeniden çağrılır.

> **v2 Notu:** Bu sürüm, orijinal dokümana ek olarak production'a çıkmadan önce mutlaka çözülmesi gereken kritik boşlukları (RLS+pooling, tenant resolution, migration stratejisi, gözlemlenebilirlik, provisioning, vb.) içerir. Yeni bölümler **9. bölümden itibaren** eklenmiştir.

---

## 1. Genel Mimari Yaklaşım

* **Mimari Desen:** Modular Monolith & Clean Architecture
* **İzolasyon Stratejisi:** Shared Database, Shared Schema + PostgreSQL Row-Level Security (RLS)
* **Hedef Ölçek:** Binlerce Tenant
* **Framework / ORM:** .NET 8/9, Entity Framework Core & Dapper
* **Veritabanı Katmanı:** Master DB (Abonelik/Tenant Catalog) + App DB (Tenant İş Verisi)

---

## 2. Veritabanı ve İzolasyon Yapısı (PostgreSQL RLS)

Binlerce tenant için en performanslı ve yönetilebilir model olan **Shared Schema** yaklaşımı benimsenmiştir. Veri izolasyonu PostgreSQL seviyesinde **RLS (Row-Level Security)** ile sağlanır.

### RLS Çalışma Mantığı
Her iş tablosunda bir `tenant_id` kolonu bulunur. Bağlantı açıldığında PostgreSQL session değişkenine tenant bilgisi atanır (`SET LOCAL app.current_tenant_id = '...'`).

```sql
-- Tablo seviyesinde RLS aktif etme
ALTER TABLE inventory.products ENABLE ROW LEVEL SECURITY;

-- Isolation Policy
CREATE POLICY tenant_isolation_policy ON inventory.products
    FOR ALL
    USING (tenant_id = NULLIF(current_setting('app.current_tenant_id', true), '')::uuid);
```

> ⚠️ **Kritik:** Bu policy tek başına yeterli değildir. Bkz. Bölüm 9 (Connection Pooling) ve Bölüm 10 (Defense in Depth).

---

## 3. Master DB & App DB Ayrımı

Sistemde mantıksal ve fiziksel olarak iki ana veritabanı alanı bulunur:

- **Master DB (master_db):** Tenant tanımları, abonelik/lisans durumları, domain/subdomain eşleşmeleri tutulur. RLS uygulanmaz. TenantManagement modülü tarafından yönetilir.
- **App DB (app_db):** Tüm tenant'ların iş verilerinin (Stok, Satış, Fatura vb.) durduğu veritabanıdır. Modüller PostgreSQL SCHEMA'ları ile ayrılır (inventory, sales, billing vb.). RLS zorunludur.

---

## 4. Solution & Modül Yapısı (Modular Monolith)

```
MySaaS.sln
 ├── 📁 BuildingBlocks
 │    ├── BuildingBlocks.Domain           // Shared Interfaces (ITenantEntity, ITenantContext)
 │    ├── BuildingBlocks.Infrastructure     // RLS Interceptor, Redis Cache, Master Context
 │    └── BuildingBlocks.Application        // Common CQRS Behaviors
 │
 ├── 📁 Modules
 │    ├── 📁 TenantManagement               // Master DB Modülü
 │    │    └── TenantManagement.Infrastructure (MasterDbContext)
 │    │
 │    ├── 📁 Inventory                      // App DB İş Modülü 1 (Schema: inventory)
 │    │    ├── Inventory.Domain
 │    │    ├── Inventory.Application
 │    │    ├── Inventory.Infrastructure     (InventoryDbContext -> app_db)
 │    │    └── Inventory.Endpoints
 │    │
 │    └── 📁 Sales                          // App DB İş Modülü 2 (Schema: sales)
 │         ├── Sales.Domain
 │         ├── Sales.Application
 │         ├── Sales.Infrastructure         (SalesDbContext -> app_db)
 │         └── Sales.Endpoints
 │
 └── 📁 WebAPI (Host Project)                // Bootstrapper
```

---

## 5. Migration & EF Core Yönetimi

Her modül kendi Infrastructure projesi altında kendi Migrations klasörüne sahiptir. `InventoryDbContext` ve `SalesDbContext` bağımsız migration geçmişi tutar (`inventory.__EFMigrationsHistory`, `sales.__EFMigrationsHistory`).

```bash
dotnet ef migrations add InitialInventory \
  --project src/Modules/Inventory/Inventory.Infrastructure \
  --startup-project src/WebAPI \
  --context InventoryDbContext \
  --output-dir Migrations
```

> Bkz. Bölüm 11 için tenant_id kolonu ekleme / geriye dönük veri doldurma stratejisi.

---

## 6. Read-Replica ve CQRS Stratejisi

Performansı artırmak ve ana veritabanı (Primary) üzerindeki yükü azaltmak için PostgreSQL Streaming Replication ile bir Read-Replica kurgulanır.

- **Yazma İşlemleri (Commands):** EF Core üzerinden Primary DB (`AppDbWriteConnection`) sunucusuna gider.
- **Okuma İşlemleri (Queries):** Dapper veya No-Tracking EF Core üzerinden Replica DB (`AppDbReadConnection`) sunucusuna yönlendirilir.
- **Geliştirme (Development) Notu:** Lokal ortamda Docker üzerinde çalışan tek bir PostgreSQL konteyneri kullanılır. `appsettings.Development.json` içerisinde Write ve Read bağlantı cümleleri aynı veritabanına yönlendirilir.

> Replica lag yönetimi için Bölüm 19'a bakın — "write sonrası hemen oku" senaryoları (örn. fatura oluştur → hemen listele) replica lag nedeniyle tutarsızlık üretebilir.

---

## 7. Canlıya Alım (Deployment) & Taşıma Yol Haritası

**Faz 1: Lansman & İlk 100-200 Tenant (Uygun Maliyetli Hibrit Yapı)**
- Veritabanı: Aiven / Hetzner / DigitalOcean Managed PostgreSQL (master_db + app_db).
- API Host: Hetzner Cloud üzerinde Dokploy / Docker Swarm ile çalışan 2+ .NET API konteyneri.
- Object Storage: Tenant dosya/görselleri için MinIO veya Cloudflare R2 / AWS S3 (Lokal diske dosya yazılmaz).

**Faz 2: Büyüme & 1000+ Tenant (Auto-Scaling & Replica)**
- Veritabanı: Managed High-Availability Postgres Cluster + Read-Replica (AWS RDS veya Hetzner HA).
- API Host: Managed Kubernetes (AWS EKS / Azure AKS) veya Auto-Scaling VPS Grubu.
- Geçiş (Migration): Veriler PostgreSQL Logical Replication ile canlıda 0-1 dakika arası bakım moduna alınarak kesintisiz şekilde yeni sunuculara taşınır.

---

## 8. Geliştiriciler İçin Temel Kurallar (Best Practices)

- **Stateless API:** Sunucu içinde Session veya In-Memory state tutulmaz. Yetkilendirme JWT, önbellekleme Redis üzerinden yapılır.
- **Hardcoded IP Yasağı:** Bağlantılarda IP adresi yerine dahili DNS/Domain (`db.domain.com`) kullanılır.
- **Composite Index Zorunluluğu:** Tablolara atılan indekslerde `TenantId` her zaman ilk sırada yer almalıdır (`HasIndex(p => new { p.TenantId, p.Id })`).
- **Lokal Diske Dosya Yazılmamalı:** Yüklenen tüm medya ve belgeler S3 uyumlu bir depolama servisine aktarılmalıdır.

---

