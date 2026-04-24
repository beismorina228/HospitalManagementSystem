using System;
using System.Windows.Forms;
using HospitalManagementSystem.WinForms.Data;
using HospitalManagementSystem.WinForms.Forms;
using HospitalManagementSystem.WinForms.Services;

namespace HospitalManagementSystem.WinForms
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                DatabaseInitializer.Initialize();
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    $"Database initialization failed.\r\n\r\n{exception.Message}",
                    "Hospital Management System",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            var services = new ServiceRegistry();

            while (true)
            {
                using (var loginForm = new LoginForm(services.AuthService))
                {
                    if (loginForm.ShowDialog() != DialogResult.OK || loginForm.AuthenticatedUser == null)
                    {
                        return;
                    }

                    using (var dashboardForm = new DashboardForm(services, loginForm.AuthenticatedUser))
                    {
                        dashboardForm.ShowDialog();
                        if (!dashboardForm.LogoutRequested)
                        {
                            return;
                        }
                    }
                }
            }
        }
    }
}
