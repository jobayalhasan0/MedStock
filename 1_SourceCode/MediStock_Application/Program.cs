using System.Windows.Forms;

namespace MediStock
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                Db.Cfg = AppConfig.Load();
                DbSetup.EnsureAll();          // creates the database, tables and admin account automatically
            }
            catch (Exception ex)
            {
                MessageBox.Show("Cannot connect to PostgreSQL.\n\nPlease check:\n1) The PostgreSQL service is running.\n2) Host, port, user and password in config.json are correct.\n\n" + ex.Message,
                                "MediStock", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Theme.Apply(UserSettings.LoadDarkMode());

            User user = null;
            bool needLogin = true;
            while (true)
            {
                if (needLogin)
                {
                    using (var login = new LoginForm())
                    {
                        if (login.ShowDialog() != DialogResult.OK) break;
                        user = login.LoggedIn;
                    }
                }
                var main = new MainForm(user);
                Application.Run(main);
                bool relogin = main.LoggedOut;
                bool themeSwitch = main.ThemeChanged;
                main.Dispose();
                if (themeSwitch)
                {
                    Theme.Apply(!Theme.Dark);                 // switch palette, stay signed in
                    UserSettings.SaveDarkMode(Theme.Dark);
                    needLogin = false;
                    continue;
                }
                if (!relogin) break;
                needLogin = true;
            }
        }
    }
}
