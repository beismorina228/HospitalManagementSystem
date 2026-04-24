using System;
using System.Collections.Generic;
using HospitalManagementSystem.WinForms.Data;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Services
{
    public sealed class RoomService
    {
        private readonly SqlDatabase _database;

        public RoomService(SqlDatabase database)
        {
            _database = database;
        }

        public List<Room> GetRooms()
        {
            return _database.Query(
                "SELECT * FROM Rooms ORDER BY RoomNumber",
                reader => new Room
                {
                    RoomId = reader.GetInt32Safe("RoomId"),
                    RoomNumber = reader.GetStringSafe("RoomNumber"),
                    RoomType = reader.GetStringSafe("RoomType"),
                    DailyRate = reader.GetDecimalSafe("DailyRate"),
                    Status = reader.GetStringSafe("Status"),
                    CreatedAt = reader.GetDateTimeSafe("CreatedAt")
                });
        }

        public List<Bed> GetBeds(int? roomId = null)
        {
            return _database.Query(
                @"SELECT
                    b.BedId,
                    b.RoomId,
                    r.RoomNumber,
                    b.BedNumber,
                    b.Status,
                    b.CreatedAt
                FROM Beds b
                INNER JOIN Rooms r ON r.RoomId = b.RoomId
                WHERE (@RoomId IS NULL OR b.RoomId = @RoomId)
                ORDER BY r.RoomNumber, b.BedNumber",
                reader => new Bed
                {
                    BedId = reader.GetInt32Safe("BedId"),
                    RoomId = reader.GetInt32Safe("RoomId"),
                    RoomNumber = reader.GetStringSafe("RoomNumber"),
                    BedNumber = reader.GetStringSafe("BedNumber"),
                    Status = reader.GetStringSafe("Status"),
                    CreatedAt = reader.GetDateTimeSafe("CreatedAt")
                },
                SqlDatabase.Parameter("@RoomId", roomId));
        }

        public int SaveRoom(Room room)
        {
            ValidateRoom(room);

            var duplicateCount = _database.ExecuteScalar<int>(
                @"SELECT COUNT(1)
                FROM Rooms
                WHERE RoomNumber = @RoomNumber
                    AND RoomId <> @RoomId",
                SqlDatabase.Parameter("@RoomNumber", room.RoomNumber.Trim()),
                SqlDatabase.Parameter("@RoomId", room.RoomId));

            if (duplicateCount > 0)
            {
                throw new InvalidOperationException("Another room already uses this room number.");
            }

            if (room.RoomId == 0)
            {
                return _database.ExecuteScalar<int>(
                    @"INSERT INTO Rooms (RoomNumber, RoomType, DailyRate, Status)
                    OUTPUT INSERTED.RoomId
                    VALUES (@RoomNumber, @RoomType, @DailyRate, @Status)",
                    SqlDatabase.Parameter("@RoomNumber", room.RoomNumber.Trim()),
                    SqlDatabase.Parameter("@RoomType", room.RoomType),
                    SqlDatabase.Parameter("@DailyRate", room.DailyRate),
                    SqlDatabase.Parameter("@Status", room.Status));
            }

            _database.Execute(
                @"UPDATE Rooms
                SET RoomNumber = @RoomNumber,
                    RoomType = @RoomType,
                    DailyRate = @DailyRate,
                    Status = @Status
                WHERE RoomId = @RoomId",
                SqlDatabase.Parameter("@RoomId", room.RoomId),
                SqlDatabase.Parameter("@RoomNumber", room.RoomNumber.Trim()),
                SqlDatabase.Parameter("@RoomType", room.RoomType),
                SqlDatabase.Parameter("@DailyRate", room.DailyRate),
                SqlDatabase.Parameter("@Status", room.Status));

            return room.RoomId;
        }

        public int SaveBed(Bed bed)
        {
            ValidateBed(bed);

            var duplicateCount = _database.ExecuteScalar<int>(
                @"SELECT COUNT(1)
                FROM Beds
                WHERE RoomId = @RoomId
                    AND BedNumber = @BedNumber
                    AND BedId <> @BedId",
                SqlDatabase.Parameter("@RoomId", bed.RoomId),
                SqlDatabase.Parameter("@BedNumber", bed.BedNumber.Trim()),
                SqlDatabase.Parameter("@BedId", bed.BedId));

            if (duplicateCount > 0)
            {
                throw new InvalidOperationException("This bed number already exists in the selected room.");
            }

            if (bed.BedId == 0)
            {
                return _database.ExecuteScalar<int>(
                    @"INSERT INTO Beds (RoomId, BedNumber, Status)
                    OUTPUT INSERTED.BedId
                    VALUES (@RoomId, @BedNumber, @Status)",
                    SqlDatabase.Parameter("@RoomId", bed.RoomId),
                    SqlDatabase.Parameter("@BedNumber", bed.BedNumber.Trim()),
                    SqlDatabase.Parameter("@Status", bed.Status));
            }

            _database.Execute(
                @"UPDATE Beds
                SET RoomId = @RoomId,
                    BedNumber = @BedNumber,
                    Status = @Status
                WHERE BedId = @BedId",
                SqlDatabase.Parameter("@BedId", bed.BedId),
                SqlDatabase.Parameter("@RoomId", bed.RoomId),
                SqlDatabase.Parameter("@BedNumber", bed.BedNumber.Trim()),
                SqlDatabase.Parameter("@Status", bed.Status));

            return bed.BedId;
        }

        public void DeleteRoom(int roomId)
        {
            ValidationHelper.EnsureSelection(roomId, "Room");

            var bedCount = _database.ExecuteScalar<int>(
                "SELECT COUNT(1) FROM Beds WHERE RoomId = @RoomId",
                SqlDatabase.Parameter("@RoomId", roomId));

            if (bedCount > 0)
            {
                throw new InvalidOperationException("Delete the beds in this room before deleting the room.");
            }

            _database.Execute(
                "DELETE FROM Rooms WHERE RoomId = @RoomId",
                SqlDatabase.Parameter("@RoomId", roomId));
        }

        public void DeleteBed(int bedId)
        {
            ValidationHelper.EnsureSelection(bedId, "Bed");

            var admissionCount = _database.ExecuteScalar<int>(
                "SELECT COUNT(1) FROM Admissions WHERE BedId = @BedId",
                SqlDatabase.Parameter("@BedId", bedId));

            if (admissionCount > 0)
            {
                throw new InvalidOperationException("This bed is already linked to admissions and cannot be deleted.");
            }

            _database.Execute("DELETE FROM Beds WHERE BedId = @BedId", SqlDatabase.Parameter("@BedId", bedId));
        }

        private static void ValidateRoom(Room room)
        {
            if (room == null)
            {
                throw new ArgumentNullException(nameof(room));
            }

            ValidationHelper.Required(room.RoomNumber, "Room Number");
            ValidationHelper.OneOf(room.RoomType, "Room Type", RoomTypes.ICU, RoomTypes.Private, RoomTypes.Normal);
            ValidationHelper.Positive(room.DailyRate, "Daily Rate");
            ValidationHelper.Required(room.Status, "Room Status");
        }

        private static void ValidateBed(Bed bed)
        {
            if (bed == null)
            {
                throw new ArgumentNullException(nameof(bed));
            }

            ValidationHelper.EnsureSelection(bed.RoomId, "Room");
            ValidationHelper.Required(bed.BedNumber, "Bed Number");
            ValidationHelper.OneOf(bed.Status, "Bed Status", BedStatuses.Free, BedStatuses.Occupied, BedStatuses.Reserved);
        }
    }
}
