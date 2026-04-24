using System;
using System.Collections.Generic;
using System.Windows.Forms;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Services;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Forms
{
    public sealed class AdmissionForm : ModuleFormBase
    {
        private readonly int? _contextPatientId;
        private readonly DataGridView _grid;
        private readonly ComboBox _patientComboBox;
        private readonly ComboBox _doctorComboBox;
        private readonly ComboBox _bedComboBox;
        private readonly DateTimePicker _admissionDatePicker;
        private readonly DateTimePicker _dischargeDatePicker;
        private readonly ComboBox _statusComboBox;
        private readonly TextBox _reasonTextBox;
        private List<AdmissionSummary> _admissions;
        private int _selectedAdmissionId;

        public AdmissionForm(ServiceRegistry services, SessionUser currentUser, Action<AppModule, int?> navigator, int? contextPatientId = null)
            : base(services, currentUser, navigator, "Admissions", "Admit patients, assign beds, and update occupancy in real time.")
        {
            _contextPatientId = contextPatientId;
            _admissions = new List<AdmissionSummary>();

            _grid = ControlFactory.CreateGrid();
            _patientComboBox = ControlFactory.CreateComboBox();
            _doctorComboBox = ControlFactory.CreateComboBox();
            _bedComboBox = ControlFactory.CreateComboBox();
            _admissionDatePicker = ControlFactory.CreateDatePicker(includeTime: true);
            _dischargeDatePicker = ControlFactory.CreateDatePicker(includeTime: true);
            _statusComboBox = ControlFactory.CreateComboBox();
            _reasonTextBox = ControlFactory.CreateTextBox(multiline: true);

            BuildLayout();
            LoadLookups();
            LoadAdmissions();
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
            _grid.Dock = DockStyle.Fill;
            listPanel.Controls.Add(_grid);
            listPanel.Controls.Add(ControlFactory.CreateSectionTitle("Admissions", "Active and discharged admissions update bed status in the room module."));

            var editorPanel = ControlFactory.CreateSurface(new Padding(14));
            editorPanel.Dock = DockStyle.Fill;

            var buttonBar = ControlFactory.CreateButtonBar();
            var newButton = ControlFactory.CreateSecondaryButton("New");
            var saveButton = ControlFactory.CreatePrimaryButton("Save");
            var dischargeButton = ControlFactory.CreateSecondaryButton("Discharge");
            var refreshButton = ControlFactory.CreateSecondaryButton("Refresh Beds");

            newButton.Click += (_, __) => ClearForm();
            saveButton.Click += (_, __) => ExecuteSafely(SaveAdmission, "Admission saved.");
            dischargeButton.Click += (_, __) => ExecuteSafely(DischargeSelectedAdmission, "Admission discharged.");
            refreshButton.Click += (_, __) => ExecuteSafely(LoadLookups, "Bed and staff lists refreshed.");
            buttonBar.Controls.AddRange(new Control[] { newButton, saveButton, dischargeButton, refreshButton });

            var editorLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1
            };

            _dischargeDatePicker.ShowCheckBox = true;

            editorLayout.Controls.Add(buttonBar);
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Patient", _patientComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Attending Doctor", _doctorComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Bed", _bedComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Admission Date", _admissionDatePicker));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Discharge Date", _dischargeDatePicker));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Status", _statusComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Reason", _reasonTextBox, 110));

            var editorScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            editorScroll.Controls.Add(editorLayout);
            editorPanel.Controls.Add(editorScroll);
            editorPanel.Controls.Add(ControlFactory.CreateSectionTitle("Admission Details"));

            splitContainer.Panel1.Controls.Add(listPanel);
            splitContainer.Panel2.Controls.Add(editorPanel);
            BodyPanel.Controls.Add(splitContainer);

            _grid.SelectionChanged += (_, __) => LoadSelectedAdmission();
            _grid.DataBindingComplete += (_, __) => ApplyStatusColors();
            _statusComboBox.SelectedValueChanged += (_, __) => SyncDischargeState();
        }

        private void LoadLookups()
        {
            ControlFactory.BindLookup(_patientComboBox, Services.LookupService.GetPatients(), includeEmpty: true);
            ControlFactory.BindLookup(_doctorComboBox, Services.LookupService.GetDoctors(), includeEmpty: true, emptyText: "Optional doctor");
            ControlFactory.BindLookup(_bedComboBox, Services.LookupService.GetBeds(availableOnly: false), includeEmpty: true);
            ControlFactory.SetItems(_statusComboBox, AdmissionStatuses.Active, AdmissionStatuses.Reserved, AdmissionStatuses.Discharged);

            if (_contextPatientId.HasValue)
            {
                _patientComboBox.SelectedValue = _contextPatientId.Value;
            }
        }

        private void LoadAdmissions()
        {
            _admissions = Services.AdmissionService.GetAdmissions(_contextPatientId);
            _grid.DataSource = null;
            _grid.DataSource = _admissions;

            ControlFactory.HideColumns(_grid, "PatientId", "DoctorId", "BedId");
            if (_grid.Columns.Contains("AdmissionId"))
            {
                _grid.Columns["AdmissionId"].Visible = false;
            }

            if (_grid.Rows.Count > 0)
            {
                _grid.Rows[0].Selected = true;
            }

            ApplyStatusColors();
            SetStatus($"{_admissions.Count} admission record(s) loaded.");
        }

        private void ApplyStatusColors()
        {
            foreach (DataGridViewRow row in _grid.Rows)
            {
                if (!(row.DataBoundItem is AdmissionSummary admission) || !_grid.Columns.Contains("Status"))
                {
                    continue;
                }

                UiTheme.ApplyStatusCellStyle(row.Cells["Status"], UiTheme.GetAdmissionStatusColor(admission.Status));
            }
        }

        private void LoadSelectedAdmission()
        {
            if (_grid.CurrentRow?.DataBoundItem is AdmissionSummary admission)
            {
                _selectedAdmissionId = admission.AdmissionId;
                _patientComboBox.SelectedValue = admission.PatientId;
                _doctorComboBox.SelectedValue = admission.DoctorId.GetValueOrDefault();
                _bedComboBox.SelectedValue = admission.BedId;
                _admissionDatePicker.Value = admission.AdmissionDate;
                _dischargeDatePicker.Checked = admission.DischargeDate.HasValue;
                _dischargeDatePicker.Value = admission.DischargeDate ?? DateTime.Now;
                _statusComboBox.SelectedItem = admission.Status;
                _reasonTextBox.Text = admission.Reason;
            }
        }

        private void SaveAdmission()
        {
            var admission = new Admission
            {
                AdmissionId = _selectedAdmissionId,
                PatientId = ControlFactory.GetSelectedId(_patientComboBox),
                DoctorId = ControlFactory.GetSelectedId(_doctorComboBox) == 0 ? (int?)null : ControlFactory.GetSelectedId(_doctorComboBox),
                BedId = ControlFactory.GetSelectedId(_bedComboBox),
                AdmissionDate = _admissionDatePicker.Value,
                DischargeDate = _dischargeDatePicker.Checked ? _dischargeDatePicker.Value : (DateTime?)null,
                Status = Convert.ToString(_statusComboBox.SelectedItem),
                Reason = _reasonTextBox.Text
            };

            _selectedAdmissionId = Services.AdmissionService.SaveAdmission(admission);
            LoadLookups();
            LoadAdmissions();
        }

        private void DischargeSelectedAdmission()
        {
            if (_selectedAdmissionId == 0)
            {
                throw new InvalidOperationException("Select an admission first.");
            }

            _statusComboBox.SelectedItem = AdmissionStatuses.Discharged;
            _dischargeDatePicker.Checked = true;
            _dischargeDatePicker.Value = DateTime.Now;
            SaveAdmission();
        }

        private void SyncDischargeState()
        {
            if (Convert.ToString(_statusComboBox.SelectedItem) == AdmissionStatuses.Discharged)
            {
                _dischargeDatePicker.Checked = true;
                if (_dischargeDatePicker.Value < _admissionDatePicker.Value)
                {
                    _dischargeDatePicker.Value = DateTime.Now;
                }
            }
        }

        private void ClearForm()
        {
            _selectedAdmissionId = 0;
            if (_contextPatientId.HasValue)
            {
                _patientComboBox.SelectedValue = _contextPatientId.Value;
            }
            else
            {
                _patientComboBox.SelectedIndex = 0;
            }

            _doctorComboBox.SelectedIndex = 0;
            _bedComboBox.SelectedIndex = 0;
            _admissionDatePicker.Value = DateTime.Now;
            _dischargeDatePicker.Checked = false;
            _statusComboBox.SelectedItem = AdmissionStatuses.Active;
            _reasonTextBox.Clear();
        }
    }
}
