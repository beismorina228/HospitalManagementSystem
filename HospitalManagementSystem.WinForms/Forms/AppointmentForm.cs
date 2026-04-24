using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Services;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Forms
{
    public sealed class AppointmentForm : ModuleFormBase
    {
        private readonly int? _contextPatientId;
        private readonly ComboBox _statusFilterComboBox;
        private readonly DataGridView _grid;
        private readonly ComboBox _patientComboBox;
        private readonly ComboBox _doctorComboBox;
        private readonly DateTimePicker _dateTimePicker;
        private readonly ComboBox _statusComboBox;
        private readonly NumericUpDown _consultationFeeInput;
        private readonly TextBox _notesTextBox;
        private List<AppointmentSummary> _appointments;
        private List<Doctor> _doctorCatalog;
        private int _selectedAppointmentId;

        public AppointmentForm(ServiceRegistry services, SessionUser currentUser, Action<AppModule, int?> navigator, int? contextPatientId = null)
            : base(services, currentUser, navigator, "Appointment Scheduling", "Connect patients to doctors, appointment slots, and next clinical steps.")
        {
            _contextPatientId = contextPatientId;
            _appointments = new List<AppointmentSummary>();
            _doctorCatalog = new List<Doctor>();

            _statusFilterComboBox = ControlFactory.CreateComboBox();
            _grid = ControlFactory.CreateGrid();
            _patientComboBox = ControlFactory.CreateComboBox();
            _doctorComboBox = ControlFactory.CreateComboBox();
            _dateTimePicker = ControlFactory.CreateDatePicker(includeTime: true);
            _statusComboBox = ControlFactory.CreateComboBox();
            _consultationFeeInput = ControlFactory.CreateNumericInput(decimals: 2, increment: 5, maximum: 5000);
            _notesTextBox = ControlFactory.CreateTextBox(multiline: true);

            BuildLayout();
            LoadLookups();
            LoadAppointments();
        }

        private void BuildLayout()
        {
            var searchPanel = ControlFactory.CreateSurface(new Padding(12));
            searchPanel.Dock = DockStyle.Top;
            searchPanel.Height = 72;

            var searchLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5
            };

            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var filterLabel = new Label { Text = "Status filter", Anchor = AnchorStyles.Left, AutoSize = true, ForeColor = UiTheme.MutedText };
            var refreshButton = ControlFactory.CreatePrimaryButton("Refresh");
            var clearFilterButton = ControlFactory.CreateSecondaryButton("All");
            var dashboardButton = ControlFactory.CreateSecondaryButton("Overview");

            refreshButton.Click += (_, __) => ExecuteSafely(LoadAppointments);
            clearFilterButton.Click += (_, __) =>
            {
                _statusFilterComboBox.SelectedIndex = 0;
                ExecuteSafely(LoadAppointments);
            };
            dashboardButton.Click += (_, __) => Navigator?.Invoke(AppModule.Dashboard, null);

            searchLayout.Controls.Add(filterLabel, 0, 0);
            searchLayout.Controls.Add(_statusFilterComboBox, 1, 0);
            searchLayout.Controls.Add(refreshButton, 2, 0);
            searchLayout.Controls.Add(clearFilterButton, 3, 0);
            searchLayout.Controls.Add(dashboardButton, 4, 0);
            searchPanel.Controls.Add(searchLayout);

            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterDistance = 780,
                FixedPanel = FixedPanel.Panel2
            };

            var listPanel = ControlFactory.CreateSurface(new Padding(12));
            listPanel.Dock = DockStyle.Fill;
            _grid.Dock = DockStyle.Fill;
            listPanel.Controls.Add(_grid);
            listPanel.Controls.Add(ControlFactory.CreateSectionTitle("Appointments", "Color-coded appointment statuses help the reception flow."));

            var editorPanel = ControlFactory.CreateSurface(new Padding(14));
            editorPanel.Dock = DockStyle.Fill;

            var buttonBar = ControlFactory.CreateButtonBar();
            var newButton = ControlFactory.CreateSecondaryButton("New");
            var saveButton = ControlFactory.CreatePrimaryButton("Save");
            var deleteButton = ControlFactory.CreateDangerButton("Delete");
            var busyButton = ControlFactory.CreateSecondaryButton("Mark Busy");
            var completeButton = ControlFactory.CreateSecondaryButton("Complete");
            var recordButton = ControlFactory.CreateSecondaryButton("Medical Record");
            var invoiceButton = ControlFactory.CreateSecondaryButton("Billing");

            newButton.Click += (_, __) => ClearForm();
            saveButton.Click += (_, __) => ExecuteSafely(SaveAppointment, "Appointment saved.");
            deleteButton.Click += (_, __) => ExecuteSafely(DeleteAppointment);
            busyButton.Click += (_, __) => ExecuteSafely(() => UpdateStatus(AppointmentStatuses.Busy), "Appointment updated.");
            completeButton.Click += (_, __) => ExecuteSafely(() => UpdateStatus(AppointmentStatuses.Completed), "Appointment updated.");
            recordButton.Click += (_, __) => NavigateFromSelection(AppModule.MedicalRecords);
            invoiceButton.Click += (_, __) => NavigateFromSelection(AppModule.Billing);
            recordButton.Enabled = CanAccess(AppModule.MedicalRecords);
            invoiceButton.Enabled = CanAccess(AppModule.Billing);

            buttonBar.Controls.AddRange(new Control[] { newButton, saveButton, deleteButton, busyButton, completeButton, recordButton, invoiceButton });

            var editorLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1
            };

            editorLayout.Controls.Add(buttonBar);
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Patient", _patientComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Doctor", _doctorComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Appointment Date & Time", _dateTimePicker));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Status", _statusComboBox));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Consultation Fee", _consultationFeeInput));
            editorLayout.Controls.Add(ControlFactory.CreateLabeledControl("Notes", _notesTextBox, 110));

            var editorScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            editorScroll.Controls.Add(editorLayout);
            editorPanel.Controls.Add(editorScroll);
            editorPanel.Controls.Add(ControlFactory.CreateSectionTitle("Schedule Details", "Appointments feed directly into medical records and billing."));

            splitContainer.Panel1.Controls.Add(listPanel);
            splitContainer.Panel2.Controls.Add(editorPanel);

            BodyPanel.Controls.Add(splitContainer);
            BodyPanel.Controls.Add(searchPanel);

            _grid.SelectionChanged += (_, __) => LoadSelectedAppointment();
            _grid.DataBindingComplete += (_, __) => ApplyStatusColors();
            _doctorComboBox.SelectedValueChanged += (_, __) => SyncDoctorFee();
        }

        private void LoadLookups()
        {
            ControlFactory.SetItems(_statusFilterComboBox, "All", AppointmentStatuses.Available, AppointmentStatuses.Busy, AppointmentStatuses.Upcoming, AppointmentStatuses.Completed);
            ControlFactory.SetItems(_statusComboBox, AppointmentStatuses.Upcoming, AppointmentStatuses.Available, AppointmentStatuses.Busy, AppointmentStatuses.Completed);

            ControlFactory.BindLookup(_patientComboBox, Services.LookupService.GetPatients(), includeEmpty: true);
            _doctorCatalog = Services.DoctorService.GetDoctors();
            ControlFactory.BindLookup(
                _doctorComboBox,
                _doctorCatalog.Select(doctor => new LookupItem { Id = doctor.DoctorId, Name = $"{doctor.FullName} - {doctor.Specialization}" }),
                includeEmpty: true);

            if (_contextPatientId.HasValue)
            {
                _patientComboBox.SelectedValue = _contextPatientId.Value;
            }

            if (_statusComboBox.Items.Count > 0)
            {
                _statusComboBox.SelectedIndex = 0;
            }
        }

        private void LoadAppointments()
        {
            var status = Convert.ToString(_statusFilterComboBox.SelectedItem);
            if (string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
            {
                status = null;
            }

            _appointments = Services.AppointmentService.GetAppointments(
                patientId: _contextPatientId,
                status: status);

            _grid.DataSource = null;
            _grid.DataSource = _appointments;

            ControlFactory.HideColumns(_grid, "PatientId", "DoctorId");
            if (_grid.Columns.Contains("AppointmentId"))
            {
                _grid.Columns["AppointmentId"].Visible = false;
            }

            if (_grid.Rows.Count > 0)
            {
                _grid.Rows[0].Selected = true;
            }

            ApplyStatusColors();
            SetStatus($"{_appointments.Count} appointment(s) loaded.");
        }

        private void ApplyStatusColors()
        {
            foreach (DataGridViewRow row in _grid.Rows)
            {
                if (!(row.DataBoundItem is AppointmentSummary appointment))
                {
                    continue;
                }

                if (_grid.Columns.Contains("Status"))
                {
                    var statusCell = row.Cells["Status"];
                    UiTheme.ApplyStatusCellStyle(statusCell, UiTheme.GetAppointmentStatusColor(appointment.Status));
                }
            }
        }

        private void LoadSelectedAppointment()
        {
            if (_grid.CurrentRow?.DataBoundItem is AppointmentSummary appointment)
            {
                _selectedAppointmentId = appointment.AppointmentId;
                _patientComboBox.SelectedValue = appointment.PatientId;
                _doctorComboBox.SelectedValue = appointment.DoctorId;
                _dateTimePicker.Value = appointment.AppointmentDateTime;
                _statusComboBox.SelectedItem = appointment.Status;
                _consultationFeeInput.Value = appointment.ConsultationFee;
                _notesTextBox.Text = appointment.Notes;
            }
        }

        private void SyncDoctorFee()
        {
            if (!(ControlFactory.GetSelectedId(_doctorComboBox) > 0) || _selectedAppointmentId > 0)
            {
                return;
            }

            var doctor = _doctorCatalog.Find(item => item.DoctorId == ControlFactory.GetSelectedId(_doctorComboBox));
            if (doctor != null)
            {
                _consultationFeeInput.Value = doctor.ConsultationFee;
            }
        }

        private void SaveAppointment()
        {
            var appointment = new Appointment
            {
                AppointmentId = _selectedAppointmentId,
                PatientId = ControlFactory.GetSelectedId(_patientComboBox),
                DoctorId = ControlFactory.GetSelectedId(_doctorComboBox),
                AppointmentDateTime = _dateTimePicker.Value,
                Status = Convert.ToString(_statusComboBox.SelectedItem),
                ConsultationFee = _consultationFeeInput.Value,
                Notes = _notesTextBox.Text
            };

            _selectedAppointmentId = Services.AppointmentService.SaveAppointment(appointment);
            LoadAppointments();
        }

        private void DeleteAppointment()
        {
            if (_selectedAppointmentId == 0)
            {
                throw new InvalidOperationException("Select an appointment before deleting.");
            }

            if (MessageBox.Show(this, "Delete the selected appointment?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            Services.AppointmentService.DeleteAppointment(_selectedAppointmentId);
            ClearForm();
            LoadAppointments();
        }

        private void UpdateStatus(string status)
        {
            if (_selectedAppointmentId == 0)
            {
                throw new InvalidOperationException("Select an appointment first.");
            }

            _statusComboBox.SelectedItem = status;
            SaveAppointment();
        }

        private void NavigateFromSelection(AppModule module)
        {
            if (_selectedAppointmentId == 0)
            {
                SetStatus("Select an appointment first.", true);
                return;
            }

            Navigator?.Invoke(module, _selectedAppointmentId);
        }

        private void ClearForm()
        {
            _selectedAppointmentId = 0;
            if (_contextPatientId.HasValue)
            {
                _patientComboBox.SelectedValue = _contextPatientId.Value;
            }
            else
            {
                _patientComboBox.SelectedIndex = 0;
            }

            _doctorComboBox.SelectedIndex = 0;
            _dateTimePicker.Value = DateTime.Now.AddHours(1);
            _statusComboBox.SelectedItem = AppointmentStatuses.Upcoming;
            _consultationFeeInput.Value = 0;
            _notesTextBox.Clear();
        }
    }
}
