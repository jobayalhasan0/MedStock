using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace MediStock
{
    public class ReportsTab : UserControl, IRefreshable
    {
        readonly User user;
        readonly DateTimePicker from = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd", Width = 120, Margin = new Padding(3, 6, 12, 3) };
        readonly DateTimePicker to = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd", Width = 120, Margin = new Padding(3, 6, 12, 3) };
        readonly Label summary = new Label { Dock = DockStyle.Top, Height = 40, Font = Theme.Heading, ForeColor = Theme.Text, TextAlign = ContentAlignment.MiddleLeft, Text = "Choose a date range and a report." };
        readonly DataGridView grid = Ui.Grid();

        public ReportsTab(User u)
        {
            user = u;
            DateTime today = DateTime.Today;
            from.Value = new DateTime(today.Year, today.Month, 1);
            to.Value = today;

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
            bar.Controls.Add(Ui.Lbl("From"));
            bar.Controls.Add(from);
            bar.Controls.Add(Ui.Lbl("To"));
            bar.Controls.Add(to);
            bar.Controls.Add(Ui.Btn("Daily sales", () => ShowSales(false)));
            bar.Controls.Add(Ui.Btn("Monthly sales", () => ShowSales(true)));
            bar.Controls.Add(Ui.Btn("Best sellers", ShowBest, ButtonKind.Secondary));
            bar.Controls.Add(Ui.Btn("Dead stock (60 days)", ShowDead, ButtonKind.Secondary));
            Panel filter = Ui.Card(10);
            filter.Dock = DockStyle.Top;
            filter.AutoSize = true;
            filter.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            filter.Controls.Add(bar);

            Panel gridCard = Ui.Card(8);
            gridCard.Dock = DockStyle.Fill;
            gridCard.Controls.Add(grid);

            Controls.Add(gridCard);               // Fill first
            Controls.Add(summary);
            Controls.Add(Ui.Spacer(10));
            Controls.Add(filter);
        }

        public void RefreshData() { }

        DateOnly F { get { return DateOnly.FromDateTime(from.Value); } }
        DateOnly T { get { return DateOnly.FromDateTime(to.Value); } }

        void ShowSales(bool monthly)
        {
            DataTable dt = Reports.Sales(user, F, T, monthly);
            Ui.Bind(grid, dt, "period=" + (monthly ? "Month" : "Date"), "bills=Bills", "revenue=Revenue (Tk)", "cost=Cost (Tk)", "profit=Profit (Tk)");
            decimal rev = 0, prof = 0;
            int bills = 0;
            foreach (DataRow r in dt.Rows) { rev += (decimal)r["revenue"]; prof += (decimal)r["profit"]; bills += (int)r["bills"]; }
            summary.Text = "Revenue Tk " + rev.ToString("N2") + "   |   Profit Tk " + prof.ToString("N2") + "   |   " + bills + " bills";
        }

        void ShowBest()
        {
            Ui.Bind(grid, Reports.BestSellers(user, F, T), "name=Medicine", "qty=Units sold", "revenue=Revenue (Tk)", "gross_profit=Gross profit (Tk)");
            summary.Text = "Best-selling medicines in the selected period";
        }

        void ShowDead()
        {
            Ui.Bind(grid, Reports.DeadStock(user, 60), "name=Medicine", "stock=In stock", "last_sold=Last sold");
            summary.Text = "Dead stock: in stock but not sold for 60 days";
        }
    }
}
