using System;

namespace HospitalManagementSystem.WinForms.Models
{
    public sealed class DashboardStats
    {
        public int TotalPatients { get; set; }
        public int TodaysAppointments { get; set; }
        public int AvailableDoctors { get; set; }
        public int ActiveAdmissions { get; set; }
    }

    public sealed class DailyCountPoint
    {
        public DateTime Day { get; set; }
        public int Count { get; set; }
    }

    public sealed class DoctorAppointmentReport
    {
        public string DoctorName { get; set; }
        public int AppointmentCount { get; set; }
    }

    public sealed class RevenuePoint
    {
        public DateTime Day { get; set; }
        public decimal Revenue { get; set; }
    }

    public sealed class AdmissionReportItem
    {
        public string Status { get; set; }
        public int Count { get; set; }
    }
}
