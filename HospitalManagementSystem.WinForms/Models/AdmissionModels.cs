using System;

namespace HospitalManagementSystem.WinForms.Models
{
    public sealed class Room
    {
        public int RoomId { get; set; }
        public string RoomNumber { get; set; }
        public string RoomType { get; set; }
        public decimal DailyRate { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public sealed class Bed
    {
        public int BedId { get; set; }
        public int RoomId { get; set; }
        public string RoomNumber { get; set; }
        public string BedNumber { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public sealed class Admission
    {
        public int AdmissionId { get; set; }
        public int PatientId { get; set; }
        public int? DoctorId { get; set; }
        public int BedId { get; set; }
        public DateTime AdmissionDate { get; set; }
        public DateTime? DischargeDate { get; set; }
        public string Status { get; set; }
        public string Reason { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public sealed class AdmissionSummary
    {
        public int AdmissionId { get; set; }
        public int PatientId { get; set; }
        public int? DoctorId { get; set; }
        public int BedId { get; set; }
        public string PatientName { get; set; }
        public string DoctorName { get; set; }
        public string RoomNumber { get; set; }
        public string BedNumber { get; set; }
        public string RoomType { get; set; }
        public DateTime AdmissionDate { get; set; }
        public DateTime? DischargeDate { get; set; }
        public string Status { get; set; }
        public string Reason { get; set; }
    }
}
