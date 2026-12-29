using System.Drawing;
using System.Windows.Forms;

namespace MediStock
{
    public class DashboardTab : UserControl, IRefreshable
    {
        readonly Label vBills, vSales, vExpired, vSoon, vLow;
        readonly Label hSoon = Ui.Heading("Expiring soon");
        readonly DataGridView gExpired = Ui.Grid(), gSoon = Ui.Grid(), gLow = Ui.Grid();

        public DashboardTab()
        {
            // ---- stat tiles ----
            var tiles = new TableLayoutPanel { Dock = DockStyle.Top, Height = 92, ColumnCount = 6, RowCount = 1 };
            for (int i = 0; i < 5; i++) tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            tiles.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            AddTile(tiles, 0, Ui.StatTile("TODAY'S BILLS", Theme.Info, out vBills));
            AddTile(tiles, 1, Ui.StatTile("TODAY'S SALES (TK)", Theme.Success, out vSales));
            AddTile(tiles, 2, Ui.StatTile("EXPIRED BATCHES", Theme.Danger, out vExpired));
            AddTile(tiles, 3, Ui.StatTile("EXPIRING SOON", Theme.Warning, out vSoon));
            AddTile(tiles, 4, Ui.StatTile("LOW STOCK ITEMS", Theme.Warning, out vLow));
            var refresh = Ui.Btn("Refresh", RefreshData, ButtonKind.Secondary);
            refresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            refresh.Margin = new Padding(0, 4, 0, 0);
            tiles.Controls.Add(refresh, 5, 0);

            // ---- three lists ----
            var lists = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
            for (int i = 0; i < 3; i++) lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            lists.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            gExpired.DefaultCellStyle.ForeColor = Theme.Danger;
            gSoon.DefaultCellStyle.ForeColor = Theme.Warning;
            gLow.DefaultCellStyle.ForeColor = Theme.Warning;
            lists.Controls.Add(ListCard(Ui.Heading("Expired - do not sell"), gExpired, true), 0, 0);
            lists.Controls.Add(ListCard(hSoon, gSoon, true), 1, 0);
            lists.Controls.Add(ListCard(Ui.Heading("Low stock - reorder"), gLow, false), 2, 0);

            Controls.Add(lists);              // Fill first
            Controls.Add(Ui.Spacer(14));
            Controls.Add(tiles);
        }

        static void AddTile(TableLayoutPanel t, int col, Panel tile)
        {
            tile.Dock = DockStyle.Fill;
            tile.Margin = new Padding(0, 0, 12, 0);
            t.Controls.Add(tile, col, 0);
        }

        static Panel ListCard(Label heading, DataGridView grid, bool gapRight)
        {
            Panel card = Ui.Card(14);
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, gapRight ? 12 : 0, 0);
            card.Controls.Add(grid);
            card.Controls.Add(heading);
            return card;
        }

        public void RefreshData()
        {
            DashboardData d = Dashboard.Load();
            vBills.Text = d.TodayBills.ToString();
            vSales.Text = d.TodayTotal.ToString("N2");
            vExpired.Text = d.Expired.Rows.Count.ToString();
            vSoon.Text = d.Expiring.Rows.Count.ToString();
            vLow.Text = d.Low.Rows.Count.ToString();
            hSoon.Text = "Expiring within " + d.Days + " days";
            Ui.Bind(gExpired, d.Expired, "name=Medicine", "batch_no=Batch", "quantity=Qty", "expiry_date=Expired on");
            Ui.Bind(gSoon, d.Expiring, "name=Medicine", "batch_no=Batch", "quantity=Qty", "days_left=Days left");
            Ui.Bind(gLow, d.Low, "name=Medicine", "stock=In stock", "reorder_level=Reorder at");
        }
    }
}
