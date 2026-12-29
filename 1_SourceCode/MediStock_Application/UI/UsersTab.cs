using System.Windows.Forms;

namespace MediStock
{
    public class UsersTab : UserControl, IRefreshable
    {
        readonly User user;
        readonly DataGridView grid = Ui.Grid();

        public UsersTab(User u)
        {
            user = u;
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, 0, 0, 12) };
            bar.Controls.Add(Ui.Btn("Add user", AddUser));
            bar.Controls.Add(Ui.Btn("Activate / Deactivate", Toggle, ButtonKind.Secondary));

            Panel card = Ui.Card(8);
            card.Dock = DockStyle.Fill;
            card.Controls.Add(grid);

            Controls.Add(card);                   // Fill first
            Controls.Add(bar);
        }

        public void RefreshData()
        {
            Ui.Bind(grid, Auth.ListUsers(user), "username=Username", "full_name=Full name", "role=Role", "is_active=Active");
        }

        void AddUser()
        {
            var r = InputDialog.Ask(this, "Add user",
                new Field("username", "Username"), new Field("full", "Full name"),
                new Field("pass", "Password (min 6)") { Password = true },
                new Field("role", "Role", "salesman") { Options = new[] { ("salesman", "salesman"), ("owner", "owner") } });
            if (r == null) return;
            Auth.CreateUser(user, r["username"], r["full"], r["pass"], r["role"]);
            RefreshData();
        }

        void Toggle()
        {
            int? id = Ui.SelectedId(grid);
            if (id == null) throw new BusinessException("Select a user first");
            bool active = grid.CurrentRow.Cells["is_active"].Value is bool b && b;
            Auth.SetActive(user, id.Value, !active);
            RefreshData();
        }
    }
}
