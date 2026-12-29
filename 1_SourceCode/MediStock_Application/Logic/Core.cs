using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using Npgsql;

namespace MediStock
{
    /// <summary>An error that is safe to show to the user (bad input, insufficient stock, no permission, ...).</summary>
    public class BusinessException : Exception
    {
        public BusinessException(string message) : base(message) { }
    }

    public class User
    {
        public int Id;
        public string Username;
        public string FullName;
        public string Role;
        public bool IsOwner { get { return Role == "owner"; } }
    }

    /// <summary>Input validation helpers.</summary>
    public static class Val
    {
        public static int Int(string s, string label, int min = int.MinValue)
        {
            if (!int.TryParse((s ?? "").Trim(), out int n))
                throw new BusinessException(label + " must be a whole number");
            if (n < min)
                throw new BusinessException(label + " must be at least " + min);
            return n;
        }

        public static decimal Money(string s, string label)
        {
            if (!decimal.TryParse((s ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal d))
                throw new BusinessException(label + " must be a number");
            if (d < 0)
                throw new BusinessException(label + " cannot be negative");
            return Math.Round(d, 2);
        }

        public static DateOnly Date(string s, string label)
        {
            if (!DateOnly.TryParseExact((s ?? "").Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly d))
                throw new BusinessException(label + " must use the format YYYY-MM-DD (e.g. 2027-05-31)");
            return d;
        }
    }

    public static class Auth
    {
        public static string Hash(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] h = Rfc2898DeriveBytes.Pbkdf2(password, salt, 200000, HashAlgorithmName.SHA256, 32);
            return Convert.ToHexString(salt) + "$" + Convert.ToHexString(h);
        }

        static bool Verify(string password, string stored)
        {
            string[] parts = stored.Split('$');
            byte[] salt = Convert.FromHexString(parts[0]);
            byte[] expected = Convert.FromHexString(parts[1]);
            byte[] h = Rfc2898DeriveBytes.Pbkdf2(password, salt, 200000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(h, expected);
        }

        public static void RequireOwner(User actor)
        {
            if (actor == null || !actor.IsOwner)
                throw new BusinessException("Only the owner can do this");
        }

        public static User Login(string username, string password)
        {
            DataTable dt = Db.Query("SELECT id, username, full_name, password_hash, role, is_active FROM users WHERE username=@p0",
                                    (username ?? "").Trim());
            if (dt.Rows.Count == 0)
                throw new BusinessException("Incorrect username or password");
            DataRow r = dt.Rows[0];
            if (!(bool)r["is_active"] || !Verify(password ?? "", (string)r["password_hash"]))
                throw new BusinessException("Incorrect username or password");
            return new User { Id = (int)r["id"], Username = (string)r["username"], FullName = (string)r["full_name"], Role = (string)r["role"] };
        }

        public static void CreateUser(User actor, string username, string fullName, string password, string role)
        {
            RequireOwner(actor);
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(fullName))
                throw new BusinessException("Username and full name are required");
            if ((password ?? "").Length < 6)
                throw new BusinessException("Password must be at least 6 characters");
            if (role != "owner" && role != "salesman")
                throw new BusinessException("Role must be owner or salesman");
            try
            {
                Db.Exec("INSERT INTO users (username, full_name, password_hash, role) VALUES (@p0,@p1,@p2,@p3)",
                        username.Trim(), fullName.Trim(), Hash(password), role);
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                throw new BusinessException("This username already exists");
            }
        }

        public static DataTable ListUsers(User actor)
        {
            RequireOwner(actor);
            return Db.Query("SELECT id, username, full_name, role, is_active FROM users ORDER BY id");
        }

        public static void SetActive(User actor, int userId, bool active)
        {
            RequireOwner(actor);
            if (userId == actor.Id && !active)
                throw new BusinessException("You cannot deactivate your own account");
            Db.Exec("UPDATE users SET is_active=@p0 WHERE id=@p1", active, userId);
        }
    }

