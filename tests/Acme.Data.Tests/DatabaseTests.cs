using System;
using System.Configuration;
using System.Data;
using System.Data.Common;
using System.IO;
using Xunit;

namespace Acme.Data.Tests
{
    public class DatabaseTests : DatabaseTestBase
    {
        [Fact]
        public void Open_returns_an_open_connection_from_the_provider_the_connection_string_names()
        {
            using (DbConnection connection = Database.Open())
            {
                Assert.Equal(ConnectionState.Open, connection.State);
                Assert.Equal("System.Data.SQLite.SQLiteConnection", connection.GetType().FullName);
            }

            Assert.True(File.Exists(Folder.File("orderdesk.db")));
        }

        [Fact]
        public void Open_uses_the_connection_the_app_setting_names()
        {
            Database.Execute("CREATE TABLE OnlyInOrderDesk (Id INTEGER)");
            Settings.Set("Acme.Data.ConnectionName", "Archive");

            object found = Database.Scalar("SELECT COUNT(*) FROM sqlite_master WHERE name = 'OnlyInOrderDesk'");

            Assert.Equal(0L, found);
            Assert.True(File.Exists(Folder.File("archive.db")));
        }

        [Fact]
        public void Open_fails_when_the_connection_string_is_not_in_the_configuration_file()
        {
            Settings.Set("Acme.Data.ConnectionName", "Missing");

            ConfigurationErrorsException error = Assert.Throws<ConfigurationErrorsException>(() => Database.Open());

            Assert.Equal("Connection string 'Missing' is missing from the configuration file.", error.Message);
        }

        [Fact]
        public void Open_fails_when_the_provider_is_not_registered()
        {
            Settings.Set("Acme.Data.ConnectionName", "UnknownProvider");

            Assert.Throws<ArgumentException>(() => Database.Open());
        }

        [Fact]
        public void Execute_returns_the_number_of_rows_changed()
        {
            Assert.Equal(0, Database.Execute("CREATE TABLE Items (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Price REAL, Stock INTEGER, Notes TEXT)"));
            Assert.Equal(1, Database.Execute("INSERT INTO Items (Name, Price, Stock) VALUES ('Hammer', 12.5, 40)"));
            Assert.Equal(1, Database.Execute("INSERT INTO Items (Name, Price, Stock) VALUES ('Level', 34.99, 3)"));
            Assert.Equal(2, Database.Execute("UPDATE Items SET Stock = Stock + 1"));
            Assert.Equal(0, Database.Execute("UPDATE Items SET Stock = 0 WHERE Name = 'Nothing'"));
            Assert.Equal(1, Database.Execute("DELETE FROM Items WHERE Name = 'Level'"));
        }

        [Fact]
        public void Execute_runs_every_statement_of_a_script_and_adds_up_the_rows()
        {
            int changed = Database.Execute(
                "CREATE TABLE Colors (Name TEXT);\r\n" +
                "INSERT INTO Colors (Name) VALUES ('red');\r\n" +
                "INSERT INTO Colors (Name) VALUES ('green');\r\n" +
                "-- a comment\r\n" +
                "INSERT INTO Colors (Name) VALUES ('blue');\r\n");

            Assert.Equal(3, changed);
            Assert.Equal(3L, Database.Scalar("SELECT COUNT(*) FROM Colors"));
        }

        [Fact]
        public void Query_returns_every_row_with_the_names_and_types_the_provider_reports()
        {
            CreateItems();

            DataTable items = Database.Query("SELECT Id, Name, Price, Stock, Notes FROM Items ORDER BY Id");

            Assert.Equal(new[] { "Id", "Name", "Price", "Stock", "Notes" }, ColumnNames(items));
            Assert.Equal(new[] { typeof(long), typeof(string), typeof(double), typeof(long), typeof(string) }, ColumnTypes(items));
            Assert.Equal(3, items.Rows.Count);
            Assert.Equal(1L, items.Rows[0]["Id"]);
            Assert.Equal("Hammer", items.Rows[0]["Name"]);
            Assert.Equal(12.5, items.Rows[0]["Price"]);
            Assert.Equal(40L, items.Rows[0]["Stock"]);
            Assert.Equal("Leave at loading dock B.", items.Rows[0]["Notes"]);
            Assert.Equal(DBNull.Value, items.Rows[1]["Notes"]);
            Assert.Equal("", items.Rows[2]["Notes"]);
        }

