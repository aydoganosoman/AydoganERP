# AydoganERP Architecture

Bu doküman, AydoganERP projesinin temel mimari kararlarını ve veri yapılarını içerir.

## Kullanıcı ve Multi-Tenant (Çoklu Kiracı) Yönetimi

Sistem, bir kullanıcının birden fazla firmada (tenant) farklı yetkilerle yer alabileceği (Multi-Tenant) ve rol bazlı erişim kontrolünün (RBAC) sağlandığı bir yapıda tasarlanmıştır.

### Temel Gereksinimler
1. **Hiyerarşik Yapı:**
   - **SuperAdmin:** Tüm sistemi ve tüm tenant'ları yönetebilir.
   - **TenantAdmin:** Sadece kendi tenant'ı (firması) üzerindeki yetkilere sahiptir.
   - **User:** TenantAdmin tarafından davet edilen/yönetilen standart kullanıcılardır.
2. **Çapraz Firma (Cross-Tenant) Kullanımı:** Bir kullanıcı (örneğin `ahmet@mail.com`), A firmasında "TenantAdmin" iken, B firmasında sadece "User" (örneğin muhasebeci) olabilir.
3. **Dinamik Rol ve İzinler (RBAC):** Yetkiler statik olmamalı, "Roller" ve bu rollere atanan "İzinler" (Permissions) üzerinden yürümelidir.

---

### Veritabanı Şeması Yaklaşımı (Entity-Relationship)

Bu yapıyı kurmak için veri tabanında aşağıdaki gibi bir modelleme yapılmalıdır:

```mermaid
erDiagram
    USERS ||--o{ TENANT_USERS : "has memberships"
    TENANTS ||--o{ TENANT_USERS : "has members"
    USERS ||--o{ USER_ROLES : "assigned"
    TENANTS ||--o{ USER_ROLES : "context for role"
    ROLES ||--o{ USER_ROLES : "has"
    ROLES ||--o{ ROLE_PERMISSIONS : "contains"
    PERMISSIONS ||--o{ ROLE_PERMISSIONS : "assigned to"

    USERS {
        uuid Id PK
        string Email
        string PasswordHash
        bool IsGlobalSuperAdmin "SuperAdmin bayrağı (opsiyonel)"
    }

    TENANTS {
        uuid Id PK
        string Name
        string TaxNumber
    }

    TENANT_USERS {
        uuid TenantId FK
        uuid UserId FK
        string Status "Active, Invited, Suspended vs."
    }

    ROLES {
        uuid Id PK
        string Name "Örn: TenantAdmin, Manager, Viewer"
        uuid TenantId FK "NULL ise sistem geneli varsayılan rol, dolu ise firmaya özel rol"
    }

    PERMISSIONS {
        string Code PK "Örn: invoice.create, user.invite, tenant.edit"
        string Description
    }

    ROLE_PERMISSIONS {
        uuid RoleId FK
        string PermissionCode FK
    }

    USER_ROLES {
        uuid UserId FK
        uuid RoleId FK
        uuid TenantId FK "Bu rol kullanıcının hangi firmadaki rolü?"
    }
```

### Tasarımın Detayları ve İşleyişi

1. **Merkezi Kullanıcı (Users) Tablosu:**
   - Sisteme kayıt olan herkes `Users` tablosunda tutulur. Kullanıcılar sisteme giriş (Login) yaptıklarında, hangi firmalara üye olduklarını `Tenant_Users` tablosundan çekeriz.
   - Eğer bir kişi sisteme SuperAdmin olacaksa, `Users` tablosunda `IsGlobalSuperAdmin` gibi bir bayrak (flag) tutulabilir veya TenantId'si `NULL` olan özel bir SuperAdmin rolü atanabilir.

2. **Kullanıcının Firmalara Bağlanması (Tenant_Users):**
   - Bir kullanıcıyı firmaya davet ettiğinizde, `Tenant_Users` tablosunda durumu `Invited` (Davet edildi) olarak bir kayıt oluşturulur. Kullanıcı daveti kabul ettiğinde `Active` olur.
   - Sisteme giriş yapan bir kullanıcı (örneğin 3 farklı firmada kaydı varsa), arayüzde bir "Firma Seçimi (Switch Tenant)" ekranı görür. Hangi firmayı seçerse, o anki oturumu (Context) o firmanın ID'si ile devam eder.

3. **Firma Bazlı Rol Ataması (User_Roles):**
   - Kritik nokta burasıdır: Bir kullanıcıya rol atarken, bu rolün **hangi firma için** geçerli olduğunu belirtmeliyiz.
   - Örneğin; Ahmet kullanıcısına `RoleId = [TenantAdmin Rolünün ID'si]` atamasını yaparken, `TenantId = [A Firmasının ID'si]` olarak `User_Roles` tablosuna kaydederiz.
   - Ahmet, B firması için sisteme girdiğinde sistem `User_Roles` tablosuna bakar: *"Ahmet'in B firması için rolü ne?"* Cevap: *"Sadece Fatura Görüntüleyici"*.

4. **İzin Kontrolü (Role_Permissions):**
   - Kod tarafında (Backend'de) yetki kontrolü yaparken (Örn: Fatura kesme API isteği geldiğinde);
     1. İstek yapan kullanıcının kim olduğu (UserId) bulunur.
     2. İşlem yapılmak istenen firmanın ne olduğu (TenantId) bulunur.
     3. Kullanıcının o firmadaki rolü çekilir.
     4. O rolün "fatura kesme" (örn: `invoice.create`) izni olup olmadığı kontrol edilir.

5. **Firma Bazlı Özelleştirilebilir Roller (Custom Roles):**
   - `Roles` tablosundaki `TenantId` alanı `NULL` bırakılırsa, bunlar sistemin **sabit/varsayılan** rolleridir (Tüm firmaların kullanabileceği TenantAdmin, Standart User vb. roller).
   - **TenantAdmin Kendi Rollerini Oluşturabilir:** `Roles` tablosundaki `TenantId` kolonu tam olarak bu işe yarar. Bir TenantAdmin kendi firmasına özel yeni rol grupları tanımlayabilir.
     * *Örnek:* TenantAdmin "Muhasebe 1" adında yeni bir rol oluşturur ve buna sadece `fatura.olustur` ve `fatura.duzenle` izinlerini bağlar. Bu yeni rol veritabanına `TenantId = [Kendi Firmasının ID'si]` ile kaydedilir.
     * Ardından "Muhasebe 2" adında başka bir rol oluşturup buna da sadece `fatura.listele` ve `fatura.sil` izinlerini verebilir. 
     * Bu oluşturulan özel roller (Muhasebe 1 ve 2) sadece o firmaya ait olur, diğer firmaların sisteminde veya rol listesinde kesinlikle görünmez.