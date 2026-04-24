using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Services;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Forms
{
    public sealed class BillingForm : ModuleFormBase
    {
        private readonly int? _contextAppointmentId;
        private readonly ComboBox _patientComboBox;
        private readonly ComboBox _appointmentComboBox;
        private readonly ComboBox _admissionComboBox;
        private readonly DateTimePicker _invoiceDatePicker;
        private readonly ComboBox _paymentStatusComboBox;
        private readonly TextBox _notesTextBox;
        private readonly DataGridView _draftItemsGrid;
        private readonly ComboBox _manualTypeComboBox;
        private readonly TextBox _manualDescriptionTextBox;
        private readonly NumericUpDown _manualQuantityInput;
        private readonly NumericUpDown _manualPriceInput;
        private readonly Label _draftTotalLabel;
        private readonly DataGridView _invoiceGrid;
        private readonly DataGridView _invoiceItemsGrid;
        private readonly Label _selectedInvoiceSummaryLabel;
        private readonly BindingList<InvoiceItem> _draftItems;
        private List<AdmissionSummary> _admissions;

        public BillingForm(ServiceRegistry services, SessionUser currentUser, Action<AppModule, int?> navigator, int? contextAppointmentId = null)
            : base(services, currentUser, navigator, "Billing", "Generate invoices from consultations, room charges, and manual services.")
        {
            _contextAppointmentId = contextAppointmentId;
            _draftItems = new BindingList<InvoiceItem>();
            _admissions = new List<AdmissionSummary>();

            _patientComboBox = ControlFactory.CreateComboBox();
            _appointmentComboBox = ControlFactory.CreateComboBox();
            _admissionComboBox = ControlFactory.CreateComboBox();
            _invoiceDatePicker = ControlFactory.CreateDatePicker(includeTime: true);
            _paymentStatusComboBox = ControlFactory.CreateComboBox();
            _notesTextBox = ControlFactory.CreateTextBox(multiline: true);
            _draftItemsGrid = ControlFactory.CreateGrid();
            _manualTypeComboBox = ControlFactory.CreateComboBox();
            _manualDescriptionTextBox = ControlFactory.CreateTextBox();
            _manualQuantityInput = ControlFactory.CreateNumericInput(decimals: 0, increment: 1, maximum: 100);
            _manualPriceInput = ControlFactory.CreateNumericInput(decimals: 2, increment: 5, maximum: 100000);
            _draftTotalLabel = new Label { Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold), ForeColor = UiTheme.Secondary };
            _invoiceGrid = ControlFactory.CreateGrid();
            _invoiceItemsGrid = ControlFactory.CreateGrid();
            _selectedInvoiceSummaryLabel = new Label { Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold), ForeColor = UiTheme.Text };

            BuildLayout();
            LoadLookups();
            LoadInvoices();
            PreselectContext();
        }

        private void BuildLayout()
        {
            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(CreateDraftTab());
            tabs.TabPages.Add(CreateInvoicesTab());
            BodyPanel.Controls.Add(tabs);

            _draftItems.ListChanged += (_, __) => RefreshDraftGrid();
            _invoiceGrid.SelectionChanged += (_, __) => LoadSelectedInvoiceItems();
            _appointmentComboBox.SelectedValueChanged += (_, __) => SyncPatientFromAppointment();
            _admissionComboBox.SelectedValueChanged += (_, __) => SyncPatientFromAdmission();
        }

        private TabPage CreateDraftTab()
        {
            var tabPage = new TabPage("Create Invoice") { BackColor = UiTheme.Background };
            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterDistance = 470,
                FixedPanel = FixedPanel.Panel1
            };

            var leftPanel = ControlFactory.CreateSurface(new Padding(14));
            leftPanel.Dock = DockStyle.Fill;

            var draftButtons = ControlFactory.CreateButtonBar();
            var newButton = ControlFactory.CreateSecondaryButton("New Invoice");
            var consultationButton = ControlFactory.CreateSecondaryButton("Add Consultation");
            var roomChargeButton = ControlFactory.CreateSecondaryButton("Add Room Charge");
            var saveButton = ControlFactory.CreatePrimaryButton("Create Invoice");

            newButton.Click += (_, __) => ResetDraft();
            consultationButton.Click += (_, __) => ExecuteSafely(AddConsultationItem, "Consultation charge added.");
            roomChargeButton.Click += (_, __) => ExecuteSafely(AddRoomChargeItem, "Room charge added.");
            saveButton.Click += (_, __) => ExecuteSafely(CreateInvoice, "Invoice created successfully.");

            draftButtons.Controls.AddRange(new Control[] { newButton, consultationButton, roomChargeButton, saveButton });

            var leftLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1
            };

            ControlFactory.SetItems(_paymentStatusComboBox, InvoiceStatuses.Pending, InvoiceStatuses.Paid);
            ControlFactory.SetItems(_manualTypeComboBox, "Service", "Lab", "Procedure", "Medicine", "Other");
            _manualQuantityInput.Value = 1;

            leftLayout.Controls.Add(draftButtons);
            leftLayout.Controls.Add(ControlFactory.CreateLabeledControl("Patient", _patientComboBox));
            leftLayout.Controls.Add(ControlFactory.CreateLabeledControl("Appointment", _appointmentComboBox));
            leftLayout.Controls.Add(ControlFactory.CreateLabeledControl("Admission", _admissionComboBox));
            leftLayout.Controls.Add(ControlFactory.CreateLabeledControl("Invoice Date", _invoiceDatePicker));
            leftLayout.Controls.Add(ControlFactory.CreateLabeledControl("Payment Status", _paymentStatusComboBox));
            leftLayout.Controls.Add(ControlFactory.CreateLabeledControl("Notes", _notesTextBox, 100));

            var manualPanel = ControlFactory.CreateSurface(new Padding(12));
            manualPanel.Dock = DockStyle.Top;
            manualPanel.Height = 250;

            var manualLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                ColumnCount = 1
            };

            var addManualButton = ControlFactory.CreatePrimaryButton("Add Manual Item");
            addManualButton.Click += (_, __) => ExecuteSafely(AddManualItem, "Manual item added.");

            manualLayout.Controls.Add(ControlFactory.CreateSectionTitle("Manual Item", "Add services not pulled directly from the clinical workflow."));
            manualLayout.Controls.Add(ControlFactory.CreateLabeledControl("Item Type", _manualTypeComboBox));
            manualLayout.Controls.Add(ControlFactory.CreateLabeledControl("Description", _manualDescriptionTextBox));
            manualLayout.Controls.Add(ControlFactory.CreateLabeledControl("Quantity", _manualQuantityInput));
            manualLayout.Controls.Add(ControlFactory.CreateLabeledControl("Unit Price", _manualPriceInput));
            manualLayout.Controls.Add(addManualButton);
            manualPanel.Controls.Add(manualLayout);

            leftLayout.Controls.Add(manualPanel);

            var leftScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            leftScroll.Controls.Add(leftLayout);
            leftPanel.Controls.Add(leftScroll);
            leftPanel.Controls.Add(ControlFactory.CreateSectionTitle("Invoice Draft"));

            var rightPanel = ControlFactory.CreateSurface(new Padding(14));
            rightPanel.Dock = DockStyle.Fill;
            var removeButton = ControlFactory.CreateDangerButton("Remove Selected Item");
            removeButton.Dock = DockStyle.Top;
            removeButton.Click += (_, __) => RemoveDraftItem();

            _draftItemsGrid.Dock = DockStyle.Fill;
            _draftItemsGrid.DataSource = _draftItems;
            rightPanel.Controls.Add(_draftItemsGrid);
            rightPanel.Controls.Add(removeButton);
            rightPanel.Controls.Add(_draftTotalLabel);
            rightPanel.Controls.Add(ControlFactory.CreateSectionTitle("Draft Items", "Charges are calculated into the invoice total below."));

            splitContainer.Panel1.Controls.Add(leftPanel);
            splitContainer.Panel2.Controls.Add(rightPanel);
            tabPage.Controls.Add(splitContainer);
            return tabPage;
        }

        private TabPage CreateInvoicesTab()
        {
            var tabPage = new TabPage("Invoices") { BackColor = UiTheme.Background };
            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 320
            };

            var invoiceListPanel = ControlFactory.CreateSurface(new Padding(12));
            invoiceListPanel.Dock = DockStyle.Fill;
            _invoiceGrid.Dock = DockStyle.Fill;
            invoiceListPanel.Controls.Add(_invoiceGrid);
            invoiceListPanel.Controls.Add(ControlFactory.CreateSectionTitle("Existing Invoices", "Track totals, payment status, and patient billing history."));

            var detailsPanel = ControlFactory.CreateSurface(new Padding(12));
            detailsPanel.Dock = DockStyle.Fill;
            var markPaidButton = ControlFactory.CreatePrimaryButton("Mark as Paid");
            markPaidButton.Dock = DockStyle.Top;
            markPaidButton.Click += (_, __) => ExecuteSafely(MarkSelectedInvoicePaid, "Invoice marked as paid.");

            _invoiceItemsGrid.Dock = DockStyle.Fill;
            detailsPanel.Controls.Add(_invoiceItemsGrid);
            detailsPanel.Controls.Add(markPaidButton);
            detailsPanel.Controls.Add(_selectedInvoiceSummaryLabel);
            detailsPanel.Controls.Add(ControlFactory.CreateSectionTitle("Invoice Details"));

            splitContainer.Panel1.Controls.Add(invoiceListPanel);
            splitContainer.Panel2.Controls.Add(detailsPanel);
            tabPage.Controls.Add(splitContainer);
            return tabPage;
        }

        private void LoadLookups()
        {
            ControlFactory.BindLookup(_patientComboBox, Services.LookupService.GetPatients(), includeEmpty: true);
            ControlFactory.BindLookup(_appointmentComboBox, Services.LookupService.GetAppointments(), includeEmpty: true, emptyText: "Optional appointment");
            _admissions = Services.AdmissionService.GetAdmissions();
            ControlFactory.BindLookup(
                _admissionComboBox,
                _admissions.Select(admission => new LookupItem
                {
                    Id = admission.AdmissionId,
                    Name = $"{admission.PatientName} | Room {admission.RoomNumber} Bed {admission.BedNumber}"
                }),
                includeEmpty: true,
                emptyText: "Optional admission");
            if (_paymentStatusComboBox.Items.Count > 0)
            {
                _paymentStatusComboBox.SelectedIndex = 0;
            }
        }

        private void PreselectContext()
        {
            if (!_contextAppointmentId.HasValue)
            {
                RefreshDraftGrid();
                return;
            }

            _appointmentComboBox.SelectedValue = _contextAppointmentId.Value;
            SyncPatientFromAppointment();
            AddConsultationItem();
        }

        private void SyncPatientFromAppointment()
        {
            var appointmentId = ControlFactory.GetSelectedId(_appointmentComboBox);
            if (appointmentId <= 0)
            {
                return;
            }

            var appointment = Services.AppointmentService.GetAppointment(appointmentId);
            if (appointment != null)
            {
                _patientComboBox.SelectedValue = appointment.PatientId;
            }
        }

        private void SyncPatientFromAdmission()
        {
            var admissionId = ControlFactory.GetSelectedId(_admissionComboBox);
            if (admissionId <= 0)
            {
                return;
            }

            var admission = _admissions.Find(item => item.AdmissionId == admissionId);
            if (admission != null)
            {
                _patientComboBox.SelectedValue = admission.PatientId;
            }
        }

        private void AddConsultationItem()
        {
            var appointmentId = ControlFactory.GetSelectedId(_appointmentComboBox);
            if (appointmentId == 0)
            {
                throw new InvalidOperationException("Select an appointment first.");
            }

            var item = Services.BillingService.CreateConsultationItem(appointmentId);
            if (item == null)
            {
                throw new InvalidOperationException("Consultation charge could not be created for this appointment.");
            }

            item.LineTotal = item.Quantity * item.UnitPrice;
            _draftItems.Add(item);
        }

        private void AddRoomChargeItem()
        {
            var admissionId = ControlFactory.GetSelectedId(_admissionComboBox);
            if (admissionId == 0)
            {
                throw new InvalidOperationException("Select an admission first.");
            }

            var item = Services.BillingService.CreateRoomChargeItem(admissionId);
            if (item == null)
            {
                throw new InvalidOperationException("Room charge could not be created for this admission.");
            }

            item.LineTotal = item.Quantity * item.UnitPrice;
            _draftItems.Add(item);
        }

        private void AddManualItem()
        {
            var item = new InvoiceItem
            {
                ItemType = Convert.ToString(_manualTypeComboBox.SelectedItem),
                Description = _manualDescriptionTextBox.Text,
                Quantity = Convert.ToInt32(_manualQuantityInput.Value),
                UnitPrice = _manualPriceInput.Value
            };
            item.LineTotal = item.Quantity * item.UnitPrice;
            _draftItems.Add(item);
            _manualDescriptionTextBox.Clear();
            _manualQuantityInput.Value = 1;
            _manualPriceInput.Value = 0;
        }

        private void RemoveDraftItem()
        {
            if (_draftItemsGrid.CurrentRow?.DataBoundItem is InvoiceItem item)
            {
                _draftItems.Remove(item);
            }
        }

        private void RefreshDraftGrid()
        {
            _draftItemsGrid.DataSource = null;
            _draftItemsGrid.DataSource = _draftItems.ToList();
            ControlFactory.HideColumns(_draftItemsGrid, "InvoiceId", "InvoiceItemId");
            _draftTotalLabel.Text = $"Draft Total: {_draftItems.Sum(item => item.Quantity * item.UnitPrice):C2}";
        }

        private void CreateInvoice()
        {
            var invoice = new Invoice
            {
                PatientId = ControlFactory.GetSelectedId(_patientComboBox),
                AppointmentId = ControlFactory.GetSelectedId(_appointmentComboBox) == 0 ? (int?)null : ControlFactory.GetSelectedId(_appointmentComboBox),
                AdmissionId = ControlFactory.GetSelectedId(_admissionComboBox) == 0 ? (int?)null : ControlFactory.GetSelectedId(_admissionComboBox),
                InvoiceDate = _invoiceDatePicker.Value,
                PaymentStatus = Convert.ToString(_paymentStatusComboBox.SelectedItem),
                PaidDate = Convert.ToString(_paymentStatusComboBox.SelectedItem) == InvoiceStatuses.Paid ? (DateTime?)DateTime.Now : null,
                Notes = _notesTextBox.Text
            };

            Services.BillingService.CreateInvoice(invoice, _draftItems.ToList());
            ResetDraft();
            LoadInvoices();
        }

        private void LoadInvoices()
        {
            _invoiceGrid.DataSource = null;
            _invoiceGrid.DataSource = Services.BillingService.GetInvoices();
            ControlFactory.HideColumns(_invoiceGrid, "PatientId", "AppointmentId", "AdmissionId");
            if (_invoiceGrid.Columns.Contains("InvoiceId"))
            {
                _invoiceGrid.Columns["InvoiceId"].Visible = false;
            }

            if (_invoiceGrid.Rows.Count > 0)
            {
                _invoiceGrid.Rows[0].Selected = true;
            }

            ApplyInvoiceStatusColors();
        }

        private void ApplyInvoiceStatusColors()
        {
            foreach (DataGridViewRow row in _invoiceGrid.Rows)
            {
                if (!(row.DataBoundItem is InvoiceSummary invoice) || !_invoiceGrid.Columns.Contains("PaymentStatus"))
                {
                    continue;
                }

                UiTheme.ApplyStatusCellStyle(row.Cells["PaymentStatus"], UiTheme.GetPaymentStatusColor(invoice.PaymentStatus));
            }
        }

        private void LoadSelectedInvoiceItems()
        {
            if (!(_invoiceGrid.CurrentRow?.DataBoundItem is InvoiceSummary invoice))
            {
                _selectedInvoiceSummaryLabel.Text = "Select an invoice to view details.";
                _invoiceItemsGrid.DataSource = null;
                return;
            }

            _selectedInvoiceSummaryLabel.Text = $"{invoice.PatientName} | {invoice.TotalAmount:C2} | {invoice.PaymentStatus}";
            _invoiceItemsGrid.DataSource = null;
            _invoiceItemsGrid.DataSource = Services.BillingService.GetInvoiceItems(invoice.InvoiceId);
            ControlFactory.HideColumns(_invoiceItemsGrid, "InvoiceId", "InvoiceItemId");
        }

        private void MarkSelectedInvoicePaid()
        {
            if (!(_invoiceGrid.CurrentRow?.DataBoundItem is InvoiceSummary invoice))
            {
                throw new InvalidOperationException("Select an invoice first.");
            }

            Services.BillingService.MarkInvoiceAsPaid(invoice.InvoiceId);
            LoadInvoices();
        }

        private void ResetDraft()
        {
            _draftItems.Clear();
            _patientComboBox.SelectedIndex = 0;
            _appointmentComboBox.SelectedIndex = 0;
            _admissionComboBox.SelectedIndex = 0;
            _invoiceDatePicker.Value = DateTime.Now;
            _paymentStatusComboBox.SelectedItem = InvoiceStatuses.Pending;
            _notesTextBox.Clear();
            _manualTypeComboBox.SelectedIndex = 0;
            _manualDescriptionTextBox.Clear();
            _manualQuantityInput.Value = 1;
            _manualPriceInput.Value = 0;
            RefreshDraftGrid();
        }
    }
}
