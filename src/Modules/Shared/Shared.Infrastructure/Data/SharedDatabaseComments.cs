using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Entities;

namespace Shared.Infrastructure.Data;

internal static class SharedDatabaseComments
{
    public static void ApplySharedDatabaseComments(this ModelBuilder modelBuilder)
    {
        modelBuilder.CommentTable<Category>(
            "Cari, ürün ve belgelerde ortak kullanılan hiyerarşik kategori ağacı."
        );
        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(e => e.Name).HasComment("Kategori adı.");
            entity.Property(e => e.Description).HasComment("Kategori açıklaması.");
            entity.Property(e => e.GroupId).HasComment("Bağlı olduğu üst grup kimliği (shared.groups.Id); NULL ise tüm alanlarda önerilir.");
            entity.Property(e => e.ParentId).HasComment("Hiyerarşideki üst kategori kimliği (shared.categories.Id); NULL ise kök kategoridir.");
            entity.Property(e => e.IsActive).HasComment("Kategorinin yeni kayıtlarda seçilebilir olup olmadığı.");
        });

        modelBuilder.CommentTable<Group>(
            "Kategorileri modül kullanım alanına göre gruplayan üst sınıflandırma tanımları."
        );
        modelBuilder.Entity<Group>(entity =>
        {
            entity.Property(e => e.Name).HasComment("Kategori grubu adı.");
            entity.Property(e => e.Description).HasComment("Grup açıklaması.");
            entity.Property(e => e.UsageArea).HasComment("Bit maskesi olarak kullanım alanı (0: Hiçbiri / None, 1: Cari / Customer, 2: Stok / Stock, 4: Belge / Document; toplamlar birleşimi ifade eder).");
            entity.Property(e => e.IsActive).HasComment("Grubun aktif olup olmadığı.");
        });

        modelBuilder.CommentTable<Folder>(
            "Fatura, irsaliye ve ticari fişlerin arşivlenmesi/gruplanması için hiyerarşik klasör yapısı."
        );
        modelBuilder.Entity<Folder>(entity =>
        {
            entity.Property(e => e.Name).HasComment("Klasör adı.");
            entity.Property(e => e.ParentId).HasComment("Üst klasör kimliği (shared.folders.Id); NULL ise kök klasördür.");
            entity.Property(e => e.IsActive).HasComment("Klasörün aktif olup olmadığı.");
        });

        modelBuilder.CommentTable<TagGroup>(
            "Etiketlerin (Tag) ait olduğu grup ve kullanım alanı tanımları."
        );
        modelBuilder.Entity<TagGroup>(entity =>
        {
            entity.Property(e => e.Name).HasComment("Etiket grubu adı.");
            entity.Property(e => e.UsageArea).HasComment("Bit maskesi olarak kullanım alanı (0: Hiçbiri / None, 1: Cari / Customer, 2: Stok / Stock, 4: Belge / Document; toplamlar birleşimi ifade eder).");
            entity.Property(e => e.IsActive).HasComment("Etiket grubunun aktif olup olmadığı.");
        });

        modelBuilder.CommentTable<Tag>(
            "Belge ve finansal hareketlere çoklu olarak atanabilen renkli etiket tanımları."
        );
        modelBuilder.Entity<Tag>(entity =>
        {
            entity.Property(e => e.TagGroupId).HasComment("Bağlı olduğu etiket grubu kimliği (shared.tag_groups.Id).");
            entity.Property(e => e.Name).HasComment("Etiket adı.");
            entity.Property(e => e.Color).HasComment("Arayüz gösterim rengi (Hex kodu; örn. #FF5733).");
        });
    }
}
