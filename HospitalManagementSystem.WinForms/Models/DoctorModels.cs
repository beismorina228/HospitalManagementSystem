using System;

namespace HospitalManagementSystem.WinForms.Models
{
    public sealed class Doctor
    {
        public int DoctorId { get; set; }
        public string FullName { get; set; }
        public string Specialization { get; set; }
        public string Availability { get; set; }
        public string Status { get; set; }
        public decimal ConsultationFee { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
