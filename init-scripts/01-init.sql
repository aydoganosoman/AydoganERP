-- Create master and app databases
CREATE DATABASE aydogan_master_db;
CREATE DATABASE aydogan_app_db;

-- Connect to aydogan_master_db and enable extensions
\c aydogan_master_db;
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- Connect to aydogan_app_db and enable extensions
\c aydogan_app_db;
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS "pgcrypto";
