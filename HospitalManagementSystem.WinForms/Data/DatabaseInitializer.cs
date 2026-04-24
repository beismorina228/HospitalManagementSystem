using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;

namespace HospitalManagementSystem.WinForms.Data
{
    public static class DatabaseInitializer
    {
        public static void Initialize()
        {
            EnsureDatabase();
            ExecuteScript("Schema.sql");
            ExecuteScript("Seed.sql");
        }

        private static void EnsureDatabase()
        {
            using (var connection = new SqlConnection(DatabaseConfig.MasterConnectionString))
            using (var command = connection.CreateCommand())
            {
                connection.Open();
                command.CommandText =
                    $"IF DB_ID('{DatabaseConfig.DatabaseName}') IS NULL CREATE DATABASE [{DatabaseConfig.DatabaseName}]";
                command.ExecuteNonQuery();
            }
        }

        private static void ExecuteScript(string fileName)
        {
            var scriptPath = Path.Combine(DatabaseConfig.ScriptDirectory, fileName);
            if (!File.Exists(scriptPath))
            {
                throw new FileNotFoundException($"Missing database script: {scriptPath}");
            }

            var script = File.ReadAllText(scriptPath);
            var batches = SplitSqlBatches(script);

            using (var connection = new SqlConnection(DatabaseConfig.ApplicationConnectionString))
            {
                connection.Open();

                foreach (var batch in batches)
                {
                    if (string.IsNullOrWhiteSpace(batch))
                    {
                        continue;
                    }

                    using (var command = connection.CreateCommand())
                    {
                        command.CommandText = batch;
                        command.ExecuteNonQuery();
                    }
                }
            }
        }

        private static IEnumerable<string> SplitSqlBatches(string script)
        {
            return Regex.Split(
                script,
                @"^\s*GO\s*$",
                RegexOptions.Multiline | RegexOptions.IgnoreCase);
        }
    }
}
