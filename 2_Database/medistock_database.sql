-- =====================================================================
--  MediStock database (PostgreSQL)  -  tables + sample data
-- =====================================================================
--  How to load it (pgAdmin 4):
--    1. Right-click Databases > Create > Database...  name: medistock   (skip if it exists)
--    2. Right-click 'medistock' > Query Tool > open this file > press F5
--    3. Refresh, then browse  medistock > Schemas > public > Tables
--
--  Or with psql:   psql -U postgres -c "CREATE DATABASE medistock"
--                  psql -U postgres -d medistock -f medistock_database.sql
--
--  WARNING: this file REPLACES all data in the database with the sample data
--  (see the TRUNCATE line below). Use it on the sample/demo database only.
--
--  App logins in this data:   admin / admin123 (owner)   rahim / sales123 (salesman)
--  (Passwords are stored as salted PBKDF2-SHA256 hashes, not plain text.)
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

-- 2. SAMPLE DATA (replaces existing rows) -----------------------------
TRUNCATE TABLE sale_items, sales, batches, medicines, suppliers, users RESTART IDENTITY CASCADE;

-- Sample data. Dates are stored relative to the day you load it (e.g. 'expires in 60 days',
-- 'sold 5 days ago'), so the alerts and reports always look fresh.

-- users (2 rows)
INSERT INTO users (id, username, full_name, password_hash, role, is_active, created_at) VALUES (1, 'admin', 'Shop Owner', '562fa04d9f1a27870c76dcf2c5f140ad$6abd546353ba3809fa778bd3a1abd7a842daf00ee24c327f965276697509d412', 'owner', true, now()) ON CONFLICT DO NOTHING;
INSERT INTO users (id, username, full_name, password_hash, role, is_active, created_at) VALUES (2, 'rahim', 'Rahim Uddin', 'd05bef34ee76d369262df42d7aa6783a$73c48a03f3e47132926b822bc15dcb484cabdd5c026cf8a3b77d7ea73056e0b3', 'salesman', true, now()) ON CONFLICT DO NOTHING;

-- suppliers (4 rows)
INSERT INTO suppliers (id, name, phone, address) VALUES (1, 'Square Distributors', '01711000001', 'Mirpur, Dhaka');
INSERT INTO suppliers (id, name, phone, address) VALUES (2, 'Beximco Agent', '01811000002', 'Tejgaon, Dhaka');
INSERT INTO suppliers (id, name, phone, address) VALUES (3, 'Incepta Depot', '01911000003', 'Motijheel, Dhaka');
INSERT INTO suppliers (id, name, phone, address) VALUES (4, 'Renata Supply', '01611000004', 'Uttara, Dhaka');

-- medicines (12 rows)
INSERT INTO medicines (id, name, generic_name, barcode, sell_price, reorder_level, is_active) VALUES (1, 'Napa Extra 500mg', 'Paracetamol + Caffeine', '8901001', 12.00, 50, true);
INSERT INTO medicines (id, name, generic_name, barcode, sell_price, reorder_level, is_active) VALUES (2, 'Seclo 20mg', 'Omeprazole', '8901002', 9.00, 40, true);
INSERT INTO medicines (id, name, generic_name, barcode, sell_price, reorder_level, is_active) VALUES (3, 'Fexo 120mg', 'Fexofenadine', '8901003', 9.00, 30, true);
INSERT INTO medicines (id, name, generic_name, barcode, sell_price, reorder_level, is_active) VALUES (4, 'Ecosprin 75mg', 'Aspirin', '8901004', 3.50, 60, true);
INSERT INTO medicines (id, name, generic_name, barcode, sell_price, reorder_level, is_active) VALUES (5, 'Ace Plus 500mg', 'Paracetamol + Caffeine', '8901005', 10.00, 50, true);
INSERT INTO medicines (id, name, generic_name, barcode, sell_price, reorder_level, is_active) VALUES (6, 'Maxpro 20mg', 'Esomeprazole', '8901006', 10.00, 40, true);
INSERT INTO medicines (id, name, generic_name, barcode, sell_price, reorder_level, is_active) VALUES (7, 'Zimax 500mg', 'Azithromycin', '8901007', 45.00, 20, true);
INSERT INTO medicines (id, name, generic_name, barcode, sell_price, reorder_level, is_active) VALUES (8, 'Monas 10mg', 'Montelukast', '8901008', 16.00, 25, true);
INSERT INTO medicines (id, name, generic_name, barcode, sell_price, reorder_level, is_active) VALUES (9, 'Entacyd Plus Syrup', 'Antacid', '8901009', 110.00, 10, true);
INSERT INTO medicines (id, name, generic_name, barcode, sell_price, reorder_level, is_active) VALUES (10, 'Sergel 20mg', 'Esomeprazole', '8901010', 8.00, 40, true);
INSERT INTO medicines (id, name, generic_name, barcode, sell_price, reorder_level, is_active) VALUES (11, 'Cetirizine 10mg', 'Cetirizine', '8901011', 3.00, 60, true);
INSERT INTO medicines (id, name, generic_name, barcode, sell_price, reorder_level, is_active) VALUES (12, 'Old Cough Syrup', 'Bromhexine', '8901012', 80.00, 5, true);

