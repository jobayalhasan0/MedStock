using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace MediStock
{
    public class BillingTab : UserControl, IRefreshable
    {
        readonly User user;
        readonly TextBox search = new TextBox { Dock = DockStyle.Top, Font = Theme.Input, PlaceholderText = "Search by name or generic name, or scan a barcode and press Enter" };
        readonly DataGridView results = Ui.Grid();
        readonly NumericUpDown qty = new NumericUpDown { Minimum = 1, Maximum = 9999, Value = 1, Width = 80, Margin = new Padding(3, 6, 12, 3) };
        readonly DataTable cart = new DataTable();
        readonly DataGridView cartGrid = Ui.Grid();
        readonly TextBox customer = new TextBox { Anchor = AnchorStyles.Left | AnchorStyles.Right, PlaceholderText = "Optional", Margin = new Padding(3, 6, 3, 6) };
        readonly TextBox discount = new TextBox { Width = 110, Text = "0", Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 3, 6) };
        readonly Label totalLbl = new Label { AutoSize = true, Font = new Font("Segoe UI", 18F, FontStyle.Bold), ForeColor = Theme.Primary, Text = "Total: Tk 0.00", Anchor = AnchorStyles.Right, Margin = new Padding(3, 8, 3, 8) };
        DataTable found = new DataTable();

        public BillingTab(User u)
        {
            user = u;
            cart.Columns.Add("id", typeof(int));
            cart.Columns.Add("name", typeof(string));
            cart.Columns.Add("qty", typeof(int));
            cart.Columns.Add("price", typeof(decimal));
            cart.Columns.Add("total", typeof(decimal));
            Ui.Bind(cartGrid, cart, "name=Medicine", "qty=Qty", "price=Price", "total=Total");

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            // ---------- left card: find medicine ----------
            Panel left = Ui.Card();
            left.Dock = DockStyle.Fill;
            left.Margin = new Padding(0, 0, 14, 0);
            var addBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 54, Padding = new Padding(0, 8, 0, 0) };
            addBar.Controls.Add(Ui.Lbl("Quantity"));
            addBar.Controls.Add(qty);
            addBar.Controls.Add(Ui.Btn("Add to bill", AddSelected));
            left.Controls.Add(results);               // Fill first
            left.Controls.Add(addBar);
            left.Controls.Add(Ui.Spacer(10));
            left.Controls.Add(search);
            left.Controls.Add(Ui.Heading("Find medicine"));
            search.TextChanged += (s, e) => Ui.Guard(Search);
            search.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Ui.Guard(OnEnter); }
            };
            results.CellDoubleClick += (s, e) => Ui.Guard(AddSelected);

            // ---------- right card: current bill ----------
            Panel right = Ui.Card();
            right.Dock = DockStyle.Fill;

            var form = new TableLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, ColumnCount = 2, Padding = new Padding(0, 10, 0, 0) };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            var lc = Ui.Lbl("Customer"); lc.Anchor = AnchorStyles.Left;
            var ld = Ui.Lbl("Discount (Tk)"); ld.Anchor = AnchorStyles.Left;
            form.Controls.Add(lc, 0, 0);
            form.Controls.Add(customer, 1, 0);
            form.Controls.Add(ld, 0, 1);
            form.Controls.Add(discount, 1, 1);
            form.Controls.Add(totalLbl, 0, 2);
            form.SetColumnSpan(totalLbl, 2);

            var tools = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Left };
            tools.Controls.Add(Ui.Btn("Remove selected", RemoveSelected, ButtonKind.Secondary));
            tools.Controls.Add(Ui.Btn("Clear bill", ClearCart, ButtonKind.Secondary));
            form.Controls.Add(tools, 0, 3);
            form.SetColumnSpan(tools, 2);

            var pay = new Button { Text = "Save && Print Bill", AutoSize = false, Height = 48, Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(4, 8, 4, 0) };
            Ui.StyleButton(pay, ButtonKind.Primary);
            pay.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);
            pay.Click += (s, e) => Ui.Guard(Checkout);
            form.Controls.Add(pay, 0, 4);
            form.SetColumnSpan(pay, 2);

            discount.TextChanged += (s, e) => UpdateTotal();

            right.Controls.Add(cartGrid);             // Fill first
            right.Controls.Add(form);
            right.Controls.Add(Ui.Heading("Current bill"));

            layout.Controls.Add(left, 0, 0);
            layout.Controls.Add(right, 1, 0);
            Controls.Add(layout);
        }

        public bool HasItems { get { return cart.Rows.Count > 0; } }

        public void RefreshData()
        {
            Search();
            search.Focus();
        }

        void Search()
        {
            found = Catalog.Search(search.Text);
            Ui.Bind(results, found, "name=Medicine", "generic_name=Generic", "barcode=Barcode", "sell_price=Price", "stock=In stock", "reorder_level=Reorder at");
            foreach (DataGridViewRow r in results.Rows)
            {
                int stock = Convert.ToInt32(r.Cells["stock"].Value);
                int reorder = Convert.ToInt32(r.Cells["reorder_level"].Value);
                if (stock == 0) r.DefaultCellStyle.ForeColor = Theme.Danger;
                else if (stock <= reorder) r.DefaultCellStyle.ForeColor = Theme.Warning;
            }
        }

        void OnEnter()
        {
            Search();
            string term = search.Text.Trim();
            DataRow hit = null;
            if (term.Length > 0)
            {
                foreach (DataRow r in found.Rows)
                    if ((string)r["barcode"] == term) { hit = r; break; }
            }
            if (hit == null && found.Rows.Count == 1) hit = found.Rows[0];
            if (hit != null)
            {
                AddRow(hit, 1);
                search.Clear();
                Search();
            }
        }

        void AddSelected()
        {
            if (results.CurrentRow == null)
                throw new BusinessException("Select a medicine from the list first");
            var drv = results.CurrentRow.DataBoundItem as DataRowView;
            if (drv == null) throw new BusinessException("Select a medicine from the list first");
            AddRow(drv.Row, (int)qty.Value);
            qty.Value = 1;
        }

        void AddRow(DataRow med, int q)
        {
            int id = (int)med["id"];
            string name = (string)med["name"];
            decimal price = (decimal)med["sell_price"];
            int stock = (int)med["stock"];
            DataRow existing = null;
            foreach (DataRow r in cart.Rows)
                if ((int)r["id"] == id) { existing = r; break; }
            int have = existing == null ? 0 : (int)existing["qty"];
            if (have + q > stock)
                throw new BusinessException(name + ": only " + stock + " in stock, but the bill would have " + (have + q));
            if (existing == null) cart.Rows.Add(id, name, q, price, price * q);
            else { existing["qty"] = have + q; existing["total"] = price * (have + q); }
            UpdateTotal();
        }

        void RemoveSelected()
        {
            int? id = Ui.SelectedId(cartGrid);
            if (id == null) return;
            foreach (DataRow r in cart.Rows)
                if ((int)r["id"] == id.Value) { r.Delete(); break; }
            cart.AcceptChanges();
            UpdateTotal();
        }

        void ClearCart()
        {
            cart.Rows.Clear();
            discount.Text = "0";
            customer.Text = "";
            UpdateTotal();
        }

        void UpdateTotal()
        {
            decimal sub = 0;
            foreach (DataRow r in cart.Rows) sub += (decimal)r["total"];
            decimal disc;
            if (!decimal.TryParse(discount.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out disc)) disc = 0;
            totalLbl.Text = "Total: Tk " + (sub - disc).ToString("N2");
        }

        void Checkout()
        {
            var items = new List<(int MedicineId, int Qty)>();
            foreach (DataRow r in cart.Rows) items.Add(((int)r["id"], (int)r["qty"]));
            int saleId = Billing.CreateSale(user, items, discount.Text, customer.Text);
            InvoiceData inv = Billing.GetInvoice(saleId);
            InvoiceHtml.SaveAndOpen(inv);
            ClearCart();
            Search();
            MessageBox.Show("Bill saved: " + inv.InvoiceNo + "\nStock has been updated automatically.", "MediStock", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
