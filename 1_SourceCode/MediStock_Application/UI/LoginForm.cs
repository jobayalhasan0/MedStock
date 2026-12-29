using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MediStock
{
    public class LoginForm : Form
    {
        public User LoggedIn;
        readonly TextBox txtUser = new TextBox
        {
            Width = 330,
            Font = new Font("Segoe UI", 11.5F),
            BackColor = Color.FromArgb(20, 20, 20),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 4, 0, 16)
        };

        readonly TextBox txtPass = new TextBox
        {
            Width = 330,
            Font = new Font("Segoe UI", 11.5F),
            UseSystemPasswordChar = true,
            BackColor = Color.FromArgb(20, 20, 20),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 4, 0, 24)
        };

        public LoginForm()
        {
            Text = "MediStock - Sign in";
            Font = Theme.Base;
            BackColor = Color.Black; // Pure Black Background
            ForeColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(860, 520);

            // ---- left glossy black brand panel ----
            var left = new Panel
            {
                Dock = DockStyle.Left,
                Width = 370,
                BackColor = Color.FromArgb(12, 12, 15),
                Padding = new Padding(44, 0, 30, 0)
            };

            // Glossy gradient & sheen effect
            left.Paint += (s, e) =>
            {
                var g = e.Graphics;
                var rect = left.ClientRectangle;
                using (var brush = new LinearGradientBrush(
                    rect,
                    Color.FromArgb(38, 38, 45),   // Top glossy charcoal
                    Color.FromArgb(5, 5, 8),      // Bottom deep black
                    LinearGradientMode.ForwardDiagonal))
                {
                    g.FillRectangle(brush, rect);
                }

                // Subtle glossy diagonal shine
                using (var shineBrush = new LinearGradientBrush(
                    new Point(0, 0),
                    new Point(rect.Width, rect.Height / 2),
                    Color.FromArgb(35, 255, 255, 255),
                    Color.FromArgb(0, 255, 255, 255)))
                {
                    g.FillRectangle(shineBrush, new Rectangle(0, 0, rect.Width, rect.Height / 2));
                }

                // Thin silver divider line on the right edge
                using (var pen = new Pen(Color.FromArgb(60, 60, 70), 1))
                {
                    g.DrawLine(pen, rect.Width - 1, 0, rect.Width - 1, rect.Height);
                }
            };

            var brand = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 130, 0, 0)
            };
            brand.Controls.Add(new Label
            {
                Text = "MediStock",
                Font = new Font("Segoe UI", 32F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                AutoSize = true
            });
            brand.Controls.Add(new Label
            {
                Text = "Pharmacy stock & billing,\nmade simple.",
                Font = new Font("Segoe UI", 12F),
                ForeColor = Color.FromArgb(180, 180, 190),
                BackColor = Color.Transparent,
                AutoSize = true,
                Margin = new Padding(3, 4, 3, 30)
            });
            foreach (string line in new[] { "Expiry alerts before it is too late", "Fast, accurate billing", "Works offline, your data stays with you" })
                brand.Controls.Add(new Label
                {
                    Text = "\u2713  " + line,
                    Font = new Font("Segoe UI Semibold", 10.5F),
                    ForeColor = Color.FromArgb(220, 220, 230),
                    BackColor = Color.Transparent,
                    AutoSize = true,
                    Margin = new Padding(3, 5, 3, 5)
                });
            left.Controls.Add(brand);

            // ---- right pure black form ----
            var right = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.Black,
                Padding = new Padding(60, 110, 40, 0)
            };
            right.Controls.Add(new Label
            {
                Text = "Welcome back",
                Font = new Font("Segoe UI", 24F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true
            });
            right.Controls.Add(new Label
            {
                Text = "Sign in to continue",
                Font = new Font("Segoe UI", 10.5F),
                ForeColor = Color.FromArgb(140, 140, 150),
                AutoSize = true,
                Margin = new Padding(3, 2, 3, 28)
            });
            right.Controls.Add(new Label
            {
                Text = "Username",
                Font = new Font("Segoe UI Semibold", 9.5F),
                ForeColor = Color.FromArgb(190, 190, 200),
                AutoSize = true
            });
            right.Controls.Add(txtUser);
            right.Controls.Add(new Label
            {
                Text = "Password",
                Font = new Font("Segoe UI Semibold", 9.5F),
                ForeColor = Color.FromArgb(190, 190, 200),
                AutoSize = true
            });
            right.Controls.Add(txtPass);

            // Glossy Metallic/White Button
            var btn = new Button
            {
                Text = "Sign in",
                Width = 330,
                Height = 44,
                Font = new Font("Segoe UI Semibold", 11F),
                BackColor = Color.FromArgb(235, 235, 240),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.White;
            btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(190, 190, 200);
            btn.Click += (s, e) => DoLogin();
            right.Controls.Add(btn);

            Controls.Add(right);      // Fill first, then Left
            Controls.Add(left);
            AcceptButton = btn;
            Shown += (s, e) => txtUser.Focus();
        }

        void DoLogin()
        {
            try
            {
                LoggedIn = Auth.Login(txtUser.Text, txtPass.Text);
                DialogResult = DialogResult.OK;
            }
            catch (BusinessException ex)
            {
                MessageBox.Show(ex.Message, "Sign in", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Cannot connect to PostgreSQL:\n" + ex.Message, "Database error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}