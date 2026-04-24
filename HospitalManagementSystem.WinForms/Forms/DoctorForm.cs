using System;
using System.Collections.Generic;
using System.Windows.Forms;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Services;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Forms
{
    public sealed class DoctorForm : ModuleFormBase
    {
        private readonly TextBox _searchTextBox;
        private readonly DataGridView _grid;
        private readonly TextBox _fullNameTextBox;
        private readonly TextBox _specializationTextBox;
        private readonly TextBox _availabilityTextBox;
        private readonly ComboBox _statusComboBox;
        private readonly NumericUpDown _consultationFeeInput;
        private List<Doctor> _doctors;
        private int _selectedDoctorId;

        public DoctorForm(ServiceRegistry services, SessionUser currentUser, Action<AppModule, int?> navigator)
            : base(services, currentUser, navigator, "Doctor Management", "Maintain the medical staff directory, availability, and consultation fees.")
        {
            _doctors = new List<Doctor>();
            _searchTextBox = ControlFactory.CreateTextBox();
            _grid = ControlFactory.CreateGrid();
            _fullNameTextBox = ControlFactory.CreateTextBox();
            _specializationTextBox = ControlFactory.CreateTextBox();
            _availabilityTextBox = ControlFactory.CreateTextBox();
            _statusComboBox = ControlFactory.CreateComboBox();
            _consultationFeeInput = ControlFactory.CreateNumericInput(decimals: 2, increment: 5, maximum: 10000);

            BuildLayout();
            ControlFactory.SetItems(_statusComboBox, DoctorStatuses.Available, DoctorStatuses.Busy);
            LoadDoctors();
        }

        private void BuildLayout()
        {
            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterDistance = 760,
                FixedPanel = FixedPanel.Panel2
            };

            var listPanel = ControlFactory.CreateSurface(new Padding(12));
            listPanel.Dock = DockStyle.Fill;
            listPanel.Controls.Add(_grid);
            listPanel.Controls.Add(ControlFactory.CreateSectionTitle("Doctors", "Search by doctor name or specialization."));
            _grid.Dock = DockStyle.Fill;

            var editorPanel = ControlFactory.CreateSurface(new Padding(14));
            editorPanel.Dock = DockStyle.Fill;

            var buttonBar = ControlFactory.CreateButtonBar();
            var newButton = ControlFactory.CreateSecondaryButton("New");
            var saveButton = ControlFactory.CreatePrimaryButton("Save");
            var deleteButton = ControlFactory.CreateDangerButton("Delete");
            var refreshButton = ControlFactory.CreateSecondaryButton("Refresh");

            newButton.Click += (_, __) => ClearForm();
            saveButton.Click += (_, __) => ExecuteSafely(SaveDoctor, "Doctor record saved.");
            deleteButton.Click += (_, __) => ExecuteSafely(DeleteDoctor);
            refreshButton.Click += (_, __) => ExecuteSafely(LoadDoctors);
            buttonBar.Controls.AddRange(new Control[] { newButton, saveButton, deleteButton, refreshButton });

            var editorLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1
            };

            editorLayout.Controls.Add(buttonBar);
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Doctor Name", _fullNameTextBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Specialization", _specializationTextBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Availability", _availabilityTextBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Status", _statusComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Consultation Fee", _consultationFeeInput));

            var editorScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            editorScroll.Controls.Add(editorLayout);
            editorPanel.Controls.Add(editorScroll);
            editorPanel.Controls.Add(ControlFactory.CreateSectionTitle("Doctor Details"));

            splitContainer.Panel1.Controls.Add(listPanel);
            splitContainer.Panel2.Controls.Add(editorPanel);

            var searchPanel = ControlFactory.CreateSurface(new Padding(12));
            searchPanel.Dock = DockStyle.Top;
            searchPanel.Height = 70;

            var searchLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4
            };

            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var searchLabel = new Label { Text = "Search", Anchor = AnchorStyles.Left, AutoSize = true, ForeColor = UiTheme.MutedText };
            var searchButton = ControlFactory.CreatePrimaryButton("Apply");
            var clearButton = ControlFactory.CreateSecondaryButton("Clear");

            searchButton.Click += (_, __) => ExecuteSafely(LoadDoctors);
            clearButton.Click += (_, __) =>
            {
                _searchTextBox.Clear();
                ExecuteSafely(LoadDoctors);
            };

            searchLayout.Controls.Add(searchLabel, 0, 0);
            searchLayout.Controls.Add(_searchTextBox, 1, 0);
            searchLayout.Controls.Add(searchButton, 2, 0);
            searchLayout.Controls.Add(clearButton, 3, 0);
            searchPanel.Controls.Add(searchLayout);

            BodyPanel.Controls.Add(splitContainer);
            BodyPanel.Controls.Add(searchPanel);

            _grid.SelectionChanged += (_, __) => LoadSelectedDoctor();
        }

        private void LoadDoctors()
        {
            _doctors = Services.DoctorService.GetDoctors(_searchTextBox.Text);
            _grid.DataSource = null;
            _grid.DataSource = _doctors;

            ControlFactory.HideColumns(_grid, "CreatedAt");
            if (_grid.Columns.Contains("DoctorId"))
            {
                _grid.Columns["DoctorId"].Visible = false;
            }

            if (_grid.Rows.Count > 0)
            {
                _grid.Rows[0].Selected = true;
            }

            SetStatus($"{_doctors.Count} doctor record(s) loaded.");
        }

        private void LoadSelectedDoctor()
        {
            if (_grid.CurrentRow?.DataBoundItem is Doctor doctor)
            {
                _selectedDoctorId = doctor.DoctorId;
                _fullNameTextBox.Text = doctor.FullName;
                _specializationTextBox.Text = doctor.Specialization;
                _availabilityTextBox.Text = doctor.Availability;
                _statusComboBox.SelectedItem = doctor.Status;
                _consultationFeeInput.Value = doctor.ConsultationFee;
            }
        }

        private void SaveDoctor()
        {
            var doctor = new Doctor
            {
                DoctorId = _selectedDoctorId,
                FullName = _fullNameTextBox.Text,
                Specialization = _specializationTextBox.Text,
                Availability = _availabilityTextBox.Text,
                Status = Convert.ToString(_statusComboBox.SelectedItem),
                ConsultationFee = _consultationFeeInput.Value
            };

            _selectedDoctorId = Services.DoctorService.SaveDoctor(doctor);
            LoadDoctors();
        }

        private void DeleteDoctor()
        {
            if (_selectedDoctorId == 0)
            {
                throw new InvalidOperationException("Select a doctor before deleting.");
            }

            if (MessageBox.Show(this, "Delete the selected doctor?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            Services.DoctorService.DeleteDoctor(_selectedDoctorId);
            ClearForm();
            LoadDoctors();
            SetStatus("Doctor deleted.");
        }

        private void ClearForm()
        {
            _selectedDoctorId = 0;
            _fullNameTextBox.Clear();
            _specializationTextBox.Clear();
            _availabilityTextBox.Clear();
            _statusComboBox.SelectedIndex = 0;
            _consultationFeeInput.Value = 0;
        }
    }
}
