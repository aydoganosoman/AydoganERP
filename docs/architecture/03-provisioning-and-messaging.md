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

## 23. Integration Event Bus (Transactional Outbox + Inbox Pattern)

Modüller arası iletişimde iki farklı event türü ayrılır:

- **Domain Event (`IDomainEvent`):** Aynı modül içinde entity metodları tarafından `_domainEvents.Enqueue(...)` ile kuyruklanır (örn. `InvoiceIssued`, `InvoiceCancelled`, `DespatchIssued`).
- **Integration Event (`*.Contracts.Events`):** Modüller arası (farklı `DbContext` / farklı şema veya veritabanı) asenkron iletişim içindir. Senkron çağrı veya doğrudan `IPublishEndpoint.Publish(...)` kullanılmaz; tüm integration event'ler **Transactional Outbox** üzerinden RabbitMQ'ya (MassTransit 8.x) gider ve hedef modülde **Transactional Inbox** ile tüketilir.

### Uçtan Uca Mimari Şema

```mermaid
flowchart LR
    subgraph Producer["Producer Modül (Örn. Finance / TenantManagement)"]
        E["Entity / Service<br/>(Domain Event veya EnqueueOutboxMessage)"]
        DB1[("Modül DbContext<br/>Tek DB Transaction")]
        OB[("schema.outbox_messages<br/>(Id, EventType, Payload,<br/>LockedUntil, ProcessedOn, FailedOn)")]
        E --> DB1
        DB1 -->|"İş verisi + Outbox atomik commit"| OB
    end

    subgraph Worker["OutboxProcessor&lt;TContext&gt; (3 Fazlı Lease)"]
        P1["Faz 1: Kısa TX<br/>FOR UPDATE SKIP LOCKED<br/>LockedUntil = now + 2dk"]
        P2["Faz 2: TX Dışı Publish<br/>SendContext.MessageId = Outbox.Id"]
        P3["Faz 3: Kısa Update<br/>ProcessedOn / FailedOn / ReleaseLock"]
        P1 --> P2 --> P3
    end

    MQ(("RabbitMQ<br/>(MassTransit 8.x)"))

    subgraph Consumer["Consumer Modül (Örn. Inventory / Identity / Storage)"]
        C["IConsumer&lt;TEvent&gt;"]
        IX["TryExecuteInboxAsync<br/>(Tek DB Transaction + RLS)"]
        IB[("schema.inbox_messages<br/>PK: (MessageId, Consumer)")]
        BIZ[("Hedef İş Tabloları<br/>(Stok, Rol, vb.)")]
        C --> IX
        IX -->|"UniqueViolation (23505) → Skip"| IB
        IX -->|"Atomik commit"| BIZ
    end

    subgraph Ops["Bakım & Yönetim"]
        CL["OutboxCleanupService /<br/>InboxCleanupService<br/>(30 gün retention, batch 1000)"]
        DL["SuperAdmin UI & API<br/>/admin/outbox<br/>Summary / Dead-Letters / Requeue"]
    end

    OB --> P1
    P2 --> MQ
    P3 -.-> OB
    MQ --> C
    CL -.->|"ProcessedOn &lt; 30g siler<br/>(FailedOn korunur)"| OB
    CL -.->|"ProcessedOn &lt; 30g siler"| IB
    DL <-->|"İzleme & Requeue"| OB
```

### Tablo Şemaları

#### Outbox (`<schema>.outbox_messages`)
`BuildingBlocks.Infrastructure/Outbox/OutboxModelBuilderExtensions.cs` → `modelBuilder.ConfigureOutbox(schema)` ile oluşturulur:

| Sütun | Tip | Açıklama |
|---|---|---|
| `Id` | `uuid` (PK) | Aynı zamanda RabbitMQ'ya gönderilen deterministik `MessageId` |
| `EventType` | `varchar(500)` | Integration event'in `AssemblyQualifiedName` değeri |
| `Payload` | `jsonb` | Serialize edilmiş integration event içeriği |
| `OccurredOn` | `timestamptz` | Event'in üretildiği UTC zamanı |
| `LockedUntil` | `timestamptz` (nullable) | 2 dakikalık lease kilidi; worker crash olursa süre bitiminde başka instance devralır |
| `ProcessedOn` | `timestamptz` (nullable) | Broker kabul ettikten (publish confirm) sonra set edilir |
| `FailedOn` | `timestamptz` (nullable) | `MaxAttempts = 5` sonrası dead-letter işareti |
| `RetryCount` | `int` | Geçersiz/deserialize edilemeyen mesaj deneme sayacı |
| `Error` | `text` (nullable) | Son hata mesajı |

- **İndeksler:**
  - `OccurredOn` üzerinde partial index: `WHERE "ProcessedOn" IS NULL AND "FailedOn" IS NULL`
  - `ProcessedOn` üzerinde partial index: `WHERE "ProcessedOn" IS NOT NULL` (retention temizliği için)
