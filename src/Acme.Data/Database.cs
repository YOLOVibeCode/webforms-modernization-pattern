using System;
using System.Configuration;
using System.Data;
using System.Data.Common;
using Acme.Common;

namespace Acme.Data
{
    /// <summary>
    /// One-line data access. Uses the connection string named by the "Acme.Data.ConnectionName"
    /// app setting (default "OrderDesk") and whichever ADO.NET provider that connection string names.
    /// Arguments are bound as @p0, @p1, ... in the order given.
    /// </summary>
    public static class Database
    {
        /// <summary>Opens a new connection. The caller disposes it.</summary>
        public static DbConnection Open()
        {
            string name = AppConfig.Get("Acme.Data.ConnectionName", "OrderDesk");
            ConnectionStringSettings settings = ConfigurationManager.ConnectionStrings[name];
            if (settings == null)
                throw new ConfigurationErrorsException("Connection string '" + name + "' is missing from the configuration file.");

            DbProviderFactory factory = DbProviderFactories.GetFactory(settings.ProviderName);
            DbConnection connection = factory.CreateConnection();
            connection.ConnectionString = settings.ConnectionString;
            connection.Open();
            return connection;
        }

        /// <summary>Runs a query and returns every row.</summary>
        public static DataTable Query(string sql, params object[] args)
        {
            using (DbConnection connection = Open())
            using (DbCommand command = CreateCommand(connection, sql, args))
            using (DbDataReader reader = command.ExecuteReader())
            {
                DataTable table = new DataTable();
                for (int i = 0; i < reader.FieldCount; i++)
                    table.Columns.Add(reader.GetName(i), reader.GetFieldType(i));

                object[] values = new object[reader.FieldCount];
                while (reader.Read())
                {
                    reader.GetValues(values);
                    table.Rows.Add(values);
                }
                return table;
            }
        }

        /// <summary>Runs a query and returns the first column of the first row.</summary>
        public static object Scalar(string sql, params object[] args)
        {
            using (DbConnection connection = Open())
            using (DbCommand command = CreateCommand(connection, sql, args))
            {
                return command.ExecuteScalar();
            }
        }

        /// <summary>Runs a statement and returns the number of rows it changed.</summary>
        public static int Execute(string sql, params object[] args)
        {
            using (DbConnection connection = Open())
            using (DbCommand command = CreateCommand(connection, sql, args))
            {
                return command.ExecuteNonQuery();
            }
        }

        /// <summary>Runs an INSERT and returns the id of the new row.</summary>
        public static long Insert(string sql, params object[] args)
        {
            using (DbConnection connection = Open())
            using (DbCommand command = CreateCommand(connection, sql + "; SELECT last_insert_rowid();", args))
            {
                return Convert.ToInt64(command.ExecuteScalar());
            }
        }

        private static DbCommand CreateCommand(DbConnection connection, string sql, object[] args)
        {
            DbCommand command = connection.CreateCommand();
            command.CommandText = sql;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    DbParameter parameter = command.CreateParameter();
                    parameter.ParameterName = "@p" + i;
                    parameter.Value = args[i] ?? DBNull.Value;
                    command.Parameters.Add(parameter);
                }
            }
            return command;
        }
    }
}
