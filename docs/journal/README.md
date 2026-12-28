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
| [2026-12-28](./2026-12-28.md) | SMTP E-Posta Altyapısı (`BuildingBlocks` + `MailKit`) ve Kiracı Hoş Geldin HTML E-Postası (Outbox/Inbox + AES-GCM) | Tamamlandı |

## Ertelenen Faz 4 Maddeleri (Notlar)

Finans Faz 4 kapsamında planlanıp bilinçli olarak sonraki dalgaya bırakılan maddeler:

### 1. POS Bloke / Valör Çözümü
- **Amaç:** POS ve yemek kartı hesaplarındaki `CommissionRate`, `SettlementDays` ve `SettlementAccountId` alanlarını kullanarak valör günü dolduğunda komisyon gideri düşülerek bağlı ana banka hesabına otomatik/manuel takas virmanı oluşturmak.
- **Planlanan Yapı:** Arka plan worker + manuel tetikleme komutu, idempotent valör çözümü, `AccountMovement` ve komisyon gider kaydı.

### 4. YN ÖKC (GMP-3) & Banka Ekstresi (MT940/CSV) İçe Aktarım API'si
- **Amaç:** Harici cihaz/banka formatlarını (GMP-3 fiş/POS logları, MT940 ve CSV banka ekstreleri) **Adapter / Anti-Corruption Layer** deseniyle içeri alıp mevcut `FinancialTransaction` / `AccountMovement` kayıtlarıyla mutabakat (reconciliation) sağlamak.
- **Planlanan Yapı:** `finance.reconciliation.manage` yetkisi, dosya/payload ayrıştırıcı adapter'ları, eşleşme önerisi ve onay akışı.
