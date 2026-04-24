using System;
using System.IO;

namespace HospitalManagementSystem.WinForms.Data
{
    public static class DatabaseConfig
    {
        public const string DatabaseName = "HospitalManagementSystemDb";

        public static string MasterConnectionString =>
            @"Data Source=(LocalDB)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;Connect Timeout=30;TrustServerCertificate=True";

        public static string ApplicationConnectionString =>
            $@"Data Source=(LocalDB)\MSSQLLocalDB;Initial Catalog={DatabaseName};Integrated Security=True;Connect Timeout=30;TrustServerCertificate=True";

        public static string ScriptDirectory =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Database");
    }
}
