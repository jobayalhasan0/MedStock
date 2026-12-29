# MediStock - Pharmacy Stock & Billing (C# WinForms + PostgreSQL)

Architecture: `UI/` (presentation) -> `Logic/` (business rules) -> `Data/` (PostgreSQL via Npgsql)

## Setup
1. Install **Visual Studio 2022** with the ".NET desktop development" workload.
2. Install **PostgreSQL** (note the password you set for the `postgres` user; default port 5432).
3. Open `MediStock.sln`.
4. Open `config.json` and set `"Password"` to your PostgreSQL password.
5. Press **F5**. On first run the app creates the database, tables and an admin account automatically.
6. Sign in with `admin` / `admin123`, then create your own owner account in **Users** and deactivate `admin`.

`"SeedDemoData": true` loads the full sample data (12 medicines, 60 sales, alerts) into PostgreSQL on the first run. Set it to `false` for a real shop.
Already ran an older version? Its database only has the small old sample. In pgAdmin right-click the `medistock` database > Delete, then press F5 again (or load `medistock_database.sql` from the `2_Database` folder in the Query Tool).

## Keep the database online (so your teacher needs no PostgreSQL installed)
Use a free hosted PostgreSQL such as **Neon** (neon.com - free plan, no credit card). The app works with it unchanged.

1. Sign up at neon.com and create a project (pick the region closest to you).
2. Open the project's **Connect** panel and copy the connection string. It looks like
   `postgresql://USER:PASSWORD@HOST.neon.tech/DBNAME?sslmode=require`
3. Open `config.json` and paste it into `"ConnectionUrl"` (leave the other database fields alone):
   ```json
   "ConnectionUrl": "postgresql://USER:PASSWORD@HOST.neon.tech/DBNAME?sslmode=require",
   ```
   (`config.online.example.json` shows a minimal file.)
4. Run the app once. It creates the tables and loads the sample data **in the online database**.
5. Send your teacher the exe + this `config.json`. He only needs an internet connection.

Notes
- On the free plan the server sleeps after about 5 minutes without use; the first connection after that can take a few seconds.
- The URL contains the password: share the files only with your teacher, and reset the password (or delete the project) after grading.
- To look at the tables online: connect pgAdmin / DBeaver / any PostgreSQL client with the same host, database, user and password.

## Dark mode
Click **Dark mode / Light mode** at the bottom of the sidebar. Your choice is remembered
(`%AppData%\MediStock\settings.json`). If a bill is in progress you are asked first, because the screen is rebuilt.

## The database
The database is delivered **separately** in the `2_Database` folder (SQL file, ER diagram, Excel preview, guide), and a ready-made backup is in `3_Backup`.
You do not have to load it by hand: on first run the app creates the `medistock` database, the tables and the same
sample data by itself. If you prefer to load the delivered SQL file yourself, do it before the first run (into a
database named `medistock`, or change `"Database"` in `config.json`); the app then simply uses what is there.

## Features
- Dashboard: today's sales, expired / expiring / low-stock alerts
- Billing: search or scan barcode, automatic FEFO stock deduction, printable invoice
- Stock: medicines, batches (with expiry), suppliers
- Reports (owner): daily / monthly sales and profit, best sellers, dead stock
- Backup (owner): encrypted local backup and restore
- Users (owner): owner and salesman roles

## Backup / restore
Needs `pg_dump.exe` / `pg_restore.exe`. If they are not found, set `"PgBin"` in `config.json`,
e.g. `"PgBin": "C:\\Program Files\\PostgreSQL\\16\\bin"`.

## Publish a single .exe
Build > Publish Selection > Folder > Target runtime `win-x64`, Self-contained, "Produce single file".
Keep `config.json` next to the exe.

## Re-theming
All colours and fonts are in `Theme` (top of `UI/Ui.cs`).
