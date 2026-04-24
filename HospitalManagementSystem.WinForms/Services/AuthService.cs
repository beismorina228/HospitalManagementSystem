using System;
using HospitalManagementSystem.WinForms.Data;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Services
{
    public sealed class AuthService
    {
        private readonly SqlDatabase _database;

        public AuthService(SqlDatabase database)
        {
            _database = database;
        }

        public SessionUser Authenticate(string username, string password)
        {
            ValidationHelper.Required(username, "Username");
            ValidationHelper.Required(password, "Password");

            var account = _database.QuerySingleOrDefault(
                @"SELECT TOP 1
                    u.UserId,
                    u.RoleId,
                    u.DoctorId,
                    u.Username,
                    u.DisplayName,
                    u.PasswordHash,
                    u.IsActive,
                    r.Name AS RoleName
                FROM Users u
                INNER JOIN Roles r ON r.RoleId = u.RoleId
                WHERE u.Username = @Username",
                reader => new UserAccount
                {
                    UserId = reader.GetInt32Safe("UserId"),
                    RoleId = reader.GetInt32Safe("RoleId"),
                    DoctorId = reader.GetNullableInt32("DoctorId"),
                    Username = reader.GetStringSafe("Username"),
                    DisplayName = reader.GetStringSafe("DisplayName"),
                    PasswordHash = reader.GetStringSafe("PasswordHash"),
                    IsActive = reader.GetBooleanSafe("IsActive"),
                    RoleName = reader.GetStringSafe("RoleName")
                },
                SqlDatabase.Parameter("@Username", username.Trim()));

            if (account == null || !account.IsActive)
            {
                return null;
            }

            var passwordHash = PasswordHasher.Hash(password.Trim());
            if (!string.Equals(passwordHash, account.PasswordHash, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return new SessionUser
            {
                UserId = account.UserId,
                RoleId = account.RoleId,
                DoctorId = account.DoctorId,
                Username = account.Username,
                DisplayName = account.DisplayName,
                RoleName = account.RoleName,
                LoginTime = DateTime.Now
            };
        }
    }
}
