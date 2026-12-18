-- 2) Run as db_user ONCE IN EACH database: aydogan_master_db, then aydogan_app_db.
-- Grants aydogan_app access to every non-system schema that exists in the current database
-- (master, system, customers, inventory, finance, shared, company_settings, einvoice, public ...)
-- and to tables that future migrations (run as db_user) create.
DO $$
DECLARE
    s text;
BEGIN
    FOR s IN
        SELECT schema_name FROM information_schema.schemata
        WHERE schema_name NOT IN ('pg_catalog', 'information_schema', 'pg_toast')
          AND schema_name NOT LIKE 'pg\_temp\_%' AND schema_name NOT LIKE 'pg\_toast\_temp\_%'
    LOOP
        EXECUTE format('GRANT USAGE ON SCHEMA %I TO aydogan_app', s);
        EXECUTE format('GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA %I TO aydogan_app', s);
        EXECUTE format('GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA %I TO aydogan_app', s);
        EXECUTE format('ALTER DEFAULT PRIVILEGES FOR ROLE db_user IN SCHEMA %I GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO aydogan_app', s);
        EXECUTE format('ALTER DEFAULT PRIVILEGES FOR ROLE db_user IN SCHEMA %I GRANT USAGE, SELECT ON SEQUENCES TO aydogan_app', s);
        RAISE NOTICE 'granted on schema %', s;
    END LOOP;
END
$$;
