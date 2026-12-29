using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace MediStock
{
    public interface IRefreshable
    {
        void RefreshData();
    }

    public enum ButtonKind { Primary, Secondary, Danger }

    /// <summary>Colours and fonts used across the whole app. Light and dark palettes live in Apply().</summary>
    public static class Theme
    {
        public static bool Dark;
        public static Color Sidebar, SidebarHover, SidebarActive, Primary, PrimaryDark, Page, Card, Border, Text, Muted,
                            Danger, Warning, Success, Info, HeaderBack, AltRow, Selection, InputBack,
                            BtnSecondary, BtnSecondaryHover, BtnSecondaryBorder;

        public static readonly Font Base = new Font("Segoe UI", 10F);
        public static readonly Font Bold = new Font("Segoe UI", 10F, FontStyle.Bold);
        public static readonly Font Heading = new Font("Segoe UI Semibold", 11.5F);
        public static readonly Font Title = new Font("Segoe UI", 20F, FontStyle.Bold);
        public static readonly Font Stat = new Font("Segoe UI", 20F, FontStyle.Bold);
        public static readonly Font Tiny = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        public static readonly Font Input = new Font("Segoe UI", 12F);

        static Theme() { Apply(false); }

        /// <summary>Call this BEFORE creating forms; controls read these colours when they are built.</summary>
        public static void Apply(bool dark)
        {
            Dark = dark;
            if (!dark)
            {
                Sidebar = Color.FromArgb(11, 61, 58); SidebarHover = Color.FromArgb(20, 84, 80); SidebarActive = Color.FromArgb(27, 122, 115);
                Primary = Color.FromArgb(14, 138, 125); PrimaryDark = Color.FromArgb(10, 110, 100);
                Page = Color.FromArgb(243, 246, 248); Card = Color.White; Border = Color.FromArgb(226, 232, 236);
                Text = Color.FromArgb(31, 41, 51); Muted = Color.FromArgb(107, 119, 133);
                Danger = Color.FromArgb(214, 69, 69); Warning = Color.FromArgb(217, 119, 6);
                Success = Color.FromArgb(46, 158, 91); Info = Color.FromArgb(59, 130, 246);
                HeaderBack = Theme.HeaderBack; AltRow = Color.FromArgb(250, 252, 252); Selection = Color.FromArgb(214, 240, 236);
                InputBack = Color.White;
                BtnSecondary = Color.White; BtnSecondaryHover = Color.FromArgb(236, 242, 244); BtnSecondaryBorder = Color.FromArgb(205, 214, 220);
            }
            else
            {
                Sidebar = Color.FromArgb(9, 22, 27); SidebarHover = Color.FromArgb(20, 40, 47); SidebarActive = Color.FromArgb(16, 110, 100);
                Primary = Color.FromArgb(22, 163, 148); PrimaryDark = Color.FromArgb(17, 130, 118);
                Page = Color.FromArgb(17, 23, 29); Card = Color.FromArgb(27, 35, 43); Border = Color.FromArgb(46, 58, 68);
                Text = Color.FromArgb(229, 235, 240); Muted = Color.FromArgb(146, 159, 172);
                Danger = Color.FromArgb(240, 104, 104); Warning = Color.FromArgb(245, 166, 35);
                Success = Color.FromArgb(74, 201, 124); Info = Color.FromArgb(96, 165, 250);
                HeaderBack = Color.FromArgb(35, 45, 55); AltRow = Color.FromArgb(31, 40, 49); Selection = Color.FromArgb(24, 75, 72);
                InputBack = Color.FromArgb(36, 46, 56);
                BtnSecondary = Color.FromArgb(36, 46, 56); BtnSecondaryHover = Color.FromArgb(46, 58, 70); BtnSecondaryBorder = Color.FromArgb(66, 80, 92);
            }
        }
    }

    public static class Ui
    {
        // ---------- buttons ----------
        public static void StyleButton(Button b, ButtonKind kind)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.Cursor = Cursors.Hand;
            b.Font = Theme.Bold;
            b.UseVisualStyleBackColor = false;
            Color back, fore, hover;
            switch (kind)
            {
                case ButtonKind.Secondary:
                    back = Theme.BtnSecondary; fore = Theme.Text; hover = Theme.BtnSecondaryHover; break;
                case ButtonKind.Danger:
                    back = Theme.Danger; fore = Color.White; hover = Color.FromArgb(182, 52, 52); break;
                default:
                    back = Theme.Primary; fore = Color.White; hover = Theme.PrimaryDark; break;
            }
            b.BackColor = back;
            b.ForeColor = fore;
            b.FlatAppearance.BorderSize = kind == ButtonKind.Secondary ? 1 : 0;
            b.FlatAppearance.BorderColor = Theme.BtnSecondaryBorder;
            b.FlatAppearance.MouseOverBackColor = hover;
            b.FlatAppearance.MouseDownBackColor = hover;
        }

        public static Button Btn(string text, Action onClick, ButtonKind kind = ButtonKind.Primary)
        {
            var b = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(96, 36),
                Padding = new Padding(10, 0, 10, 0),
                Margin = new Padding(4)
            };
            StyleButton(b, kind);
            b.Click += (s, e) => Guard(onClick);
            return b;
        }

        // ---------- labels / containers ----------
        public static Label Lbl(string text)
        {
            return new Label { Text = text, AutoSize = true, ForeColor = Theme.Muted, Margin = new Padding(8, 9, 4, 0) };
        }

        public static Label Heading(string text)
        {
            return new Label
            {
                Text = text,
                Font = Theme.Heading,
                ForeColor = Theme.Text,
                Dock = DockStyle.Top,
                Height = 34,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }

        public static Panel Spacer(int height)
        {
            return new Panel { Dock = DockStyle.Top, Height = height };
        }

        /// <summary>White card with a thin border.</summary>
        public static Panel Card(int padding = 16)
        {
            var p = new Panel { BackColor = Theme.Card, Padding = new Padding(padding) };
            p.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
            };
            p.Resize += (s, e) => p.Invalidate();
            return p;
        }

        /// <summary>Dashboard number tile: coloured left edge, small caption, big value.</summary>
        public static Panel StatTile(string caption, Color accent, out Label value)
        {
            Panel card = Card(0);
            var bar = new Panel { Dock = DockStyle.Left, Width = 6, BackColor = accent };
            var cap = new Label
            {
                Text = caption,
                Dock = DockStyle.Top,
                Height = 36,
                Font = Theme.Tiny,
                ForeColor = Theme.Muted,
                TextAlign = ContentAlignment.BottomLeft,
                Padding = new Padding(16, 0, 0, 0)
            };
            value = new Label
            {
                Text = "-",
                Dock = DockStyle.Fill,
                Font = Theme.Stat,
                ForeColor = Theme.Text,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(16, 0, 0, 0)
            };
            card.Controls.Add(value);
            card.Controls.Add(cap);
            card.Controls.Add(bar);
            return card;
        }

        // ---------- grids ----------
        public static DataGridView Grid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                BackgroundColor = Theme.Card,
                BorderStyle = BorderStyle.None,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                GridColor = Theme.Border,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            };
            g.ColumnHeadersHeight = 38;
            g.RowTemplate.Height = 34;
            g.ColumnHeadersDefaultCellStyle.BackColor = Theme.HeaderBack;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Muted;
            g.ColumnHeadersDefaultCellStyle.Font = Theme.Bold;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.HeaderBack;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.Muted;
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            g.DefaultCellStyle.Font = Theme.Base;
            g.DefaultCellStyle.ForeColor = Theme.Text;
            g.DefaultCellStyle.BackColor = Theme.Card;
            g.DefaultCellStyle.SelectionBackColor = Theme.Selection;
            g.DefaultCellStyle.SelectionForeColor = Theme.Text;
            g.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            g.AlternatingRowsDefaultCellStyle.BackColor = Theme.AltRow;
            return g;
        }

        /// <summary>headers = "column=Heading" pairs. The "id" column is hidden.</summary>
        public static void Bind(DataGridView g, DataTable dt, params string[] headers)
        {
            g.DataSource = dt;
            if (g.Columns.Contains("id")) g.Columns["id"].Visible = false;
            foreach (DataGridViewColumn c in g.Columns)
            {
                if (c.ValueType == typeof(decimal))
                {
                    c.DefaultCellStyle.Format = "N2";
                    c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
            foreach (string h in headers)
            {
                int i = h.IndexOf('=');
                string key = h.Substring(0, i);
                if (g.Columns.Contains(key)) g.Columns[key].HeaderText = h.Substring(i + 1);
            }
        }

        public static int? SelectedId(DataGridView g)
        {
            if (g.CurrentRow == null || !g.Columns.Contains("id")) return null;
            object v = g.CurrentRow.Cells["id"].Value;
            if (v == null || v == DBNull.Value) return null;
            return Convert.ToInt32(v);
        }

        public static string CellText(DataGridView g, string column)
        {
            if (g.CurrentRow == null) return "";
            object v = g.CurrentRow.Cells[column].Value;
            return (v == null || v == DBNull.Value) ? "" : Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Gives text boxes, number boxes and drop-downs the current theme colours (needed for dark mode).</summary>
        public static void StyleInputs(Control root)
        {
            foreach (Control c in root.Controls)
            {
                var tb = c as TextBox;
                var cb = c as ComboBox;
                if (tb != null)
                {
                    tb.BackColor = Theme.InputBack;
                    tb.ForeColor = Theme.Text;
                    tb.BorderStyle = BorderStyle.FixedSingle;
                }
                else if (c is NumericUpDown)
                {
                    c.BackColor = Theme.InputBack;
                    c.ForeColor = Theme.Text;
                }
                else if (cb != null)
                {
                    cb.FlatStyle = FlatStyle.Flat;
                    cb.BackColor = Theme.InputBack;
                    cb.ForeColor = Theme.Text;
                }
                if (c.HasChildren) StyleInputs(c);
            }
        }

        // ---------- error handling ----------
        public static void Guard(Action a)
        {
            try { a(); }
            catch (BusinessException e)
            {
                MessageBox.Show(e.Message, "MediStock", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message, "System / Database error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    public class Field
    {
        public string Key, Label, Initial = "";
        public (string Value, string Text)[] Options;
        public bool Password;
        public Field(string key, string label, string initial = "") { Key = key; Label = label; Initial = initial ?? ""; }
    }

    public class ListItem
    {
        public string Value, Text;
        public override string ToString() { return Text; }
    }

    public class InputDialog : Form
    {
        readonly Dictionary<string, Control> controls = new Dictionary<string, Control>();
        public Dictionary<string, string> Result;

        public InputDialog(string title, Field[] fields)
        {
            Text = title;
            Font = Theme.Base;
            BackColor = Theme.Card;
            ForeColor = Theme.Text;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(20);

            var outer = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            var tl = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            int row = 0;
            foreach (Field f in fields)
            {
                tl.Controls.Add(new Label { Text = f.Label, AutoSize = true, ForeColor = Theme.Muted, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 16, 8) }, 0, row);
                Control c;
                if (f.Options != null)
                {
                    var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 280, Margin = new Padding(3, 6, 3, 6) };
                    int idx = 0;
                    for (int i = 0; i < f.Options.Length; i++)
                    {
                        cb.Items.Add(new ListItem { Value = f.Options[i].Value, Text = f.Options[i].Text });
                        if (f.Options[i].Value == f.Initial) idx = i;
                    }
                    cb.SelectedIndex = idx;
                    c = cb;
                }
                else
                {
                    c = new TextBox { Width = 280, Text = f.Initial, UseSystemPasswordChar = f.Password, Margin = new Padding(3, 6, 3, 6) };
                }
                tl.Controls.Add(c, 1, row);
                controls[f.Key] = c;
                row++;
            }

            var ok = new Button { Text = "Save", AutoSize = true, MinimumSize = new Size(100, 36), Margin = new Padding(4, 10, 0, 0) };
            Ui.StyleButton(ok, ButtonKind.Primary);
            ok.Click += (s, e) =>
            {
                Result = new Dictionary<string, string>();
                foreach (var kv in controls)
                {
                    var combo = kv.Value as ComboBox;
                    Result[kv.Key] = combo != null ? ((ListItem)combo.SelectedItem).Value : kv.Value.Text;
                }
                DialogResult = DialogResult.OK;
            };
            var cancel = new Button { Text = "Cancel", AutoSize = true, MinimumSize = new Size(100, 36), DialogResult = DialogResult.Cancel, Margin = new Padding(4, 10, 0, 0) };
            Ui.StyleButton(cancel, ButtonKind.Secondary);
            var bar = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
            bar.Controls.Add(cancel);
            bar.Controls.Add(ok);

            outer.Controls.Add(tl, 0, 0);
            outer.Controls.Add(bar, 0, 1);
            Controls.Add(outer);
            AcceptButton = ok;
            CancelButton = cancel;
            Ui.StyleInputs(this);
        }

        public static Dictionary<string, string> Ask(IWin32Window owner, string title, params Field[] fields)
        {
            using (var d = new InputDialog(title, fields))
                return d.ShowDialog(owner) == DialogResult.OK ? d.Result : null;
        }
    }
}
