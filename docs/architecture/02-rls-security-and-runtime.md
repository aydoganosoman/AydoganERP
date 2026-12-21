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

