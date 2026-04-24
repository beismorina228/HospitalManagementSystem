using System;
using System.Collections.Generic;
using HospitalManagementSystem.WinForms.Data;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Services
{
    public sealed class DashboardService
    {
        private readonly SqlDatabase _database;

        public DashboardService(SqlDatabase database)
        {
            _database = database;
        }

        public DashboardStats GetStats()
        {
            return new DashboardStats
            {
                TotalPatients = _database.ExecuteScalar<int>("SELECT COUNT(1) FROM Patients"),
                TodaysAppointments = _database.ExecuteScalar<int>(
                    "SELECT COUNT(1) FROM Appointments WHERE CAST(AppointmentDateTime AS date) = CAST(GETDATE() AS date)"),
                AvailableDoctors = _database.ExecuteScalar<int>(
                    "SELECT COUNT(1) FROM Doctors WHERE Status = @Status",
                    SqlDatabase.Parameter("@Status", DoctorStatuses.Available)),
                ActiveAdmissions = _database.ExecuteScalar<int>(
                    "SELECT COUNT(1) FROM Admissions WHERE Status = @Status",
                    SqlDatabase.Parameter("@Status", AdmissionStatuses.Active))
            };
        }

        public List<AppointmentSummary> GetTodaysAppointments()
        {
            return _database.Query(
                @"SELECT
                    a.AppointmentId,
                    a.PatientId,
                    a.DoctorId,
                    p.FullName AS PatientName,
                    d.FullName AS DoctorName,
                    d.Specialization,
                    a.AppointmentDateTime,
                    a.Status,
                    a.ConsultationFee,
                    a.Notes,
                    CASE WHEN mr.MedicalRecordId IS NULL THEN 0 ELSE 1 END AS HasMedicalRecord,
                    CASE WHEN i.InvoiceId IS NULL THEN 0 ELSE 1 END AS HasInvoice
                FROM Appointments a
                INNER JOIN Patients p ON p.PatientId = a.PatientId
                INNER JOIN Doctors d ON d.DoctorId = a.DoctorId
                LEFT JOIN MedicalRecords mr ON mr.AppointmentId = a.AppointmentId
                LEFT JOIN Invoices i ON i.AppointmentId = a.AppointmentId
                WHERE CAST(a.AppointmentDateTime AS date) = CAST(GETDATE() AS date)
                ORDER BY a.AppointmentDateTime",
                reader => new AppointmentSummary
                {
                    AppointmentId = reader.GetInt32Safe("AppointmentId"),
                    PatientId = reader.GetInt32Safe("PatientId"),
                    DoctorId = reader.GetInt32Safe("DoctorId"),
                    PatientName = reader.GetStringSafe("PatientName"),
                    DoctorName = reader.GetStringSafe("DoctorName"),
                    Specialization = reader.GetStringSafe("Specialization"),
                    AppointmentDateTime = reader.GetDateTimeSafe("AppointmentDateTime"),
                    Status = reader.GetStringSafe("Status"),
                    ConsultationFee = reader.GetDecimalSafe("ConsultationFee"),
                    Notes = reader.GetStringSafe("Notes"),
                    HasMedicalRecord = reader.GetBooleanSafe("HasMedicalRecord"),
                    HasInvoice = reader.GetBooleanSafe("HasInvoice")
                });
        }

        public List<AdmissionSummary> GetActiveAdmissions()
        {
            return _database.Query(
                @"SELECT
                    a.AdmissionId,
                    a.PatientId,
                    a.DoctorId,
                    a.BedId,
                    p.FullName AS PatientName,
                    d.FullName AS DoctorName,
                    r.RoomNumber,
                    b.BedNumber,
                    r.RoomType,
                    a.AdmissionDate,
                    a.DischargeDate,
                    a.Status,
                    a.Reason
                FROM Admissions a
                INNER JOIN Patients p ON p.PatientId = a.PatientId
                LEFT JOIN Doctors d ON d.DoctorId = a.DoctorId
                INNER JOIN Beds b ON b.BedId = a.BedId
                INNER JOIN Rooms r ON r.RoomId = b.RoomId
                WHERE a.Status = @Status
                ORDER BY a.AdmissionDate DESC",
                reader => new AdmissionSummary
                {
                    AdmissionId = reader.GetInt32Safe("AdmissionId"),
                    PatientId = reader.GetInt32Safe("PatientId"),
                    DoctorId = reader.GetNullableInt32("DoctorId"),
                    BedId = reader.GetInt32Safe("BedId"),
                    PatientName = reader.GetStringSafe("PatientName"),
                    DoctorName = reader.GetStringSafe("DoctorName"),
                    RoomNumber = reader.GetStringSafe("RoomNumber"),
                    BedNumber = reader.GetStringSafe("BedNumber"),
                    RoomType = reader.GetStringSafe("RoomType"),
                    AdmissionDate = reader.GetDateTimeSafe("AdmissionDate"),
                    DischargeDate = reader.GetNullableDateTime("DischargeDate"),
                    Status = reader.GetStringSafe("Status"),
                    Reason = reader.GetStringSafe("Reason")
                },
                SqlDatabase.Parameter("@Status", AdmissionStatuses.Active));
        }
    }
}
