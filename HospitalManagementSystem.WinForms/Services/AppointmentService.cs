using System;
using System.Collections.Generic;
using HospitalManagementSystem.WinForms.Data;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Services
{
    public sealed class AppointmentService
    {
        private readonly SqlDatabase _database;

        public AppointmentService(SqlDatabase database)
        {
            _database = database;
        }

        public List<AppointmentSummary> GetAppointments(int? doctorId = null, int? patientId = null, string status = null)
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
                WHERE (@DoctorId IS NULL OR a.DoctorId = @DoctorId)
                    AND (@PatientId IS NULL OR a.PatientId = @PatientId)
                    AND (@Status IS NULL OR a.Status = @Status)
                ORDER BY a.AppointmentDateTime DESC",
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
                },
                SqlDatabase.Parameter("@DoctorId", doctorId),
                SqlDatabase.Parameter("@PatientId", patientId),
                SqlDatabase.Parameter("@Status", string.IsNullOrWhiteSpace(status) ? (object)null : status));
        }

        public Appointment GetAppointment(int appointmentId)
        {
            return _database.QuerySingleOrDefault(
                "SELECT * FROM Appointments WHERE AppointmentId = @AppointmentId",
                reader => new Appointment
                {
                    AppointmentId = reader.GetInt32Safe("AppointmentId"),
                    PatientId = reader.GetInt32Safe("PatientId"),
                    DoctorId = reader.GetInt32Safe("DoctorId"),
                    AppointmentDateTime = reader.GetDateTimeSafe("AppointmentDateTime"),
                    Status = reader.GetStringSafe("Status"),
                    ConsultationFee = reader.GetDecimalSafe("ConsultationFee"),
                    Notes = reader.GetStringSafe("Notes"),
                    CreatedAt = reader.GetDateTimeSafe("CreatedAt")
                },
                SqlDatabase.Parameter("@AppointmentId", appointmentId));
        }

        public int SaveAppointment(Appointment appointment)
        {
            Validate(appointment);

            var conflictingAppointmentCount = _database.ExecuteScalar<int>(
                @"SELECT COUNT(1)
                FROM Appointments
                WHERE DoctorId = @DoctorId
                    AND AppointmentDateTime = @AppointmentDateTime
                    AND AppointmentId <> @AppointmentId",
                SqlDatabase.Parameter("@DoctorId", appointment.DoctorId),
                SqlDatabase.Parameter("@AppointmentDateTime", appointment.AppointmentDateTime),
                SqlDatabase.Parameter("@AppointmentId", appointment.AppointmentId));

            if (conflictingAppointmentCount > 0)
            {
                throw new InvalidOperationException("This doctor already has an appointment at the selected date and time.");
            }

            if (appointment.AppointmentId == 0)
            {
                return _database.ExecuteScalar<int>(
                    @"INSERT INTO Appointments
                        (PatientId, DoctorId, AppointmentDateTime, Status, ConsultationFee, Notes)
                    OUTPUT INSERTED.AppointmentId
                    VALUES
                        (@PatientId, @DoctorId, @AppointmentDateTime, @Status, @ConsultationFee, @Notes)",
                    SqlDatabase.Parameter("@PatientId", appointment.PatientId),
                    SqlDatabase.Parameter("@DoctorId", appointment.DoctorId),
                    SqlDatabase.Parameter("@AppointmentDateTime", appointment.AppointmentDateTime),
                    SqlDatabase.Parameter("@Status", appointment.Status),
                    SqlDatabase.Parameter("@ConsultationFee", appointment.ConsultationFee),
                    SqlDatabase.Parameter("@Notes", string.IsNullOrWhiteSpace(appointment.Notes) ? (object)null : appointment.Notes.Trim()));
            }

            _database.Execute(
                @"UPDATE Appointments
                SET PatientId = @PatientId,
                    DoctorId = @DoctorId,
                    AppointmentDateTime = @AppointmentDateTime,
                    Status = @Status,
                    ConsultationFee = @ConsultationFee,
                    Notes = @Notes
                WHERE AppointmentId = @AppointmentId",
                SqlDatabase.Parameter("@AppointmentId", appointment.AppointmentId),
                SqlDatabase.Parameter("@PatientId", appointment.PatientId),
                SqlDatabase.Parameter("@DoctorId", appointment.DoctorId),
                SqlDatabase.Parameter("@AppointmentDateTime", appointment.AppointmentDateTime),
                SqlDatabase.Parameter("@Status", appointment.Status),
                SqlDatabase.Parameter("@ConsultationFee", appointment.ConsultationFee),
                SqlDatabase.Parameter("@Notes", string.IsNullOrWhiteSpace(appointment.Notes) ? (object)null : appointment.Notes.Trim()));

            return appointment.AppointmentId;
        }

        public void DeleteAppointment(int appointmentId)
        {
            ValidationHelper.EnsureSelection(appointmentId, "Appointment");

            var dependencyCount = _database.ExecuteScalar<int>(
                @"SELECT
                    (SELECT COUNT(1) FROM MedicalRecords WHERE AppointmentId = @AppointmentId) +
                    (SELECT COUNT(1) FROM Invoices WHERE AppointmentId = @AppointmentId)",
                SqlDatabase.Parameter("@AppointmentId", appointmentId));

            if (dependencyCount > 0)
            {
                throw new InvalidOperationException("This appointment already has downstream records and cannot be deleted.");
            }

            _database.Execute(
                "DELETE FROM Appointments WHERE AppointmentId = @AppointmentId",
                SqlDatabase.Parameter("@AppointmentId", appointmentId));
        }

        private static void Validate(Appointment appointment)
        {
            if (appointment == null)
            {
                throw new ArgumentNullException(nameof(appointment));
            }

            ValidationHelper.EnsureSelection(appointment.PatientId, "Patient");
            ValidationHelper.EnsureSelection(appointment.DoctorId, "Doctor");
            ValidationHelper.OneOf(
                appointment.Status,
                "Appointment Status",
                AppointmentStatuses.Available,
                AppointmentStatuses.Busy,
                AppointmentStatuses.Upcoming,
                AppointmentStatuses.Completed);
            ValidationHelper.Positive(appointment.ConsultationFee, "Consultation Fee");
        }
    }
}
