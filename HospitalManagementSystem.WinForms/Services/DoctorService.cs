using System;
using System.Collections.Generic;
using HospitalManagementSystem.WinForms.Data;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Services
{
    public sealed class DoctorService
    {
        private readonly SqlDatabase _database;

        public DoctorService(SqlDatabase database)
        {
            _database = database;
        }

        public List<Doctor> GetDoctors(string searchTerm = null)
        {
            return _database.Query(
                @"SELECT *
                FROM Doctors
                WHERE @SearchTerm IS NULL
                    OR FullName LIKE '%' + @SearchTerm + '%'
                    OR Specialization LIKE '%' + @SearchTerm + '%'
                ORDER BY FullName",
                reader => new Doctor
                {
                    DoctorId = reader.GetInt32Safe("DoctorId"),
                    FullName = reader.GetStringSafe("FullName"),
                    Specialization = reader.GetStringSafe("Specialization"),
                    Availability = reader.GetStringSafe("Availability"),
                    Status = reader.GetStringSafe("Status"),
                    ConsultationFee = reader.GetDecimalSafe("ConsultationFee"),
                    CreatedAt = reader.GetDateTimeSafe("CreatedAt")
                },
                SqlDatabase.Parameter("@SearchTerm", string.IsNullOrWhiteSpace(searchTerm) ? (object)null : searchTerm.Trim()));
        }

        public int SaveDoctor(Doctor doctor)
        {
            Validate(doctor);

            if (doctor.DoctorId == 0)
            {
                return _database.ExecuteScalar<int>(
                    @"INSERT INTO Doctors
                        (FullName, Specialization, Availability, Status, ConsultationFee)
                    OUTPUT INSERTED.DoctorId
                    VALUES
                        (@FullName, @Specialization, @Availability, @Status, @ConsultationFee)",
                    SqlDatabase.Parameter("@FullName", doctor.FullName.Trim()),
                    SqlDatabase.Parameter("@Specialization", doctor.Specialization.Trim()),
                    SqlDatabase.Parameter("@Availability", doctor.Availability.Trim()),
                    SqlDatabase.Parameter("@Status", doctor.Status),
                    SqlDatabase.Parameter("@ConsultationFee", doctor.ConsultationFee));
            }

            _database.Execute(
                @"UPDATE Doctors
                SET FullName = @FullName,
                    Specialization = @Specialization,
                    Availability = @Availability,
                    Status = @Status,
                    ConsultationFee = @ConsultationFee
                WHERE DoctorId = @DoctorId",
                SqlDatabase.Parameter("@DoctorId", doctor.DoctorId),
                SqlDatabase.Parameter("@FullName", doctor.FullName.Trim()),
                SqlDatabase.Parameter("@Specialization", doctor.Specialization.Trim()),
                SqlDatabase.Parameter("@Availability", doctor.Availability.Trim()),
                SqlDatabase.Parameter("@Status", doctor.Status),
                SqlDatabase.Parameter("@ConsultationFee", doctor.ConsultationFee));

            return doctor.DoctorId;
        }

        public void DeleteDoctor(int doctorId)
        {
            ValidationHelper.EnsureSelection(doctorId, "Doctor");

            var dependencyCount = _database.ExecuteScalar<int>(
                @"SELECT
                    (SELECT COUNT(1) FROM Appointments WHERE DoctorId = @DoctorId) +
                    (SELECT COUNT(1) FROM MedicalRecords WHERE DoctorId = @DoctorId) +
                    (SELECT COUNT(1) FROM Admissions WHERE DoctorId = @DoctorId) +
                    (SELECT COUNT(1) FROM Users WHERE DoctorId = @DoctorId)",
                SqlDatabase.Parameter("@DoctorId", doctorId));

            if (dependencyCount > 0)
            {
                throw new InvalidOperationException("This doctor already has linked activity and cannot be deleted.");
            }

            _database.Execute(
                "DELETE FROM Doctors WHERE DoctorId = @DoctorId",
                SqlDatabase.Parameter("@DoctorId", doctorId));
        }

        private static void Validate(Doctor doctor)
        {
            if (doctor == null)
            {
                throw new ArgumentNullException(nameof(doctor));
            }

            ValidationHelper.Required(doctor.FullName, "Doctor Name");
            ValidationHelper.Required(doctor.Specialization, "Specialization");
            ValidationHelper.Required(doctor.Availability, "Availability");
            ValidationHelper.OneOf(doctor.Status, "Doctor Status", DoctorStatuses.Available, DoctorStatuses.Busy);
            ValidationHelper.Positive(doctor.ConsultationFee, "Consultation Fee");
        }
    }
}
