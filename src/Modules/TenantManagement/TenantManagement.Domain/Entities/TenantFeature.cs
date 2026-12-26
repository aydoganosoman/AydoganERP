using System;
using System.Collections.Generic;
using System.Linq;
using BuildingBlocks.Domain.Common;

namespace TenantManagement.Domain.Entities;

public record FeatureDefinition(
    string Key,
    string Name,
    string Description,
    IReadOnlyList<string> DefaultPlans)
{
    public bool IsDefaultForPlan(string plan) => DefaultPlans.Contains(plan);
}

public static class FeatureCatalog
{
    public static readonly IReadOnlyList<FeatureDefinition> All =
    [
        new FeatureDefinition(
            FeatureKeys.Inventory,
            "Stok & Depo Yönetimi",
            "Ürün kartları, stok hareketleri ve depo takibi.",
            [TenantPlans.Basic, TenantPlans.Standard, TenantPlans.Enterprise]),
        new FeatureDefinition(
            FeatureKeys.InventorySerialTracking,
            "Seri / Lot Takibi",
            "Ürün bazlı seri numarası ve lot envanter yönetimi.",
            [TenantPlans.Standard, TenantPlans.Enterprise]),
        new FeatureDefinition(
            FeatureKeys.Finance,
            "Fatura & İrsaliye",
            "Satış/alış faturaları ve irsaliye yönetimi.",
            [TenantPlans.Basic, TenantPlans.Standard, TenantPlans.Enterprise]),
        new FeatureDefinition(
            FeatureKeys.EInvoice,
            "E-Fatura / E-Arşiv / E-İrsaliye",
            "GİB entegratör bağlantısı, giden/gelen e-belge süreçleri.",
            [TenantPlans.Basic, TenantPlans.Standard, TenantPlans.Enterprise]),
        new FeatureDefinition(
            FeatureKeys.MultiCompany,
            "Çoklu Firma Yönetimi",
            "Tek kiracı altında birden fazla firma oluşturma ve yönetme.",
            [TenantPlans.Standard, TenantPlans.Enterprise]),
        new FeatureDefinition(
            FeatureKeys.MultiBranch,
            "Çoklu Şube / İşyeri Yönetimi",
            "Firma altında şube ve işyeri tanımlama, kullanıcı bazlı şube izolasyonu ve konsolide yönetim.",
            [TenantPlans.Basic, TenantPlans.Standard, TenantPlans.Enterprise])
    ];

    public static FeatureDefinition? Find(string key) =>
        All.FirstOrDefault(f => string.Equals(f.Key, key, StringComparison.OrdinalIgnoreCase));

    public static bool IsKnown(string key) => Find(key) is not null;
}

/// <summary>Per-tenant override for a licensed module/feature. Absence of a row means the tenant follows its plan default.</summary>
public class TenantFeature
{
    public Guid TenantId { get; private set; }
    public string FeatureKey { get; private set; } = null!;
    public bool IsEnabled { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public string? UpdatedBy { get; private set; }

    private TenantFeature() { }

    public TenantFeature(Guid tenantId, string featureKey, bool isEnabled, string? updatedBy)
    {
        if (string.IsNullOrWhiteSpace(featureKey))
            throw new ArgumentException("Feature key is required.", nameof(featureKey));

        TenantId = tenantId;
        FeatureKey = featureKey.Trim().ToLowerInvariant();
        IsEnabled = isEnabled;
        UpdatedAt = DateTime.UtcNow;
        UpdatedBy = updatedBy;
    }

    public void SetEnabled(bool isEnabled, string? updatedBy)
    {
        IsEnabled = isEnabled;
        UpdatedAt = DateTime.UtcNow;
        UpdatedBy = updatedBy;
    }
}
