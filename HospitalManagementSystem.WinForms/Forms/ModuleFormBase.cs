using System;
using System.Drawing;
using System.Windows.Forms;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Services;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Forms
{
    public abstract class ModuleFormBase : Form
    {
        private readonly Label _statusLabel;

        protected ModuleFormBase(
            ServiceRegistry services,
            SessionUser currentUser,
            Action<AppModule, int?> navigator,
            string title,
            string subtitle)
        {
            Services = services;
            CurrentUser = currentUser;
            Navigator = navigator;

            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;
            BackColor = UiTheme.Background;

            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                Padding = new Padding(18, 14, 18, 12),
                BackColor = UiTheme.Background
            };

            var titleLabel = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 32,
                Font = new Font("Segoe UI Semibold", 16F, FontStyle.Bold),
                ForeColor = UiTheme.Text
            };

            var subtitleLabel = new Label
            {
                Text = subtitle,
                Dock = DockStyle.Top,
                Height = 22,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = UiTheme.MutedText
            };

            headerPanel.Controls.Add(subtitleLabel);
            headerPanel.Controls.Add(titleLabel);

            BodyPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18, 0, 18, 12),
                BackColor = UiTheme.Background
            };

            var footerPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 34,
                Padding = new Padding(18, 6, 18, 6),
                BackColor = UiTheme.Background
            };

            _statusLabel = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = UiTheme.MutedText,
                Font = new Font("Segoe UI", 9F)
            };

            footerPanel.Controls.Add(_statusLabel);

            Controls.Add(BodyPanel);
            Controls.Add(footerPanel);
            Controls.Add(headerPanel);
        }

        protected ServiceRegistry Services { get; }
        protected SessionUser CurrentUser { get; }
        protected Action<AppModule, int?> Navigator { get; }
        protected Panel BodyPanel { get; }

        protected void SetStatus(string message, bool isError = false)
        {
            _statusLabel.Text = message;
            _statusLabel.ForeColor = isError ? UiTheme.Danger : UiTheme.MutedText;
        }

        protected void ExecuteSafely(Action action, string successMessage = null)
        {
            try
            {
                action();
                if (!string.IsNullOrWhiteSpace(successMessage))
                {
                    SetStatus(successMessage);
                }
            }
            catch (Exception exception)
            {
                SetStatus(exception.Message, true);
                MessageBox.Show(this, exception.Message, "Hospital Management System", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected bool CanAccess(AppModule module)
        {
            if (CurrentUser.RoleName == AppRoles.Admin)
            {
                return true;
            }

            if (module == AppModule.Dashboard)
            {
                return true;
            }

            if (CurrentUser.RoleName == AppRoles.Doctor)
            {
                return module == AppModule.Patients || module == AppModule.MedicalRecords;
            }

            if (CurrentUser.RoleName == AppRoles.Receptionist)
            {
                return module == AppModule.Patients || module == AppModule.Appointments;
            }

            return false;
        }
    }
}
