using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Services;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Forms
{
    public sealed class PatientForm : ModuleFormBase
    {
        private readonly int? _contextPatientId;
        private readonly TextBox _searchTextBox;
        private readonly DataGridView _grid;
        private readonly TextBox _fullNameTextBox;
        private readonly TextBox _personalIdTextBox;
        private readonly DateTimePicker _dateOfBirthPicker;
        private readonly ComboBox _genderComboBox;
        private readonly TextBox _phoneTextBox;
        private readonly TextBox _addressTextBox;
        private readonly ComboBox _bloodGroupComboBox;
        private readonly TextBox _allergiesTextBox;
        private List<Patient> _patients;
        private int _selectedPatientId;

        public PatientForm(ServiceRegistry services, SessionUser currentUser, Action<AppModule, int?> navigator, int? contextPatientId = null)
            : base(services, currentUser, navigator, "Patient Management", "Register, update, and route patients into appointments or admissions.")
        {
            _contextPatientId = contextPatientId;
            _patients = new List<Patient>();

            _searchTextBox = ControlFactory.CreateTextBox();
            _grid = ControlFactory.CreateGrid();
            _fullNameTextBox = ControlFactory.CreateTextBox();
            _personalIdTextBox = ControlFactory.CreateTextBox();
            _dateOfBirthPicker = ControlFactory.CreateDatePicker();
            _genderComboBox = ControlFactory.CreateComboBox();
            _phoneTextBox = ControlFactory.CreateTextBox();
            _addressTextBox = ControlFactory.CreateTextBox(multiline: true);
            _bloodGroupComboBox = ControlFactory.CreateComboBox();
            _allergiesTextBox = ControlFactory.CreateTextBox(multiline: true);

            BuildLayout();
            LoadReferenceData();
            LoadPatients();
        }

        private void BuildLayout()
        {
            var container = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1
            };

            container.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            container.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var searchPanel = ControlFactory.CreateSurface(new Padding(12));
            searchPanel.Height = 70;
            searchPanel.Dock = DockStyle.Fill;

            var searchLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4
            };

            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var searchLabel = new Label
            {
                Text = "Search patients",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                ForeColor = UiTheme.MutedText,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold)
            };

            var searchButton = ControlFactory.CreatePrimaryButton("Refresh");
            searchButton.Click += (_, __) => ExecuteSafely(LoadPatients);

            var clearButton = ControlFactory.CreateSecondaryButton("Clear");
            clearButton.Click += (_, __) =>
            {
                _searchTextBox.Clear();
                ExecuteSafely(LoadPatients);
            };

            searchLayout.Controls.Add(searchLabel, 0, 0);
            searchLayout.Controls.Add(_searchTextBox, 1, 0);
            searchLayout.Controls.Add(searchButton, 2, 0);
            searchLayout.Controls.Add(clearButton, 3, 0);
            searchPanel.Controls.Add(searchLayout);

            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterDistance = 760,
                FixedPanel = FixedPanel.Panel2
            };

            var listPanel = ControlFactory.CreateSurface(new Padding(12));
            listPanel.Dock = DockStyle.Fill;
            listPanel.Controls.Add(_grid);
            listPanel.Controls.Add(ControlFactory.CreateSectionTitle("Patients", "Select a patient to edit details or continue the workflow."));
            _grid.Dock = DockStyle.Fill;

            var editorPanel = ControlFactory.CreateSurface(new Padding(14));
            editorPanel.Dock = DockStyle.Fill;

            var buttonBar = ControlFactory.CreateButtonBar();
            var newButton = ControlFactory.CreateSecondaryButton("New");
            var saveButton = ControlFactory.CreatePrimaryButton("Save");
            var deleteButton = ControlFactory.CreateDangerButton("Delete");
            var appointmentButton = ControlFactory.CreateSecondaryButton("Schedule");
            var admissionButton = ControlFactory.CreateSecondaryButton("Admit");

            newButton.Click += (_, __) => ClearForm();
            saveButton.Click += (_, __) => ExecuteSafely(SavePatient, "Patient saved successfully.");
            deleteButton.Click += (_, __) => ExecuteSafely(DeletePatient);
            appointmentButton.Click += (_, __) => NavigateTo(AppModule.Appointments);
            admissionButton.Click += (_, __) => NavigateTo(AppModule.Admissions);
            appointmentButton.Enabled = CanAccess(AppModule.Appointments);
            admissionButton.Enabled = CanAccess(AppModule.Admissions);

            buttonBar.Controls.AddRange(new Control[] { newButton, saveButton, deleteButton, appointmentButton, admissionButton });

            var editorLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1
            };

            editorLayout.Controls.Add(buttonBar);
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Full Name", _fullNameTextBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Personal ID", _personalIdTextBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Date of Birth", _dateOfBirthPicker));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Gender", _genderComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Phone", _phoneTextBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Address", _addressTextBox, 100));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Blood Group", _bloodGroupComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Allergies", _allergiesTextBox, 100));

            var editorScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            editorScroll.Controls.Add(editorLayout);
            editorPanel.Controls.Add(editorScroll);
            editorPanel.Controls.Add(ControlFactory.CreateSectionTitle("Patient Details", "All fields are validated before saving."));

            splitContainer.Panel1.Controls.Add(listPanel);
            splitContainer.Panel2.Controls.Add(editorPanel);

            container.Controls.Add(searchPanel, 0, 0);
            container.Controls.Add(splitContainer, 0, 1);
            BodyPanel.Controls.Add(container);

            _grid.SelectionChanged += (_, __) => LoadSelectedPatient();
        }

        private void LoadReferenceData()
        {
            ControlFactory.SetItems(_genderComboBox, "Female", "Male", "Other");
            ControlFactory.SetItems(_bloodGroupComboBox, "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-");
        }

        private void LoadPatients()
        {
            _patients = Services.PatientService.GetPatients(_searchTextBox.Text);
            _grid.DataSource = null;
            _grid.DataSource = _patients;
            ControlFactory.HideColumns(_grid, "CreatedAt");

            if (_grid.Columns.Contains("PatientId"))
            {
                _grid.Columns["PatientId"].Visible = false;
            }

            if (_grid.Columns.Contains("FullName"))
            {
                _grid.Columns["FullName"].HeaderText = "Patient";
            }

            if (_grid.Columns.Contains("PersonalId"))
            {
                _grid.Columns["PersonalId"].HeaderText = "Personal ID";
            }

            if (_contextPatientId.HasValue)
            {
                SelectPatientRow(_contextPatientId.Value);
            }
            else if (_grid.Rows.Count > 0)
            {
                _grid.Rows[0].Selected = true;
            }

            SetStatus($"{_patients.Count} patient record(s) loaded.");
        }

        private void SelectPatientRow(int patientId)
        {
            foreach (DataGridViewRow row in _grid.Rows)
            {
                if (row.DataBoundItem is Patient patient && patient.PatientId == patientId)
                {
                    row.Selected = true;
                    _grid.CurrentCell = row.Cells[1];
                    break;
                }
            }
        }

        private void LoadSelectedPatient()
        {
            if (_grid.CurrentRow?.DataBoundItem is Patient patient)
            {
                _selectedPatientId = patient.PatientId;
                _fullNameTextBox.Text = patient.FullName;
                _personalIdTextBox.Text = patient.PersonalId;
                _dateOfBirthPicker.Value = patient.DateOfBirth;
                _genderComboBox.SelectedItem = patient.Gender;
                _phoneTextBox.Text = patient.Phone;
                _addressTextBox.Text = patient.Address;
                _bloodGroupComboBox.SelectedItem = patient.BloodGroup;
                _allergiesTextBox.Text = patient.Allergies;
            }
        }

        private void SavePatient()
        {
            var patient = new Patient
            {
                PatientId = _selectedPatientId,
                FullName = _fullNameTextBox.Text,
                PersonalId = _personalIdTextBox.Text,
                DateOfBirth = _dateOfBirthPicker.Value.Date,
                Gender = Convert.ToString(_genderComboBox.SelectedItem),
                Phone = _phoneTextBox.Text,
                Address = _addressTextBox.Text,
                BloodGroup = Convert.ToString(_bloodGroupComboBox.SelectedItem),
                Allergies = _allergiesTextBox.Text
            };

            var patientId = Services.PatientService.SavePatient(patient);
            _selectedPatientId = patientId;
            LoadPatients();
            SelectPatientRow(patientId);
        }

        private void DeletePatient()
        {
            if (_selectedPatientId == 0)
            {
                throw new InvalidOperationException("Select a patient before deleting.");
            }

            var confirm = MessageBox.Show(
                this,
                "Delete the selected patient?",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            Services.PatientService.DeletePatient(_selectedPatientId);
            ClearForm();
            LoadPatients();
            SetStatus("Patient deleted.");
        }

        private void NavigateTo(AppModule module)
        {
            if (_selectedPatientId == 0)
            {
                SetStatus("Select a patient first.", true);
                return;
            }

            Navigator?.Invoke(module, _selectedPatientId);
        }

        private void ClearForm()
        {
            _selectedPatientId = 0;
            _fullNameTextBox.Clear();
            _personalIdTextBox.Clear();
            _dateOfBirthPicker.Value = DateTime.Today.AddYears(-30);
            _genderComboBox.SelectedIndex = 0;
            _phoneTextBox.Clear();
            _addressTextBox.Clear();
            _bloodGroupComboBox.SelectedIndex = 0;
            _allergiesTextBox.Clear();
            SetStatus("Ready for a new patient entry.");
        }
    }
}
