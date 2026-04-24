using System;
using System.Collections.Generic;
using HospitalManagementSystem.WinForms.Data;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Services
{
    public sealed class PatientService
    {
        private readonly SqlDatabase _database;

        public PatientService(SqlDatabase database)
        {
            _database = database;
        }

        public List<Patient> GetPatients(string searchTerm = null)
        {
            return _database.Query(
                @"SELECT *
                FROM Patients
                WHERE @SearchTerm IS NULL
                    OR FullName LIKE '%' + @SearchTerm + '%'
                    OR PersonalId LIKE '%' + @SearchTerm + '%'
                    OR Phone LIKE '%' + @SearchTerm + '%'
                ORDER BY FullName",
                reader => new Patient
                {
                    PatientId = reader.GetInt32Safe("PatientId"),
                    FullName = reader.GetStringSafe("FullName"),
                    PersonalId = reader.GetStringSafe("PersonalId"),
                    DateOfBirth = reader.GetDateTimeSafe("DateOfBirth"),
                    Gender = reader.GetStringSafe("Gender"),
                    Phone = reader.GetStringSafe("Phone"),
                    Address = reader.GetStringSafe("Address"),
                    BloodGroup = reader.GetStringSafe("BloodGroup"),
                    Allergies = reader.GetStringSafe("Allergies"),
                    CreatedAt = reader.GetDateTimeSafe("CreatedAt")
                },
                SqlDatabase.Parameter("@SearchTerm", string.IsNullOrWhiteSpace(searchTerm) ? (object)null : searchTerm.Trim()));
        }

        public int SavePatient(Patient patient)
        {
            Validate(patient);

            var duplicateCount = _database.ExecuteScalar<int>(
                @"SELECT COUNT(1)
                FROM Patients
                WHERE PersonalId = @PersonalId
                    AND PatientId <> @PatientId",
                SqlDatabase.Parameter("@PersonalId", patient.PersonalId.Trim()),
                SqlDatabase.Parameter("@PatientId", patient.PatientId));

            if (duplicateCount > 0)
            {
                throw new InvalidOperationException("Another patient already uses this personal ID.");
            }

            if (patient.PatientId == 0)
            {
                return _database.ExecuteScalar<int>(
                    @"INSERT INTO Patients
                        (FullName, PersonalId, DateOfBirth, Gender, Phone, Address, BloodGroup, Allergies)
                    OUTPUT INSERTED.PatientId
                    VALUES
                        (@FullName, @PersonalId, @DateOfBirth, @Gender, @Phone, @Address, @BloodGroup, @Allergies)",
                    SqlDatabase.Parameter("@FullName", patient.FullName.Trim()),
                    SqlDatabase.Parameter("@PersonalId", patient.PersonalId.Trim()),
                    SqlDatabase.Parameter("@DateOfBirth", patient.DateOfBirth.Date),
                    SqlDatabase.Parameter("@Gender", patient.Gender),
                    SqlDatabase.Parameter("@Phone", patient.Phone.Trim()),
                    SqlDatabase.Parameter("@Address", patient.Address.Trim()),
                    SqlDatabase.Parameter("@BloodGroup", patient.BloodGroup),
                    SqlDatabase.Parameter("@Allergies", string.IsNullOrWhiteSpace(patient.Allergies) ? (object)null : patient.Allergies.Trim()));
            }

            _database.Execute(
                @"UPDATE Patients
                SET FullName = @FullName,
                    PersonalId = @PersonalId,
                    DateOfBirth = @DateOfBirth,
                    Gender = @Gender,
                    Phone = @Phone,
                    Address = @Address,
                    BloodGroup = @BloodGroup,
                    Allergies = @Allergies
                WHERE PatientId = @PatientId",
                SqlDatabase.Parameter("@PatientId", patient.PatientId),
                SqlDatabase.Parameter("@FullName", patient.FullName.Trim()),
                SqlDatabase.Parameter("@PersonalId", patient.PersonalId.Trim()),
                SqlDatabase.Parameter("@DateOfBirth", patient.DateOfBirth.Date),
                SqlDatabase.Parameter("@Gender", patient.Gender),
                SqlDatabase.Parameter("@Phone", patient.Phone.Trim()),
                SqlDatabase.Parameter("@Address", patient.Address.Trim()),
                SqlDatabase.Parameter("@BloodGroup", patient.BloodGroup),
                SqlDatabase.Parameter("@Allergies", string.IsNullOrWhiteSpace(patient.Allergies) ? (object)null : patient.Allergies.Trim()));

            return patient.PatientId;
        }

        public void DeletePatient(int patientId)
        {
            ValidationHelper.EnsureSelection(patientId, "Patient");

            var dependencyCount = _database.ExecuteScalar<int>(
                @"SELECT
                    (SELECT COUNT(1) FROM Appointments WHERE PatientId = @PatientId) +
                    (SELECT COUNT(1) FROM MedicalRecords WHERE PatientId = @PatientId) +
                    (SELECT COUNT(1) FROM Admissions WHERE PatientId = @PatientId) +
                    (SELECT COUNT(1) FROM Invoices WHERE PatientId = @PatientId)",
                SqlDatabase.Parameter("@PatientId", patientId));

            if (dependencyCount > 0)
            {
                throw new InvalidOperationException("This patient already participates in the workflow and cannot be deleted.");
            }

            _database.Execute(
                "DELETE FROM Patients WHERE PatientId = @PatientId",
                SqlDatabase.Parameter("@PatientId", patientId));
        }

        private static void Validate(Patient patient)
        {
            if (patient == null)
            {
                throw new ArgumentNullException(nameof(patient));
            }

            ValidationHelper.Required(patient.FullName, "Full Name");
            ValidationHelper.Required(patient.PersonalId, "Personal ID");
            ValidationHelper.Required(patient.Gender, "Gender");
            ValidationHelper.Required(patient.Phone, "Phone");
            ValidationHelper.Required(patient.Address, "Address");
            ValidationHelper.Required(patient.BloodGroup, "Blood Group");
        }
    }
}
