using System.Collections.Generic;
using HospitalManagementSystem.WinForms.Data;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Services
{
    public sealed class LookupService
    {
        private readonly SqlDatabase _database;

        public LookupService(SqlDatabase database)
        {
            _database = database;
        }

        public List<LookupItem> GetPatients()
        {
            return _database.Query(
                @"SELECT PatientId AS Id, CONCAT(FullName, ' (', PersonalId, ')') AS Name
                FROM Patients
                ORDER BY FullName",
                reader => new LookupItem
                {
                    Id = reader.GetInt32Safe("Id"),
                    Name = reader.GetStringSafe("Name")
                });
        }

        public List<LookupItem> GetDoctors(bool availableOnly = false, int? specificDoctorId = null)
        {
            var sql =
                @"SELECT DoctorId AS Id, CONCAT(FullName, ' - ', Specialization) AS Name
                FROM Doctors
                WHERE (@AvailableOnly = 0 OR Status = @AvailableStatus)
                    AND (@DoctorId IS NULL OR DoctorId = @DoctorId)
                ORDER BY FullName";

            return _database.Query(
                sql,
                reader => new LookupItem
                {
                    Id = reader.GetInt32Safe("Id"),
                    Name = reader.GetStringSafe("Name")
                },
                SqlDatabase.Parameter("@AvailableOnly", availableOnly),
                SqlDatabase.Parameter("@AvailableStatus", DoctorStatuses.Available),
                SqlDatabase.Parameter("@DoctorId", specificDoctorId));
        }

        public List<LookupItem> GetRoles()
        {
            return _database.Query(
                @"SELECT RoleId AS Id, Name FROM Roles ORDER BY Name",
                reader => new LookupItem
                {
                    Id = reader.GetInt32Safe("Id"),
                    Name = reader.GetStringSafe("Name")
                });
        }

        public List<LookupItem> GetAppointments(int? doctorId = null, int? patientId = null)
        {
            return _database.Query(
                @"SELECT
                    a.AppointmentId AS Id,
                    CONCAT(CONVERT(varchar(16), a.AppointmentDateTime, 120), ' | ', p.FullName, ' | ', d.FullName) AS Name
                FROM Appointments a
                INNER JOIN Patients p ON p.PatientId = a.PatientId
                INNER JOIN Doctors d ON d.DoctorId = a.DoctorId
                WHERE (@DoctorId IS NULL OR a.DoctorId = @DoctorId)
                    AND (@PatientId IS NULL OR a.PatientId = @PatientId)
                ORDER BY a.AppointmentDateTime DESC",
                reader => new LookupItem
                {
                    Id = reader.GetInt32Safe("Id"),
                    Name = reader.GetStringSafe("Name")
                },
                SqlDatabase.Parameter("@DoctorId", doctorId),
                SqlDatabase.Parameter("@PatientId", patientId));
        }

        public List<LookupItem> GetBeds(bool availableOnly = false, int? specificBedId = null)
        {
            return _database.Query(
                @"SELECT
                    b.BedId AS Id,
                    CONCAT('Room ', r.RoomNumber, ' / Bed ', b.BedNumber, ' (', b.Status, ')') AS Name
                FROM Beds b
                INNER JOIN Rooms r ON r.RoomId = b.RoomId
                WHERE (@AvailableOnly = 0 OR b.Status = @FreeStatus)
                    AND (@BedId IS NULL OR b.BedId = @BedId)
                ORDER BY r.RoomNumber, b.BedNumber",
                reader => new LookupItem
                {
                    Id = reader.GetInt32Safe("Id"),
                    Name = reader.GetStringSafe("Name")
                },
                SqlDatabase.Parameter("@AvailableOnly", availableOnly),
                SqlDatabase.Parameter("@FreeStatus", BedStatuses.Free),
                SqlDatabase.Parameter("@BedId", specificBedId));
        }

        public List<LookupItem> GetRooms()
        {
            return _database.Query(
                @"SELECT RoomId AS Id, CONCAT(RoomNumber, ' - ', RoomType) AS Name FROM Rooms ORDER BY RoomNumber",
                reader => new LookupItem
                {
                    Id = reader.GetInt32Safe("Id"),
                    Name = reader.GetStringSafe("Name")
                });
        }

        public List<LookupItem> GetAdmissions(int? patientId = null)
        {
            return _database.Query(
                @"SELECT
                    a.AdmissionId AS Id,
                    CONCAT(p.FullName, ' | Room ', r.RoomNumber, ' Bed ', b.BedNumber, ' | ', a.Status) AS Name
                FROM Admissions a
                INNER JOIN Patients p ON p.PatientId = a.PatientId
                INNER JOIN Beds b ON b.BedId = a.BedId
                INNER JOIN Rooms r ON r.RoomId = b.RoomId
                WHERE (@PatientId IS NULL OR a.PatientId = @PatientId)
                ORDER BY a.AdmissionDate DESC",
                reader => new LookupItem
                {
                    Id = reader.GetInt32Safe("Id"),
                    Name = reader.GetStringSafe("Name")
                },
                SqlDatabase.Parameter("@PatientId", patientId));
        }
    }
}
