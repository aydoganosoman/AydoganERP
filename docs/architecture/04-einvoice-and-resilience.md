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

