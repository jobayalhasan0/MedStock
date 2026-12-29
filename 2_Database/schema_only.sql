-- =====================================================================
--  MediStock database (PostgreSQL)  -  tables only (no data)
-- =====================================================================
--  How to load it (pgAdmin 4):
--    1. Right-click Databases > Create > Database...  name: medistock   (skip if it exists)
--    2. Right-click 'medistock' > Query Tool > open this file > press F5
--    3. Refresh, then browse  medistock > Schemas > public > Tables
--
--  Or with psql:   psql -U postgres -c "CREATE DATABASE medistock"
--                  psql -U postgres -d medistock -f schema_only.sql
--
--  The app creates the 'admin' / 'admin123' owner account on first run.
-- =====================================================================

BEGIN;

-- 1. TABLES -----------------------------------------------------------
-- MediStock PostgreSQL schema (Data Layer)
CREATE TABLE IF NOT EXISTS users (
  id            SERIAL PRIMARY KEY,
  username      VARCHAR(50)  UNIQUE NOT NULL,
  full_name     VARCHAR(100) NOT NULL,
  password_hash TEXT         NOT NULL,
  role          VARCHAR(10)  NOT NULL CHECK (role IN ('owner','salesman')),
  is_active     BOOLEAN      NOT NULL DEFAULT TRUE,
  created_at    TIMESTAMP    NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS suppliers (
  id      SERIAL PRIMARY KEY,
  name    VARCHAR(120) UNIQUE NOT NULL,
  phone   VARCHAR(30),
  address TEXT
);

CREATE TABLE IF NOT EXISTS medicines (
  id            SERIAL PRIMARY KEY,
  name          VARCHAR(120) UNIQUE NOT NULL,
  generic_name  VARCHAR(120),
  barcode       VARCHAR(60)  UNIQUE,
  sell_price    NUMERIC(10,2) NOT NULL CHECK (sell_price >= 0),
  reorder_level INTEGER       NOT NULL DEFAULT 10 CHECK (reorder_level >= 0),
  is_active     BOOLEAN       NOT NULL DEFAULT TRUE
);

CREATE TABLE IF NOT EXISTS batches (
  id          SERIAL PRIMARY KEY,
  medicine_id INTEGER NOT NULL REFERENCES medicines(id),
  supplier_id INTEGER REFERENCES suppliers(id),
  batch_no    VARCHAR(60) NOT NULL,
  quantity    INTEGER NOT NULL CHECK (quantity >= 0),
  cost_price  NUMERIC(10,2) NOT NULL CHECK (cost_price >= 0),
  expiry_date DATE NOT NULL,
  received_at TIMESTAMP NOT NULL DEFAULT now(),
  UNIQUE (medicine_id, batch_no)
);
CREATE INDEX IF NOT EXISTS idx_batches_med_exp ON batches (medicine_id, expiry_date);
CREATE INDEX IF NOT EXISTS idx_batches_exp     ON batches (expiry_date);

CREATE SEQUENCE IF NOT EXISTS invoice_seq;

CREATE TABLE IF NOT EXISTS sales (
  id            SERIAL PRIMARY KEY,
  invoice_no    VARCHAR(30) UNIQUE NOT NULL,
  user_id       INTEGER NOT NULL REFERENCES users(id),
  customer_name VARCHAR(100),
  subtotal      NUMERIC(12,2) NOT NULL,
  discount      NUMERIC(12,2) NOT NULL DEFAULT 0 CHECK (discount >= 0),
  total         NUMERIC(12,2) NOT NULL,
  created_at    TIMESTAMP NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS idx_sales_created ON sales (created_at);

CREATE TABLE IF NOT EXISTS sale_items (
  id          SERIAL PRIMARY KEY,
  sale_id     INTEGER NOT NULL REFERENCES sales(id) ON DELETE CASCADE,
  medicine_id INTEGER NOT NULL REFERENCES medicines(id),
  batch_id    INTEGER NOT NULL REFERENCES batches(id),
  quantity    INTEGER NOT NULL CHECK (quantity > 0),
  unit_price  NUMERIC(10,2) NOT NULL,
  cost_price  NUMERIC(10,2) NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_items_sale ON sale_items (sale_id);
CREATE INDEX IF NOT EXISTS idx_items_med  ON sale_items (medicine_id);

COMMIT;