        [Fact]
        public void Query_names_and_types_computed_columns()
        {
            CreateItems();

            DataTable totals = Database.Query("SELECT COUNT(*) AS Lines, SUM(Price) AS Total, MAX(Name) AS Last, SUM(Stock) FROM Items");

            Assert.Equal(new[] { "Lines", "Total", "Last", "SUM(Stock)" }, ColumnNames(totals));
            Assert.Equal(new[] { typeof(long), typeof(double), typeof(string), typeof(long) }, ColumnTypes(totals));
            Assert.Equal(3L, totals.Rows[0]["Lines"]);
            Assert.Equal(12.5 + 34.99 + 0.1, totals.Rows[0]["Total"]);
            Assert.Equal("Washer", totals.Rows[0]["Last"]);
            Assert.Equal(1043L, totals.Rows[0][3]);
        }

        [Fact]
        public void Query_with_no_rows_still_has_the_columns()
        {
            CreateItems();

            DataTable none = Database.Query("SELECT Id, Name FROM Items WHERE Stock < 0");

            Assert.Empty(none.Rows);
            Assert.Equal(new[] { "Id", "Name" }, ColumnNames(none));
        }

        [Fact]
        public void Arguments_are_bound_in_order_as_p0_p1_and_so_on()
        {
            CreateItems();

            DataTable found = Database.Query("SELECT Name FROM Items WHERE Stock >= @p0 AND Price < @p1 ORDER BY Name", 40, 20.0m);
            Assert.Equal(new[] { "Hammer", "Washer" }, Column(found, "Name"));

            // a value with a quote in it is data, not SQL
            Assert.Equal(0L, Database.Scalar("SELECT COUNT(*) FROM Items WHERE Name = @p0", "O'Brien' OR '1'='1"));
        }

        [Fact]
        public void A_null_argument_is_stored_as_database_null()
        {
            CreateItems();

            Database.Execute("UPDATE Items SET Notes = @p0 WHERE Name = @p1", null, "Hammer");

            Assert.Equal(DBNull.Value, Database.Scalar("SELECT Notes FROM Items WHERE Name = 'Hammer'"));
            Assert.Equal(2L, Database.Scalar("SELECT COUNT(*) FROM Items WHERE Notes IS NULL"));
        }

        [Fact]
        public void An_argument_array_that_is_null_means_no_arguments()
        {
            CreateItems();

            Assert.Equal(3L, Database.Scalar("SELECT COUNT(*) FROM Items", (object[])null));
        }

        [Fact]
        public void Scalar_returns_the_first_column_of_the_first_row()
        {
            CreateItems();

            Assert.Equal(3L, Database.Scalar("SELECT COUNT(*) FROM Items"));
            Assert.Equal("Hammer", Database.Scalar("SELECT Name, Price FROM Items ORDER BY Id"));
            Assert.Equal(12.5, Database.Scalar("SELECT Price FROM Items WHERE Name = 'Hammer'"));
            Assert.Null(Database.Scalar("SELECT Name FROM Items WHERE Stock < 0"));            // no row at all
            Assert.Equal(DBNull.Value, Database.Scalar("SELECT Notes FROM Items WHERE Name = 'Level'"));
        }

        [Fact]
        public void Insert_returns_the_id_of_the_new_row()
        {
            CreateItems();

            long first = Database.Insert("INSERT INTO Items (Name, Price, Stock) VALUES (@p0, @p1, @p2)", "Chisel", 9.75, 12);
            long second = Database.Insert("INSERT INTO Items (Name, Price, Stock) VALUES (@p0, @p1, @p2)", "Square", 15.0, 5);

            Assert.Equal(4L, first);
            Assert.Equal(5L, second);
            Assert.Equal("Chisel", Database.Scalar("SELECT Name FROM Items WHERE Id = @p0", first));
        }

        [Fact]
        public void A_statement_the_database_rejects_throws_the_providers_exception()
        {
            CreateItems();

            DbException error = Assert.ThrowsAny<DbException>(() => Database.Query("SELECT * FROM Items WHERE Name LIKE '%O'Brien%'"));

            Assert.Equal("System.Data.SQLite.SQLiteException", error.GetType().FullName);
            Assert.Contains("near \"Brien\": syntax error", error.Message);
        }

        private static string[] ColumnNames(DataTable table)
        {
            string[] names = new string[table.Columns.Count];
            for (int i = 0; i < names.Length; i++) names[i] = table.Columns[i].ColumnName;
            return names;
        }

        private static Type[] ColumnTypes(DataTable table)
        {
            Type[] types = new Type[table.Columns.Count];
            for (int i = 0; i < types.Length; i++) types[i] = table.Columns[i].DataType;
            return types;
        }

        private static string[] Column(DataTable table, string name)
        {
            string[] values = new string[table.Rows.Count];
            for (int i = 0; i < values.Length; i++) values[i] = Convert.ToString(table.Rows[i][name]);
            return values;
        }
    }
}
