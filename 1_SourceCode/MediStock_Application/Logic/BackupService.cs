using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Npgsql;

namespace MediStock
{
    /// <summary>Local encrypted backup / restore (pg_dump / pg_restore + AES-GCM). No cloud needed.</summary>
    public static class BackupService
    {
        static readonly byte[] Magic = Encoding.ASCII.GetBytes("MSBK1");

        static string Tool(string name)
        {
            string exe = name + ".exe";
            if (!string.IsNullOrWhiteSpace(Db.Cfg.PgBin))
            {
                string p = Path.Combine(Db.Cfg.PgBin, exe);
                if (File.Exists(p)) return p;
            }
            // Search PATH
            foreach (string dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            {
                try
                {
                    string p = Path.Combine(dir.Trim(), exe);
                    if (File.Exists(p)) return p;
                }
                catch { }
            }
            // Default PostgreSQL install folder
            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PostgreSQL");
            if (Directory.Exists(root))
            {
                foreach (string v in Directory.GetDirectories(root).OrderByDescending(x => x))
                {
                    string p = Path.Combine(v, "bin", exe);
                    if (File.Exists(p)) return p;
                }
            }
            throw new BusinessException(exe + " not found. Set PgBin in config.json to your PostgreSQL bin folder.");
        }

        static ProcessStartInfo Psi(string tool)
        {
            var psi = new ProcessStartInfo(tool)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            psi.Environment["PGPASSWORD"] = Db.Cfg.Password;
            psi.Environment["PGSSLMODE"] = Db.Cfg.SslMode.ToLowerInvariant();   // online servers need "require"
            psi.ArgumentList.Add("-w");
            psi.ArgumentList.Add("-h"); psi.ArgumentList.Add(Db.Cfg.Host);
            psi.ArgumentList.Add("-p"); psi.ArgumentList.Add(Db.Cfg.Port.ToString());
            psi.ArgumentList.Add("-U"); psi.ArgumentList.Add(Db.Cfg.User);
            return psi;
        }

        public static string Backup(User actor, string folder, string password)
        {
            Auth.RequireOwner(actor);
            if ((password ?? "").Length < 6) throw new BusinessException("Backup password must be at least 6 characters");
            Directory.CreateDirectory(folder);

            var psi = Psi(Tool("pg_dump"));
            psi.ArgumentList.Add("-F"); psi.ArgumentList.Add("c");
            psi.ArgumentList.Add(Db.Cfg.Database);
            using var proc = Process.Start(psi);
            var errTask = proc.StandardError.ReadToEndAsync();
            using var ms = new MemoryStream();
            proc.StandardOutput.BaseStream.CopyTo(ms);
            proc.WaitForExit();
            if (proc.ExitCode != 0)
                throw new BusinessException("Backup failed: " + errTask.Result);

            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] nonce = RandomNumberGenerator.GetBytes(12);
            byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 200000, HashAlgorithmName.SHA256, 32);
            byte[] plain = ms.ToArray();
            byte[] cipher = new byte[plain.Length];
            byte[] tag = new byte[16];
            using (var aes = new AesGcm(key, 16))
                aes.Encrypt(nonce, plain, cipher, tag);

            string path = Path.Combine(folder, "medistock_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".msbak");
            using (var fs = File.Create(path))
            {
                fs.Write(Magic); fs.Write(salt); fs.Write(nonce); fs.Write(tag); fs.Write(cipher);
            }
            return path;
        }

