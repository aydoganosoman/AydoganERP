# Multi-Tenant SaaS Mimarisi & Altyapı Tasarım Dokümanı (v2)

Bu doküman; **.NET (C#)**, **PostgreSQL (RLS)**, **Modular Monolith** ve **Clean Architecture** prensipleri kullanılarak binlerce tenant (kiracı) ölçeği için tasarlanmış uçtan uca mimari kararları ve teknik detayları içerir.

> **Uygulama Notu:** Koddaki örneklerde geçen MediatR kaldırılmıştır. İstek hattı `BuildingBlocks.Application.Messaging` altındaki kendi dispatcher'ımızla çalışır (`ISender`, `IRequestHandler`, `IPipelineBehavior`). Integration event'ler outbox'tan RabbitMQ'ya MassTransit 8.x ile gider; lokal broker kurulumu için `scripts/setup-rabbitmq-dev.sh` çalıştırılır. MassTransit 9 ticari lisanslı olduğundan 8.x sürümünde kalınır.

> **Şirket Notu:** Bir tenant birden fazla şirket içerebilir. Şirketler `master.companies` tablosundadır ve TenantManagement modülüne aittir. İş verileri `ICompanyEntity` ile şirkete bağlanır; RLS ve EF filtresi `TenantId` + `CompanyId` düzeyinde çalışır. Aktif şirket imzalı token'daki `company_id` claim'inden okunur; şirket değiştirmek için `/api/identity/token` yeniden çağrılır.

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

## 9. RLS + Connection Pooling — En Kritik Boşluk

`SET LOCAL app.current_tenant_id` bir **transaction'a bağlıdır**, connection'a değil. Npgsql/PgBouncer connection pooling kullanıldığında (ki binlerce tenant ölçeğinde kullanılacak), bir connection pool'a geri döndüğünde session değişkeni bir sonraki request tarafından yanlış tenant ile "miras" alınabilir. Bu, **tenant A'nın tenant B'nin verisini görmesi** anlamına gelen kritik bir güvenlik açığıdır.

**Çözüm — EF Core SaveChanges/Command Interceptor ile her transaction başında zorunlu set:**

```csharp
public class TenantRlsInterceptor : DbConnectionInterceptor
{
    private readonly ITenantContext _tenantContext;

    public TenantRlsInterceptor(ITenantContext tenantContext) => _tenantContext = tenantContext;

    public override async Task<InterceptionResult> ConnectionOpeningAsync(
        DbConnection connection, ConnectionEventData eventData,
        InterceptionResult result, CancellationToken cancellationToken = default)
    {
        return result;
    }

    // Her transaction başladığında (BeginTransaction) SET LOCAL çağrısı zorunlu tutulur.
    public override async ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(
        DbConnection connection, TransactionEventData eventData,
        InterceptionResult<DbTransaction> result, CancellationToken cancellationToken = default)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT set_config('app.current_tenant_id', @tenantId, true);";
        var param = cmd.CreateParameter();
        param.ParameterName = "tenantId";
        param.Value = _tenantContext.TenantId?.ToString() ?? (object)DBNull.Value;
        cmd.Parameters.Add(param);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
        return result;
    }
}
```

**Kural:** Her EF Core `SaveChangesAsync` ve her Dapper okuma çağrısı **mutlaka bir transaction/implicit transaction içinde** çalışmalı; "autocommit" tekil komutlarda `SET LOCAL` transaction sınırı olmadığı için işe yaramaz. PgBouncer **transaction pooling modu** kullanılıyorsa bu zaten doğal olarak zorunlu hale gelir — **session pooling modunda RLS güvenilmezdir, kullanmayın.**

---

## 10. Defense in Depth — RLS Tek Başına Yeterli Değil

AI ile kod üretirken en sık düşülen tuzak: "RLS var, uygulama katmanında filtre yazmaya gerek yok" varsayımı. Bunun yerine **iki katman birlikte** kullanılmalı:

```csharp
modelBuilder.Entity<Product>().HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
```

- RLS: Veritabanı seviyesinde son çizgi (bug, yanlış migration, raw SQL hatası vb. durumlarda kurtarıcı).
- EF Core Query Filter: Uygulama seviyesinde ilk çizgi (performans + niyet netliği).

Ayrıca **raw SQL / Dapper sorgularında** `WHERE tenant_id = @tenantId` filtresi manuel yazılmalı — RLS bu sorguları da korur ama açık filtre okunabilirlik ve query planner performansı için de gereklidir.

---

## 11. Migration Stratejisi: Tenant_id Ekleme & Geriye Dönük Doldurma

Var olan bir tabloya `tenant_id` eklerken:

```sql
-- 1. Nullable olarak ekle
ALTER TABLE inventory.products ADD COLUMN tenant_id uuid;

-- 2. Mevcut satırları uygun tenant ile doldur (backfill script — tek seferlik)
UPDATE inventory.products SET tenant_id = '<ilgili-tenant-uuid>' WHERE tenant_id IS NULL;

-- 3. NOT NULL kısıtını sonradan uygula
ALTER TABLE inventory.products ALTER COLUMN tenant_id SET NOT NULL;

-- 4. RLS policy ve index'i en son ekle
CREATE INDEX ix_products_tenant_id ON inventory.products (tenant_id, id);
ALTER TABLE inventory.products ENABLE ROW LEVEL SECURITY;
```

Bu 4 adımı tek migration'da birleştirmeyin — production'da kilitlenme (table lock) ve büyük tablolarda uzun süreli downtime riski oluşturur. Büyük tablolarda `ADD COLUMN ... NOT NULL DEFAULT` PostgreSQL 11+ ile hızlıdır ama backfill script'i yine ayrı bir adım olarak planlanmalı.

---

## 12. Tenant Resolution & Authentication Akışı

Her request'te "bu istek hangi tenant'a ait?" sorusu net çözülmeli. Önerilen sıra:

1. **Subdomain / Custom Domain** (`acme.mysaas.com` → Master DB'den tenant lookup) — genelde ilk temas noktası (login sayfası öncesi).
2. **JWT Claim** (`tenant_id` claim'i, login sonrası her API isteğinde) — asıl kaynak burası olmalı, subdomain sadece routing/branding içindir.
3. Middleware, JWT'den `tenant_id`'yi çözüp `ITenantContext`'e (scoped service) yazar; bu servis hem EF Core interceptor'ı hem query filter'ı besler.

```csharp
app.Use(async (context, next) =>
{
    var tenantIdClaim = context.User.FindFirst("tenant_id")?.Value;
    if (Guid.TryParse(tenantIdClaim, out var tenantId))
    {
        var tenantContext = context.RequestServices.GetRequiredService<ITenantContext>();
        tenantContext.SetTenant(tenantId);
    }
    await next();
});
```

> Subdomain'e güvenip JWT claim'ini doğrulamamak, bir tenant'ın URL değiştirerek başka tenant'a erişmesine yol açabilir — **JWT claim her zaman otoriter kaynaktır.**

---

## 13. Background Jobs (Hangfire/Quartz) ve Tenant Context

HTTP request dışında çalışan job'larda (fatura hatırlatma, rapor üretme, periyodik senkronizasyon) `ITenantContext` scoped service HTTP pipeline'a bağlı olduğu için mevcut değildir. Her job:

- Tenant ID'yi **job parametresi olarak** almalı (asla "ambient/global context" varsayılmamalı).
- Job başlangıcında yeni bir scope açıp `ITenantContext`'i job parametresinden manuel set etmeli.
- Tüm tenant'lar için tekrarlanan bir job (örn. "her tenant için günlük rapor") tek bir job olarak değil, **tenant sayısı kadar ayrı job enqueue edilerek** çalıştırılmalı — böylece bir tenant'ın hatası diğerlerini etkilemez ve retry/izleme tenant bazlı yapılabilir.

---

## 14. Redis Cache Anahtar Stratejisi

Tüm cache key'leri tenant-scoped olmalı, aksi halde tenant'lar arası veri sızıntısı riski oluşur:

```
{tenant_id}:products:list:{page}
{tenant_id}:settings:currency
```

Tenant silindiğinde/deaktive edildiğinde ilgili tüm key'lerin temizlenebilmesi için `SCAN {tenant_id}:*` ile toplu invalidation planlanmalı (Redis `KEYS` komutu production'da kullanılmamalı, `SCAN` tercih edilmeli).

---

## 15. Observability & Logging

Multi-tenant ortamda log/metrik/trace **tenant_id ile zenginleştirilmeden** hata ayıklamak neredeyse imkansız hale gelir.

- **Serilog Enrichment:** Her log satırına otomatik `TenantId` eklenmeli (`LogContext.PushProperty("TenantId", tenantContext.TenantId)`), middleware seviyesinde.
- **Metrikler:** Prometheus/Grafana'da tenant bazlı dashboard (istek sayısı, hata oranı, response time per tenant) — "gürültücü komşu" (noisy neighbor) tespiti için gereklidir.
- **Distributed Tracing:** OpenTelemetry ile trace'lere `tenant.id` attribute'u eklenmesi, bir tenant'ın sorununu izole etmeyi kolaylaştırır.

---

## 16. Tenant Provisioning & Onboarding Akışı

Yeni tenant kaydı sırasında otomatikleştirilmesi gereken adımlar:

1. Master DB'ye tenant kaydı (subdomain, plan, durum = `Provisioning`).
2. App DB'de gerekli schema'larda seed/default veri oluşturma (örn. varsayılan para birimi, roller, izinler) — bu iş bir **domain event / background job** ile asenkron yapılmalı, kayıt isteğini bloklamamalı.
3. Tenant durumunun `Active` olarak güncellenmesi.
4. Başarısız provisioning için retry/rollback stratejisi (yarım kalan tenant'ların temizlenmesi).

> Bu akış AI ile hızlı yazılırken genelde "senkron, tek transaction'da her şeyi yap" şeklinde basitleştirilir; binlerce tenant ölçeğinde bu, kayıt endpoint'ini yavaşlatır ve kısmi hatalarda tutarsız tenant'lar (yarı oluşmuş) üretir.

---

## 17. Plan/Feature Flag Bazlı Erişim

ERP'de modüller (Inventory, Sales, Billing vb.) tenant'ın planına göre açılıp kapanabilmeli. Bunu kod içinde `if` dallanmalarıyla değil, Master DB'deki `TenantFeatures` tablosu + bir yetkilendirme handler'ı (CQRS pipeline behavior) ile merkezi yönetin. Böylece yeni plan/feature eklemek migration gerektirmez.

---

## 18. Yedekleme, Kurtarma ve Tenant Bazlı Veri İhracı (KVKK/GDPR)

- **Backup:** Shared schema modelinde tek bir tenant'ın verisini geri yüklemek (point-in-time restore tüm DB'yi etkiler) zordur. Bu yüzden tenant bazlı **mantıksal export** (pg_dump ile `WHERE tenant_id = X` filtreli) script'i baştan hazırlanmalı.
- **Silme Talebi (KVKK/GDPR "unutulma hakkı"):** Bir tenant'ın/kullanıcının verisini tamamen silme talebi geldiğinde, hangi tabloların hangi sırayla temizleneceğini tanımlayan bir "tenant deletion runbook"u olmalı (foreign key sırası, soft-delete vs hard-delete kararı, object storage'daki dosyaların silinmesi).

---

## 19. Rate Limiting & Noisy Neighbor Koruması

Shared infrastructure'da bir tenant'ın aşırı yük üretmesi diğer tüm tenant'ları etkileyebilir. `AspNetCoreRateLimit` veya API Gateway seviyesinde **tenant_id bazlı** rate limit tanımlanmalı (global IP bazlı değil). Ayrıca read-replica lag'ının gözlemlenebilir olması için (Bölüm 6), kritik "yaz sonrası hemen oku" akışlarında replica yerine primary'den okuma zorlanmalı (`read-your-writes` stratejisi, örn. session-based routing).

---

## 20. Secrets Management

`appsettings.json` içine connection string/API key yazılmamalı. Faz 1'de en azından ortam değişkenleri + Docker secrets, Faz 2'de HashiCorp Vault / AWS Secrets Manager / Azure Key Vault kullanılmalı. Vibe coding sürecinde AI'nın örnek kod içine gerçek görünümlü secret yazması (ör. `"ConnectionString": "Host=prod-db;Password=changeme123"`) sık rastlanan bir hata — üretilen her kod incelenirken bu satırlara özellikle bakılmalı.

---

## 21. Test Stratejisi (RLS Dahil)

RLS'in gerçekten çalıştığını doğrulayan entegrasyon testleri yazılmadan production'a güvenilmemeli:

```csharp
[Fact]
public async Task TenantA_CannotSee_TenantB_Products()
{
    // Tenant A context ile ürün oluştur
    // Tenant B context'e geçip aynı sorguyu çalıştır
    // Sonuç: 0 satır dönmeli (RLS + query filter ikisi de devre dışı bırakılsa bile)
}
```

Bu test suite'i CI/CD pipeline'ında **her PR'da zorunlu** çalıştırılmalı; RLS policy'de yapılacak yanlışlıkla bir değişiklik ilk fark edileceği yer burası olmalı.

---

## 23. Integration Event Bus (Outbox + Inbox Pattern)

> **Güncel Uygulama Notu:** Sistemde her event üreten/tüketen modül kendi şemasında `ConfigureOutbox(schema)` ve/veya `ConfigureInbox(schema)` kullanır; `Program.cs`'de tek satırlık `AddModuleOutbox<TContext>(name)` (publisher + 30 günlük retention cleanup + admin dead-letter kaynağı) ve `AddModuleInbox<TContext>()` (30 günlük retention cleanup) ile kaydedilir. `OutboxProcessor` iki aşamalı lease (`LockedUntil`, 2 dk) ile DB kilidi tutmadan RabbitMQ'ya deterministik `MessageId = OutboxMessage.Id` ile yayınlar; tüm consumer'lar `TryExecuteInboxAsync` ile iş verisini ve `(MessageId, Consumer)` kaydını tek DB transaction'ında commit eder. Dead-letter kayıtları `GlobalSuperAdmin` yetkisiyle `/api/admin/outbox/summary`, `/api/admin/outbox/dead-letters` ve `/api/admin/outbox/dead-letters/{source}/{id}/requeue` üzerinden izlenir ve yeniden kuyruğa alınır.

Modüller arası iletişimde iki farklı event türü ayrılmalı:

- **Domain Event:** Aynı modül, aynı transaction içinde (örn. "Ürün stoktan düştü → düşük stok uyarısı"). MediatR `INotification` ile senkron, doğrudan aynı DbContext/transaction içinde çalışır.
- **Integration Event:** Modüller arası (örn. "Sales sipariş oluşturdu → Inventory stok düşsün"). Farklı DbContext'ler arasında geçtiği için (aynı `app_db` olsa bile ayrı transaction) senkron `Publish()` çağrısı **atomiklik garantisi vermez** — Sales commit olur ama Inventory güncellemesi bir hata nedeniyle kaybolabilir.

### Neden Outbox Gerekli

Vibe coding ile en sık düşülen tuzak: modül A, işlemini kaydettikten hemen sonra `_mediator.Publish(evt)` çağırıp modül B'yi senkron tetiklemek. Bu, iki modülün transaction'larını görünmez şekilde birbirine bağlar ve kısmi hata (network, deadlock, timeout) durumunda veri tutarsızlığı üretir. Çözüm: event'i **aynı transaction içinde outbox tablosuna yaz**, gerçek dağıtımı ayrı bir worker'a bırak.

### Tenant-Aware Outbox Tablosu

Outbox tablosu da bir iş tablosu olduğundan **RLS ve tenant_id kuralına tabidir** (Bölüm 2 ve 9-10'daki tüm kurallar geçerli):

```sql
CREATE TABLE shared.outbox_messages (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id UUID NOT NULL,
    event_type VARCHAR(200) NOT NULL,
    payload JSONB NOT NULL,
    occurred_on TIMESTAMPTZ NOT NULL DEFAULT now(),
    processed_on TIMESTAMPTZ NULL,
    retry_count INT NOT NULL DEFAULT 0,
    error_message TEXT NULL
);

CREATE INDEX ix_outbox_tenant_unprocessed
    ON shared.outbox_messages (tenant_id, occurred_on)
    WHERE processed_on IS NULL;

ALTER TABLE shared.outbox_messages ENABLE ROW LEVEL SECURITY;
CREATE POLICY tenant_isolation_policy ON shared.outbox_messages
    FOR ALL
    USING (tenant_id = NULLIF(current_setting('app.current_tenant_id', true), '')::uuid);
```

### Yazma Tarafı — Aynı Transaction İçinde Outbox'a Yaz

```csharp
public class SalesDbContext : DbContext
{
    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var domainEvents = ChangeTracker.Entries<IHasDomainEvents>()
            .SelectMany(e => e.Entity.DomainEvents)
            .ToList();

        foreach (var domainEvent in domainEvents)
        {
            OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantContext.TenantId!.Value,
                EventType = domainEvent.GetType().AssemblyQualifiedName!,
                Payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType()),
                OccurredOn = DateTime.UtcNow
            });
        }

        // Sipariş kaydı ve event kaydı AYNI transaction'da, atomik commit olur.
        var result = await base.SaveChangesAsync(ct);
        return result;
    }
}
```

### Okuma Tarafı — Background Worker (Polling Publisher)

```csharp
public class OutboxProcessor : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<SharedOutboxDbContext>();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();

            // RLS bypass edilmemeli: her mesaj kendi tenant context'i ile işlenmeli
            var pending = await dbContext.OutboxMessages
                .FromSqlRaw("SELECT * FROM shared.outbox_messages WHERE processed_on IS NULL ORDER BY occurred_on LIMIT 50")
                .ToListAsync(ct); // bu sorgu superuser/bypass-rls bağlantısı ile atılır, çünkü worker tüm tenant'lara bakmalı

            foreach (var msg in pending)
            {
                try
                {
                    tenantContext.SetTenant(msg.TenantId); // hedef modülün işlemesi kendi tenant izolasyonu içinde olsun
                    var eventType = Type.GetType(msg.EventType)!;
                    var domainEvent = JsonSerializer.Deserialize(msg.Payload, eventType)!;
                    await mediator.Publish(domainEvent, ct);

                    msg.ProcessedOn = DateTime.UtcNow;
                }
                catch (Exception ex)
                {
                    msg.RetryCount++;
                    msg.ErrorMessage = ex.Message;
                    // 5 denemeden sonra dead-letter'a taşı (ayrı tablo/flag), sonsuz retry döngüsüne girme
                }
            }
            await dbContext.SaveChangesAsync(ct);
            await Task.Delay(TimeSpan.FromSeconds(2), ct);
        }
    }
}
```

> **Not:** Worker'ın tüm tenant'ların bekleyen mesajlarını görebilmesi için bu tek sorgu RLS-bypass bir bağlantı (örn. ayrı bir DB rolü, `BYPASSRLS` yetkili) kullanır — bu **istisnai ve tek noktadır**, uygulamanın geri kalanı asla bu yetkiyi kullanmamalı. Mesaj işlenirken (`mediator.Publish`) ise tenant context tekrar set edilerek normal RLS akışına dönülür.

### Soyutlama — İleride Gerçek Message Broker'a Geçiş

```csharp
public interface IIntegrationEventBus
{
    Task PublishAsync(IIntegrationEvent @event, CancellationToken ct = default);
}

// Faz 1: Outbox + MediatR implementasyonu
// Faz 2 (mikroservise bölünme ihtimali doğarsa): RabbitMQ/MassTransit implementasyonu
// Modül kodları PublishAsync çağırdığı için implementasyon değişimi modüllere sızmaz.
```

### Kritik Kurallar

- **Idempotency:** Handler'lar aynı event'i iki kez alabileceğini varsaymalı (worker restart, retry). Her event'e `EventId` taşıyın ve handler tarafında "bu event daha önce işlendi mi" kontrolü (processed-events tablosu) ekleyin.
- **Sıra Garantisi Yok:** Polling publisher tek worker/tek partition değilse event sırası garanti edilmez. Sıra kritikse (örn. stok artır/azalt) `occurred_on` + tek worker per tenant-batch stratejisi düşünün.
- **Dead-Letter:** Belirli retry sayısından sonra mesajı `failed` olarak işaretleyip alarm üretin — sonsuz döngüde retry etmeyin.

---

## 24. E-Fatura / E-Arşiv Entegrasyonu (Dış Entegratör Modeli)

GİB ile doğrudan entegrasyon yapılmayacak; tenant'lar kendi tercih ettikleri entegratör firmasını (Foriba, Uyumsoft, Logo, İzibiz vb.) seçip o firmanın kendilerine verdiği kullanıcı bilgileriyle bağlanacak. Bu model mimariyi iki başlıkta etkiler: **çoklu sağlayıcı soyutlaması** ve **tenant bazlı kimlik bilgisi (credential) güvenliği**.

### Provider Soyutlaması (Strategy Pattern)

Her entegratörün kendi API'si/SOAP-REST yapısı farklı olacağından, modül kodu hiçbir zaman doğrudan bir entegratöre bağımlı olmamalı:

```csharp
public interface IEInvoiceProvider
{
    string ProviderKey { get; }              // "foriba", "uyumsoft", "logo" vb.
    Task<EInvoiceResult> SendInvoiceAsync(EInvoiceRequest request, TenantIntegrationCredentials credentials, CancellationToken ct);
    Task<EInvoiceStatus> GetStatusAsync(string invoiceUuid, TenantIntegrationCredentials credentials, CancellationToken ct);
}

public class ForibaEInvoiceProvider : IEInvoiceProvider
{
    public string ProviderKey => "foriba";
    // Foriba'ya özel SOAP/REST çağrıları burada
}

public class EInvoiceProviderFactory
{
    private readonly IEnumerable<IEInvoiceProvider> _providers;

    public IEInvoiceProvider Resolve(string providerKey) =>
        _providers.SingleOrDefault(p => p.ProviderKey == providerKey)
        ?? throw new NotSupportedException($"Entegratör desteklenmiyor: {providerKey}");
}
```

Billing modülü sadece `IEInvoiceProvider` ile konuşur; hangi entegratörün kullanılacağını `EInvoiceProviderFactory` tenant'ın Master DB'deki tercihine göre çözer. Yeni bir entegratör eklemek yeni bir sınıf yazmak demektir, mevcut kodu değiştirmez.

### Tenant Kimlik Bilgilerinin Saklanması

Entegratör login bilgileri (kullanıcı adı/şifre veya API key) **çok hassas** veridir — mali mühür kadar kritik. Kurallar:

- Plaintext olarak asla veritabanında saklanmaz. Uygulama seviyesinde şifreleme (`AES-256`, anahtar Vault/Key Vault'ta) veya PostgreSQL `pgcrypto` extension'ı ile kolon bazlı şifreleme kullanılır.
- Bu tablo Master DB'de tutulur (App DB'de değil), çünkü entegrasyon tercihi de bir abonelik/tenant ayarıdır:

```sql
CREATE TABLE tenant_integration_credentials (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id UUID NOT NULL REFERENCES tenants(id),
    provider_key VARCHAR(50) NOT NULL,          -- 'foriba', 'uyumsoft' vb.
    encrypted_username BYTEA NOT NULL,
    encrypted_password BYTEA NOT NULL,
    encrypted_api_key BYTEA NULL,
    is_active BOOLEAN NOT NULL DEFAULT true,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    UNIQUE (tenant_id, provider_key)
);
```

```csharp
public class CredentialEncryptionService
{
    private readonly byte[] _masterKey; // Key Vault'tan çekilir, koda/appsettings'e yazılmaz

    public byte[] Encrypt(string plainText) { /* AES-GCM ile şifrele */ }
    public string Decrypt(byte[] cipherText) { /* çöz */ }
}
```

- Decrypt işlemi **sadece entegratöre istek atılacağı an, memory'de geçici olarak** yapılmalı; decrypt edilmiş değer loglanmamalı (Bölüm 15'teki tenant-aware logging'de credential alanları maskelenmiş olmalı).
- Kimlik bilgisi güncelleme/silme işlemleri audit trail'e (Bölüm 30) mutlaka yazılmalı — "kim ne zaman entegratör bilgisini değiştirdi" izlenebilir olmalı.

### Hata Toleransı

Entegratör firmalarının kendi API'leri zaman zaman kesintiye uğrayabilir (dış sistem). Fatura kesme işlemi senkron API çağrısına bağımlı kalmamalı:

- Fatura kesme talebi önce kendi sisteminizde `Pending` durumunda kaydedilir (outbox'a event yazılır — Bölüm 23).
- Ayrı bir worker entegratöre gönderir, sonucu (`Sent` / `Failed` / `Retry`) günceller.
- Entegratör tarafı 3-5 kez retry sonrası kalıcı hata veriyorsa tenant'a bildirim (Bölüm 35 - Webhook veya uygulama içi uyarı) gönderilir.

---

## 25. Tenant Bazlı Sequence / Numaralandırma Yönetimi

Fatura no, sipariş no, irsaliye no gibi alanlarda her tenant'ın **kendi bağımsız ve boşluksuz** sırası olmalı. PostgreSQL'in global `SERIAL`/`IDENTITY` kolonu bunun için uygun değildir (tüm tenant'lar aynı sırayı paylaşır, mali mevzuatta "her tenant kendi seri numarasında 1'den başlar ve boşluksuz ilerler" zorunluluğu genelde vardır).

```sql
CREATE TABLE billing.tenant_sequences (
    tenant_id UUID NOT NULL,
    sequence_key VARCHAR(50) NOT NULL,   -- 'invoice', 'order', 'waybill' vb.
    current_value BIGINT NOT NULL DEFAULT 0,
    PRIMARY KEY (tenant_id, sequence_key)
);
```

```csharp
public async Task<long> GetNextNumberAsync(Guid tenantId, string sequenceKey)
{
    // SELECT ... FOR UPDATE ile satır kilidi alınır, concurrency altında çakışma önlenir
    var sql = @"
        UPDATE billing.tenant_sequences
        SET current_value = current_value + 1
        WHERE tenant_id = @tenantId AND sequence_key = @sequenceKey
        RETURNING current_value;";

    return await _connection.ExecuteScalarAsync<long>(sql, new { tenantId, sequenceKey });
}
```

`FOR UPDATE`/atomik `UPDATE ... RETURNING` kullanmadan "SELECT max + 1" mantığıyla numara üretmek, eşzamanlı iki isteğin aynı numarayı almasına (mükerrer fatura no) yol açar — bu ERP'lerde en sık rastlanan bug'lardan biridir.

---

## 26. Idempotency Key Yönetimi

Özellikle fatura kesme, ödeme, entegratöre gönderim gibi **tekrarlanması sakıncalı** işlemlerde, client'ın (ağ hatası nedeniyle) aynı isteği iki kez göndermesi ihtimaline karşı koruma gerekir.

```csharp
// Client, her "riskli" isteğe kendi ürettiği bir Idempotency-Key header'ı ekler
[HttpPost("invoices")]
public async Task<IActionResult> CreateInvoice(
    [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
    [FromBody] CreateInvoiceRequest request)
{
    var existing = await _idempotencyStore.GetAsync(tenantId, idempotencyKey);
    if (existing is not null)
        return Ok(existing.CachedResponse); // aynı istek daha önce işlendi, aynı sonucu dön

    var result = await _mediator.Send(new CreateInvoiceCommand(request));
    await _idempotencyStore.SaveAsync(tenantId, idempotencyKey, result);
    return Ok(result);
}
```

Idempotency kayıtları da tenant-scoped tutulmalı (`tenant_id + idempotency_key` composite unique key) ve belirli bir süre sonra (örn. 24-48 saat) temizlenmeli.

---

## 27. Saga / Uzun Süren İş Akışları (Compensation)

Sipariş → stok rezervasyonu → ödeme → fatura kesme gibi çok adımlı ve modüller arası akışlarda, bir adım başarısız olduğunda önceki adımların **geri alınması** gerekir. Distributed transaction (2PC) kullanılmaz; bunun yerine her adım için bir "telafi edici" (compensating) işlem tanımlanır.

```csharp
public class OrderFulfillmentSaga :
    INotificationHandler<OrderCreatedEvent>,
    INotificationHandler<StockReservationFailedEvent>,
    INotificationHandler<PaymentFailedEvent>
{
    // OrderCreatedEvent -> stok rezervasyonu komutu gönderilir
    // StockReservationFailedEvent -> siparişi "İptal" durumuna çek (compensation)
    // PaymentFailedEvent -> rezerve edilen stoğu geri bırak (compensation)
}
```

Saga durumu (hangi adımda olduğu) kalıcı olarak saklanmalı (`saga_state` tablosu), çünkü worker restart olsa bile yarım kalan akışların devam ettirilebilmesi/telafi edilebilmesi gerekir. Bölüm 23'teki outbox altyapısı saga adımları arasındaki event akışı için doğal bir temel oluşturur.

---

## 28. Custom Fields / Dinamik Alanlar

Her tenant'ın kendi iş sürecine göre standart entity'lere (Ürün, Müşteri, Sipariş) ek alan tanımlayabilmesi ERP'lerde neredeyse her zaman istenir. İki yaygın yaklaşım:

**JSONB Kolon (önerilen, basit):**

```sql
ALTER TABLE inventory.products ADD COLUMN custom_fields JSONB NOT NULL DEFAULT '{}';
CREATE INDEX ix_products_custom_fields ON inventory.products USING GIN (custom_fields);
```

```csharp
public class Product
{
    // ... standart alanlar
    public Dictionary<string, object> CustomFields { get; set; } = new();
}
```

Tenant'ın hangi custom field'ları tanımladığı ayrı bir metadata tablosunda (`custom_field_definitions`: tenant_id, entity_type, field_key, field_type, is_required) tutulur; UI bu metadata'ya göre dinamik form üretir. Validasyon (zorunlu alan, tip kontrolü) uygulama katmanında bu metadata'ya göre yapılır.

**EAV Pattern:** Çok daha esnek ama sorgu performansı ve karmaşıklık maliyeti yüksektir — binlerce tenant ölçeğinde genellikle JSONB yeterli olur, EAV'a ancak alan sayısı/arama ihtiyacı çok büyürse geçilmeli.

---

## 29. Rapor & Şablon Motoru

Fatura, teklif, irsaliye gibi belgelerin tenant bazlı özelleştirilebilir (logo, renk, alan sırası) şablonlarla üretilmesi gerekir.

- Şablonlar bir template engine ile (örn. **QuestPDF**, **Scriban**, veya HTML→PDF için **Playwright/PuppeteerSharp**) tanımlanır.
- Her tenant'ın aktif şablonu Master DB'de veya App DB'nin ilgili şemasında saklanır; varsayılan sistem şablonu + tenant override mantığı kurulur (tenant özelleştirmesi yoksa default kullanılır).
- Üretilen PDF'ler **lokal diske değil** object storage'a yazılır (Bölüm 8'deki kural burada da geçerli).

---

## 30. Workflow / Onay Mekanizması

Satın alma onayı, harcama onayı gibi çok adımlı yetkilendirme süreçleri için genel amaçlı bir "approval engine" düşünülmeli — her modülde ayrı ayrı onay mantığı yazmak yerine ortak bir `ApprovalWorkflow` building block'u:

```csharp
public class ApprovalRequest
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string EntityType { get; set; }   // "PurchaseOrder", "ExpenseReport" vb.
    public Guid EntityId { get; set; }
    public List<ApprovalStep> Steps { get; set; } // sıralı onay adımları (rol bazlı)
    public ApprovalStatus Status { get; set; }
}
```

Onay tamamlandığında/reddedildiğinde outbox üzerinden (Bölüm 23) ilgili modüle event gönderilir (örn. `PurchaseOrderApprovedEvent` → Inventory modülü siparişi işleme alır).

---

## 31. API Versiyonlama

Mobil uygulama veya 3. parti entegrasyonlar (muhasebe yazılımları, e-ticaret entegrasyonları vb.) büyüdükçe API'de breaking change yapmak zorlaşır. Baştan bir strateji belirleyin:

- URL bazlı versiyonlama (`/api/v1/products`, `/api/v2/products`) — en açık ve önerilen yöntem.
- Eski versiyonlar için bir "sunset" (kullanımdan kaldırma) tarihi ve tenant'lara bildirim süreci tanımlanmalı.

---

## 32. Health Check & Readiness/Liveness

Faz 2'de Kubernetes'e geçişte zorunlu; Faz 1'de de erken kurulması operasyonel görünürlük sağlar:

```csharp
builder.Services.AddHealthChecks()
    .AddNpgSql(masterDbConnectionString, name: "master-db")
    .AddNpgSql(appDbConnectionString, name: "app-db")
    .AddRedis(redisConnectionString, name: "redis");

app.MapHealthChecks("/health/live");   // process ayakta mı
app.MapHealthChecks("/health/ready");  // bağımlılıklara (DB, Redis) erişim var mı
```

---

## 33. CI/CD Pipeline & Migration Otomasyonu

Bölüm 11'deki çok adımlı migration'ların (nullable ekle → backfill → NOT NULL → index/RLS) elle değil, pipeline içinde sıralı ve onaylı adımlarla uygulanması gerekir:

- Her modülün migration'ı ayrı bir pipeline adımı olarak çalıştırılmalı (`dotnet ef database update --context InventoryDbContext`).
- Migration'lar **her zaman geriye dönük uyumlu** olacak şekilde yazılmalı (deploy sırası: önce migration, sonra yeni kod — mevcut çalışan eski kod, henüz uygulanmamış şema değişikliğiyle çakışmamalı).
- Production migration'ları için manuel onay adımı (approval gate) eklenmesi, büyük tablolarda kilitlenme riskini insan gözünden geçirir.

---

## 34. Audit Trail

Mali kayıtlar için genelde yasal zorunluluk olan "kim, ne zaman, neyi, nasıl değiştirdi" izlenebilirliği, EF Core `SaveChanges` interceptor'ı ile merkezi olarak çözülür:

```csharp
public override async Task<int> SaveChangesAsync(CancellationToken ct)
{
    var entries = ChangeTracker.Entries()
        .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);

    foreach (var entry in entries)
    {
        AuditLogs.Add(new AuditLog
        {
            TenantId = _tenantContext.TenantId!.Value,
            EntityName = entry.Entity.GetType().Name,
            EntityId = entry.Property("Id").CurrentValue!.ToString()!,
            Action = entry.State.ToString(),
            ChangedBy = _currentUser.UserId,
            ChangedAt = DateTime.UtcNow,
            OldValues = entry.State == EntityState.Modified ? Serialize(entry.OriginalValues) : null,
            NewValues = Serialize(entry.CurrentValues)
        });
    }
    return await base.SaveChangesAsync(ct);
}
```

Audit log tablosu da tenant-scoped ve RLS'e tabidir; ayrıca hacmi hızla büyüyeceğinden zamanla partitioning (`tenant_id` + aylık partition) düşünülmelidir.

---

## 35. Webhook Altyapısı

Tenant'ların kendi sistemlerine (örn. "sipariş oluştu", "fatura kesildi") bildirim gönderebilmesi için Bölüm 23'teki outbox altyapısı doğal bir temel oluşturur — aynı event akışı, bir handler ile tenant'ın kayıtlı webhook URL'sine HTTP POST olarak da iletilebilir:

```csharp
public class WebhookDispatchHandler : INotificationHandler<OrderCreatedEvent>
{
    public async Task Handle(OrderCreatedEvent evt, CancellationToken ct)
    {
        var webhookSubscriptions = await _webhookRepo.GetActiveAsync(evt.TenantId, "order.created");
        foreach (var sub in webhookSubscriptions)
        {
            // HMAC imzası ile birlikte gönder, tenant kendi tarafında doğrulayabilsin
            await _httpClient.PostAsJsonAsync(sub.TargetUrl, evt, ct);
        }
    }
}
```

- Başarısız teslimler için retry + exponential backoff, belirli sayıda başarısızlıktan sonra webhook'u otomatik pasifleştirme.
- Her webhook isteğine HMAC-SHA256 imza eklenmeli ki tenant, isteğin gerçekten sizden geldiğini doğrulayabilsin.

---

## 36. Öncelik Sırası — Nereden Başlamalı

Vibe coding sürecinde her şeyi aynı anda yazmaya çalışmak yerine önerilen sıra:

1. BuildingBlocks (ITenantContext, RLS Interceptor, Query Filter altyapısı) — **Bölüm 9 & 10 önce bitmeli.**
2. TenantManagement modülü + Tenant Resolution middleware (Bölüm 12).
3. İlk iş modülü (örn. Inventory) uçtan uca — RLS testi dahil (Bölüm 21).
4. Observability (Bölüm 15) — ikinci modülden önce, çünkü hata ayıklamayı kolaylaştırır.
5. Provisioning akışı, background jobs, cache, geri kalan modüller.

Bu sıralamanın amacı: tenant izolasyonu ile ilgili temel altyapı hatalarının, 10 modül yazıldıktan sonra değil, ilk modülde yakalanmasını sağlamak.