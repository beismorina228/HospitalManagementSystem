namespace HospitalManagementSystem.WinForms.Utils
{
    public static class AppRoles
    {
        public const string Admin = "Admin";
        public const string Doctor = "Doctor";
        public const string Receptionist = "Receptionist";
    }

    public static class AppointmentStatuses
    {
        public const string Available = "Available";
        public const string Busy = "Busy";
        public const string Upcoming = "Upcoming";
        public const string Completed = "Completed";
    }

    public static class DoctorStatuses
    {
        public const string Available = "Available";
        public const string Busy = "Busy";
    }

    public static class BedStatuses
    {
        public const string Free = "Free";
        public const string Occupied = "Occupied";
        public const string Reserved = "Reserved";
    }

    public static class AdmissionStatuses
    {
        public const string Active = "Active";
        public const string Discharged = "Discharged";
        public const string Reserved = "Reserved";
    }

    public static class InvoiceStatuses
    {
        public const string Pending = "Pending";
        public const string Paid = "Paid";
    }

    public static class RoomTypes
    {
        public const string ICU = "ICU";
        public const string Private = "Private";
        public const string Normal = "Normal";
    }

    public enum AppModule
    {
        Dashboard,
        Patients,
        Doctors,
        Appointments,
        MedicalRecords,
        Admissions,
        Rooms,
        Billing,
        Pharmacy,
        Reports,
        Admin
    }
}