-- batches (15 rows)
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (1, 1, 1, 'B001', 536, 8.00, CURRENT_DATE + 395, now());
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (2, 2, 1, 'B002', 329, 6.00, CURRENT_DATE + 60, now());
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (3, 3, 2, 'B003', 8, 6.00, CURRENT_DATE + 455, now());
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (4, 4, 1, 'B004', 348, 2.00, CURRENT_DATE + 485, now());
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (5, 5, 2, 'B005', 219, 7.00, CURRENT_DATE + 515, now());
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (6, 6, 3, 'B006', 282, 7.00, CURRENT_DATE + 545, now());
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (7, 7, 3, 'B007', 232, 32.00, CURRENT_DATE + 575, now());
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (8, 8, 4, 'B008', 247, 11.00, CURRENT_DATE + 605, now());
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (9, 9, 4, 'B009', 204, 80.00, CURRENT_DATE + 45, now());
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (10, 10, 2, 'B010', 300, 5.00, CURRENT_DATE + 665, now());
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (11, 11, 4, 'B011', 498, 1.80, CURRENT_DATE + 695, now());
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (12, 12, 2, 'B012', 12, 55.00, CURRENT_DATE + 20, now());
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (13, 1, 2, 'B101', 400, 8.50, CURRENT_DATE + 720, now());
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (14, 11, 4, 'B102', 300, 1.90, CURRENT_DATE + 800, now());
INSERT INTO batches (id, medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date, received_at) VALUES (15, 12, 2, 'B-OLD', 5, 55.00, CURRENT_DATE - 10, now());