        public static void Restore(User actor, string path, string password)
        {
            Auth.RequireOwner(actor);
            byte[] blob = File.ReadAllBytes(path);
            if (blob.Length < Magic.Length + 44 || !blob.Take(Magic.Length).SequenceEqual(Magic))
                throw new BusinessException("This is not a MediStock backup file");
            int o = Magic.Length;
            byte[] salt = blob[o..(o + 16)]; o += 16;
            byte[] nonce = blob[o..(o + 12)]; o += 12;
            byte[] tag = blob[o..(o + 16)]; o += 16;
            byte[] cipher = blob[o..];
            byte[] key = Rfc2898DeriveBytes.Pbkdf2(password ?? "", salt, 200000, HashAlgorithmName.SHA256, 32);
            byte[] plain = new byte[cipher.Length];
            try
            {
                using var aes = new AesGcm(key, 16);
                aes.Decrypt(nonce, cipher, tag, plain);
            }
            catch (CryptographicException)
            {
                throw new BusinessException("Wrong password, or the file is damaged");
            }

            string tmp = Path.Combine(Path.GetTempPath(), "medistock_restore_" + Guid.NewGuid().ToString("N") + ".dump");
            try
            {
                File.WriteAllBytes(tmp, plain);
                NpgsqlConnection.ClearAllPools();      // release the app's own connections
                var psi = Psi(Tool("pg_restore"));
                psi.ArgumentList.Add("--clean"); psi.ArgumentList.Add("--if-exists"); psi.ArgumentList.Add("--no-owner");
                psi.ArgumentList.Add("-d"); psi.ArgumentList.Add(Db.Cfg.Database);
                psi.ArgumentList.Add(tmp);
                using var proc = Process.Start(psi);
                var errTask = proc.StandardError.ReadToEndAsync();
                proc.StandardOutput.ReadToEnd();
                proc.WaitForExit();
                if (proc.ExitCode != 0)
                    throw new BusinessException("Restore failed: " + errTask.Result);
            }
            finally
            {
                try { File.Delete(tmp); } catch { }
            }
        }
    }

    /// <summary>Printable invoice (HTML). Opens in the browser and shows the print dialog automatically.</summary>
    public static class InvoiceHtml
    {
        static string E(string s) { return System.Net.WebUtility.HtmlEncode(s ?? ""); }

        const string Css = "body{font-family:Arial,sans-serif;max-width:380px;margin:20px auto;font-size:14px}"
            + "h2,p{text-align:center;margin:2px}table{width:100%;border-collapse:collapse;margin-top:10px}"
            + "th,td{padding:4px 2px;border-bottom:1px dashed #999}.r{text-align:right}.t td{font-weight:bold;border:none}";

        public static string Build(InvoiceData inv)
        {
            var sb = new StringBuilder();
            sb.Append("<!doctype html><html><head><meta charset=\"utf-8\"><title>").Append(E(inv.InvoiceNo)).Append("</title><style>")
              .Append(Css).Append("</style></head><body>");
            sb.Append("<h2>").Append(E(Db.Cfg.ShopName)).Append("</h2><p>").Append(E(Db.Cfg.ShopAddress)).Append("</p><p>")
              .Append(E(Db.Cfg.ShopPhone)).Append("</p><hr>");
            sb.Append("<p>Invoice: ").Append(E(inv.InvoiceNo)).Append("<br>Date: ").Append(inv.CreatedAt.ToString("yyyy-MM-dd HH:mm"))
              .Append("<br>Customer: ").Append(E(string.IsNullOrEmpty(inv.Customer) ? "-" : inv.Customer))
              .Append("<br>Cashier: ").Append(E(inv.Cashier)).Append("</p>");
            sb.Append("<table><tr><th align=\"left\">Medicine</th><th class=\"r\">Qty</th><th class=\"r\">Price</th><th class=\"r\">Total</th></tr>");
            foreach (System.Data.DataRow r in inv.Lines.Rows)
                sb.Append("<tr><td>").Append(E((string)r["name"])).Append("</td><td class=\"r\">").Append((int)r["qty"])
                  .Append("</td><td class=\"r\">").Append(((decimal)r["unit_price"]).ToString("N2"))
                  .Append("</td><td class=\"r\">").Append(((decimal)r["line_total"]).ToString("N2")).Append("</td></tr>");
            sb.Append("<tr class=\"t\"><td colspan=\"3\" class=\"r\">Subtotal</td><td class=\"r\">").Append(inv.Subtotal.ToString("N2")).Append("</td></tr>");
            sb.Append("<tr class=\"t\"><td colspan=\"3\" class=\"r\">Discount</td><td class=\"r\">").Append(inv.Discount.ToString("N2")).Append("</td></tr>");
            sb.Append("<tr class=\"t\"><td colspan=\"3\" class=\"r\">TOTAL (&#2547;)</td><td class=\"r\">").Append(inv.Total.ToString("N2")).Append("</td></tr></table>");
            sb.Append("<p>Thank you!</p><script>window.onload=function(){window.print()}</script></body></html>");
            return sb.ToString();
        }

        public static string SaveAndOpen(InvoiceData inv)
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "MediStock", "invoices");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, inv.InvoiceNo + ".html");
            File.WriteAllText(path, Build(inv), new UTF8Encoding(false));
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            return path;
        }
    }
}
