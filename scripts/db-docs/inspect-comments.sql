-- =============================================================================
-- AydoganERP — PostgreSQL Veri Sözlüğü (Tablo ve Sütun Açıklamaları) Sorguları
-- =============================================================================
--
-- Kullanım Notu:
--   AydoganERP iki ayrı PostgreSQL veritabanı kullanır:
--     1) MasterDb : "master" şeması (kiracılar, şirketler, kullanıcılar, roller,
--                   yetkiler, lisans/faturalama ve e-belge entegratör ayarları)
--     2) AppDb    : "company_settings", "customers", "einvoice", "finance",
--                   "idempotency", "inventory", "shared", "system" şemaları
--
--   Aşağıdaki sorguları hem MasterDb hem de AppDb üzerinde ayrı ayrı çalıştırarak
--   pgAdmin, DBeaver, DataGrip veya psql içinden tüm Türkçe açıklamaları
--   inceleyebilir ve CSV/Excel olarak dışa aktarabilirsiniz.
--
-- Not: Açıklamalar EF Core migration'ları ile yönetilir; uygulama ilk ayağa
--      kalktığında otomatik olarak uygulanır.
-- =============================================================================


-- -----------------------------------------------------------------------------
-- 1) ŞEMA VE TABLO ÖZETİ
--    Her tablonun ne işe yaradığını, sütun sayısını ve RLS durumunu listeler.
-- -----------------------------------------------------------------------------
SELECT
    n.nspname AS sema,
    COALESCE(obj_description(n.oid, 'pg_namespace'), '') AS sema_aciklamasi,
    c.relname AS tablo,
    COALESCE(obj_description(c.oid, 'pg_class'), '') AS tablo_aciklamasi,
    (
        SELECT COUNT(*)
        FROM pg_catalog.pg_attribute a
        WHERE a.attrelid = c.oid
          AND a.attnum > 0
          AND NOT a.attisdropped
    ) AS sutun_sayisi,
    CASE WHEN c.relrowsecurity THEN 'Evet' ELSE 'Hayır' END AS rls_aktif
FROM pg_catalog.pg_class c
JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
WHERE c.relkind IN ('r', 'p')
  AND n.nspname NOT IN ('pg_catalog', 'information_schema', 'pg_toast')
  AND n.nspname NOT LIKE 'pg\_temp\_%'
  AND n.nspname NOT LIKE 'pg\_toast\_temp\_%'
  AND c.relname <> '__EFMigrationsHistory'
ORDER BY n.nspname, c.relname;


-- -----------------------------------------------------------------------------
-- 2) TAM VERİ SÖZLÜĞÜ (TABLO + SÜTUN + VERİ TİPİ + PK/FK + AÇIKLAMALAR)
--    ERP danışmanı için tüm şema, tablo ve sütun detaylarını (enum değer
--    karşılıkları dahil) tek tabloda verir.
-- -----------------------------------------------------------------------------
WITH pk_cols AS (
    SELECT
        con.conrelid,
        unnest(con.conkey) AS attnum
    FROM pg_catalog.pg_constraint con
    WHERE con.contype = 'p'
),
fk_cols AS (
    SELECT
        con.conrelid,
        con.conkey[1] AS attnum,
        string_agg(fn.nspname || '.' || fc.relname || '(' || fa.attname || ')', ', ' ORDER BY fn.nspname, fc.relname, fa.attname) AS ref_target
    FROM pg_catalog.pg_constraint con
    JOIN pg_catalog.pg_class fc ON fc.oid = con.confrelid
    JOIN pg_catalog.pg_namespace fn ON fn.oid = fc.relnamespace
    JOIN pg_catalog.pg_attribute fa ON fa.attrelid = con.confrelid AND fa.attnum = con.confkey[1]
    WHERE con.contype = 'f'
      AND array_length(con.conkey, 1) = 1
    GROUP BY con.conrelid, con.conkey[1]
)
SELECT
    n.nspname AS sema,
    c.relname AS tablo,
    COALESCE(obj_description(c.oid, 'pg_class'), '') AS tablo_aciklamasi,
    a.attnum AS sira,
    a.attname AS sutun,
    pg_catalog.format_type(a.atttypid, a.atttypmod) AS veri_tipi,
    CASE WHEN a.attnotnull THEN 'Hayır' ELSE 'Evet' END AS bos_olabilir,
    CASE WHEN pk.attnum IS NOT NULL THEN 'PK' ELSE '' END AS birincil_anahtar,
    COALESCE(fk.ref_target, '') AS iliskili_tablo,
    COALESCE(pg_catalog.pg_get_expr(ad.adbin, ad.adrelid), '') AS varsayilan_deger,
    COALESCE(col_description(a.attrelid, a.attnum), '') AS sutun_aciklamasi
