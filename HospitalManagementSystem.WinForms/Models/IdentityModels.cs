using System;

namespace HospitalManagementSystem.WinForms.Models
{
    public sealed class LookupItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public override string ToString() => Name;
    }

    public sealed class SessionUser
    {
        public int UserId { get; set; }
        public int RoleId { get; set; }
        public int? DoctorId { get; set; }
        public string Username { get; set; }
        public string DisplayName { get; set; }
        public string RoleName { get; set; }
        public DateTime LoginTime { get; set; }
    }

    public sealed class UserAccount
    {
        public int UserId { get; set; }
        public int RoleId { get; set; }
        public int? DoctorId { get; set; }
        public string Username { get; set; }
        public string DisplayName { get; set; }
        public string PasswordHash { get; set; }
        public string RoleName { get; set; }
        public string DoctorName { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
