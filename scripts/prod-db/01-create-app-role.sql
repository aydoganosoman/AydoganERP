-- 1) Run ONCE as db_user (any database). Replace <GUCLU_PAROLA> first.
-- Creates the restricted application role: no superuser, no BYPASSRLS, so row-level security applies.
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'aydogan_app') THEN
        CREATE ROLE aydogan_app LOGIN PASSWORD '<GUCLU_PAROLA>'
            NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
    ELSE
        ALTER ROLE aydogan_app LOGIN PASSWORD '<GUCLU_PAROLA>'
            NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
    END IF;
END
$$;

-- Check: both columns must be false.
SELECT rolname, rolsuper, rolbypassrls FROM pg_roles WHERE rolname IN ('aydogan_app', 'db_user');
