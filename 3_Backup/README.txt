MEDISTOCK - DATABASE BACKUP
===========================

Two backup files of the same database (a snapshot of the sample data, made with PostgreSQL 16 on 28 December 2026):

1) medistock.backup      - native PostgreSQL backup (pg_dump custom format)
2) medistock.msbak       - backup made by the MediStock application itself (encrypted)
                           password:  backup123

Each contains 6 tables: users, suppliers, medicines, batches, sales, sale_items
(12 medicines, 15 batches, 60 sales, 138 bill lines, 2 users).

Note: the stock expiry dates in the snapshot are fixed. Expired / expiring-soon alerts are always calculated
from today's date, so they change as time passes. Sales dates are also fixed (the last 30 days before the snapshot).

The backup files need PostgreSQL 16 or newer to restore. With an older PostgreSQL, load
2_Database\medistock_database.sql instead (works on PostgreSQL 14 and newer).


HOW TO RESTORE medistock.backup  (pgAdmin 4)
--------------------------------------------
1. Right-click Databases > Create > Database...   name: medistock   (or any empty database)
2. Right-click that database > Restore...
3. Format: Custom or tar     Filename: choose medistock.backup
4. Switch "Do not save: Owner" ON (important if your login is not "postgres")
5. Press Restore, then refresh the Tables list.

Command line:
   createdb -U postgres medistock
   pg_restore -U postgres --no-owner -d medistock medistock.backup


HOW TO RESTORE medistock.msbak  (in the application)
----------------------------------------------------
1. Start MediStock and sign in as the owner (admin / admin123).
2. Open the "Backup" page > "Restore" box.
3. Choose the .msbak file, type the password (backup123) and press Restore.
   All current data is replaced by the backup. Sign in again afterwards.
(The application needs pg_restore.exe from your PostgreSQL installation; set "PgBin" in config.json if it is not found.)


HOW TO MAKE A NEW BACKUP
------------------------
Application: Backup page > "Back up", choose a folder (for example a USB drive), type a password, press "Back up now".
