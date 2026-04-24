using System;
using System.Data.SqlClient;

namespace HospitalManagementSystem.WinForms.Utils
{
    public static class SqlReaderExtensions
    {
        public static string GetStringSafe(this SqlDataReader reader, string columnName)
        {
            var value = reader[columnName];
            return value == DBNull.Value ? string.Empty : Convert.ToString(value);
        }

        public static int GetInt32Safe(this SqlDataReader reader, string columnName)
        {
            return Convert.ToInt32(reader[columnName]);
        }

        public static int? GetNullableInt32(this SqlDataReader reader, string columnName)
        {
            var value = reader[columnName];
            return value == DBNull.Value ? (int?)null : Convert.ToInt32(value);
        }

        public static decimal GetDecimalSafe(this SqlDataReader reader, string columnName)
        {
            var value = reader[columnName];
            return value == DBNull.Value ? 0m : Convert.ToDecimal(value);
        }

        public static bool GetBooleanSafe(this SqlDataReader reader, string columnName)
        {
            var value = reader[columnName];
            return value != DBNull.Value && Convert.ToBoolean(value);
        }

        public static DateTime GetDateTimeSafe(this SqlDataReader reader, string columnName)
        {
            return Convert.ToDateTime(reader[columnName]);
        }

        public static DateTime? GetNullableDateTime(this SqlDataReader reader, string columnName)
        {
            var value = reader[columnName];
            return value == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(value);
        }
    }
}
