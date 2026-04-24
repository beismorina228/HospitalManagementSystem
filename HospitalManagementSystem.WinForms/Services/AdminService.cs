using System;
using System.Collections.Generic;
using HospitalManagementSystem.WinForms.Data;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Services
{
    public sealed class AdminService
    {
        private readonly SqlDatabase _database;

        public AdminService(SqlDatabase database)
        {
            _database = database;
        }

        public List<UserAccount> GetUsers()
        {
            return _database.Query(
                @"SELECT
                    u.UserId,
                    u.RoleId,
                    u.DoctorId,
                    u.Username,
                    u.DisplayName,
                    u.PasswordHash,
                    u.IsActive,
                    u.CreatedAt,
                    r.Name AS RoleName,
                    d.FullName AS DoctorName
                FROM Users u
                INNER JOIN Roles r ON r.RoleId = u.RoleId
                LEFT JOIN Doctors d ON d.DoctorId = u.DoctorId
                ORDER BY u.DisplayName",
                reader => new UserAccount
                {
                    UserId = reader.GetInt32Safe("UserId"),
                    RoleId = reader.GetInt32Safe("RoleId"),
                    DoctorId = reader.GetNullableInt32("DoctorId"),
                    Username = reader.GetStringSafe("Username"),
                    DisplayName = reader.GetStringSafe("DisplayName"),
                    PasswordHash = reader.GetStringSafe("PasswordHash"),
                    RoleName = reader.GetStringSafe("RoleName"),
                    DoctorName = reader.GetStringSafe("DoctorName"),
                    IsActive = reader.GetBooleanSafe("IsActive"),
                    CreatedAt = reader.GetDateTimeSafe("CreatedAt")
                });
        }

        public int SaveUser(UserAccount user, string plainTextPassword = null)
        {
            Validate(user, plainTextPassword);

            var duplicateCount = _database.ExecuteScalar<int>(
                @"SELECT COUNT(1)
                FROM Users
                WHERE Username = @Username
                    AND UserId <> @UserId",
                SqlDatabase.Parameter("@Username", user.Username.Trim()),
                SqlDatabase.Parameter("@UserId", user.UserId));

            if (duplicateCount > 0)
            {
                throw new InvalidOperationException("Another user already uses this username.");
            }

            var passwordHash = string.IsNullOrWhiteSpace(plainTextPassword)
                ? user.PasswordHash
                : PasswordHasher.Hash(plainTextPassword.Trim());

            if (user.UserId == 0)
            {
                return _database.ExecuteScalar<int>(
                    @"INSERT INTO Users
                        (RoleId, DoctorId, Username, PasswordHash, DisplayName, IsActive)
                    OUTPUT INSERTED.UserId
                    VALUES
                        (@RoleId, @DoctorId, @Username, @PasswordHash, @DisplayName, @IsActive)",
                    SqlDatabase.Parameter("@RoleId", user.RoleId),
                    SqlDatabase.Parameter("@DoctorId", user.DoctorId),
                    SqlDatabase.Parameter("@Username", user.Username.Trim()),
                    SqlDatabase.Parameter("@PasswordHash", passwordHash),
                    SqlDatabase.Parameter("@DisplayName", user.DisplayName.Trim()),
                    SqlDatabase.Parameter("@IsActive", user.IsActive));
            }

            _database.Execute(
                @"UPDATE Users
                SET RoleId = @RoleId,
                    DoctorId = @DoctorId,
                    Username = @Username,
                    PasswordHash = @PasswordHash,
                    DisplayName = @DisplayName,
                    IsActive = @IsActive
                WHERE UserId = @UserId",
                SqlDatabase.Parameter("@UserId", user.UserId),
                SqlDatabase.Parameter("@RoleId", user.RoleId),
                SqlDatabase.Parameter("@DoctorId", user.DoctorId),
                SqlDatabase.Parameter("@Username", user.Username.Trim()),
                SqlDatabase.Parameter("@PasswordHash", passwordHash),
                SqlDatabase.Parameter("@DisplayName", user.DisplayName.Trim()),
                SqlDatabase.Parameter("@IsActive", user.IsActive));

            return user.UserId;
        }

        private static void Validate(UserAccount user, string plainTextPassword)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user));
            }

            ValidationHelper.EnsureSelection(user.RoleId, "Role");
            ValidationHelper.Required(user.Username, "Username");
            ValidationHelper.Required(user.DisplayName, "Display Name");

            if (user.UserId == 0)
            {
                ValidationHelper.Required(plainTextPassword, "Password");
            }
        }
    }
}
