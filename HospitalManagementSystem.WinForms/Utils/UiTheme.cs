using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HospitalManagementSystem.WinForms.Utils
{
    public static class UiTheme
    {
        public static readonly Color Background = Color.FromArgb(244, 247, 252);
        public static readonly Color Panel = Color.White;
        public static readonly Color Border = Color.FromArgb(203, 213, 225);
        public static readonly Color Primary = Color.FromArgb(26, 86, 219);
        public static readonly Color Secondary = Color.FromArgb(15, 118, 110);
        public static readonly Color Success = Color.FromArgb(22, 163, 74);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);
        public static readonly Color Warning = Color.FromArgb(245, 158, 11);
        public static readonly Color Info = Color.FromArgb(37, 99, 235);
        public static readonly Color Text = Color.FromArgb(30, 41, 59);
        public static readonly Color MutedText = Color.FromArgb(100, 116, 139);
        public static readonly Color HeaderBackground = Color.FromArgb(30, 64, 175);
        public static readonly Color AlternateRow = Color.FromArgb(248, 250, 252);
        public static readonly Color GridSelection = Color.FromArgb(219, 234, 254);

        private static readonly Dictionary<string, string> HeaderTextOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "FullName", "Full Name" },
            { "PatientName", "Patient Name" },
            { "DoctorName", "Doctor Name" },
            { "DisplayName", "Display Name" },
            { "RoleName", "Role" },
            { "PersonalId", "Personal ID" },
            { "DateOfBirth", "Date of Birth" },
            { "AppointmentDateTime", "Appointment Date & Time" },
            { "ConsultationFee", "Consultation Fee" },
            { "MedicalRecordId", "Medical Record ID" },
            { "RecordDate", "Record Date" },
            { "AdmissionDate", "Admission Date & Time" },
            { "DischargeDate", "Discharge Date & Time" },
            { "InvoiceDate", "Invoice Date & Time" },
            { "PaidDate", "Paid Date & Time" },
            { "PaymentStatus", "Payment Status" },
            { "RoomNumber", "Room Number" },
            { "RoomType", "Room Type" },
            { "BedNumber", "Bed Number" },
            { "DailyRate", "Daily Rate" },
            { "TotalAmount", "Total Amount" },
            { "LineTotal", "Line Total" },
            { "UnitPrice", "Unit Price" },
            { "StockQuantity", "Stock Quantity" },
            { "HasMedicalRecord", "Medical Record" },
            { "HasInvoice", "Invoice" }
        };

        public static void ApplyPrimaryButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Primary;
            button.ForeColor = Color.White;
            button.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            button.Height = 36;
            button.Cursor = Cursors.Hand;
        }

        public static void ApplySecondaryButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.BorderSize = 1;
            button.BackColor = Color.White;
            button.ForeColor = Text;
            button.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            button.Height = 36;
            button.Cursor = Cursors.Hand;
        }

        public static void ApplyDangerButton(Button button)
        {
            ApplyPrimaryButton(button);
            button.BackColor = Danger;
        }

        public static void ApplyGrid(DataGridView grid)
        {
            grid.Dock = DockStyle.Fill;
            grid.Margin = Padding.Empty;
            grid.BackgroundColor = Panel;
            grid.BorderStyle = BorderStyle.None;
            grid.GridColor = Border;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = HeaderBackground;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = HeaderBackground;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            grid.ColumnHeadersHeight = 42;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            grid.DefaultCellStyle.SelectionBackColor = GridSelection;
            grid.DefaultCellStyle.SelectionForeColor = Text;
            grid.DefaultCellStyle.BackColor = Panel;
            grid.DefaultCellStyle.ForeColor = Text;
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F);
            grid.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
            grid.RowsDefaultCellStyle.BackColor = Panel;
            grid.RowsDefaultCellStyle.ForeColor = Text;
            grid.RowsDefaultCellStyle.SelectionBackColor = GridSelection;
            grid.RowsDefaultCellStyle.SelectionForeColor = Text;
            grid.AlternatingRowsDefaultCellStyle.BackColor = AlternateRow;
            grid.AlternatingRowsDefaultCellStyle.ForeColor = Text;
            grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = GridSelection;
            grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = Text;
            grid.RowHeadersVisible = false;
            grid.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.RowTemplate.Height = 36;
            grid.RowTemplate.Resizable = DataGridViewTriState.False;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.EditMode = DataGridViewEditMode.EditProgrammatically;
            grid.ReadOnly = true;
            grid.DataBindingComplete -= OnGridDataBindingComplete;
            grid.DataBindingComplete += OnGridDataBindingComplete;
        }

        public static void ApplyGridLayout(DataGridView grid)
        {
            if (grid == null || grid.Columns.Count == 0)
            {
                return;
            }

            foreach (DataGridViewColumn column in grid.Columns)
            {
                column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                column.MinimumWidth = GetMinimumWidth(column);
                column.FillWeight = GetFillWeight(column);
                column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                column.DefaultCellStyle.Alignment = GetAlignment(column);
                column.DefaultCellStyle.Format = GetFormat(column);
                column.DefaultCellStyle.NullValue = GetNullValue(column);

                if (ShouldApplyFriendlyHeader(column))
                {
                    column.HeaderText = GetFriendlyHeader(column.Name);
                }
            }
        }

        public static void ApplyInput(Control control)
        {
            control.Font = new Font("Segoe UI", 9.25F);
            control.ForeColor = Text;
        }

        public static Color GetAppointmentStatusColor(string status)
        {
            switch (status)
            {
                case AppointmentStatuses.Available:
                    return Success;
                case AppointmentStatuses.Busy:
                    return Danger;
                case AppointmentStatuses.Upcoming:
                    return Warning;
                case AppointmentStatuses.Completed:
                    return Info;
                default:
                    return Border;
            }
        }

        public static Color GetAdmissionStatusColor(string status)
        {
            switch (status)
            {
                case AdmissionStatuses.Active:
                    return Danger;
                case AdmissionStatuses.Reserved:
                    return Warning;
                case AdmissionStatuses.Discharged:
                    return Success;
                default:
                    return Border;
            }
        }

        public static Color GetBedStatusColor(string status)
        {
            switch (status)
            {
                case BedStatuses.Free:
                    return Success;
                case BedStatuses.Occupied:
                    return Danger;
                case BedStatuses.Reserved:
                    return Warning;
                default:
                    return Border;
            }
        }

        public static Color GetPaymentStatusColor(string status)
        {
            return status == InvoiceStatuses.Paid ? Success : Warning;
        }

        public static void ApplyStatusCellStyle(DataGridViewCell cell, Color backgroundColor)
        {
            var foregroundColor = GetReadableTextColor(backgroundColor);
            cell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            cell.Style.BackColor = backgroundColor;
            cell.Style.ForeColor = foregroundColor;
            cell.Style.SelectionBackColor = backgroundColor;
            cell.Style.SelectionForeColor = foregroundColor;
            cell.Style.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        }

        public static Color GetReadableTextColor(Color backgroundColor)
        {
            return backgroundColor.GetBrightness() >= 0.58F ? Text : Color.White;
        }

        private static void OnGridDataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            ApplyGridLayout(sender as DataGridView);
        }

        private static bool ShouldApplyFriendlyHeader(DataGridViewColumn column)
        {
            return string.IsNullOrWhiteSpace(column.HeaderText)
                || string.Equals(column.HeaderText, column.Name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(column.HeaderText, column.DataPropertyName, StringComparison.OrdinalIgnoreCase);
        }

        private static string GetFriendlyHeader(string columnName)
        {
            if (string.IsNullOrWhiteSpace(columnName))
            {
                return string.Empty;
            }

            if (HeaderTextOverrides.TryGetValue(columnName, out var headerText))
            {
                return headerText;
            }

            var matches = Regex.Matches(columnName, @"[A-Z]+(?![a-z])|[A-Z]?[a-z]+|\d+");
            var parts = new List<string>();

            foreach (Match match in matches)
            {
                if (!match.Success)
                {
                    continue;
                }

                var value = match.Value;
                if (parts.Count == 0 && string.Equals(value, "Has", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (string.Equals(value, "Id", StringComparison.OrdinalIgnoreCase))
                {
                    parts.Add("ID");
                    continue;
                }

                if (string.Equals(value, "Icu", StringComparison.OrdinalIgnoreCase))
                {
                    parts.Add("ICU");
                    continue;
                }

                parts.Add(value);
            }

            return string.Join(" ", parts).Replace("Date Time", "Date & Time");
        }

        private static int GetMinimumWidth(DataGridViewColumn column)
        {
            var name = column.Name ?? string.Empty;

            if (IsLongTextColumn(name))
            {
                return 150;
            }

            if (IsNameColumn(name))
            {
                return 140;
            }

            if (IsDateColumn(name))
            {
                return 130;
            }

            if (IsMonetaryColumn(name))
            {
                return 110;
            }

            if (IsStatusColumn(name) || IsCountColumn(name) || IsIndicatorColumn(name))
            {
                return 90;
            }

            return 100;
        }

        private static float GetFillWeight(DataGridViewColumn column)
        {
            var name = column.Name ?? string.Empty;

            if (IsLongTextColumn(name))
            {
                return 180F;
            }

            if (string.Equals(name, "PatientName", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "DoctorName", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "FullName", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "DisplayName", StringComparison.OrdinalIgnoreCase))
            {
                return 160F;
            }

            if (IsNameColumn(name))
            {
                return 135F;
            }

            if (IsDateColumn(name))
            {
                return 125F;
            }

            if (IsStatusColumn(name))
            {
                return 90F;
            }

            if (IsIndicatorColumn(name))
            {
                return 85F;
            }

            if (IsMonetaryColumn(name))
            {
                return 105F;
            }

            if (IsCountColumn(name))
            {
                return 85F;
            }

            return 100F;
        }

        private static DataGridViewContentAlignment GetAlignment(DataGridViewColumn column)
        {
            var name = column.Name ?? string.Empty;
            var valueType = column.ValueType;

            if (valueType == typeof(bool) || IsStatusColumn(name) || IsIndicatorColumn(name) || IsCenteredColumn(name))
            {
                return DataGridViewContentAlignment.MiddleCenter;
            }

            if (IsMonetaryColumn(name))
            {
                return DataGridViewContentAlignment.MiddleRight;
            }

            if (IsCountColumn(name))
            {
                return DataGridViewContentAlignment.MiddleCenter;
            }

            if (IsDateColumn(name))
            {
                return DataGridViewContentAlignment.MiddleCenter;
            }

            return DataGridViewContentAlignment.MiddleLeft;
        }

        private static string GetFormat(DataGridViewColumn column)
        {
            var name = column.Name ?? string.Empty;

            if (IsMonetaryColumn(name))
            {
                return "N2";
            }

            if (IsDateTimeColumn(name))
            {
                return "dd MMM yyyy HH:mm";
            }

            if (IsDateColumn(name))
            {
                return "dd MMM yyyy";
            }

            if (IsCountColumn(name))
            {
                return "N0";
            }

            return string.Empty;
        }

        private static object GetNullValue(DataGridViewColumn column)
        {
            return IsDateColumn(column.Name ?? string.Empty) ? "-" : column.DefaultCellStyle.NullValue;
        }

        private static bool IsLongTextColumn(string columnName)
        {
            return Matches(columnName, "Notes", "Description", "Address", "Diagnosis", "Prescription", "Reason", "Allergies");
        }

        private static bool IsNameColumn(string columnName)
        {
            return Matches(columnName, "PatientName", "DoctorName", "FullName", "DisplayName", "Username", "RoleName", "Specialization", "Availability", "RoomType");
        }

        private static bool IsStatusColumn(string columnName)
        {
            return Matches(columnName, "Status", "PaymentStatus");
        }

        private static bool IsMonetaryColumn(string columnName)
        {
            return Matches(columnName, "ConsultationFee", "UnitPrice", "LineTotal", "TotalAmount", "DailyRate", "Revenue");
        }

        private static bool IsCountColumn(string columnName)
        {
            return Matches(columnName, "Count", "Quantity", "StockQuantity", "AppointmentCount");
        }

        private static bool IsIndicatorColumn(string columnName)
        {
            return Matches(columnName, "HasMedicalRecord", "HasInvoice", "IsActive");
        }

        private static bool IsCenteredColumn(string columnName)
        {
            return Matches(columnName, "Gender", "BloodGroup", "RoomNumber", "BedNumber", "RoomType", "PersonalId", "Phone");
        }

        private static bool IsDateColumn(string columnName)
        {
            return Matches(columnName, "Date", "DateTime", "Day");
        }

        private static bool IsDateTimeColumn(string columnName)
        {
            return Matches(columnName, "DateTime", "AdmissionDate", "DischargeDate", "InvoiceDate", "PaidDate");
        }

        private static bool Matches(string value, params string[] patterns)
        {
            foreach (var pattern in patterns)
            {
                if (value.IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
