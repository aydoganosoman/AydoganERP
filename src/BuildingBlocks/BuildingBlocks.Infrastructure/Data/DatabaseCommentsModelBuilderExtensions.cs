using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Infrastructure.Data;

public static class DatabaseCommentsModelBuilderExtensions
{
    public static void CommentTable<TEntity>(this ModelBuilder modelBuilder, string comment)
        where TEntity : class => modelBuilder.Entity<TEntity>().Metadata.SetComment(comment);

    public static void ApplyCommonColumnComments(this ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.IsTableExcludedFromMigrations() || entityType.IsMappedToJson())
            {
                continue;
            }

            foreach (var property in entityType.GetProperties())
            {
                if (entityType.IsOwned() && property.IsPrimaryKey())
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(property.GetComment()))
                {
                    continue;
                }

                var comment = property.Name switch
                {
                    "Id" => "Kaydın benzersiz kimliği (UUID).",
                    "TenantId" => "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                    "CompanyId" => "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                    "BranchId" => "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.",
                    "TargetBranchId" => "Şubeler arası transfer işlemlerinde hedef şube kimliği.",
                    "Created" => "Kaydın oluşturulma zamanı (UTC).",
                    "CreatedBy" => "Kaydı oluşturan kullanıcı kimliği veya e-posta bilgisi.",
                    "LastModified" => "Kaydın son güncellenme zamanı (UTC).",
                    "LastModifiedBy" => "Kaydı son güncelleyen kullanıcı kimliği veya e-posta bilgisi.",
                    "CreatedAt" => "Kaydın oluşturulma zamanı (UTC).",
                    "CreatedAtUtc" => "Kaydın oluşturulma zamanı (UTC).",
                    "UpdatedAt" => "Kaydın son güncellenme zamanı (UTC).",
                    "UpdatedAtUtc" => "Kaydın son güncellenme zamanı (UTC).",
                    _ => null
                };

                if (comment is not null)
                {
                    property.SetComment(comment);
                }
            }
        }
    }
}