    /// <summary>Medicine, supplier, batch (stock in).</summary>
    public static class Catalog
    {
        public static DataTable ListSuppliers()
        {
            return Db.Query("SELECT id, name, phone, address FROM suppliers ORDER BY name");
        }

        public static void AddSupplier(User actor, string name, string phone, string address)
        {
            Auth.RequireOwner(actor);
            if (string.IsNullOrWhiteSpace(name))
                throw new BusinessException("Supplier name is required");
            try
            {
                Db.Exec("INSERT INTO suppliers (name, phone, address) VALUES (@p0,@p1,@p2)",
                        name.Trim(), Nz(phone), Nz(address));
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                throw new BusinessException("This supplier already exists");
            }
        }

        static string Nz(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }

        public static DataTable Search(string term)
        {
            term = (term ?? "").Trim();
            return Db.Query(@"
                SELECT m.id, m.name, COALESCE(m.generic_name,'') AS generic_name, COALESCE(m.barcode,'') AS barcode,
                       m.sell_price, m.reorder_level,
                       COALESCE(SUM(b.quantity) FILTER (WHERE b.expiry_date >= CURRENT_DATE), 0)::int AS stock
                FROM medicines m LEFT JOIN batches b ON b.medicine_id = m.id
                WHERE m.is_active AND (m.name ILIKE @p0 OR m.generic_name ILIKE @p0 OR m.barcode = @p1)
                GROUP BY m.id ORDER BY m.name LIMIT 200", "%" + term + "%", term);
        }

        public static int AddMedicine(User actor, string name, string generic, string barcode, string price, string reorder)
        {
            Auth.RequireOwner(actor);
            if (string.IsNullOrWhiteSpace(name))
                throw new BusinessException("Medicine name is required");
            decimal p = Val.Money(price, "Price");
            int re = Val.Int(reorder, "Reorder level", 0);
            try
            {
                return Convert.ToInt32(Db.Scalar(
                    "INSERT INTO medicines (name, generic_name, barcode, sell_price, reorder_level) VALUES (@p0,@p1,@p2,@p3,@p4) RETURNING id",
                    name.Trim(), Nz(generic), Nz(barcode), p, re));
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                throw new BusinessException("A medicine with this name or barcode already exists");
            }
        }

        public static void UpdateMedicine(User actor, int id, string name, string generic, string barcode, string price, string reorder)
        {
            Auth.RequireOwner(actor);
            if (string.IsNullOrWhiteSpace(name))
                throw new BusinessException("Medicine name is required");
            decimal p = Val.Money(price, "Price");
            int re = Val.Int(reorder, "Reorder level", 0);
            try
            {
                Db.Exec("UPDATE medicines SET name=@p0, generic_name=@p1, barcode=@p2, sell_price=@p3, reorder_level=@p4 WHERE id=@p5",
                        name.Trim(), Nz(generic), Nz(barcode), p, re, id);
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                throw new BusinessException("Another medicine already uses this name or barcode");
            }
        }

        public static void AddBatch(User actor, int medicineId, int? supplierId, string batchNo, string quantity, string costPrice, string expiry)
        {
            Auth.RequireOwner(actor);
            int qty = Val.Int(quantity, "Quantity", 1);
            decimal cost = Val.Money(costPrice, "Cost price");
            DateOnly exp = Val.Date(expiry, "Expiry date");
            if (string.IsNullOrWhiteSpace(batchNo))
                throw new BusinessException("Batch number is required");
            if (exp <= DateOnly.FromDateTime(DateTime.Today))
                throw new BusinessException("A batch that has expired (or expires today) cannot be added to stock");
            try
            {
                Db.Exec("INSERT INTO batches (medicine_id, supplier_id, batch_no, quantity, cost_price, expiry_date) VALUES (@p0,@p1,@p2,@p3,@p4,@p5)",
                        medicineId, supplierId.HasValue ? (object)supplierId.Value : null, batchNo.Trim(), qty, cost, exp);
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                throw new BusinessException("This batch number already exists for this medicine");
            }
        }

        public static DataTable ListBatches(int medicineId)
        {
            return Db.Query(@"
                SELECT b.id, b.batch_no, COALESCE(s.name,'') AS supplier, b.quantity, b.cost_price,
                       to_char(b.expiry_date,'YYYY-MM-DD') AS expiry_date, (b.expiry_date - CURRENT_DATE)::int AS days_left
                FROM batches b LEFT JOIN suppliers s ON s.id = b.supplier_id
                WHERE b.medicine_id = @p0 ORDER BY b.expiry_date, b.id", medicineId);
        }
    }

    public class DashboardData
    {
        public DataTable Expired, Expiring, Low;
        public int TodayBills, Days;
        public decimal TodayTotal;
    }

    public static class Dashboard
    {
        public static DashboardData Load()
        {
            int days = Db.Cfg.ExpiryWarningDays;
            var d = new DashboardData { Days = days };
            d.Expired = Db.Query(@"SELECT b.id, m.name, b.batch_no, b.quantity, to_char(b.expiry_date,'YYYY-MM-DD') AS expiry_date
                FROM batches b JOIN medicines m ON m.id=b.medicine_id
                WHERE b.quantity > 0 AND b.expiry_date < CURRENT_DATE ORDER BY b.expiry_date");
            d.Expiring = Db.Query(@"SELECT b.id, m.name, b.batch_no, b.quantity, (b.expiry_date - CURRENT_DATE)::int AS days_left
                FROM batches b JOIN medicines m ON m.id=b.medicine_id
                WHERE b.quantity > 0 AND b.expiry_date >= CURRENT_DATE AND b.expiry_date <= CURRENT_DATE + @p0
                ORDER BY b.expiry_date", days);
            d.Low = Db.Query(@"SELECT m.id, m.name, m.reorder_level,
                       COALESCE(SUM(b.quantity) FILTER (WHERE b.expiry_date >= CURRENT_DATE), 0)::int AS stock
                FROM medicines m LEFT JOIN batches b ON b.medicine_id = m.id
                WHERE m.is_active GROUP BY m.id
                HAVING COALESCE(SUM(b.quantity) FILTER (WHERE b.expiry_date >= CURRENT_DATE), 0) <= m.reorder_level
                ORDER BY stock, m.name");
            DataRow t = Db.Query("SELECT COUNT(*)::int AS bills, COALESCE(SUM(total),0) AS total FROM sales WHERE created_at::date = CURRENT_DATE").Rows[0];
            d.TodayBills = (int)t["bills"];
            d.TodayTotal = (decimal)t["total"];
            return d;
        }
    }

    public class InvoiceData
    {
        public string InvoiceNo, Customer, Cashier;
        public DateTime CreatedAt;
        public decimal Subtotal, Discount, Total;
        public DataTable Lines;   // name, qty, unit_price, line_total
    }

    public static class Billing
    {
        /// <summary>items = (medicineId, qty). Stock is deducted FEFO (earliest expiry first) automatically.
        /// Everything runs in one transaction: if any step fails, nothing is saved.</summary>
        public static int CreateSale(User actor, IEnumerable<(int MedicineId, int Qty)> items, string discountText, string customer)
        {
            var merged = new Dictionary<int, int>();
            foreach (var it in items)
            {
                if (it.Qty < 1) throw new BusinessException("Quantity must be at least 1");
                merged[it.MedicineId] = (merged.ContainsKey(it.MedicineId) ? merged[it.MedicineId] : 0) + it.Qty;
            }
            if (merged.Count == 0) throw new BusinessException("The bill has no items");
            decimal discount = Val.Money(string.IsNullOrWhiteSpace(discountText) ? "0" : discountText, "Discount");

            using var c = Db.Open();
            using var tx = c.BeginTransaction();      // Disposed without Commit = automatic rollback

            var plan = new List<(int Med, int Batch, int Qty, decimal Price, decimal Cost)>();
            decimal subtotal = 0;
            foreach (var kv in merged)
            {
                string name;
                decimal price;
                using (var cmd = new NpgsqlCommand("SELECT name, sell_price FROM medicines WHERE id=@id AND is_active", c, tx))
                {
                    cmd.Parameters.AddWithValue("id", kv.Key);
                    using var rd = cmd.ExecuteReader();
                    if (!rd.Read()) throw new BusinessException("Medicine not found");
                    name = rd.GetString(0);
                    price = rd.GetDecimal(1);
                }
                int need = kv.Value;
                using (var cmd = new NpgsqlCommand(
                    @"SELECT id, quantity, cost_price FROM batches
                      WHERE medicine_id=@id AND quantity > 0 AND expiry_date >= CURRENT_DATE
                      ORDER BY expiry_date, id FOR UPDATE", c, tx))
                {
                    cmd.Parameters.AddWithValue("id", kv.Key);
                    using var rd = cmd.ExecuteReader();
                    while (need > 0 && rd.Read())
                    {
                        int take = Math.Min(need, rd.GetInt32(1));
                        plan.Add((kv.Key, rd.GetInt32(0), take, price, rd.GetDecimal(2)));
                        need -= take;
                    }
                }
                if (need > 0)
                    throw new BusinessException(name + ": insufficient stock (" + (kv.Value - need) + " available excluding expired batches, " + kv.Value + " requested)");
                subtotal += price * kv.Value;
            }
            if (discount > subtotal)
                throw new BusinessException("Discount cannot be more than the bill total");
            decimal total = subtotal - discount;

            long seq;
            using (var cmd = new NpgsqlCommand("SELECT nextval('invoice_seq')", c, tx))
                seq = Convert.ToInt64(cmd.ExecuteScalar());
            string invoiceNo = "INV-" + DateTime.Today.ToString("yyMMdd") + "-" + seq.ToString("D5");

            int saleId;
            using (var cmd = new NpgsqlCommand(
                "INSERT INTO sales (invoice_no, user_id, customer_name, subtotal, discount, total) VALUES (@a,@b,@c,@d,@e,@f) RETURNING id", c, tx))
            {
                cmd.Parameters.AddWithValue("a", invoiceNo);
                cmd.Parameters.AddWithValue("b", actor.Id);
                cmd.Parameters.AddWithValue("c", string.IsNullOrWhiteSpace(customer) ? DBNull.Value : (object)customer.Trim());
                cmd.Parameters.AddWithValue("d", subtotal);
                cmd.Parameters.AddWithValue("e", discount);
                cmd.Parameters.AddWithValue("f", total);
                saleId = Convert.ToInt32(cmd.ExecuteScalar());
            }
            foreach (var p in plan)
            {
                using (var cmd = new NpgsqlCommand(
                    "INSERT INTO sale_items (sale_id, medicine_id, batch_id, quantity, unit_price, cost_price) VALUES (@a,@b,@c,@d,@e,@f)", c, tx))
                {
                    cmd.Parameters.AddWithValue("a", saleId);
                    cmd.Parameters.AddWithValue("b", p.Med);
                    cmd.Parameters.AddWithValue("c", p.Batch);
                    cmd.Parameters.AddWithValue("d", p.Qty);
                    cmd.Parameters.AddWithValue("e", p.Price);
                    cmd.Parameters.AddWithValue("f", p.Cost);
                    cmd.ExecuteNonQuery();
                }
                using (var cmd = new NpgsqlCommand("UPDATE batches SET quantity = quantity - @q WHERE id=@id", c, tx))
                {
                    cmd.Parameters.AddWithValue("q", p.Qty);
                    cmd.Parameters.AddWithValue("id", p.Batch);
                    cmd.ExecuteNonQuery();
                }
            }
            tx.Commit();
            return saleId;
        }

        public static InvoiceData GetInvoice(int saleId)
        {
            DataTable h = Db.Query(@"SELECT s.invoice_no, COALESCE(s.customer_name,'') AS customer, s.subtotal, s.discount, s.total,
                       s.created_at, u.full_name AS cashier
                FROM sales s JOIN users u ON u.id = s.user_id WHERE s.id=@p0", saleId);
            if (h.Rows.Count == 0) throw new BusinessException("Invoice not found");
            DataRow r = h.Rows[0];
            return new InvoiceData
            {
                InvoiceNo = (string)r["invoice_no"],
                Customer = (string)r["customer"],
                Cashier = (string)r["cashier"],
                CreatedAt = (DateTime)r["created_at"],
                Subtotal = (decimal)r["subtotal"],
                Discount = (decimal)r["discount"],
                Total = (decimal)r["total"],
                Lines = Db.Query(@"SELECT m.name, SUM(si.quantity)::int AS qty, si.unit_price, SUM(si.quantity * si.unit_price) AS line_total
                    FROM sale_items si JOIN medicines m ON m.id = si.medicine_id
                    WHERE si.sale_id=@p0 GROUP BY m.name, si.unit_price ORDER BY m.name", saleId)
            };
        }
    }

    /// <summary>Owner-only reports.</summary>
    public static class Reports
    {
        public static DataTable Sales(User actor, DateOnly from, DateOnly to, bool monthly)
        {
            Auth.RequireOwner(actor);
            string fmt = monthly ? "YYYY-MM" : "YYYY-MM-DD";   // literal, not user input
            return Db.Query(@"
                SELECT to_char(s.created_at,'" + fmt + @"') AS period, COUNT(*)::int AS bills,
                       SUM(s.total) AS revenue, SUM(c.cost) AS cost, SUM(s.total - c.cost) AS profit
                FROM sales s
                JOIN (SELECT sale_id, SUM(quantity * cost_price) AS cost FROM sale_items GROUP BY sale_id) c ON c.sale_id = s.id
                WHERE s.created_at::date BETWEEN @p0 AND @p1
                GROUP BY 1 ORDER BY 1", from, to);
        }

        public static DataTable BestSellers(User actor, DateOnly from, DateOnly to)
        {
            Auth.RequireOwner(actor);
            return Db.Query(@"
                SELECT m.name, SUM(si.quantity)::int AS qty, SUM(si.quantity * si.unit_price) AS revenue,
                       SUM(si.quantity * (si.unit_price - si.cost_price)) AS gross_profit
                FROM sale_items si JOIN sales s ON s.id = si.sale_id JOIN medicines m ON m.id = si.medicine_id
                WHERE s.created_at::date BETWEEN @p0 AND @p1
                GROUP BY m.name ORDER BY qty DESC LIMIT 15", from, to);
        }

        public static DataTable DeadStock(User actor, int days)
        {
            Auth.RequireOwner(actor);
            return Db.Query(@"
                SELECT m.name, st.stock, COALESCE(to_char(ls.last_sold,'YYYY-MM-DD'),'never') AS last_sold
                FROM medicines m
                JOIN (SELECT medicine_id, SUM(quantity)::int AS stock FROM batches
                      WHERE quantity > 0 AND expiry_date >= CURRENT_DATE GROUP BY medicine_id) st ON st.medicine_id = m.id
                LEFT JOIN (SELECT si.medicine_id, MAX(s.created_at)::date AS last_sold
                           FROM sale_items si JOIN sales s ON s.id = si.sale_id GROUP BY si.medicine_id) ls ON ls.medicine_id = m.id
                WHERE ls.last_sold IS NULL OR ls.last_sold < CURRENT_DATE - @p0
                ORDER BY st.stock DESC", days);
        }
    }
}
