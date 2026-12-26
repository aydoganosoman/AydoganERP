using BuildingBlocks.Infrastructure.Data;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Data;

internal static class IdentityDatabaseComments
{
    public static void ApplyIdentityDatabaseComments(this ModelBuilder modelBuilder)
    {
        modelBuilder.CommentTable<User>(
            "Platformdaki tüm kullanıcı hesapları (e-posta, parola özeti ve süper yönetici bayrağı)."
        );
        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(e => e.Email).HasComment("Kullanıcının benzersiz giriş e-posta adresi.");
            entity.Property(e => e.PasswordHash).HasComment("Güvenli algoritma ile özetlenmiş (hash) parola değeri.");
            entity.Property(e => e.IsGlobalSuperAdmin).HasComment("Tüm kiracılara erişebilen platform süper yöneticisi olup olmadığı.");
        });

        modelBuilder.CommentTable<TenantUser>(
            "Kullanıcıların kiracılara üyelik ilişkisi ve üyelik durumu (çoktan çoğa bağlantı tablosu)."
        );
        modelBuilder.Entity<TenantUser>(entity =>
        {
            entity.Property(e => e.UserId).HasComment("Üye kullanıcı kimliği (master.users.Id).");
            entity.Property(e => e.Status).HasComment("Kiracı üyelik durumu (örn. Active, Suspended, Invited).");
        });

        modelBuilder.CommentTable<Role>(
            "Kiracı bazında tanımlanan RBAC yetki rolleri (örn. Yönetici, Muhasebe, Depo Sorumlusu)."
        );
        modelBuilder.Entity<Role>(entity =>
        {
            entity.Property(e => e.Name).HasComment("Rolün kiracı içindeki benzersiz adı.");
        });

        modelBuilder.CommentTable<Invitation>(
            "Kiracıya yeni kullanıcı davet etme kayıtları; tek kullanımlık belirteç özeti ve atanacak rol/şirket listesini tutar."
        );
        modelBuilder.Entity<Invitation>(entity =>
        {
            entity.Property(e => e.Email).HasComment("Davet gönderilen kişinin e-posta adresi.");
            entity.Property(e => e.TokenHash).HasComment("Davet bağlantısındaki tek kullanımlık anahtarın SHA-256 özeti.");
            entity.Property(e => e.InvitedByUserId).HasComment("Daveti oluşturan kullanıcı kimliği (master.users.Id).");
            entity.Property(e => e.ExpiresAt).HasComment("Davetin son geçerlilik zamanı (UTC).");
            entity.Property(e => e.AcceptedAt).HasComment("Davetin kabul edilip üyeliğe dönüştüğü zaman (UTC).");
            entity.Property(e => e.RevokedAt).HasComment("Davetin yönetici tarafından iptal edildiği zaman (UTC).");
        });

        modelBuilder.CommentTable<Permission>(
            "Sistem genelinde sabit olarak tohumlanan (seed) atomik yetki kodları kataloğu."
        );
        modelBuilder.Entity<Permission>(entity =>
        {
            entity.Property(e => e.Code).HasComment("Yetkinin benzersiz kodu (örn. finance.invoices.read, inventory.warehouses.manage).");
            entity.Property(e => e.Description).HasComment("Yetkinin ne işe yaradığını açıklayan metin.");
        });

        modelBuilder.CommentTable<RolePermission>(
            "Rollere atanmış yetki kodları eşleştirme tablosu (çoktan çoğa)."
        );
        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.Property(e => e.RoleId).HasComment("Rol kimliği (master.roles.Id).");
            entity.Property(e => e.PermissionCode).HasComment("Atanan yetki kodu (master.permissions.Code).");
        });

        modelBuilder.CommentTable<UserRole>(
            "Kullanıcılara kiracı veya belirli şirket kapsamında atanan roller."
        );
        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.Property(e => e.UserId).HasComment("Kullanıcı kimliği (master.users.Id).");
            entity.Property(e => e.RoleId).HasComment("Atanan rol kimliği (master.roles.Id).");
            entity.Property(e => e.CompanyId).HasComment("Rolün geçerli olduğu şirket kimliği (master.companies.Id); NULL ise tüm kiracı genelinde geçerlidir.");
        });

        modelBuilder.CommentTable<UserPreference>(
            "Kullanıcının kiracı veya şirket bazında saklanan arayüz ve tablo tercihleri (örn. sütun görünümü, filtreler)."
        );
        modelBuilder.Entity<UserPreference>(entity =>
        {
            entity.Property(e => e.UserId).HasComment("Tercih sahibi kullanıcı kimliği (master.users.Id).");
            entity.Property(e => e.CompanyId).HasComment("Şirkete özel tercih ise şirket kimliği; NULL ise kiracı genelinde geçerlidir.");
            entity.Property(e => e.Key).HasComment("Tercih anahtar adı (örn. table.invoices.columns).");
            entity.Property(e => e.Value).HasComment("Tercih verisi (JSONB).");
        });
    }
}
