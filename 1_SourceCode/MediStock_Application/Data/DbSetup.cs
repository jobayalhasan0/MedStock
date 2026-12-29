using Npgsql;

namespace MediStock
{
    /// <summary>Creates the database, tables and the default owner account automatically when the app starts.</summary>
    public static class DbSetup
    {
        const string Schema = """
CREATE TABLE IF NOT EXISTS users (
  id SERIAL PRIMARY KEY,
  username VARCHAR(50) UNIQUE NOT NULL,
  full_name VARCHAR(100) NOT NULL,
  password_hash TEXT NOT NULL,
  role VARCHAR(10) NOT NULL CHECK (role IN ('owner','salesman')),
  is_active BOOLEAN NOT NULL DEFAULT TRUE,
  created_at TIMESTAMP NOT NULL DEFAULT now()
);
CREATE TABLE IF NOT EXISTS suppliers (
  id SERIAL PRIMARY KEY,
  name VARCHAR(120) UNIQUE NOT NULL,
  phone VARCHAR(30),
  address TEXT
);
CREATE TABLE IF NOT EXISTS medicines (
  id SERIAL PRIMARY KEY,
  name VARCHAR(120) UNIQUE NOT NULL,
  generic_name VARCHAR(120),
  barcode VARCHAR(60) UNIQUE,
  sell_price NUMERIC(10,2) NOT NULL CHECK (sell_price >= 0),
  reorder_level INTEGER NOT NULL DEFAULT 10 CHECK (reorder_level >= 0),
  is_active BOOLEAN NOT NULL DEFAULT TRUE
);
CREATE TABLE IF NOT EXISTS batches (
  id SERIAL PRIMARY KEY,
  medicine_id INTEGER NOT NULL REFERENCES medicines(id),
  supplier_id INTEGER REFERENCES suppliers(id),
  batch_no VARCHAR(60) NOT NULL,
  quantity INTEGER NOT NULL CHECK (quantity >= 0),
  cost_price NUMERIC(10,2) NOT NULL CHECK (cost_price >= 0),
  expiry_date DATE NOT NULL,
  received_at TIMESTAMP NOT NULL DEFAULT now(),
  UNIQUE (medicine_id, batch_no)
);
CREATE INDEX IF NOT EXISTS idx_batches_med_exp ON batches (medicine_id, expiry_date);
CREATE INDEX IF NOT EXISTS idx_batches_exp ON batches (expiry_date);
CREATE SEQUENCE IF NOT EXISTS invoice_seq;
CREATE TABLE IF NOT EXISTS sales (
  id SERIAL PRIMARY KEY,
  invoice_no VARCHAR(30) UNIQUE NOT NULL,
  user_id INTEGER NOT NULL REFERENCES users(id),
  customer_name VARCHAR(100),
  subtotal NUMERIC(12,2) NOT NULL,
  discount NUMERIC(12,2) NOT NULL DEFAULT 0 CHECK (discount >= 0),
  total NUMERIC(12,2) NOT NULL,
  created_at TIMESTAMP NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS idx_sales_created ON sales (created_at);
CREATE TABLE IF NOT EXISTS sale_items (
  id SERIAL PRIMARY KEY,
  sale_id INTEGER NOT NULL REFERENCES sales(id) ON DELETE CASCADE,
  medicine_id INTEGER NOT NULL REFERENCES medicines(id),
  batch_id INTEGER NOT NULL REFERENCES batches(id),
  quantity INTEGER NOT NULL CHECK (quantity > 0),
  unit_price NUMERIC(10,2) NOT NULL,
  cost_price NUMERIC(10,2) NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_items_sale ON sale_items (sale_id);
CREATE INDEX IF NOT EXISTS idx_items_med ON sale_items (medicine_id);
""";

        public static void EnsureAll()
        {
            // 1) Create the database if it does not exist (skipped for hosted servers: they give you a ready database)
            if (Db.Cfg.CreateDatabase)
            using (var c = Db.Open("postgres"))
            {
                bool exists;
                using (var cmd = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname=@n", c))
                {
                    cmd.Parameters.AddWithValue("n", Db.Cfg.Database);
                    exists = cmd.ExecuteScalar() != null;
                }
                if (!exists)
                {
                    string quoted = "\"" + Db.Cfg.Database.Replace("\"", "\"\"") + "\"";
                    using var create = new NpgsqlCommand("CREATE DATABASE " + quoted, c);
                    create.ExecuteNonQuery();
                }
            }
            // 2) Create the tables
            Db.Exec(Schema);
            // 3) Sample data (only the first time, when SeedDemoData is true in config.json and no medicines exist yet)
            if (Db.Cfg.SeedDemoData && Db.Query("SELECT 1 FROM medicines LIMIT 1").Rows.Count == 0)
                SeedDemo();
            // 4) Create the default owner if none exists
            if (Db.Query("SELECT 1 FROM users WHERE role='owner' LIMIT 1").Rows.Count == 0)
                Db.Exec("INSERT INTO users (username, full_name, password_hash, role) VALUES ('admin','Shop Owner',@p0,'owner')",
                        Auth.Hash("admin123"));
        }

        /// <summary>Loads Data/seed_data.sql (embedded in the exe): 12 medicines, batches, suppliers, 60 sales over the last 30 days.
        /// It runs as one command, so it is all-or-nothing, and a problem here never stops the app from starting.</summary>
        static void SeedDemo()
        {
            try
            {
                var asm = System.Reflection.Assembly.GetExecutingAssembly();
                using (Stream stream = asm.GetManifestResourceStream("seed_data.sql"))
                {
                    if (stream == null) return;
                    using (var reader = new StreamReader(stream, System.Text.Encoding.UTF8))
                        Db.Exec(reader.ReadToEnd());
                }
            }
            catch
            {
                // sample data is optional
            }
        }
    }
}
