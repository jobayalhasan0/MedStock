using System.Drawing;
using System.Windows.Forms;

namespace MediStock
{
    public class MainForm : Form
    {
        public bool LoggedOut;
        public bool ThemeChanged;
        BillingTab billing;
        const int SidebarWidth = 220;
        static readonly Font NavFont = new Font("Segoe UI", 10.5F);

        readonly User user;
        readonly Label pageTitle = new Label { Dock = DockStyle.Top, Height = 54, Font = Theme.Title, ForeColor = Theme.Text, TextAlign = ContentAlignment.MiddleLeft };
        readonly Panel pageHost = new Panel { Dock = DockStyle.Fill };
        readonly FlowLayoutPanel nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.Sidebar, Padding = new Padding(0, 6, 0, 0) };
        readonly List<Button> navButtons = new List<Button>();
        readonly List<Control> pages = new List<Control>();
        readonly List<string> titles = new List<string>();

        public MainForm(User u)
        {
            user = u;
            Text = "MediStock - Pharmacy Stock & Billing";
            Font = Theme.Base;
            BackColor = Theme.Page;
            ForeColor = Theme.Text;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1300, 780);
            MinimumSize = new Size(1120, 700);
            StartPosition = FormStartPosition.CenterScreen;

            // ---- sidebar ----
            var sidebar = new Panel { Dock = DockStyle.Left, Width = SidebarWidth, BackColor = Theme.Sidebar };

            var brand = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Theme.Sidebar };
            brand.Controls.Add(new Label { Text = "MediStock", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 18F, FontStyle.Bold), ForeColor = Color.White, TextAlign = ContentAlignment.BottomLeft, Padding = new Padding(22, 0, 0, 0) });
            brand.Controls.Add(new Label { Text = "Pharmacy Manager", Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9F), ForeColor = Color.FromArgb(160, 200, 195), TextAlign = ContentAlignment.TopLeft, Padding = new Padding(23, 2, 0, 0) });

            var account = new Panel { Dock = DockStyle.Bottom, Height = 164, BackColor = Theme.Sidebar };
            var logout = new Button { Text = "Log out", Dock = DockStyle.Bottom, Height = 44, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Theme.SidebarHover, Font = Theme.Bold, Cursor = Cursors.Hand, UseVisualStyleBackColor = false };
            logout.FlatAppearance.BorderSize = 0;
            logout.FlatAppearance.MouseOverBackColor = Theme.SidebarActive;
            logout.FlatAppearance.MouseDownBackColor = Theme.SidebarActive;
            logout.Click += (s, e) => { LoggedOut = true; Close(); };
            var themeBtn = new Button { Text = Theme.Dark ? "Light mode" : "Dark mode", Dock = DockStyle.Bottom, Height = 40, FlatStyle = FlatStyle.Flat, ForeColor = Color.FromArgb(200, 225, 220), BackColor = Theme.Sidebar, Font = Theme.Base, Cursor = Cursors.Hand, UseVisualStyleBackColor = false };
            themeBtn.FlatAppearance.BorderSize = 0;
            themeBtn.FlatAppearance.MouseOverBackColor = Theme.SidebarHover;
            themeBtn.FlatAppearance.MouseDownBackColor = Theme.SidebarActive;
            themeBtn.Click += (s, e) =>
            {
                if (billing != null && billing.HasItems &&
                    MessageBox.Show("Switching the theme will clear the bill that is in progress. Continue?", "Switch theme",
                                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                ThemeChanged = true;
                Close();
            };
            var role = new Label { Text = char.ToUpper(u.Role[0]) + u.Role.Substring(1), Dock = DockStyle.Top, Height = 24, ForeColor = Color.FromArgb(160, 200, 195), Font = new Font("Segoe UI", 9F), Padding = new Padding(22, 0, 0, 0) };
            var who = new Label { Text = u.FullName, Dock = DockStyle.Top, Height = 34, ForeColor = Color.White, Font = Theme.Bold, TextAlign = ContentAlignment.BottomLeft, Padding = new Padding(22, 0, 0, 0) };
            account.Controls.Add(themeBtn);
            account.Controls.Add(logout);
            account.Controls.Add(role);
            account.Controls.Add(who);

            sidebar.Controls.Add(nav);        // Fill first
            sidebar.Controls.Add(account);
            sidebar.Controls.Add(brand);

            // ---- pages ----
            AddPage("Dashboard", new DashboardTab());
            billing = new BillingTab(user);
            AddPage("Billing", billing);
            AddPage("Stock", new StockTab(user));
            if (user.IsOwner)
            {
                AddPage("Reports", new ReportsTab(user));
                var backup = new BackupTab(user);
                backup.Restored += () => { LoggedOut = true; Close(); };
                AddPage("Backup", backup);
                AddPage("Users", new UsersTab(user));
            }

            var content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Page, Padding = new Padding(28, 14, 28, 22) };
            content.Controls.Add(pageHost);   // Fill first
            content.Controls.Add(pageTitle);

            Controls.Add(content);            // Fill first, then Left
            Controls.Add(sidebar);
            Ui.StyleInputs(this);
            Shown += (s, e) => ShowPage(0);
        }

        void AddPage(string title, Control page)
        {
            var btn = new Button
            {
                Text = title,
                Width = SidebarWidth,
                Height = 48,
                Margin = new Padding(0),
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(22, 0, 0, 0),
                ForeColor = Color.FromArgb(225, 240, 238),
                BackColor = Theme.Sidebar,
                Font = NavFont,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Theme.SidebarHover;
            btn.FlatAppearance.MouseDownBackColor = Theme.SidebarActive;
            int index = pages.Count;
            btn.Click += (s, e) => ShowPage(index);
            nav.Controls.Add(btn);
            navButtons.Add(btn);

            page.Dock = DockStyle.Fill;
            page.Visible = false;
            pageHost.Controls.Add(page);
            pages.Add(page);
            titles.Add(title);
        }

        void ShowPage(int index)
        {
            for (int i = 0; i < pages.Count; i++)
            {
                pages[i].Visible = i == index;
                navButtons[i].BackColor = i == index ? Theme.SidebarActive : Theme.Sidebar;
            }
            pageTitle.Text = titles[index];
            var r = pages[index] as IRefreshable;
            if (r != null) Ui.Guard(r.RefreshData);
        }
    }
}
