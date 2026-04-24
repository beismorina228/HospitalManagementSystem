using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using HospitalManagementSystem.WinForms.Data;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Services
{
    public sealed class MedicalRecordService
    {
        private readonly SqlDatabase _database;

        public MedicalRecordService(SqlDatabase database)
        {
            _database = database;
        }

        public List<MedicalRecordSummary> GetRecords(int? patientId = null, int? doctorId = null)
        {
            return _database.Query(
                @"SELECT
                    mr.MedicalRecordId,
                    mr.PatientId,
                    mr.DoctorId,
                    mr.AppointmentId,
                    p.FullName AS PatientName,
                    d.FullName AS DoctorName,
                    mr.RecordDate,
                    mr.Diagnosis,
                    mr.Prescription,
                    mr.Notes
                FROM MedicalRecords mr
                INNER JOIN Patients p ON p.PatientId = mr.PatientId
                INNER JOIN Doctors d ON d.DoctorId = mr.DoctorId
                WHERE (@PatientId IS NULL OR mr.PatientId = @PatientId)
                    AND (@DoctorId IS NULL OR mr.DoctorId = @DoctorId)
                ORDER BY mr.RecordDate DESC, mr.MedicalRecordId DESC",
                reader => new MedicalRecordSummary
                {
                    MedicalRecordId = reader.GetInt32Safe("MedicalRecordId"),
                    PatientId = reader.GetInt32Safe("PatientId"),
                    DoctorId = reader.GetInt32Safe("DoctorId"),
                    AppointmentId = reader.GetNullableInt32("AppointmentId"),
                    PatientName = reader.GetStringSafe("PatientName"),
                    DoctorName = reader.GetStringSafe("DoctorName"),
                    RecordDate = reader.GetDateTimeSafe("RecordDate"),
                    Diagnosis = reader.GetStringSafe("Diagnosis"),
                    Prescription = reader.GetStringSafe("Prescription"),
                    Notes = reader.GetStringSafe("Notes")
                },
                SqlDatabase.Parameter("@PatientId", patientId),
                SqlDatabase.Parameter("@DoctorId", doctorId));
        }

        public int SaveRecord(MedicalRecord record)
        {
            Validate(record);

            return _database.ExecuteTransaction((connection, transaction) =>
            {
                if (record.AppointmentId.HasValue)
                {
                    var duplicateCount = ExecuteScalar<int>(
                        connection,
                        transaction,
                        @"SELECT COUNT(1)
                        FROM MedicalRecords
                        WHERE AppointmentId = @AppointmentId
                            AND MedicalRecordId <> @MedicalRecordId",
                        SqlDatabase.Parameter("@AppointmentId", record.AppointmentId.Value),
                        SqlDatabase.Parameter("@MedicalRecordId", record.MedicalRecordId));

                    if (duplicateCount > 0)
                    {
                        throw new InvalidOperationException("A medical record already exists for this appointment.");
                    }
                }

                int medicalRecordId;
                if (record.MedicalRecordId == 0)
                {
                    medicalRecordId = ExecuteScalar<int>(
                        connection,
                        transaction,
                        @"INSERT INTO MedicalRecords
                            (PatientId, DoctorId, AppointmentId, Diagnosis, Prescription, Notes, RecordDate)
                        OUTPUT INSERTED.MedicalRecordId
                        VALUES
                            (@PatientId, @DoctorId, @AppointmentId, @Diagnosis, @Prescription, @Notes, @RecordDate)",
                        SqlDatabase.Parameter("@PatientId", record.PatientId),
                        SqlDatabase.Parameter("@DoctorId", record.DoctorId),
                        SqlDatabase.Parameter("@AppointmentId", record.AppointmentId),
                        SqlDatabase.Parameter("@Diagnosis", record.Diagnosis.Trim()),
                        SqlDatabase.Parameter("@Prescription", record.Prescription.Trim()),
                        SqlDatabase.Parameter("@Notes", string.IsNullOrWhiteSpace(record.Notes) ? (object)null : record.Notes.Trim()),
                        SqlDatabase.Parameter("@RecordDate", record.RecordDate.Date));
                }
                else
                {
                    ExecuteNonQuery(
                        connection,
                        transaction,
                        @"UPDATE MedicalRecords
                        SET PatientId = @PatientId,
                            DoctorId = @DoctorId,
                            AppointmentId = @AppointmentId,
                            Diagnosis = @Diagnosis,
                            Prescription = @Prescription,
                            Notes = @Notes,
                            RecordDate = @RecordDate
                        WHERE MedicalRecordId = @MedicalRecordId",
                        SqlDatabase.Parameter("@MedicalRecordId", record.MedicalRecordId),
                        SqlDatabase.Parameter("@PatientId", record.PatientId),
                        SqlDatabase.Parameter("@DoctorId", record.DoctorId),
                        SqlDatabase.Parameter("@AppointmentId", record.AppointmentId),
                        SqlDatabase.Parameter("@Diagnosis", record.Diagnosis.Trim()),
                        SqlDatabase.Parameter("@Prescription", record.Prescription.Trim()),
                        SqlDatabase.Parameter("@Notes", string.IsNullOrWhiteSpace(record.Notes) ? (object)null : record.Notes.Trim()),
                        SqlDatabase.Parameter("@RecordDate", record.RecordDate.Date));
                    medicalRecordId = record.MedicalRecordId;
                }

                if (record.AppointmentId.HasValue)
                {
                    ExecuteNonQuery(
                        connection,
                        transaction,
                        @"UPDATE Appointments
                        SET Status = @Status
                        WHERE AppointmentId = @AppointmentId",
                        SqlDatabase.Parameter("@Status", AppointmentStatuses.Completed),
                        SqlDatabase.Parameter("@AppointmentId", record.AppointmentId.Value));
                }

                return medicalRecordId;
            });
        }

        public void DeleteRecord(int medicalRecordId)
        {
            ValidationHelper.EnsureSelection(medicalRecordId, "Medical Record");

            _database.Execute(
                "DELETE FROM MedicalRecords WHERE MedicalRecordId = @MedicalRecordId",
                SqlDatabase.Parameter("@MedicalRecordId", medicalRecordId));
        }

        private static void Validate(MedicalRecord record)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            ValidationHelper.EnsureSelection(record.PatientId, "Patient");
            ValidationHelper.EnsureSelection(record.DoctorId, "Doctor");
            ValidationHelper.Required(record.Diagnosis, "Diagnosis");
            ValidationHelper.Required(record.Prescription, "Prescription");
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
