using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace MediStock
{
    public class StockTab : UserControl, IRefreshable
    {
        readonly User user;
        readonly TextBox search = new TextBox { Width = 300, PlaceholderText = "Search medicines...", Margin = new Padding(3, 8, 12, 3) };
        readonly DataGridView meds = Ui.Grid(), batches = Ui.Grid();

        public StockTab(User u)
        {
            user = u;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, 0, 0, 12) };
            top.Controls.Add(search);
            if (user.IsOwner)
            {
                top.Controls.Add(Ui.Btn("Add medicine", AddMed));
                top.Controls.Add(Ui.Btn("Edit medicine", EditMed, ButtonKind.Secondary));
                top.Controls.Add(Ui.Btn("Add batch (stock in)", AddBatch, ButtonKind.Secondary));
                top.Controls.Add(Ui.Btn("Add supplier", AddSupplier, ButtonKind.Secondary));
            }

            Panel medsCard = Ui.Card(14);
            medsCard.Dock = DockStyle.Fill;
            medsCard.Controls.Add(meds);
            medsCard.Controls.Add(Ui.Heading("Medicines"));

            Panel batchCard = Ui.Card(14);
            batchCard.Dock = DockStyle.Bottom;
            batchCard.Height = 250;
            batchCard.Controls.Add(batches);
            batchCard.Controls.Add(Ui.Heading("Batches of the selected medicine"));

            Controls.Add(medsCard);               // Fill first
            var gap = new Panel { Dock = DockStyle.Bottom, Height = 14 };
            Controls.Add(gap);
            Controls.Add(batchCard);
            Controls.Add(top);

            search.TextChanged += (s, e) => Ui.Guard(RefreshData);
            meds.SelectionChanged += (s, e) => Ui.Guard(ShowBatches);
        }

        public void RefreshData()
        {
            Ui.Bind(meds, Catalog.Search(search.Text), "name=Medicine", "generic_name=Generic", "barcode=Barcode",
                    "sell_price=Price", "stock=In stock", "reorder_level=Reorder at");
            foreach (DataGridViewRow r in meds.Rows)
            {
                int stock = Convert.ToInt32(r.Cells["stock"].Value);
                int reorder = Convert.ToInt32(r.Cells["reorder_level"].Value);
                if (stock == 0) r.DefaultCellStyle.ForeColor = Theme.Danger;
                else if (stock <= reorder) r.DefaultCellStyle.ForeColor = Theme.Warning;
            }
            ShowBatches();
        }

        void ShowBatches()
        {
            int? id = Ui.SelectedId(meds);
            if (id == null) { batches.DataSource = null; return; }
            Ui.Bind(batches, Catalog.ListBatches(id.Value), "batch_no=Batch", "supplier=Supplier", "quantity=Qty",
                    "cost_price=Cost", "expiry_date=Expiry", "days_left=Days left");
            foreach (DataGridViewRow r in batches.Rows)
            {
                int days = Convert.ToInt32(r.Cells["days_left"].Value);
                if (days < 0) r.DefaultCellStyle.ForeColor = Theme.Danger;
                else if (days <= Db.Cfg.ExpiryWarningDays) r.DefaultCellStyle.ForeColor = Theme.Warning;
            }
        }

        int SelectedMedicine()
        {
            int? id = Ui.SelectedId(meds);
            if (id == null) throw new BusinessException("Select a medicine first");
            return id.Value;
        }

        void AddMed()
        {
            var r = InputDialog.Ask(this, "Add medicine",
                new Field("name", "Name"), new Field("generic", "Generic name"), new Field("barcode", "Barcode"),
                new Field("price", "Sell price (Tk)"), new Field("reorder", "Reorder level", "10"));
            if (r == null) return;
            Catalog.AddMedicine(user, r["name"], r["generic"], r["barcode"], r["price"], r["reorder"]);
            RefreshData();
        }

        void EditMed()
        {
            int id = SelectedMedicine();
            var r = InputDialog.Ask(this, "Edit medicine",
                new Field("name", "Name", Ui.CellText(meds, "name")),
                new Field("generic", "Generic name", Ui.CellText(meds, "generic_name")),
                new Field("barcode", "Barcode", Ui.CellText(meds, "barcode")),
                new Field("price", "Sell price (Tk)", Ui.CellText(meds, "sell_price")),
                new Field("reorder", "Reorder level", Ui.CellText(meds, "reorder_level")));
            if (r == null) return;
            Catalog.UpdateMedicine(user, id, r["name"], r["generic"], r["barcode"], r["price"], r["reorder"]);
            RefreshData();
        }

        void AddBatch()
        {
            int id = SelectedMedicine();
            string medName = Ui.CellText(meds, "name");
            var opts = new List<(string Value, string Text)> { ("", "(none)") };
            foreach (DataRow s in Catalog.ListSuppliers().Rows)
                opts.Add((((int)s["id"]).ToString(CultureInfo.InvariantCulture), (string)s["name"]));
            var r = InputDialog.Ask(this, "Add batch - " + medName,
                new Field("batch", "Batch no"), new Field("qty", "Quantity"), new Field("cost", "Cost price (Tk)"),
                new Field("expiry", "Expiry (YYYY-MM-DD)"),
                new Field("supplier", "Supplier") { Options = opts.ToArray() });
            if (r == null) return;
            int? supplier = string.IsNullOrEmpty(r["supplier"]) ? (int?)null : int.Parse(r["supplier"], CultureInfo.InvariantCulture);
            Catalog.AddBatch(user, id, supplier, r["batch"], r["qty"], r["cost"], r["expiry"]);
            RefreshData();
        }

        void AddSupplier()
        {
            var r = InputDialog.Ask(this, "Add supplier", new Field("name", "Name"), new Field("phone", "Phone"), new Field("address", "Address"));
            if (r == null) return;
            Catalog.AddSupplier(user, r["name"], r["phone"], r["address"]);
            MessageBox.Show("Supplier added.", "MediStock", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
