using HospitalManagementSystem.WinForms.Data;

namespace HospitalManagementSystem.WinForms.Services
{
    public sealed class ServiceRegistry
    {
        public ServiceRegistry()
        {
            var database = new SqlDatabase(DatabaseConfig.ApplicationConnectionString);

            AuthService = new AuthService(database);
            LookupService = new LookupService(database);
            DashboardService = new DashboardService(database);
            PatientService = new PatientService(database);
            DoctorService = new DoctorService(database);
            AppointmentService = new AppointmentService(database);
            MedicalRecordService = new MedicalRecordService(database);
            RoomService = new RoomService(database);
            AdmissionService = new AdmissionService(database);
            BillingService = new BillingService(database);
            PharmacyService = new PharmacyService(database);
            ReportService = new ReportService(database);
            AdminService = new AdminService(database);
        }

        public AuthService AuthService { get; }
        public LookupService LookupService { get; }
        public DashboardService DashboardService { get; }
        public PatientService PatientService { get; }
        public DoctorService DoctorService { get; }
        public AppointmentService AppointmentService { get; }
        public MedicalRecordService MedicalRecordService { get; }
        public RoomService RoomService { get; }
        public AdmissionService AdmissionService { get; }
        public BillingService BillingService { get; }
        public PharmacyService PharmacyService { get; }
        public ReportService ReportService { get; }
        public AdminService AdminService { get; }
    }
}
