using System;

namespace HospitalManagementSystem.WinForms.Models
{
    public sealed class Appointment
    {
        public int AppointmentId { get; set; }
        public int PatientId { get; set; }
        public int DoctorId { get; set; }
        public DateTime AppointmentDateTime { get; set; }
        public string Status { get; set; }
        public decimal ConsultationFee { get; set; }
        public string Notes { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public sealed class AppointmentSummary
    {
        public int AppointmentId { get; set; }
        public int PatientId { get; set; }
        public int DoctorId { get; set; }
        public string PatientName { get; set; }
        public string DoctorName { get; set; }
        public string Specialization { get; set; }
        public DateTime AppointmentDateTime { get; set; }
        public string Status { get; set; }
        public decimal ConsultationFee { get; set; }
        public bool HasMedicalRecord { get; set; }
        public bool HasInvoice { get; set; }
        public string Notes { get; set; }
    }
}
