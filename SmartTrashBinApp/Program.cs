using System;
using System.Windows.Forms;


namespace SmartTrashBinApp
{
    internal static class Program
    {
        public static string NamaUserLogin { get; set; } = string.Empty;

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            while (true)
            {
                string namaUser;
                UserRole peran;

                using (LoginForm login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK)
                        return;
                    namaUser = login.Username;
                    peran = login.Peran;
                }

                NamaUserLogin = namaUser;

                DialogResult hasilMenu;
                using (FormMain menu = new FormMain(namaUser, peran))
                {
                    hasilMenu = menu.ShowDialog();
                }

                // Kembali ke login hanya jika pengguna memilih Logout.
                if (hasilMenu != DialogResult.Retry)
                    return;
            }
        }
    }
}