FROM pg_catalog.pg_attribute a
JOIN pg_catalog.pg_class c ON c.oid = a.attrelid
JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
LEFT JOIN pg_catalog.pg_attrdef ad ON ad.adrelid = a.attrelid AND ad.adnum = a.attnum
LEFT JOIN pk_cols pk ON pk.conrelid = a.attrelid AND pk.attnum = a.attnum
LEFT JOIN fk_cols fk ON fk.conrelid = a.attrelid AND fk.attnum = a.attnum
WHERE c.relkind IN ('r', 'p')
  AND a.attnum > 0
  AND NOT a.attisdropped
  AND n.nspname NOT IN ('pg_catalog', 'information_schema', 'pg_toast')
  AND n.nspname NOT LIKE 'pg\_temp\_%'
  AND n.nspname NOT LIKE 'pg\_toast\_temp\_%'
  AND c.relname <> '__EFMigrationsHistory'
ORDER BY n.nspname, c.relname, a.attnum;


-- -----------------------------------------------------------------------------
-- 3) ANAHTAR KELİME / ŞEMA / TABLO ARAMA ŞABLONU
--    Örn: 'fatura', 'stok', 'tevkifat', 'VKN' gibi kelimeleri tablo adı,
--    sütun adı ve açıklamalar içinde arar.
-- -----------------------------------------------------------------------------
SELECT
    n.nspname AS sema,
    c.relname AS tablo,
    a.attname AS sutun,
    pg_catalog.format_type(a.atttypid, a.atttypmod) AS veri_tipi,
    COALESCE(col_description(a.attrelid, a.attnum), '') AS sutun_aciklamasi,
    COALESCE(obj_description(c.oid, 'pg_class'), '') AS tablo_aciklamasi
FROM pg_catalog.pg_attribute a
JOIN pg_catalog.pg_class c ON c.oid = a.attrelid
JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
WHERE c.relkind IN ('r', 'p')
  AND a.attnum > 0
  AND NOT a.attisdropped
  AND n.nspname NOT IN ('pg_catalog', 'information_schema', 'pg_toast')
  AND c.relname <> '__EFMigrationsHistory'
  AND (
      c.relname ILIKE '%fatura%'
      OR a.attname ILIKE '%fatura%'
      OR COALESCE(obj_description(c.oid, 'pg_class'), '') ILIKE '%fatura%'
      OR COALESCE(col_description(a.attrelid, a.attnum), '') ILIKE '%fatura%'
  )
ORDER BY n.nspname, c.relname, a.attnum;


-- -----------------------------------------------------------------------------
-- 4) EKSİK AÇIKLAMA DENETİM SORGUSU
--    Migration'lar uygulandıktan sonra bu sorgu 0 satır dönmelidir.
-- -----------------------------------------------------------------------------
SELECT
    n.nspname AS sema,
    c.relname AS tablo,
    '(TABLO)' AS sutun
FROM pg_catalog.pg_class c
JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
WHERE c.relkind IN ('r', 'p')
  AND n.nspname NOT IN ('pg_catalog', 'information_schema', 'pg_toast')
  AND c.relname <> '__EFMigrationsHistory'
  AND NULLIF(TRIM(obj_description(c.oid, 'pg_class')), '') IS NULL

UNION ALL

SELECT
    n.nspname AS sema,
    c.relname AS tablo,
    a.attname AS sutun
FROM pg_catalog.pg_attribute a
JOIN pg_catalog.pg_class c ON c.oid = a.attrelid
JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
WHERE c.relkind IN ('r', 'p')
  AND a.attnum > 0
  AND NOT a.attisdropped
  AND n.nspname NOT IN ('pg_catalog', 'information_schema', 'pg_toast')
  AND c.relname <> '__EFMigrationsHistory'
  AND NULLIF(TRIM(col_description(a.attrelid, a.attnum)), '') IS NULL
ORDER BY sema, tablo, sutun;
