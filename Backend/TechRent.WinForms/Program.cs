using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

namespace TechRent.WinForms
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("hu-HU");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // belépés -> főablak; kijelentkezés után újra a belépés jön
            while (true)
            {
                using (var login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK) return;
                }
                using (var main = new MainForm())
                {
                    main.ShowDialog();
                    if (!main.Kijelentkezett) return;
                }
            }
        }
    }
}
