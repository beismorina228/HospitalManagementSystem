using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace HospitalManagementSystem.WinForms.Data
{
    public sealed class SqlDatabase
    {
        private readonly string _connectionString;

        public SqlDatabase(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public SqlConnection CreateOpenConnection()
        {
            var connection = new SqlConnection(_connectionString);
            connection.Open();
            return connection;
        }

        public int Execute(string sql, params SqlParameter[] parameters)
        {
            using (var connection = CreateOpenConnection())
            using (var command = CreateCommand(connection, null, sql, parameters))
            {
                return command.ExecuteNonQuery();
            }
        }

        public T ExecuteScalar<T>(string sql, params SqlParameter[] parameters)
        {
            using (var connection = CreateOpenConnection())
            using (var command = CreateCommand(connection, null, sql, parameters))
            {
                var result = command.ExecuteScalar();
                if (result == null || result == DBNull.Value)
                {
                    return default(T);
                }

                return (T)Convert.ChangeType(result, typeof(T));
            }
        }

        public List<T> Query<T>(string sql, Func<SqlDataReader, T> map, params SqlParameter[] parameters)
        {
            var results = new List<T>();

            using (var connection = CreateOpenConnection())
            using (var command = CreateCommand(connection, null, sql, parameters))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    results.Add(map(reader));
                }
            }

            return results;
        }

        public T QuerySingleOrDefault<T>(string sql, Func<SqlDataReader, T> map, params SqlParameter[] parameters)
        {
            using (var connection = CreateOpenConnection())
            using (var command = CreateCommand(connection, null, sql, parameters))
            using (var reader = command.ExecuteReader())
            {
                if (reader.Read())
                {
                    return map(reader);
                }
            }

            return default(T);
        }

        public T ExecuteTransaction<T>(Func<SqlConnection, SqlTransaction, T> work)
        {
            using (var connection = CreateOpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                try
                {
                    var result = work(connection, transaction);
                    transaction.Commit();
                    return result;
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        public static SqlCommand CreateCommand(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            params SqlParameter[] parameters)
        {
            var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandType = CommandType.Text;
            command.CommandText = sql;

            if (parameters != null)
            {
                foreach (var parameter in parameters)
                {
                    command.Parameters.Add(parameter);
                }
            }

            return command;
        }

        public static SqlParameter Parameter(string name, object value)
        {
            return new SqlParameter(name, value ?? DBNull.Value);
        }
    }
}
