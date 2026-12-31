# Geliştirme Günlüğü (`docs/journal`)

Bu klasör, projede gün bazlı tamamlanan fazları, mimari kararları, migration kayıtlarını ve ertelenen maddeleri takip eder.

> **Kural:** Fazlara bölünmüş veya çok adımlı karmaşık işler günlük kaydına eklenirken, fazların sırası değil **her fazın içinde yapılan işin/verinin akış şeması** (Mermaid `flowchart`) eklenir ve her `.md` dosyası en fazla **200 satır** tutulur.

## Günlük Kayıtlar

| Tarih | Başlık | Durum |
| --- | --- | --- |
| [2026-12-25](./2026-12-25.md) | ISO 4217 Döviz, Gözlemlenebilirlik, Idempotency-Key ve Finans Faz 1–4 (Kısmi) | Tamamlandı |
| [2026-12-26](./2026-12-26.md) | Depo Yönetimi (Faz 1–4), Modüller Arası Sorgu Kuralları / OpenAPI `[ApiField]`, Alış/Satış & Perakende Fişleri (Faz 1) ve 5 Hata Düzeltmesi (P0–P2) | Tamamlandı |
| [2026-12-26 (Bölüm 2)](./2026-12-26-part2.md) | PostgreSQL Veri Sözlüğü (9 şema, 89 tablo, 1.107 sütun Türkçe `COMMENT ON` + 10 migration + danışman SQL'i) | Tamamlandı |
| [2026-12-26 (Bölüm 3)](./2026-12-26-part3.md) | Çoklu Şube / İşyeri (`Branch`) Yönetimi — Backend (6 modül, 4 katmanlı RLS, JWT/RBAC, 6 migration, Read-Model Snapshot) | Tamamlandı |
| [2026-12-26 (Bölüm 4)](./2026-12-26-part4.md) | Identity: Refresh Token Rotasyonu, Reuse Detection, Oturum Yönetimi ve Giriş Geçmişi (`UserLoginHistory`) + WebUI | Tamamlandı |
| [2026-12-28](./2026-12-28.md) | SMTP E-Posta Altyapısı, Kiracı Hoş Geldin E-Postası, Faz 1 (8 Madde) ve CORS/Compression | Tamamlandı |
| [2026-12-28 (Bölüm 2)](./2026-12-28-part2.md) | Arayüz Backend Gereksinimleri — Faz 2 (Depo GPS/İl-İlçe, KDV Oranları, Kod Sayaçları, 81 İl Vergi Daireleri, 3 Migration, 659 Test) | Tamamlandı |
| [2026-12-28 (Bölüm 3)](./2026-12-28-part3.md) | Arayüz Backend Gereksinimleri — Faz 3 (Cari Bakiye Snapshot, Ana Banka Kartı, Şube–Kasa Eşleştirmesi, Ürün/Kârlılık Raporları, 3 Migration, 666 Test) | Tamamlandı |
| [2026-12-28 (Bölüm 4)](./2026-12-28-part4.md) | Arayüz Backend Gereksinimleri — Faz 4 (Marka Kataloğu `/api/brands`, Fiyat Listeleri `/api/price-lists`, Çoklu Birim Fiyatları, `Customer.PriceListId`, 2 Migration, 670 Test) | Tamamlandı |
| [2026-12-28 (Bölüm 5)](./2026-12-28-part5.md) | Arayüz Backend Gereksinimleri — Faz 5 (Küresel Navigasyon Modül Kataloğu, Kiracı Menü Geçersiz Kılmaları, Canlı ERP Yan Menüsü `/api/navigation/menu`, 1 Migration, 673 Test) | Tamamlandı |
| [2026-12-29](./2026-12-29.md) | Alt Ajan Delegasyon Kuralı (`Gemini Helium`), Yerel E2E Test Fazları 0–4, KDV Backfill/SuperAdmin Yayılımı ve Finans Hesabı Silme (690/690 Birim) | Tamamlandı |
| [2026-12-31](./2026-12-31.md) | GS1 Ülke Kodları (`SystemReference`), Stok Menşei Zorunluluğu ve Otomatik Barkod Backfill Migration'ı (Faz 1, 2 Migration, 732 Test) | Tamamlandı |
| [2026-12-31 (Bölüm 2)](./2026-12-31-part2.md) | Merkezi Onay (`Approvals`) ve Sipariş/Teklif (`Orders`) Modülleri, Stok Rezervasyonu ve Fatura/İrsaliye Dönüşüm & İzlenebilirlik (Faz 2, 2 Migration, 749 Test) | Tamamlandı |
| [2026-12-31 (Bölüm 3)](./2026-12-31-part3.md) | Rapor & Baskı Şablonu Yönetimi (`SystemReportTemplates` + `ReportTemplates`, 6 Standart Seed, Otomatik Kiracı Dağıtımı, ERP/Admin API, 1 Migration, 758 Test) + Backend-Driven / Thin Frontend Kuralı | Tamamlandı |

## Ertelenen Faz 4 Maddeleri (Notlar)

Finans Faz 4 kapsamında planlanıp bilinçli olarak sonraki dalgaya bırakılan maddeler:

### 1. POS Bloke / Valör Çözümü
- **Amaç:** POS ve yemek kartı hesaplarındaki `CommissionRate`, `SettlementDays` ve `SettlementAccountId` alanlarını kullanarak valör günü dolduğunda komisyon gideri düşülerek bağlı ana banka hesabına otomatik/manuel takas virmanı oluşturmak.
- **Planlanan Yapı:** Arka plan worker + manuel tetikleme komutu, idempotent valör çözümü, `AccountMovement` ve komisyon gider kaydı.

### 4. YN ÖKC (GMP-3) & Banka Ekstresi (MT940/CSV) İçe Aktarım API'si
- **Amaç:** Harici cihaz/banka formatlarını (GMP-3 fiş/POS logları, MT940 ve CSV banka ekstreleri) **Adapter / Anti-Corruption Layer** deseniyle içeri alıp mevcut `FinancialTransaction` / `AccountMovement` kayıtlarıyla mutabakat (reconciliation) sağlamak.
- **Planlanan Yapı:** `finance.reconciliation.manage` yetkisi, dosya/payload ayrıştırıcı adapter'ları, eşleşme önerisi ve onay akışı.
