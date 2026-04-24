using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Services;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Forms
{
    public sealed class MedicalRecordForm : ModuleFormBase
    {
        private readonly int? _contextAppointmentId;
        private readonly DataGridView _grid;
        private readonly ComboBox _appointmentComboBox;
        private readonly ComboBox _patientComboBox;
        private readonly ComboBox _doctorComboBox;
        private readonly DateTimePicker _recordDatePicker;
        private readonly TextBox _diagnosisTextBox;
        private readonly TextBox _prescriptionTextBox;
        private readonly TextBox _notesTextBox;
        private List<MedicalRecordSummary> _records;
        private int _selectedMedicalRecordId;

        public MedicalRecordForm(ServiceRegistry services, SessionUser currentUser, Action<AppModule, int?> navigator, int? contextAppointmentId = null)
            : base(services, currentUser, navigator, "Medical Records", "Capture diagnosis, prescription, and clinical notes linked to appointments.")
        {
            _contextAppointmentId = contextAppointmentId;
            _records = new List<MedicalRecordSummary>();

            _grid = ControlFactory.CreateGrid();
            _appointmentComboBox = ControlFactory.CreateComboBox();
            _patientComboBox = ControlFactory.CreateComboBox();
            _doctorComboBox = ControlFactory.CreateComboBox();
            _recordDatePicker = ControlFactory.CreateDatePicker();
            _diagnosisTextBox = ControlFactory.CreateTextBox(multiline: true);
            _prescriptionTextBox = ControlFactory.CreateTextBox(multiline: true);
            _notesTextBox = ControlFactory.CreateTextBox(multiline: true);

            BuildLayout();
            LoadLookups();
            LoadRecords();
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
            listPanel.Controls.Add(ControlFactory.CreateSectionTitle("Records", "Medical records complete the clinical step after an appointment."));

            var editorPanel = ControlFactory.CreateSurface(new Padding(14));
            editorPanel.Dock = DockStyle.Fill;

            var buttonBar = ControlFactory.CreateButtonBar();
            var newButton = ControlFactory.CreateSecondaryButton("New");
            var saveButton = ControlFactory.CreatePrimaryButton("Save");
            var deleteButton = ControlFactory.CreateDangerButton("Delete");
            var invoiceButton = ControlFactory.CreateSecondaryButton("Create Invoice");

            newButton.Click += (_, __) => ClearForm();
            saveButton.Click += (_, __) => ExecuteSafely(SaveRecord, "Medical record saved.");
            deleteButton.Click += (_, __) => ExecuteSafely(DeleteRecord);
            invoiceButton.Click += (_, __) => NavigateToBilling();
            invoiceButton.Enabled = CanAccess(AppModule.Billing);

            buttonBar.Controls.AddRange(new Control[] { newButton, saveButton, deleteButton, invoiceButton });

            var editorLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1
            };

            editorLayout.Controls.Add(buttonBar);
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Appointment", _appointmentComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Patient", _patientComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Doctor", _doctorComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Record Date", _recordDatePicker));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Diagnosis", _diagnosisTextBox, 110));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Prescription", _prescriptionTextBox, 120));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Clinical Notes", _notesTextBox, 110));

            var editorScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            editorScroll.Controls.Add(editorLayout);
            editorPanel.Controls.Add(editorScroll);
            editorPanel.Controls.Add(ControlFactory.CreateSectionTitle("Clinical Entry", "Saving a record can complete the linked appointment automatically."));

            splitContainer.Panel1.Controls.Add(listPanel);
            splitContainer.Panel2.Controls.Add(editorPanel);

            BodyPanel.Controls.Add(splitContainer);

            _grid.SelectionChanged += (_, __) => LoadSelectedRecord();
            _appointmentComboBox.SelectedValueChanged += (_, __) => SyncAppointmentContext();
        }

        private void LoadLookups()
        {
            ControlFactory.BindLookup(_patientComboBox, Services.LookupService.GetPatients(), includeEmpty: true);

            var doctorFilter = CurrentUser.RoleName == AppRoles.Doctor ? CurrentUser.DoctorId : null;
            ControlFactory.BindLookup(_doctorComboBox, Services.LookupService.GetDoctors(specificDoctorId: doctorFilter), includeEmpty: true);
            ControlFactory.BindLookup(_appointmentComboBox, Services.LookupService.GetAppointments(doctorId: doctorFilter), includeEmpty: true);

            if (CurrentUser.RoleName == AppRoles.Doctor && CurrentUser.DoctorId.HasValue)
            {
                _doctorComboBox.SelectedValue = CurrentUser.DoctorId.Value;
                _doctorComboBox.Enabled = false;
            }

            if (_contextAppointmentId.HasValue)
            {
                _appointmentComboBox.SelectedValue = _contextAppointmentId.Value;
            }
        }

        private void LoadRecords()
        {
            var doctorFilter = CurrentUser.RoleName == AppRoles.Doctor ? CurrentUser.DoctorId : null;
            _records = Services.MedicalRecordService.GetRecords(doctorId: doctorFilter);
            _grid.DataSource = null;
            _grid.DataSource = _records;
            ControlFactory.HideColumns(_grid, "PatientId", "DoctorId", "AppointmentId");

            if (_grid.Columns.Contains("MedicalRecordId"))
            {
                _grid.Columns["MedicalRecordId"].Visible = false;
            }

            if (_grid.Rows.Count > 0)
            {
                _grid.Rows[0].Selected = true;
            }

            SetStatus($"{_records.Count} medical record(s) loaded.");
        }

        private void LoadSelectedRecord()
        {
            if (_grid.CurrentRow?.DataBoundItem is MedicalRecordSummary record)
            {
                _selectedMedicalRecordId = record.MedicalRecordId;
                _appointmentComboBox.SelectedValue = record.AppointmentId.GetValueOrDefault();
                _patientComboBox.SelectedValue = record.PatientId;
                _doctorComboBox.SelectedValue = record.DoctorId;
                _recordDatePicker.Value = record.RecordDate;
                _diagnosisTextBox.Text = record.Diagnosis;
                _prescriptionTextBox.Text = record.Prescription;
                _notesTextBox.Text = record.Notes;
            }
        }

        private void SyncAppointmentContext()
        {
            var appointmentId = ControlFactory.GetSelectedId(_appointmentComboBox);
            if (appointmentId <= 0)
            {
                return;
            }

            var appointment = Services.AppointmentService.GetAppointment(appointmentId);
            if (appointment == null)
            {
                return;
            }

            _patientComboBox.SelectedValue = appointment.PatientId;
            _doctorComboBox.SelectedValue = appointment.DoctorId;
            _recordDatePicker.Value = appointment.AppointmentDateTime.Date;
        }

        private void SaveRecord()
        {
            var record = new MedicalRecord
            {
                MedicalRecordId = _selectedMedicalRecordId,
                AppointmentId = ControlFactory.GetSelectedId(_appointmentComboBox) == 0 ? (int?)null : ControlFactory.GetSelectedId(_appointmentComboBox),
                PatientId = ControlFactory.GetSelectedId(_patientComboBox),
                DoctorId = ControlFactory.GetSelectedId(_doctorComboBox),
                RecordDate = _recordDatePicker.Value.Date,
                Diagnosis = _diagnosisTextBox.Text,
                Prescription = _prescriptionTextBox.Text,
                Notes = _notesTextBox.Text
            };

            _selectedMedicalRecordId = Services.MedicalRecordService.SaveRecord(record);
            LoadRecords();
        }

        private void DeleteRecord()
        {
            if (_selectedMedicalRecordId == 0)
            {
                throw new InvalidOperationException("Select a medical record before deleting.");
            }

            if (MessageBox.Show(this, "Delete the selected medical record?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            Services.MedicalRecordService.DeleteRecord(_selectedMedicalRecordId);
            ClearForm();
            LoadRecords();
        }

        private void NavigateToBilling()
        {
            var appointmentId = ControlFactory.GetSelectedId(_appointmentComboBox);
            if (appointmentId == 0)
            {
                SetStatus("Select or link an appointment before opening billing.", true);
                return;
            }

            Navigator?.Invoke(AppModule.Billing, appointmentId);
        }

        private void ClearForm()
        {
            _selectedMedicalRecordId = 0;
            _appointmentComboBox.SelectedIndex = 0;
            _patientComboBox.SelectedIndex = 0;
            if (_doctorComboBox.Enabled)
            {
                _doctorComboBox.SelectedIndex = 0;
            }
            _recordDatePicker.Value = DateTime.Today;
            _diagnosisTextBox.Clear();
            _prescriptionTextBox.Clear();
            _notesTextBox.Clear();
        }
    }
}
