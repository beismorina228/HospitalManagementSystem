using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Services;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Forms
{
    public sealed class DashboardForm : Form
    {
        private readonly ServiceRegistry _services;
        private readonly SessionUser _currentUser;
        private readonly Panel _contentPanel;
        private readonly Panel _overviewPanel;
        private readonly Dictionary<AppModule, Button> _navButtons;
        private readonly Label _patientsStatLabel;
        private readonly Label _appointmentsStatLabel;
        private readonly Label _doctorsStatLabel;
        private readonly Label _admissionsStatLabel;
        private readonly DataGridView _todaysAppointmentsGrid;
        private readonly DataGridView _activeAdmissionsGrid;
        private Form _activeModuleForm;

        public DashboardForm(ServiceRegistry services, SessionUser currentUser)
        {
            _services = services;
            _currentUser = currentUser;
            _navButtons = new Dictionary<AppModule, Button>();

            Text = "Hospital Management System";
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1280, 820);
            BackColor = UiTheme.Background;

            var sidebar = BuildSidebar();
            var topBar = BuildTopBar();
            _contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.Background,
                Padding = new Padding(0, 0, 0, 0)
            };

            _overviewPanel = BuildOverviewPanel(out _patientsStatLabel, out _appointmentsStatLabel, out _doctorsStatLabel, out _admissionsStatLabel, out _todaysAppointmentsGrid, out _activeAdmissionsGrid);

            Controls.Add(_contentPanel);
            Controls.Add(topBar);
            Controls.Add(sidebar);

            ShowOverview();
        }

        public bool LogoutRequested { get; private set; }

        private Panel BuildSidebar()
        {
            var sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 230,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(18)
            };

            var title = new Label
            {
                Text = "HIS",
                Dock = DockStyle.Top,
                Height = 52,
                Font = new Font("Segoe UI Semibold", 22F, FontStyle.Bold),
                ForeColor = Color.White
            };

            var subtitle = new Label
            {
                Text = "Hospital Management",
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(191, 219, 254)
            };

            var buttonHost = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                Top = 92,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true
            };

            AddNavButton(buttonHost, AppModule.Dashboard, "Dashboard");
            AddNavButton(buttonHost, AppModule.Patients, "Patients");
            AddNavButton(buttonHost, AppModule.Doctors, "Doctors");
            AddNavButton(buttonHost, AppModule.Appointments, "Appointments");
            AddNavButton(buttonHost, AppModule.MedicalRecords, "Medical Records");
            AddNavButton(buttonHost, AppModule.Admissions, "Admissions");
            AddNavButton(buttonHost, AppModule.Rooms, "Rooms & Beds");
            AddNavButton(buttonHost, AppModule.Billing, "Billing");
            AddNavButton(buttonHost, AppModule.Pharmacy, "Pharmacy");
            AddNavButton(buttonHost, AppModule.Reports, "Reports");
            AddNavButton(buttonHost, AppModule.Admin, "Admin");

            var logoutButton = CreateSidebarButton("Logout");
            logoutButton.Dock = DockStyle.Bottom;
            logoutButton.Click += (_, __) =>
            {
                LogoutRequested = true;
                DialogResult = DialogResult.Retry;
                Close();
            };

            var exitButton = CreateSidebarButton("Exit");
            exitButton.Dock = DockStyle.Bottom;
            exitButton.Click += (_, __) => Close();

            sidebar.Controls.Add(buttonHost);
            sidebar.Controls.Add(exitButton);
            sidebar.Controls.Add(logoutButton);
            sidebar.Controls.Add(subtitle);
            sidebar.Controls.Add(title);
            return sidebar;
        }

        private Panel BuildTopBar()
        {
            var topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor = UiTheme.Panel,
                Padding = new Padding(20, 16, 20, 16)
            };

            var welcomeLabel = new Label
            {
                Text = $"Signed in as {_currentUser.DisplayName}",
                Dock = DockStyle.Left,
                Width = 320,
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                ForeColor = UiTheme.Text
            };

            var roleLabel = new Label
            {
                Text = $"Role: {_currentUser.RoleName}",
                Dock = DockStyle.Right,
                Width = 180,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = UiTheme.Secondary,
                Font = new Font("Segoe UI", 10F)
            };

            topBar.Controls.Add(roleLabel);
            topBar.Controls.Add(welcomeLabel);
            return topBar;
        }

        private void AddNavButton(Control container, AppModule module, string text)
        {
            if (!CanAccess(module))
            {
                return;
            }

            var button = CreateSidebarButton(text);
            button.Click += (_, __) => OpenModule(module);
            container.Controls.Add(button);
            _navButtons[module] = button;
        }

        private Button CreateSidebarButton(string text)
        {
            return new Button
            {
                Text = text,
                Width = 178,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                FlatAppearance = { BorderSize = 0 },
                Font = new Font("Segoe UI", 9.5F),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 0, 8)
            };
        }

        private Panel BuildOverviewPanel(
            out Label patientsStatLabel,
            out Label appointmentsStatLabel,
            out Label doctorsStatLabel,
            out Label admissionsStatLabel,
            out DataGridView todaysAppointmentsGrid,
            out DataGridView activeAdmissionsGrid)
        {
            var root = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20),
                BackColor = UiTheme.Background
            };

            var header = ControlFactory.CreateSectionTitle("Operations Dashboard", "Monitor patient flow, appointments, doctor availability, and active admissions.");
            header.Dock = DockStyle.Top;

            var cards = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 124,
                ColumnCount = 4,
                Padding = new Padding(0, 8, 0, 12)
            };

            for (var i = 0; i < 4; i++)
            {
                cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            }

            cards.Controls.Add(CreateStatCard("Total Patients", UiTheme.Info, out patientsStatLabel), 0, 0);
            cards.Controls.Add(CreateStatCard("Today's Appointments", UiTheme.Warning, out appointmentsStatLabel), 1, 0);
            cards.Controls.Add(CreateStatCard("Available Doctors", UiTheme.Success, out doctorsStatLabel), 2, 0);
            cards.Controls.Add(CreateStatCard("Active Admissions", UiTheme.Danger, out admissionsStatLabel), 3, 0);

            var bottomSplit = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterDistance = 820
            };

            todaysAppointmentsGrid = ControlFactory.CreateGrid();
            todaysAppointmentsGrid.Dock = DockStyle.Fill;
            activeAdmissionsGrid = ControlFactory.CreateGrid();
            activeAdmissionsGrid.Dock = DockStyle.Fill;

            var appointmentsPanel = ControlFactory.CreateSurface(new Padding(12));
            appointmentsPanel.Dock = DockStyle.Fill;
            appointmentsPanel.Controls.Add(todaysAppointmentsGrid);
            appointmentsPanel.Controls.Add(ControlFactory.CreateSectionTitle("Today's Appointments", "Reception and doctors can track the live daily schedule."));

            var admissionsPanel = ControlFactory.CreateSurface(new Padding(12));
            admissionsPanel.Dock = DockStyle.Fill;
            admissionsPanel.Controls.Add(activeAdmissionsGrid);
            admissionsPanel.Controls.Add(ControlFactory.CreateSectionTitle("Active Admissions", "Current in-patient activity and room occupancy."));

            bottomSplit.Panel1.Controls.Add(appointmentsPanel);
            bottomSplit.Panel2.Controls.Add(admissionsPanel);

            root.Controls.Add(bottomSplit);
            root.Controls.Add(cards);
            root.Controls.Add(header);
            return root;
        }

        private Panel CreateStatCard(string title, Color accent, out Label valueLabel)
        {
            var panel = ControlFactory.CreateSurface(new Padding(16));
            panel.Margin = new Padding(6);
            panel.Dock = DockStyle.Fill;

            var accentBar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 6,
                BackColor = accent
            };

            valueLabel = new Label
            {
                Text = "0",
                Dock = DockStyle.Top,
                Height = 42,
                Font = new Font("Segoe UI Semibold", 24F, FontStyle.Bold),
                ForeColor = UiTheme.Text
            };

            var titleLabel = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 22,
                Font = new Font("Segoe UI", 10F),
                ForeColor = UiTheme.MutedText
            };

            panel.Controls.Add(titleLabel);
            panel.Controls.Add(valueLabel);
            panel.Controls.Add(accentBar);
            valueLabel.BringToFront();
            titleLabel.BringToFront();
            return panel;
        }

        private bool CanAccess(AppModule module)
        {
            if (_currentUser.RoleName == AppRoles.Admin)
            {
                return true;
            }

            if (module == AppModule.Dashboard)
            {
                return true;
            }

            if (_currentUser.RoleName == AppRoles.Doctor)
            {
                return module == AppModule.Patients || module == AppModule.MedicalRecords;
            }

            if (_currentUser.RoleName == AppRoles.Receptionist)
            {
                return module == AppModule.Patients || module == AppModule.Appointments;
            }

            return false;
        }

        private void OpenModule(AppModule module, int? contextId = null)
        {
            if (!CanAccess(module))
            {
                MessageBox.Show(this, "You do not have access to this module.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            HighlightButton(module);

            if (module == AppModule.Dashboard)
            {
                ShowOverview();
                return;
            }

            _contentPanel.Controls.Clear();
            _overviewPanel.Visible = false;

            _activeModuleForm?.Close();
            _activeModuleForm?.Dispose();

            switch (module)
            {
                case AppModule.Patients:
                    _activeModuleForm = new PatientForm(_services, _currentUser, OpenModule, contextId);
                    break;
                case AppModule.Doctors:
                    _activeModuleForm = new DoctorForm(_services, _currentUser, OpenModule);
                    break;
                case AppModule.Appointments:
                    _activeModuleForm = new AppointmentForm(_services, _currentUser, OpenModule, contextId);
                    break;
                case AppModule.MedicalRecords:
                    _activeModuleForm = new MedicalRecordForm(_services, _currentUser, OpenModule, contextId);
                    break;
                case AppModule.Admissions:
                    _activeModuleForm = new AdmissionForm(_services, _currentUser, OpenModule, contextId);
                    break;
                case AppModule.Rooms:
                    _activeModuleForm = new RoomManagementForm(_services, _currentUser, OpenModule);
                    break;
                case AppModule.Billing:
                    _activeModuleForm = new BillingForm(_services, _currentUser, OpenModule, contextId);
                    break;
                case AppModule.Pharmacy:
                    _activeModuleForm = new PharmacyForm(_services, _currentUser, OpenModule);
                    break;
                case AppModule.Reports:
                    _activeModuleForm = new ReportsForm(_services, _currentUser, OpenModule);
                    break;
                case AppModule.Admin:
                    _activeModuleForm = new AdminForm(_services, _currentUser, OpenModule);
                    break;
                default:
                    ShowOverview();
                    return;
            }

            _contentPanel.Controls.Add(_activeModuleForm);
            _activeModuleForm.Show();
        }

        private void ShowOverview()
        {
            _contentPanel.Controls.Clear();
            _contentPanel.Controls.Add(_overviewPanel);
            _overviewPanel.Visible = true;
            RefreshOverview();
            HighlightButton(AppModule.Dashboard);
        }

        private void HighlightButton(AppModule currentModule)
        {
            foreach (var pair in _navButtons)
            {
                pair.Value.BackColor = pair.Key == currentModule
                    ? UiTheme.Primary
                    : Color.FromArgb(30, 41, 59);
            }
        }

        private void RefreshOverview()
        {
            var stats = _services.DashboardService.GetStats();
            _patientsStatLabel.Text = stats.TotalPatients.ToString();
            _appointmentsStatLabel.Text = stats.TodaysAppointments.ToString();
            _doctorsStatLabel.Text = stats.AvailableDoctors.ToString();
            _admissionsStatLabel.Text = stats.ActiveAdmissions.ToString();

            var appointments = _services.DashboardService.GetTodaysAppointments();
            _todaysAppointmentsGrid.DataSource = null;
            _todaysAppointmentsGrid.DataSource = appointments;
            ControlFactory.HideColumns(_todaysAppointmentsGrid, "PatientId", "DoctorId");
            if (_todaysAppointmentsGrid.Columns.Contains("AppointmentId"))
            {
                _todaysAppointmentsGrid.Columns["AppointmentId"].Visible = false;
            }

            foreach (DataGridViewRow row in _todaysAppointmentsGrid.Rows)
            {
                if (row.DataBoundItem is AppointmentSummary appointment && _todaysAppointmentsGrid.Columns.Contains("Status"))
                {
                    UiTheme.ApplyStatusCellStyle(row.Cells["Status"], UiTheme.GetAppointmentStatusColor(appointment.Status));
                }
            }

            var admissions = _services.DashboardService.GetActiveAdmissions();
            _activeAdmissionsGrid.DataSource = null;
            _activeAdmissionsGrid.DataSource = admissions;
            ControlFactory.HideColumns(_activeAdmissionsGrid, "PatientId", "DoctorId", "BedId");
            if (_activeAdmissionsGrid.Columns.Contains("AdmissionId"))
            {
                _activeAdmissionsGrid.Columns["AdmissionId"].Visible = false;
            }

            foreach (DataGridViewRow row in _activeAdmissionsGrid.Rows)
            {
                if (row.DataBoundItem is AdmissionSummary admission && _activeAdmissionsGrid.Columns.Contains("Status"))
                {
                    UiTheme.ApplyStatusCellStyle(row.Cells["Status"], UiTheme.GetAdmissionStatusColor(admission.Status));
                }
            }
        }
    }
}
