using System.Data;
using System.Text.Json;
using Npgsql;

namespace MediStock
{
    /// <summary>Settings from config.json.</summary>
    public class AppConfig
    {
        public string Host { get; set; } = "localhost";
        public int Port { get; set; } = 5432;
        public string Database { get; set; } = "medistock";
        public string User { get; set; } = "postgres";
        public string Password { get; set; } = "";
        public int ExpiryWarningDays { get; set; } = 90;
        public string PgBin { get; set; } = "";

        // ---- online / hosted PostgreSQL (Neon, Supabase, ...) ----
        /// <summary>Optional. Paste the postgresql://user:password@host/dbname URL from your hosting provider here;
        /// it fills Host, Port, Database, User, Password, turns SSL on and skips CREATE DATABASE.</summary>
        public string ConnectionUrl { get; set; } = "";
        /// <summary>Disable, Prefer (default, fine for local) or Require (needed by online servers).</summary>
        public string SslMode { get; set; } = "Prefer";
        /// <summary>true = create the database if missing (local PostgreSQL). Hosted servers give you a ready database: use false.</summary>
        public bool CreateDatabase { get; set; } = true;
        public bool SeedDemoData { get; set; } = false;
        public string ShopName { get; set; } = "MediStock Pharmacy";
        public string ShopAddress { get; set; } = "";
        public string ShopPhone { get; set; } = "";

        public static AppConfig Load()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "config.json");
            if (!File.Exists(path))
                throw new FileNotFoundException("config.json not found: " + path);
            var cfg = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(path)) ?? new AppConfig();
            cfg.ApplyConnectionUrl();
            return cfg;
        }

        void ApplyConnectionUrl()
        {
            if (string.IsNullOrWhiteSpace(ConnectionUrl)) return;
            Uri u;
            try { u = new Uri(ConnectionUrl.Trim()); }
            catch (UriFormatException) { throw new FormatException("ConnectionUrl in config.json is not a valid postgresql://user:password@host/database URL"); }
            string[] cred = u.UserInfo.Split(new[] { ':' }, 2);
            User = Uri.UnescapeDataString(cred[0]);
            Password = cred.Length > 1 ? Uri.UnescapeDataString(cred[1]) : "";
            Host = u.Host;
            Port = u.Port > 0 ? u.Port : 5432;
            string name = u.AbsolutePath.Trim('/');
            if (name.Length > 0) Database = name;
            SslMode = u.Query.IndexOf("sslmode=disable", StringComparison.OrdinalIgnoreCase) >= 0 ? "Disable" : "Require";
            CreateDatabase = false;
        }
    }

    /// <summary>Data layer: PostgreSQL connection and small helpers. Use @p0, @p1 ... as SQL parameters.</summary>
    public static class Db
    {
        public static AppConfig Cfg = new AppConfig();

        public static string ConnStr(string database = null)
        {
            var b = new NpgsqlConnectionStringBuilder
            {
                Host = Cfg.Host,
                Port = Cfg.Port,
                Database = database ?? Cfg.Database,
                Username = Cfg.User,
                Password = Cfg.Password,
                Timeout = 20          // online servers can take a moment to wake up
            };
            SslMode mode;
            if (!Enum.TryParse(Cfg.SslMode, true, out mode)) mode = SslMode.Prefer;
            b.SslMode = mode;
            if (mode == SslMode.Require) b.TrustServerCertificate = true;
            return b.ToString();
        }

        public static NpgsqlConnection Open(string database = null)
        {
            var c = new NpgsqlConnection(ConnStr(database));
            c.Open();
            return c;
        }

        static void Bind(NpgsqlCommand cmd, object[] p)
        {
            for (int i = 0; i < p.Length; i++)
                cmd.Parameters.AddWithValue("p" + i, p[i] ?? DBNull.Value);
        }

        public static DataTable Query(string sql, params object[] p)
        {
            using var c = Open();
            using var cmd = new NpgsqlCommand(sql, c);
            Bind(cmd, p);
            using var da = new NpgsqlDataAdapter(cmd);
            var dt = new DataTable();
            da.Fill(dt);
            return dt;
        }

        public static int Exec(string sql, params object[] p)
        {
            using var c = Open();
            using var cmd = new NpgsqlCommand(sql, c);
            Bind(cmd, p);
            return cmd.ExecuteNonQuery();
        }

        public static object Scalar(string sql, params object[] p)
        {
            using var c = Open();
            using var cmd = new NpgsqlCommand(sql, c);
            Bind(cmd, p);
            return cmd.ExecuteScalar();
        }
    }
}
