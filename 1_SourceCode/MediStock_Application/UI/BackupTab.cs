using System.Drawing;
using System.Windows.Forms;

namespace MediStock
{
    public class BackupTab : UserControl, IRefreshable
    {
        readonly User user;
        public event Action Restored;
        readonly TextBox folder = new TextBox { Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(3, 6, 3, 6) };
        readonly TextBox backupPass = new TextBox { Width = 240, UseSystemPasswordChar = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 3, 6) };
        readonly TextBox file = new TextBox { Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(3, 6, 3, 6) };
        readonly TextBox restorePass = new TextBox { Width = 240, UseSystemPasswordChar = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 3, 6) };

        public BackupTab(User u)
        {
            user = u;
            folder.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "MediStock", "backups");

            var root = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.Controls.Add(BuildBackupCard(), 0, 0);
            root.Controls.Add(BuildRestoreCard(), 0, 1);
            Controls.Add(root);
        }

        static TableLayoutPanel Rows()
        {
            var t = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3 };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            return t;
        }

        static Label RowLabel(string text)
        {
            var l = Ui.Lbl(text);
            l.Anchor = AnchorStyles.Left;
            l.MinimumSize = new Size(110, 0);
            return l;
        }

        static Panel NewCard(string title, string note, Control body)
        {
            Panel card = Ui.Card(18);
            card.Dock = DockStyle.Fill;
            card.AutoSize = true;
            card.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            card.Margin = new Padding(0, 0, 0, 16);
            var noteLbl = new Label { Text = note, Dock = DockStyle.Top, Height = 28, ForeColor = Theme.Muted };
            card.Controls.Add(body);
            card.Controls.Add(noteLbl);
            card.Controls.Add(Ui.Heading(title));
            return card;
        }

        Panel BuildBackupCard()
        {
            var t = Rows();
            t.Controls.Add(RowLabel("Save to folder"), 0, 0);
            t.Controls.Add(folder, 1, 0);
            t.Controls.Add(Ui.Btn("Browse", () =>
            {
                using (var d = new FolderBrowserDialog())
                    if (d.ShowDialog() == DialogResult.OK) folder.Text = d.SelectedPath;
            }, ButtonKind.Secondary), 2, 0);
            t.Controls.Add(RowLabel("Password"), 0, 1);
            t.Controls.Add(backupPass, 1, 1);
            var go = Ui.Btn("Back up now", DoBackup);
            go.Margin = new Padding(3, 12, 3, 3);
            t.Controls.Add(go, 1, 2);
            return NewCard("Back up", "Creates an encrypted copy of all your data. Keep the file on a USB drive and remember the password.", t);
        }

        Panel BuildRestoreCard()
        {
            var t = Rows();
            t.Controls.Add(RowLabel("Backup file"), 0, 0);
            t.Controls.Add(file, 1, 0);
            t.Controls.Add(Ui.Btn("Browse", () =>
            {
                using (var d = new OpenFileDialog { Filter = "MediStock backup (*.msbak)|*.msbak" })
                    if (d.ShowDialog() == DialogResult.OK) file.Text = d.FileName;
            }, ButtonKind.Secondary), 2, 0);
            t.Controls.Add(RowLabel("Password"), 0, 1);
            t.Controls.Add(restorePass, 1, 1);
            var go = Ui.Btn("Restore", DoRestore, ButtonKind.Danger);
            go.Margin = new Padding(3, 12, 3, 3);
            t.Controls.Add(go, 1, 2);
            return NewCard("Restore", "Warning: restoring replaces all current data with the data in the backup file.", t);
        }

        public void RefreshData() { }

        void DoBackup()
        {
            string path = BackupService.Backup(user, folder.Text, backupPass.Text);
            MessageBox.Show("Backup completed:\n" + path, "Backup", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        void DoRestore()
        {
            if (string.IsNullOrWhiteSpace(file.Text)) throw new BusinessException("Choose a backup file first");
            if (MessageBox.Show("All current data will be replaced by the backup. Continue?", "Restore",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            BackupService.Restore(user, file.Text, restorePass.Text);
            MessageBox.Show("Restore completed. Please sign in again.", "Restore", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Restored?.Invoke();
        }
    }
}
