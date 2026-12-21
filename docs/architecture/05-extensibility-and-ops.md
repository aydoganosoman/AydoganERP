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

