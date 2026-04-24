using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using HospitalManagementSystem.WinForms.Data;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Services
{
    public sealed class BillingService
    {
        private readonly SqlDatabase _database;

        public BillingService(SqlDatabase database)
        {
            _database = database;
        }

        public List<InvoiceSummary> GetInvoices(int? patientId = null)
        {
            return _database.Query(
                @"SELECT
                    i.InvoiceId,
                    i.PatientId,
                    i.AppointmentId,
                    i.AdmissionId,
                    p.FullName AS PatientName,
                    i.InvoiceDate,
                    i.TotalAmount,
                    i.PaymentStatus,
                    i.PaidDate,
                    i.Notes
                FROM Invoices i
                INNER JOIN Patients p ON p.PatientId = i.PatientId
                WHERE (@PatientId IS NULL OR i.PatientId = @PatientId)
                ORDER BY i.InvoiceDate DESC, i.InvoiceId DESC",
                reader => new InvoiceSummary
                {
                    InvoiceId = reader.GetInt32Safe("InvoiceId"),
                    PatientId = reader.GetInt32Safe("PatientId"),
                    AppointmentId = reader.GetNullableInt32("AppointmentId"),
                    AdmissionId = reader.GetNullableInt32("AdmissionId"),
                    PatientName = reader.GetStringSafe("PatientName"),
                    InvoiceDate = reader.GetDateTimeSafe("InvoiceDate"),
                    TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                    PaymentStatus = reader.GetStringSafe("PaymentStatus"),
                    PaidDate = reader.GetNullableDateTime("PaidDate"),
                    Notes = reader.GetStringSafe("Notes")
                },
                SqlDatabase.Parameter("@PatientId", patientId));
        }

        public List<InvoiceItem> GetInvoiceItems(int invoiceId)
        {
            return _database.Query(
                @"SELECT *
                FROM InvoiceItems
                WHERE InvoiceId = @InvoiceId
                ORDER BY InvoiceItemId",
                reader => new InvoiceItem
                {
                    InvoiceItemId = reader.GetInt32Safe("InvoiceItemId"),
                    InvoiceId = reader.GetInt32Safe("InvoiceId"),
                    ItemType = reader.GetStringSafe("ItemType"),
                    Description = reader.GetStringSafe("Description"),
                    Quantity = reader.GetInt32Safe("Quantity"),
                    UnitPrice = reader.GetDecimalSafe("UnitPrice"),
                    LineTotal = reader.GetDecimalSafe("LineTotal")
                },
                SqlDatabase.Parameter("@InvoiceId", invoiceId));
        }

        public int CreateInvoice(Invoice invoice, IList<InvoiceItem> items)
        {
            ValidateInvoice(invoice, items);

            return _database.ExecuteTransaction((connection, transaction) =>
            {
                var totalAmount = items.Sum(item => item.Quantity * item.UnitPrice);
                var invoiceId = ExecuteScalar<int>(
                    connection,
                    transaction,
                    @"INSERT INTO Invoices
                        (PatientId, AppointmentId, AdmissionId, InvoiceDate, TotalAmount, PaymentStatus, PaidDate, Notes)
                    OUTPUT INSERTED.InvoiceId
                    VALUES
                        (@PatientId, @AppointmentId, @AdmissionId, @InvoiceDate, @TotalAmount, @PaymentStatus, @PaidDate, @Notes)",
                    SqlDatabase.Parameter("@PatientId", invoice.PatientId),
                    SqlDatabase.Parameter("@AppointmentId", invoice.AppointmentId),
                    SqlDatabase.Parameter("@AdmissionId", invoice.AdmissionId),
                    SqlDatabase.Parameter("@InvoiceDate", invoice.InvoiceDate),
                    SqlDatabase.Parameter("@TotalAmount", totalAmount),
                    SqlDatabase.Parameter("@PaymentStatus", invoice.PaymentStatus),
                    SqlDatabase.Parameter("@PaidDate", invoice.PaidDate),
                    SqlDatabase.Parameter("@Notes", string.IsNullOrWhiteSpace(invoice.Notes) ? (object)null : invoice.Notes.Trim()));

                foreach (var item in items)
                {
                    ExecuteNonQuery(
                        connection,
                        transaction,
                        @"INSERT INTO InvoiceItems
                            (InvoiceId, ItemType, Description, Quantity, UnitPrice, LineTotal)
                        VALUES
                            (@InvoiceId, @ItemType, @Description, @Quantity, @UnitPrice, @LineTotal)",
                        SqlDatabase.Parameter("@InvoiceId", invoiceId),
                        SqlDatabase.Parameter("@ItemType", item.ItemType),
                        SqlDatabase.Parameter("@Description", item.Description.Trim()),
                        SqlDatabase.Parameter("@Quantity", item.Quantity),
                        SqlDatabase.Parameter("@UnitPrice", item.UnitPrice),
                        SqlDatabase.Parameter("@LineTotal", item.Quantity * item.UnitPrice));
                }

                return invoiceId;
            });
        }

        public void MarkInvoiceAsPaid(int invoiceId)
        {
            ValidationHelper.EnsureSelection(invoiceId, "Invoice");
            _database.Execute(
                @"UPDATE Invoices
                SET PaymentStatus = @Status,
                    PaidDate = GETDATE()
                WHERE InvoiceId = @InvoiceId",
                SqlDatabase.Parameter("@Status", InvoiceStatuses.Paid),
                SqlDatabase.Parameter("@InvoiceId", invoiceId));
        }

        public InvoiceItem CreateConsultationItem(int appointmentId)
        {
            return _database.QuerySingleOrDefault(
                @"SELECT
                    a.AppointmentId,
                    a.ConsultationFee,
                    p.FullName AS PatientName,
                    d.FullName AS DoctorName
                FROM Appointments a
                INNER JOIN Patients p ON p.PatientId = a.PatientId
                INNER JOIN Doctors d ON d.DoctorId = a.DoctorId
                WHERE a.AppointmentId = @AppointmentId",
                reader => new InvoiceItem
                {
                    ItemType = "Consultation",
                    Description = $"Consultation - {reader.GetStringSafe("PatientName")} with Dr. {reader.GetStringSafe("DoctorName")}",
                    Quantity = 1,
                    UnitPrice = reader.GetDecimalSafe("ConsultationFee")
                },
                SqlDatabase.Parameter("@AppointmentId", appointmentId));
        }

        public InvoiceItem CreateRoomChargeItem(int admissionId)
        {
            return _database.QuerySingleOrDefault(
                @"SELECT
                    p.FullName AS PatientName,
                    r.RoomNumber,
                    r.DailyRate,
                    a.AdmissionDate,
                    ISNULL(a.DischargeDate, GETDATE()) AS ChargeUntil
                FROM Admissions a
                INNER JOIN Patients p ON p.PatientId = a.PatientId
                INNER JOIN Beds b ON b.BedId = a.BedId
                INNER JOIN Rooms r ON r.RoomId = b.RoomId
                WHERE a.AdmissionId = @AdmissionId",
                reader =>
                {
                    var admissionDate = reader.GetDateTimeSafe("AdmissionDate");
                    var chargeUntil = reader.GetDateTimeSafe("ChargeUntil");
                    var days = Math.Max(1, (chargeUntil.Date - admissionDate.Date).Days + 1);
                    var dailyRate = reader.GetDecimalSafe("DailyRate");
                    return new InvoiceItem
                    {
                        ItemType = "Room Charge",
                        Description = $"Room {reader.GetStringSafe("RoomNumber")} charge for {reader.GetStringSafe("PatientName")}",
                        Quantity = days,
                        UnitPrice = dailyRate
                    };
                },
                SqlDatabase.Parameter("@AdmissionId", admissionId));
        }

        private static void ValidateInvoice(Invoice invoice, IList<InvoiceItem> items)
        {
            if (invoice == null)
            {
                throw new ArgumentNullException(nameof(invoice));
            }

            ValidationHelper.EnsureSelection(invoice.PatientId, "Patient");
            ValidationHelper.OneOf(invoice.PaymentStatus, "Payment Status", InvoiceStatuses.Pending, InvoiceStatuses.Paid);

            if (items == null || items.Count == 0)
            {
                throw new ArgumentException("At least one invoice item is required.");
            }

            foreach (var item in items)
            {
                ValidationHelper.Required(item.ItemType, "Item Type");
                ValidationHelper.Required(item.Description, "Description");
                ValidationHelper.Positive(item.Quantity, "Quantity");
                if (item.Quantity == 0)
                {
                    throw new ArgumentException("Quantity must be at least 1.");
                }

                ValidationHelper.Positive(item.UnitPrice, "Unit Price");
            }
        }

        private static int ExecuteNonQuery(SqlConnection connection, SqlTransaction transaction, string sql, params SqlParameter[] parameters)
        {
            using (var command = SqlDatabase.CreateCommand(connection, transaction, sql, parameters))
            {
                return command.ExecuteNonQuery();
            }
        }

        private static T ExecuteScalar<T>(SqlConnection connection, SqlTransaction transaction, string sql, params SqlParameter[] parameters)
        {
            using (var command = SqlDatabase.CreateCommand(connection, transaction, sql, parameters))
            {
                var result = command.ExecuteScalar();
                return result == null || result == DBNull.Value
                    ? default(T)
                    : (T)Convert.ChangeType(result, typeof(T));
            }
        }
    }
}