- **RLS Notu:** `outbox_messages` ve `inbox_messages` tablolarında `TenantId`/RLS yoktur; `OutboxProcessor` tüm kiracıların bekleyen mesajlarını tek havuzdan yayınlar, tenant/company bağlamı event payload'ı içinde taşınır ve consumer girişinde `ITenantContext` ile geri yüklenir.

#### Inbox (`<schema>.inbox_messages`)
`BuildingBlocks.Infrastructure/Inbox/InboxModelBuilderExtensions.cs` → `modelBuilder.ConfigureInbox(schema)` ile oluşturulur:

| Sütun | Tip | Açıklama |
|---|---|---|
| `MessageId` | `uuid` (PK) | MassTransit `ConsumeContext.MessageId` (= kaynak `OutboxMessage.Id`) |
| `Consumer` | `varchar(250)` (PK) | Consumer sınıf adı (`nameof(...)`); aynı event'i birden fazla consumer bağımsız tüketebilir |
| `ProcessedOn` | `timestamptz` | İşlenme UTC zamanı (indeksli — retention temizliği için) |

### Aktif Modül Dağılımı

| Veritabanı | Şema / Tablo | Sahip DbContext | Kapsam |
|---|---|---|---|
| `MasterDb` | `master.outbox_messages` | `MasterDbContext` (`IDefaultOutboxDbContext`) | `TenantCreated`, `CompanyCreated`, `FileDeletionRequested` |
| `MasterDb` | `master.inbox_messages` | `MasterDbContext` (`IDefaultInboxDbContext`), `IdentityDbContext` (`excludeFromMigrations: true`) | `TenantCreatedConsumer`, `TenantStorageProvisioningConsumer`, `CompanyStorageProvisioningConsumer`, `FileDeletionConsumer` |
| `AppDb` | `finance.outbox_messages` | `FinanceDbContext` | `InvoiceIssued`, `InvoiceCancelled`, `DespatchIssued` |
| `AppDb` | `inventory.inbox_messages` | `InventoryDbContext` | `StockDocumentConsumer` |

### Bağlayıcı Mimari Kurallar (Zorunlu)

1. **Direct Publish Yasağı:** Üretim kodunda `OutboxProcessor<TContext>` dışında hiçbir servis, handler veya endpoint doğrudan `IPublishEndpoint.Publish(...)` çağıramaz. Tüm integration event'ler (MinIO dosya silme dahil) iş verisiyle aynı DB transaction'ında `OutboxMessages`'a yazılır.
2. **Deterministik `MessageId`:** `OutboxProcessor` publish ederken her zaman `sendContext.MessageId = message.Id` set eder. Bu sayede outbox retry veya lease devralma durumlarında aynı mesaj aynı kimlikle gider ve Inbox tarafından tekilleştirilir.
3. **Kısa DB Transaction (3 Fazlı Lease):** RabbitMQ network I/O'su hiçbir zaman açık PostgreSQL transaction'ı içinde yapılmaz. `OutboxProcessor` batch'i `FOR UPDATE SKIP LOCKED` + `LockedUntil` (2 dk) ile kısa transaction'da claim eder, transaction'ı kapatır, publish eder ve sonucu ayrı kısa update ile yazar.
4. **Consumer Atomik Inbox Zorunluluğu:** Her MassTransit `IConsumer<T>` iş mantığını `db.TryExecuteInboxAsync(context.MessageId, nameof(Consumer), ...)` içinde çalıştırır. RLS kullanan modüllerde `tenant.SetTenant(...)` / `tenant.SetCompany(...)` çağrısı `TryExecuteInboxAsync`'den **önce** yapılır. `TenantTransactionBehaviour` aktif bir transaction varsa yeniden açmaz; böylece iş verisi + `inbox_messages` kaydı tek transaction'da commit edilir.
5. **Aynı Şemayı Paylaşan DbContext'ler:** İki `DbContext` aynı şemayı paylaşıyorsa (örn. `MasterDbContext` ve `IdentityDbContext` → `master`), tabloyu yalnızca sahip context migrate eder; diğeri `ConfigureInbox(schema, excludeFromMigrations: true)` kullanır.
6. **Tek Satırlık DI Kaydı:** Yeni bir modüle Outbox veya Inbox eklendiğinde `Program.cs`'de hosted service'ler tek tek değil, mutlaka `AddModuleOutbox<TContext>("kaynak_adi")` (publisher + cleanup + dead-letter admin kaynağı) ve `AddModuleInbox<TContext>()` (cleanup) extension'larıyla kaydedilir.
7. **Retention ve Dead-Letter Koruması:** `MessagingRetention` (`appsettings.json`, varsayılan 30 gün) yalnızca `ProcessedOn IS NOT NULL` kayıtları 1000'lik batch'lerle temizler. Bekleyen (`ProcessedOn IS NULL`) ve dead-letter (`FailedOn IS NOT NULL`) kayıtları **asla** otomatik silinmez; yalnızca `GlobalSuperAdmin` yetkisiyle `/admin/outbox` ekranından (`/api/admin/outbox/*`) izlenir ve yeniden kuyruğa alınır (`Requeue`).

---

