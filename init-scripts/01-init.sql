-- Restricted application role: no superuser and no BYPASSRLS, so row-level security applies.
-- Local development password only; use a generated secret in every other environment.
CREATE ROLE aydogan_app LOGIN PASSWORD 'aydogan_app_dev'
    NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;

-- Create master and app databases
CREATE DATABASE aydogan_master_db;
CREATE DATABASE aydogan_app_db;

-- Connect to aydogan_master_db and enable extensions
\c aydogan_master_db;
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- Objects created later by migrations are usable by the application role.
ALTER DEFAULT PRIVILEGES GRANT USAGE ON SCHEMAS TO aydogan_app;
ALTER DEFAULT PRIVILEGES GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO aydogan_app;

-- Connect to aydogan_app_db and enable extensions
\c aydogan_app_db;
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- Objects created later by migrations are usable by the application role.
ALTER DEFAULT PRIVILEGES GRANT USAGE ON SCHEMAS TO aydogan_app;
ALTER DEFAULT PRIVILEGES GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO aydogan_app;
