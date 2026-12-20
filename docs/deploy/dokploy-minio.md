# Dokploy: MinIO kurulumu

MinIO, Dokploy'da **Compose** servisi olarak çalışır. WebAPI ona `dokploy-network` üzerinden bağlanır. Bucket (`aydogan-erp`) varsayılan olarak **private** tutulur; tüm dosyalar WebAPI üzerinden JWT + tenant/şirket yetki doğrulamasıyla stream edilir.

## Compose dosyası

```yaml
services:
  minio:
    image: minio/minio:latest
    hostname: minio
    restart: unless-stopped
    command: server /data --console-address ":9001"
    networks:
      - dokploy-network
    environment:
      - MINIO_ROOT_USER=${MINIO_ROOT_USER}
      - MINIO_ROOT_PASSWORD=${MINIO_ROOT_PASSWORD}
    volumes:
      - minio-data:/data
    expose:
      - 9000
      - 9001
networks:
  dokploy-network:
    name: dokploy-network
    external: true
volumes:
  minio-data: {}
```

> MinIO Console (port `9001`) yalnızca yönetim/inceleme içindir; dışa açılacaksa güçlü bir parola kullanın. Uygulama (WebUI) MinIO'ya doğrudan bağlanmaz, sadece WebAPI `minio:9000` üzerinden erişir.

## WebAPI ortam değişkenleri

```
Minio__Endpoint=minio:9000
Minio__AccessKey=<MINIO_ROOT_USER veya özel access key>
Minio__SecretKey=<MINIO_ROOT_PASSWORD veya özel secret key>
Minio__UseSSL=false
Minio__BucketName=aydogan-erp
Minio__MaxFileSizeBytes=20971520
```

## Klasör (Prefix) yapısı

WebAPI açılışta `aydogan-erp` bucket'ını yoksa otomatik oluşturur. Yeni tenant veya şirket açıldığında (`TenantCreatedIntegrationEvent` / `CompanyCreatedIntegrationEvent`) aşağıdaki klasör yapısı otomatik hazırlanır:

```text
aydogan-erp/
└── tenants/
    └── {tenantId}/
        ├── companies/
        │   └── {companyId}/
        │       ├── products/{productId}/{fileId}.{ext}
        │       ├── branding/logo/{fileId}.{ext}
        │       ├── customers/{customerId}/{fileId}.{ext}
        │       ├── finance/{year}/{month}/{fileId}.{ext}
        │       └── einvoice/{year}/{month}/{fileId}.{ext}
        └── users/{userId}/{fileId}.{ext}
```

## Geçici başlangıç backfill'ini kaldırma

Mevcut tenant ve şirketlerin klasörlerini oluşturmak için `Program.cs` açılışında çalışan `MinioExistingTenantBackfill` servisi eklidir.

1. Production ortamına ilk deploy yapılıp WebAPI açıldığında loglarda şu satırı doğrulayın:
   `MinIO startup backfill ensured folder structure for <N> existing companies.`
2. Tüm ortamlar (dev + prod) backfill edildikten sonra şu 3 satırı güvenle kaldırabilirsiniz:
   - `src/Modules/TenantManagement/TenantManagement.Infrastructure/Services/MinioExistingTenantBackfill.cs` dosyasını silin.
   - `src/WebApi/AydoganERP.WebAPI/Program.cs` içindeki `AddScoped<MinioExistingTenantBackfill>()` kaydını ve `MinioExistingTenantBackfill.RunAsync()` bloğunu kaldırın.
