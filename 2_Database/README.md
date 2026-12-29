# MediStock - Database

**DBMS:** PostgreSQL 14+ (tested on 16) | **Database name:** `medistock` | **Tables:** 6 | **Sample data:** 12 medicines, 15 batches, 4 suppliers, 60 sales (138 bill lines), 2 users

| File | Purpose |
|---|---|
| `medistock_database.sql` | **The database**: tables + sample data. Load it into PostgreSQL (see below). It replaces any existing data in that database. |
| `schema_only.sql` | Tables only, no data. |
| `MediStock_ERD.png` | Entity-relationship diagram. |
| `MediStock_Database_Preview.xlsx` | Read-only Excel snapshot, one sheet per table - open it without installing anything. |
| `README.md` | This guide. |

Sample logins stored in the data: `admin` / `admin123` (owner) and `rahim` / `sales123` (salesman).
Passwords are saved only as salted PBKDF2-SHA256 hashes.

## Three ways to look at it
**A. No installation:** open `MediStock_Database_Preview.xlsx` and `MediStock_ERD.png`.

**B. In PostgreSQL (pgAdmin 4):**
1. Right-click **Databases > Create > Database...**, name it `medistock`, Save.
2. Right-click the new database > **Query Tool**, open `medistock_database.sql` (folder icon), press **F5**.
3. Browse `medistock > Schemas > public > Tables`; right-click a table > **View/Edit Data > All Rows**.

Command line alternative:
`psql -U postgres -c "CREATE DATABASE medistock"` then `psql -U postgres -d medistock -f medistock_database.sql`

**C. On an online server** (for example the free Neon PostgreSQL at neon.com): create a project, then connect pgAdmin / DBeaver /
psql to it with the host, database, user and password the host gives you, and run `medistock_database.sql` there.
Anyone with those connection details can then browse the data from any computer with internet.
To give someone view-only access, create a read-only login (if your host allows SQL roles; use your own database name):
```sql
CREATE ROLE viewer LOGIN PASSWORD 'choose-a-password';
GRANT CONNECT ON DATABASE medistock TO viewer;
GRANT USAGE ON SCHEMA public TO viewer;
GRANT SELECT ON ALL TABLES IN SCHEMA public TO viewer;
```

The sample dates are stored relative to the day the file is loaded ("expires in 60 days", "sold 5 days ago"),
so the expiry alerts and reports always look current.

## Tables
| Table | Purpose | Key columns |
|---|---|---|
| `users` | Accounts and roles | `username` (unique), `password_hash`, `role` (owner / salesman) |
| `suppliers` | Medicine suppliers | `name` (unique), `phone`, `address` |
| `medicines` | Catalogue | `name` (unique), `generic_name`, `barcode` (unique), `sell_price`, `reorder_level` |
| `batches` | Stock in, with expiry | `medicine_id` -> medicines, `supplier_id` -> suppliers, `batch_no`, `quantity`, `cost_price`, `expiry_date` |
| `sales` | One row per bill | `invoice_no` (unique), `user_id` -> users, `subtotal`, `discount`, `total`, `created_at` |
| `sale_items` | Bill lines | `sale_id` -> sales, `medicine_id` -> medicines, `batch_id` -> batches, `quantity`, `unit_price`, `cost_price` |

## Rules enforced by the database
- Primary keys, foreign keys, and unique names / barcodes / invoice numbers / (medicine, batch no).
- `CHECK` constraints: quantity >= 0, prices >= 0, role in (owner, salesman), discount >= 0.
- Indexes on batch expiry, sale date and sale items for fast reports.

## Business rules in the application
- **FEFO:** a bill takes stock from the batch that expires first. Expired batches are never sold.
- A bill is saved in **one transaction**: if any item is short of stock, nothing is saved.
- `sale_items` stores the cost price at the time of sale, so profit reports stay correct if prices change later.

## Handy queries
```sql
-- stock per medicine (expired batches excluded)
SELECT m.name, COALESCE(SUM(b.quantity) FILTER (WHERE b.expiry_date >= CURRENT_DATE),0) AS in_stock
FROM medicines m LEFT JOIN batches b ON b.medicine_id = m.id GROUP BY m.name ORDER BY m.name;

-- batches expiring within 90 days
SELECT m.name, b.batch_no, b.quantity, b.expiry_date
FROM batches b JOIN medicines m ON m.id = b.medicine_id
WHERE b.quantity > 0 AND b.expiry_date BETWEEN CURRENT_DATE AND CURRENT_DATE + 90 ORDER BY b.expiry_date;

-- sales per day
SELECT created_at::date AS day, COUNT(*) AS bills, SUM(total) AS revenue FROM sales GROUP BY 1 ORDER BY 1 DESC;
```

## Related folders
- `3_Backup`: ready-made backup files of this same database (`medistock.backup` for pgAdmin, `medistock.msbak` for the application).
- `1_SourceCode`: the Visual Studio project.