-- sales (60 rows)
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (1, 'INV-' || to_char(CURRENT_DATE - 10, 'YYMMDD') || '-00001', 1, NULL, 81.00, 0.00, 81.00, (CURRENT_DATE - 10) + TIME '11:25:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (2, 'INV-' || to_char(CURRENT_DATE - 1, 'YYMMDD') || '-00002', 2, 'Sumi', 63.00, 0.00, 63.00, (CURRENT_DATE - 1) + TIME '17:13:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (3, 'INV-' || to_char(CURRENT_DATE - 2, 'YYMMDD') || '-00003', 1, 'Karim', 12.00, 10.00, 2.00, (CURRENT_DATE - 2) + TIME '17:27:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (4, 'INV-' || to_char(CURRENT_DATE - 18, 'YYMMDD') || '-00004', 1, 'Tanvir', 10.00, 0.00, 10.00, (CURRENT_DATE - 18) + TIME '18:25:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (5, 'INV-' || to_char(CURRENT_DATE - 4, 'YYMMDD') || '-00005', 2, 'Rafiq', 186.00, 0.00, 186.00, (CURRENT_DATE - 4) + TIME '17:07:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (6, 'INV-' || to_char(CURRENT_DATE - 22, 'YYMMDD') || '-00006', 2, 'Tanvir', 24.00, 10.00, 14.00, (CURRENT_DATE - 22) + TIME '10:36:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (7, 'INV-' || to_char(CURRENT_DATE - 24, 'YYMMDD') || '-00007', 2, 'Mitu', 355.00, 10.00, 345.00, (CURRENT_DATE - 24) + TIME '14:29:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (8, 'INV-' || to_char(CURRENT_DATE - 28, 'YYMMDD') || '-00008', 2, 'Karim', 163.00, 5.00, 158.00, (CURRENT_DATE - 28) + TIME '14:46:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (9, 'INV-' || to_char(CURRENT_DATE - 21, 'YYMMDD') || '-00009', 1, 'Mitu', 718.00, 0.00, 718.00, (CURRENT_DATE - 21) + TIME '10:48:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (10, 'INV-' || to_char(CURRENT_DATE - 22, 'YYMMDD') || '-00010', 2, 'Tanvir', 100.00, 0.00, 100.00, (CURRENT_DATE - 22) + TIME '19:04:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (11, 'INV-' || to_char(CURRENT_DATE - 28, 'YYMMDD') || '-00011', 1, 'Hasan', 660.00, 10.00, 650.00, (CURRENT_DATE - 28) + TIME '19:22:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (12, 'INV-' || to_char(CURRENT_DATE - 15, 'YYMMDD') || '-00012', 1, 'Tanvir', 161.00, 5.00, 156.00, (CURRENT_DATE - 15) + TIME '09:13:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (13, 'INV-' || to_char(CURRENT_DATE - 17, 'YYMMDD') || '-00013', 2, 'Sumi', 136.00, 5.00, 131.00, (CURRENT_DATE - 17) + TIME '13:56:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (14, 'INV-' || to_char(CURRENT_DATE - 4, 'YYMMDD') || '-00014', 1, 'Jamal', 58.00, 0.00, 58.00, (CURRENT_DATE - 4) + TIME '10:11:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (15, 'INV-' || to_char(CURRENT_DATE - 0, 'YYMMDD') || '-00015', 2, 'Tanvir', 511.00, 10.00, 501.00, (CURRENT_DATE - 0) + TIME '11:26:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (16, 'INV-' || to_char(CURRENT_DATE - 12, 'YYMMDD') || '-00016', 1, 'Hasan', 770.00, 0.00, 770.00, (CURRENT_DATE - 12) + TIME '15:25:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (17, 'INV-' || to_char(CURRENT_DATE - 6, 'YYMMDD') || '-00017', 1, 'Karim', 450.00, 0.00, 450.00, (CURRENT_DATE - 6) + TIME '16:10:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (18, 'INV-' || to_char(CURRENT_DATE - 18, 'YYMMDD') || '-00018', 1, 'Sumi', 450.00, 0.00, 450.00, (CURRENT_DATE - 18) + TIME '11:34:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (19, 'INV-' || to_char(CURRENT_DATE - 19, 'YYMMDD') || '-00019', 2, 'Mitu', 982.00, 5.00, 977.00, (CURRENT_DATE - 19) + TIME '15:09:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (20, 'INV-' || to_char(CURRENT_DATE - 9, 'YYMMDD') || '-00020', 2, 'Rafiq', 225.00, 0.00, 225.00, (CURRENT_DATE - 9) + TIME '10:09:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (21, 'INV-' || to_char(CURRENT_DATE - 0, 'YYMMDD') || '-00021', 2, 'Ayesha', 151.00, 10.00, 141.00, (CURRENT_DATE - 0) + TIME '12:33:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (22, 'INV-' || to_char(CURRENT_DATE - 29, 'YYMMDD') || '-00022', 1, 'Sumi', 108.00, 10.00, 98.00, (CURRENT_DATE - 29) + TIME '11:22:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (23, 'INV-' || to_char(CURRENT_DATE - 25, 'YYMMDD') || '-00023', 2, NULL, 622.00, 0.00, 622.00, (CURRENT_DATE - 25) + TIME '12:52:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (24, 'INV-' || to_char(CURRENT_DATE - 11, 'YYMMDD') || '-00024', 1, 'Sumi', 206.00, 0.00, 206.00, (CURRENT_DATE - 11) + TIME '16:51:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (25, 'INV-' || to_char(CURRENT_DATE - 15, 'YYMMDD') || '-00025', 1, 'Tanvir', 660.00, 0.00, 660.00, (CURRENT_DATE - 15) + TIME '18:57:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (26, 'INV-' || to_char(CURRENT_DATE - 25, 'YYMMDD') || '-00026', 1, 'Mitu', 812.00, 5.00, 807.00, (CURRENT_DATE - 25) + TIME '20:48:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (27, 'INV-' || to_char(CURRENT_DATE - 12, 'YYMMDD') || '-00027', 2, NULL, 25.00, 0.00, 25.00, (CURRENT_DATE - 12) + TIME '20:05:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (28, 'INV-' || to_char(CURRENT_DATE - 26, 'YYMMDD') || '-00028', 1, 'Sumi', 27.00, 5.00, 22.00, (CURRENT_DATE - 26) + TIME '18:30:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (29, 'INV-' || to_char(CURRENT_DATE - 26, 'YYMMDD') || '-00029', 2, 'Karim', 190.00, 0.00, 190.00, (CURRENT_DATE - 26) + TIME '12:01:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (30, 'INV-' || to_char(CURRENT_DATE - 29, 'YYMMDD') || '-00030', 1, 'Nusrat', 552.00, 5.00, 547.00, (CURRENT_DATE - 29) + TIME '20:22:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (31, 'INV-' || to_char(CURRENT_DATE - 19, 'YYMMDD') || '-00031', 1, 'Karim', 116.00, 10.00, 106.00, (CURRENT_DATE - 19) + TIME '09:49:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (32, 'INV-' || to_char(CURRENT_DATE - 10, 'YYMMDD') || '-00032', 2, 'Karim', 112.00, 10.00, 102.00, (CURRENT_DATE - 10) + TIME '19:33:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (33, 'INV-' || to_char(CURRENT_DATE - 24, 'YYMMDD') || '-00033', 2, 'Sumi', 184.00, 10.00, 174.00, (CURRENT_DATE - 24) + TIME '10:28:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (34, 'INV-' || to_char(CURRENT_DATE - 22, 'YYMMDD') || '-00034', 2, 'Ayesha', 314.00, 5.00, 309.00, (CURRENT_DATE - 22) + TIME '17:56:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (35, 'INV-' || to_char(CURRENT_DATE - 2, 'YYMMDD') || '-00035', 2, 'Mitu', 156.00, 0.00, 156.00, (CURRENT_DATE - 2) + TIME '19:15:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (36, 'INV-' || to_char(CURRENT_DATE - 7, 'YYMMDD') || '-00036', 2, 'Ayesha', 957.00, 0.00, 957.00, (CURRENT_DATE - 7) + TIME '20:06:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (37, 'INV-' || to_char(CURRENT_DATE - 10, 'YYMMDD') || '-00037', 2, NULL, 1007.00, 10.00, 997.00, (CURRENT_DATE - 10) + TIME '10:46:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (38, 'INV-' || to_char(CURRENT_DATE - 9, 'YYMMDD') || '-00038', 1, 'Jamal', 20.00, 0.00, 20.00, (CURRENT_DATE - 9) + TIME '17:04:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (39, 'INV-' || to_char(CURRENT_DATE - 1, 'YYMMDD') || '-00039', 2, 'Hasan', 142.00, 0.00, 142.00, (CURRENT_DATE - 1) + TIME '11:17:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (40, 'INV-' || to_char(CURRENT_DATE - 8, 'YYMMDD') || '-00040', 1, 'Hasan', 89.00, 0.00, 89.00, (CURRENT_DATE - 8) + TIME '09:51:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (41, 'INV-' || to_char(CURRENT_DATE - 19, 'YYMMDD') || '-00041', 2, 'Nusrat', 1212.00, 10.00, 1202.00, (CURRENT_DATE - 19) + TIME '12:04:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (42, 'INV-' || to_char(CURRENT_DATE - 1, 'YYMMDD') || '-00042', 1, 'Jamal', 52.00, 0.00, 52.00, (CURRENT_DATE - 1) + TIME '17:45:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (43, 'INV-' || to_char(CURRENT_DATE - 20, 'YYMMDD') || '-00043', 2, 'Karim', 420.00, 0.00, 420.00, (CURRENT_DATE - 20) + TIME '13:33:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (44, 'INV-' || to_char(CURRENT_DATE - 8, 'YYMMDD') || '-00044', 1, 'Mitu', 72.00, 10.00, 62.00, (CURRENT_DATE - 8) + TIME '09:00:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (45, 'INV-' || to_char(CURRENT_DATE - 7, 'YYMMDD') || '-00045', 1, 'Tanvir', 706.00, 0.00, 706.00, (CURRENT_DATE - 7) + TIME '16:06:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (46, 'INV-' || to_char(CURRENT_DATE - 11, 'YYMMDD') || '-00046', 1, 'Hasan', 183.00, 0.00, 183.00, (CURRENT_DATE - 11) + TIME '09:53:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (47, 'INV-' || to_char(CURRENT_DATE - 21, 'YYMMDD') || '-00047', 1, 'Mitu', 116.00, 0.00, 116.00, (CURRENT_DATE - 21) + TIME '15:55:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (48, 'INV-' || to_char(CURRENT_DATE - 0, 'YYMMDD') || '-00048', 2, 'Karim', 273.00, 0.00, 273.00, (CURRENT_DATE - 0) + TIME '13:23:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (49, 'INV-' || to_char(CURRENT_DATE - 10, 'YYMMDD') || '-00049', 1, 'Tanvir', 163.00, 0.00, 163.00, (CURRENT_DATE - 10) + TIME '15:05:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (50, 'INV-' || to_char(CURRENT_DATE - 18, 'YYMMDD') || '-00050', 1, NULL, 50.00, 0.00, 50.00, (CURRENT_DATE - 18) + TIME '09:25:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (51, 'INV-' || to_char(CURRENT_DATE - 16, 'YYMMDD') || '-00051', 2, 'Nusrat', 859.00, 10.00, 849.00, (CURRENT_DATE - 16) + TIME '11:42:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (52, 'INV-' || to_char(CURRENT_DATE - 29, 'YYMMDD') || '-00052', 1, 'Karim', 24.00, 0.00, 24.00, (CURRENT_DATE - 29) + TIME '17:48:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (53, 'INV-' || to_char(CURRENT_DATE - 4, 'YYMMDD') || '-00053', 1, 'Rafiq', 128.00, 0.00, 128.00, (CURRENT_DATE - 4) + TIME '19:23:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (54, 'INV-' || to_char(CURRENT_DATE - 21, 'YYMMDD') || '-00054', 1, 'Jamal', 1224.00, 5.00, 1219.00, (CURRENT_DATE - 21) + TIME '12:31:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (55, 'INV-' || to_char(CURRENT_DATE - 25, 'YYMMDD') || '-00055', 1, 'Jamal', 184.00, 5.00, 179.00, (CURRENT_DATE - 25) + TIME '10:54:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (56, 'INV-' || to_char(CURRENT_DATE - 24, 'YYMMDD') || '-00056', 2, NULL, 89.00, 10.00, 79.00, (CURRENT_DATE - 24) + TIME '09:39:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (57, 'INV-' || to_char(CURRENT_DATE - 4, 'YYMMDD') || '-00057', 1, 'Mitu', 550.00, 0.00, 550.00, (CURRENT_DATE - 4) + TIME '09:30:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (58, 'INV-' || to_char(CURRENT_DATE - 9, 'YYMMDD') || '-00058', 2, 'Mitu', 306.00, 0.00, 306.00, (CURRENT_DATE - 9) + TIME '20:33:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (59, 'INV-' || to_char(CURRENT_DATE - 0, 'YYMMDD') || '-00059', 2, 'Sumi', 64.00, 5.00, 59.00, (CURRENT_DATE - 0) + TIME '13:29:00');
INSERT INTO sales (id, invoice_no, user_id, customer_name, subtotal, discount, total, created_at) VALUES (60, 'INV-' || to_char(CURRENT_DATE - 29, 'YYMMDD') || '-00060', 2, 'Nusrat', 63.00, 0.00, 63.00, (CURRENT_DATE - 29) + TIME '12:04:00');

-- sale_items (138 rows)
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (1, 1, 2, 2, 9, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (2, 2, 2, 2, 7, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (3, 3, 11, 11, 4, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (4, 4, 5, 5, 1, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (5, 5, 10, 10, 10, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (6, 5, 4, 4, 20, 3.50, 2.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (7, 5, 2, 2, 4, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (8, 6, 11, 11, 8, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (9, 7, 7, 7, 3, 45.00, 32.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (10, 7, 6, 6, 4, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (11, 7, 5, 5, 2, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (12, 7, 8, 8, 10, 16.00, 11.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (13, 8, 6, 6, 7, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (14, 8, 2, 2, 3, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (15, 8, 10, 10, 6, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (16, 8, 11, 11, 6, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (17, 9, 7, 7, 10, 45.00, 32.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (18, 9, 11, 11, 16, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (19, 9, 9, 9, 2, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (20, 10, 6, 6, 10, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (21, 11, 9, 9, 6, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (22, 12, 4, 4, 14, 3.50, 2.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (23, 12, 5, 5, 8, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (24, 12, 8, 8, 2, 16.00, 11.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (25, 13, 8, 8, 5, 16.00, 11.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (26, 13, 10, 10, 7, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (27, 14, 5, 5, 1, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (28, 14, 11, 11, 16, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (29, 15, 11, 11, 18, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (30, 15, 7, 7, 10, 45.00, 32.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (31, 15, 4, 4, 2, 3.50, 2.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (32, 16, 9, 9, 7, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (33, 17, 7, 7, 10, 45.00, 32.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (34, 18, 7, 7, 10, 45.00, 32.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (35, 19, 7, 7, 2, 45.00, 32.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (36, 19, 11, 11, 4, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (37, 19, 9, 9, 8, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (38, 20, 7, 7, 5, 45.00, 32.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (39, 21, 4, 4, 18, 3.50, 2.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (40, 21, 10, 10, 5, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (41, 21, 1, 1, 4, 12.00, 8.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (42, 22, 10, 10, 9, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (43, 22, 11, 11, 12, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (44, 23, 5, 5, 1, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (45, 23, 11, 11, 2, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (46, 23, 9, 9, 5, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (47, 23, 4, 4, 16, 3.50, 2.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (48, 24, 7, 7, 2, 45.00, 32.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (49, 24, 2, 2, 4, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (50, 24, 5, 5, 8, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (51, 25, 9, 9, 6, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (52, 26, 9, 9, 7, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (53, 26, 4, 4, 12, 3.50, 2.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (54, 27, 4, 4, 2, 3.50, 2.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (55, 27, 11, 11, 6, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (56, 28, 4, 4, 2, 3.50, 2.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (57, 28, 10, 10, 1, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (58, 28, 11, 11, 4, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (59, 29, 5, 5, 10, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (60, 29, 6, 6, 6, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (61, 29, 11, 11, 10, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (62, 30, 11, 11, 18, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (63, 30, 10, 10, 3, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (64, 30, 8, 8, 9, 16.00, 11.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (65, 30, 9, 9, 3, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (66, 31, 4, 4, 16, 3.50, 2.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (67, 31, 11, 11, 20, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (68, 32, 2, 2, 4, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (69, 32, 10, 10, 5, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (70, 32, 1, 1, 2, 12.00, 8.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (71, 32, 11, 11, 4, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (72, 33, 11, 11, 10, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (73, 33, 10, 10, 8, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (74, 33, 5, 5, 9, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (75, 34, 10, 10, 3, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (76, 34, 5, 5, 7, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (77, 34, 9, 9, 2, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (78, 35, 2, 2, 2, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (79, 35, 5, 5, 3, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (80, 35, 6, 6, 6, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (81, 35, 8, 8, 3, 16.00, 11.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (82, 36, 9, 9, 7, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (83, 36, 4, 4, 18, 3.50, 2.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (84, 36, 5, 5, 7, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (85, 36, 2, 2, 6, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (86, 37, 1, 1, 16, 12.00, 8.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (87, 37, 7, 7, 1, 45.00, 32.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (88, 37, 9, 9, 7, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (89, 38, 5, 5, 2, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (90, 39, 8, 8, 7, 16.00, 11.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (91, 39, 6, 6, 3, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (92, 40, 8, 8, 5, 16.00, 11.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (93, 40, 2, 2, 1, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (94, 41, 2, 2, 6, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (95, 41, 9, 9, 9, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (96, 41, 1, 1, 14, 12.00, 8.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (97, 42, 2, 2, 5, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (98, 42, 4, 4, 2, 3.50, 2.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (99, 43, 6, 6, 9, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (100, 43, 9, 9, 3, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (101, 44, 10, 10, 9, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (102, 45, 9, 9, 5, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (103, 45, 10, 10, 4, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (104, 45, 8, 8, 4, 16.00, 11.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (105, 45, 6, 6, 6, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (106, 46, 1, 1, 10, 12.00, 8.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (107, 46, 2, 2, 7, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (108, 47, 11, 11, 2, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (109, 47, 5, 5, 8, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (110, 47, 6, 6, 3, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (111, 48, 10, 10, 1, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (112, 48, 7, 7, 5, 45.00, 32.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (113, 48, 5, 5, 4, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (114, 49, 6, 6, 9, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (115, 49, 10, 10, 1, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (116, 49, 5, 5, 2, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (117, 49, 2, 2, 5, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (118, 50, 6, 6, 5, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (119, 51, 7, 7, 10, 45.00, 32.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (120, 51, 9, 9, 3, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (121, 51, 4, 4, 2, 3.50, 2.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (122, 51, 10, 10, 9, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (123, 52, 11, 11, 8, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (124, 53, 8, 8, 8, 16.00, 11.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (125, 54, 1, 1, 18, 12.00, 8.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (126, 54, 9, 9, 9, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (127, 54, 2, 2, 2, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (128, 55, 5, 5, 8, 10.00, 7.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (129, 55, 11, 11, 16, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (130, 55, 10, 10, 7, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (131, 56, 2, 2, 6, 9.00, 6.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (132, 56, 4, 4, 10, 3.50, 2.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (133, 57, 9, 9, 5, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (134, 58, 9, 9, 2, 110.00, 80.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (135, 58, 11, 11, 18, 3.00, 1.80);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (136, 58, 10, 10, 4, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (137, 59, 10, 10, 8, 8.00, 5.00);
INSERT INTO sale_items (id, sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (138, 60, 4, 4, 18, 3.50, 2.00);

-- keep the auto-increment counters in step with the data above
SELECT setval(pg_get_serial_sequence('users','id'), (SELECT MAX(id) FROM users));
SELECT setval(pg_get_serial_sequence('suppliers','id'), (SELECT MAX(id) FROM suppliers));
SELECT setval(pg_get_serial_sequence('medicines','id'), (SELECT MAX(id) FROM medicines));
SELECT setval(pg_get_serial_sequence('batches','id'), (SELECT MAX(id) FROM batches));
SELECT setval(pg_get_serial_sequence('sales','id'), (SELECT MAX(id) FROM sales));
SELECT setval(pg_get_serial_sequence('sale_items','id'), (SELECT MAX(id) FROM sale_items));
SELECT setval('invoice_seq', 60);

COMMIT;
