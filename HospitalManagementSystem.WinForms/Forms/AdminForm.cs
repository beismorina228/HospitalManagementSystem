using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Services;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Forms
{
    public sealed class AdminForm : ModuleFormBase
    {
        private readonly DataGridView _grid;
        private readonly ComboBox _roleComboBox;
        private readonly ComboBox _doctorComboBox;
        private readonly TextBox _usernameTextBox;
        private readonly TextBox _displayNameTextBox;
        private readonly TextBox _passwordTextBox;
        private readonly CheckBox _activeCheckBox;
        private List<UserAccount> _users;
        private int _selectedUserId;
        private string _existingPasswordHash;

        public AdminForm(ServiceRegistry services, SessionUser currentUser, Action<AppModule, int?> navigator)
            : base(services, currentUser, navigator, "Administration", "Manage system accounts, roles, and linked doctor credentials.")
        {
            _users = new List<UserAccount>();
            _grid = ControlFactory.CreateGrid();
            _roleComboBox = ControlFactory.CreateComboBox();
            _doctorComboBox = ControlFactory.CreateComboBox();
            _usernameTextBox = ControlFactory.CreateTextBox();
            _displayNameTextBox = ControlFactory.CreateTextBox();
            _passwordTextBox = ControlFactory.CreateTextBox();
            _activeCheckBox = new CheckBox { Text = "Active account", Dock = DockStyle.Top, Height = 32 };

            BuildLayout();
            LoadLookups();
            LoadUsers();
        }

        private void BuildLayout()
        {
            _passwordTextBox.UseSystemPasswordChar = true;

            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterDistance = 760,
                FixedPanel = FixedPanel.Panel2
            };

            var listPanel = ControlFactory.CreateSurface(new Padding(12));
            listPanel.Dock = DockStyle.Fill;
            _grid.Dock = DockStyle.Fill;
            listPanel.Controls.Add(_grid);
            listPanel.Controls.Add(ControlFactory.CreateSectionTitle("Users", "Admin users have full access. Doctor and receptionist accounts stay role-scoped."));

            var editorPanel = ControlFactory.CreateSurface(new Padding(14));
            editorPanel.Dock = DockStyle.Fill;

            var buttonBar = ControlFactory.CreateButtonBar();
            var newButton = ControlFactory.CreateSecondaryButton("New");
            var saveButton = ControlFactory.CreatePrimaryButton("Save");
            var refreshButton = ControlFactory.CreateSecondaryButton("Refresh");
            newButton.Click += (_, __) => ClearForm();
            saveButton.Click += (_, __) => ExecuteSafely(SaveUser, "User account saved.");
            refreshButton.Click += (_, __) => ExecuteSafely(() =>
            {
                LoadLookups();
                LoadUsers();
            }, "Lists refreshed.");
            buttonBar.Controls.AddRange(new Control[] { newButton, saveButton, refreshButton });

            var hintLabel = new Label
            {
                Text = "Leave password blank to keep the current password when editing an existing account.",
                Dock = DockStyle.Top,
                Height = 44,
                ForeColor = UiTheme.MutedText
            };

            var editorLayout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
            editorLayout.Controls.Add(buttonBar);
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Role", _roleComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Linked Doctor", _doctorComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Username", _usernameTextBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Display Name", _displayNameTextBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Password", _passwordTextBox));
            editorLayout.Controls.Add(_activeCheckBox);
            editorLayout.Controls.Add(hintLabel);

            var editorScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            editorScroll.Controls.Add(editorLayout);
            editorPanel.Controls.Add(editorScroll);
            editorPanel.Controls.Add(ControlFactory.CreateSectionTitle("User Details"));

            splitContainer.Panel1.Controls.Add(listPanel);
            splitContainer.Panel2.Controls.Add(editorPanel);
            BodyPanel.Controls.Add(splitContainer);

            _grid.SelectionChanged += (_, __) => LoadSelectedUser();
            _roleComboBox.SelectedValueChanged += (_, __) => SyncDoctorLinkState();
        }

        private void LoadLookups()
        {
            var roles = Services.LookupService.GetRoles();
            ControlFactory.BindLookup(_roleComboBox, roles, includeEmpty: true);

            var doctors = Services.DoctorService.GetDoctors()
                .Select(doctor => new LookupItem { Id = doctor.DoctorId, Name = doctor.FullName });
            ControlFactory.BindLookup(_doctorComboBox, doctors, includeEmpty: true, emptyText: "No doctor link");
        }

        private void LoadUsers()
        {
            _users = Services.AdminService.GetUsers();
            _grid.DataSource = null;
            _grid.DataSource = _users;
            ControlFactory.HideColumns(_grid, "UserId", "RoleId", "DoctorId", "PasswordHash", "CreatedAt");

            if (_grid.Rows.Count > 0)
            {
                _grid.Rows[0].Selected = true;
            }

            SetStatus($"{_users.Count} user account(s) loaded.");
        }

        private void LoadSelectedUser()
        {
            if (_grid.CurrentRow?.DataBoundItem is UserAccount user)
            {
                _selectedUserId = user.UserId;
                _existingPasswordHash = user.PasswordHash;
                _roleComboBox.SelectedValue = user.RoleId;
                _doctorComboBox.SelectedValue = user.DoctorId.GetValueOrDefault();
                _usernameTextBox.Text = user.Username;
                _displayNameTextBox.Text = user.DisplayName;
                _passwordTextBox.Clear();
                _activeCheckBox.Checked = user.IsActive;
                SyncDoctorLinkState();
            }
        }

        private void SaveUser()
        {
            var user = new UserAccount
            {
                UserId = _selectedUserId,
                RoleId = ControlFactory.GetSelectedId(_roleComboBox),
                DoctorId = _doctorComboBox.Enabled && ControlFactory.GetSelectedId(_doctorComboBox) > 0
                    ? (int?)ControlFactory.GetSelectedId(_doctorComboBox)
                    : null,
                Username = _usernameTextBox.Text,
                DisplayName = _displayNameTextBox.Text,
                PasswordHash = _existingPasswordHash,
                IsActive = _activeCheckBox.Checked
            };

            var password = string.IsNullOrWhiteSpace(_passwordTextBox.Text) ? null : _passwordTextBox.Text;
            _selectedUserId = Services.AdminService.SaveUser(user, password);
            LoadUsers();
        }

        private void SyncDoctorLinkState()
        {
            var selectedRole = _roleComboBox.Text;
            var shouldEnableDoctor = string.Equals(selectedRole, AppRoles.Doctor, StringComparison.OrdinalIgnoreCase);
            _doctorComboBox.Enabled = shouldEnableDoctor;
            if (!shouldEnableDoctor)
            {
                _doctorComboBox.SelectedIndex = 0;
            }
        }

        private void ClearForm()
        {
            _selectedUserId = 0;
            _existingPasswordHash = null;
            _roleComboBox.SelectedIndex = 0;
            _doctorComboBox.SelectedIndex = 0;
            _usernameTextBox.Clear();
            _displayNameTextBox.Clear();
            _passwordTextBox.Clear();
            _activeCheckBox.Checked = true;
            SyncDoctorLinkState();
        }
    }
}
