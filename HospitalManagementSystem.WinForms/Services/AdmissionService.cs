using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using HospitalManagementSystem.WinForms.Data;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Services
{
    public sealed class AdmissionService
    {
        private readonly SqlDatabase _database;

        public AdmissionService(SqlDatabase database)
        {
            _database = database;
        }

        public List<AdmissionSummary> GetAdmissions(int? patientId = null)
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
                WHERE (@PatientId IS NULL OR a.PatientId = @PatientId)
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
                SqlDatabase.Parameter("@PatientId", patientId));
        }

        public int SaveAdmission(Admission admission)
        {
            Validate(admission);

            return _database.ExecuteTransaction((connection, transaction) =>
            {
                int? existingBedId = null;
                if (admission.AdmissionId > 0)
                {
                    existingBedId = ExecuteScalar<int?>(
                        connection,
                        transaction,
                        "SELECT BedId FROM Admissions WHERE AdmissionId = @AdmissionId",
                        SqlDatabase.Parameter("@AdmissionId", admission.AdmissionId));
                }

                var bedStatus = ExecuteScalar<string>(
                    connection,
                    transaction,
                    "SELECT Status FROM Beds WHERE BedId = @BedId",
                    SqlDatabase.Parameter("@BedId", admission.BedId));

                if (bedStatus == null)
                {
                    throw new InvalidOperationException("Selected bed was not found.");
                }

                if (admission.AdmissionId == 0 && bedStatus != BedStatuses.Free)
                {
                    throw new InvalidOperationException("Only free beds can be assigned to a new admission.");
                }

                if (existingBedId.HasValue && existingBedId.Value != admission.BedId)
                {
                    ExecuteNonQuery(
                        connection,
                        transaction,
                        "UPDATE Beds SET Status = @Status WHERE BedId = @BedId",
                        SqlDatabase.Parameter("@Status", BedStatuses.Free),
                        SqlDatabase.Parameter("@BedId", existingBedId.Value));
                }

                int admissionId;
                if (admission.AdmissionId == 0)
                {
                    admissionId = ExecuteScalar<int>(
                        connection,
                        transaction,
                        @"INSERT INTO Admissions
                            (PatientId, DoctorId, BedId, AdmissionDate, DischargeDate, Status, Reason)
                        OUTPUT INSERTED.AdmissionId
                        VALUES
                            (@PatientId, @DoctorId, @BedId, @AdmissionDate, @DischargeDate, @Status, @Reason)",
                        SqlDatabase.Parameter("@PatientId", admission.PatientId),
                        SqlDatabase.Parameter("@DoctorId", admission.DoctorId),
                        SqlDatabase.Parameter("@BedId", admission.BedId),
                        SqlDatabase.Parameter("@AdmissionDate", admission.AdmissionDate),
                        SqlDatabase.Parameter("@DischargeDate", admission.DischargeDate),
                        SqlDatabase.Parameter("@Status", admission.Status),
                        SqlDatabase.Parameter("@Reason", admission.Reason.Trim()));
                }
                else
                {
                    ExecuteNonQuery(
                        connection,
                        transaction,
                        @"UPDATE Admissions
                        SET PatientId = @PatientId,
                            DoctorId = @DoctorId,
                            BedId = @BedId,
                            AdmissionDate = @AdmissionDate,
                            DischargeDate = @DischargeDate,
                            Status = @Status,
                            Reason = @Reason
                        WHERE AdmissionId = @AdmissionId",
                        SqlDatabase.Parameter("@AdmissionId", admission.AdmissionId),
                        SqlDatabase.Parameter("@PatientId", admission.PatientId),
                        SqlDatabase.Parameter("@DoctorId", admission.DoctorId),
                        SqlDatabase.Parameter("@BedId", admission.BedId),
                        SqlDatabase.Parameter("@AdmissionDate", admission.AdmissionDate),
                        SqlDatabase.Parameter("@DischargeDate", admission.DischargeDate),
                        SqlDatabase.Parameter("@Status", admission.Status),
                        SqlDatabase.Parameter("@Reason", admission.Reason.Trim()));
                    admissionId = admission.AdmissionId;
                }

                var bedStatusToApply = admission.Status == AdmissionStatuses.Discharged
                    ? BedStatuses.Free
                    : admission.Status == AdmissionStatuses.Reserved
                        ? BedStatuses.Reserved
                        : BedStatuses.Occupied;

                ExecuteNonQuery(
                    connection,
                    transaction,
                    "UPDATE Beds SET Status = @Status WHERE BedId = @BedId",
                    SqlDatabase.Parameter("@Status", bedStatusToApply),
                    SqlDatabase.Parameter("@BedId", admission.BedId));

                return admissionId;
            });
        }

        public void DeleteAdmission(int admissionId)
        {
            ValidationHelper.EnsureSelection(admissionId, "Admission");
            throw new InvalidOperationException("Admissions are part of the clinical history and should be discharged instead of deleted.");
        }

        private static void Validate(Admission admission)
        {
            if (admission == null)
            {
                throw new ArgumentNullException(nameof(admission));
            }

            ValidationHelper.EnsureSelection(admission.PatientId, "Patient");
            ValidationHelper.EnsureSelection(admission.BedId, "Bed");
            ValidationHelper.Required(admission.Reason, "Admission Reason");
            ValidationHelper.OneOf(
                admission.Status,
                "Admission Status",
                AdmissionStatuses.Active,
                AdmissionStatuses.Discharged,
                AdmissionStatuses.Reserved);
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
                if (result == null || result == DBNull.Value)
                {
                    return default(T);
                }

                return (T)Convert.ChangeType(result, typeof(T));
            }
        }
    }
}
