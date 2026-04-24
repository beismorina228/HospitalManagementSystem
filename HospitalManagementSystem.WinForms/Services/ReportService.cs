using System;
using System.Collections.Generic;
using HospitalManagementSystem.WinForms.Data;
using HospitalManagementSystem.WinForms.Models;
using HospitalManagementSystem.WinForms.Utils;

namespace HospitalManagementSystem.WinForms.Services
{
    public sealed class ReportService
    {
        private readonly SqlDatabase _database;

        public ReportService(SqlDatabase database)
        {
            _database = database;
        }

        public List<DailyCountPoint> GetDailyPatientRegistrations(int days = 7)
        {
            return _database.Query(
                @"SELECT
                    CAST(CreatedAt AS date) AS [Day],
                    COUNT(1) AS [Count]
                FROM Patients
                WHERE CreatedAt >= DATEADD(day, -@Days, CAST(GETDATE() AS date))
                GROUP BY CAST(CreatedAt AS date)
                ORDER BY [Day]",
                reader => new DailyCountPoint
                {
                    Day = reader.GetDateTimeSafe("Day"),
                    Count = reader.GetInt32Safe("Count")
                },
                SqlDatabase.Parameter("@Days", days));
        }

        public List<DoctorAppointmentReport> GetAppointmentsPerDoctor()
        {
            return _database.Query(
                @"SELECT d.FullName AS DoctorName, COUNT(a.AppointmentId) AS AppointmentCount
                FROM Doctors d
                LEFT JOIN Appointments a ON a.DoctorId = d.DoctorId
                GROUP BY d.FullName
                ORDER BY AppointmentCount DESC, d.FullName",
                reader => new DoctorAppointmentReport
                {
                    DoctorName = reader.GetStringSafe("DoctorName"),
                    AppointmentCount = reader.GetInt32Safe("AppointmentCount")
                });
        }

        public List<RevenuePoint> GetRevenueByDay(int days = 7)
        {
            return _database.Query(
                @"SELECT
                    CAST(PaidDate AS date) AS [Day],
                    SUM(TotalAmount) AS Revenue
                FROM Invoices
                WHERE PaymentStatus = 'Paid'
                    AND PaidDate IS NOT NULL
                    AND PaidDate >= DATEADD(day, -@Days, CAST(GETDATE() AS date))
                GROUP BY CAST(PaidDate AS date)
                ORDER BY [Day]",
                reader => new RevenuePoint
                {
                    Day = reader.GetDateTimeSafe("Day"),
                    Revenue = reader.GetDecimalSafe("Revenue")
                },
                SqlDatabase.Parameter("@Days", days));
        }

        public List<AdmissionReportItem> GetAdmissionsOverview()
        {
            return _database.Query(
                @"SELECT Status, COUNT(1) AS [Count]
                FROM Admissions
                GROUP BY Status
                ORDER BY Status",
                reader => new AdmissionReportItem
                {
                    Status = reader.GetStringSafe("Status"),
                    Count = reader.GetInt32Safe("Count")
                });
        }
    }
}
