using System;
using System.IO;
using Xunit;

namespace Acme.Data.Tests
{
    public class DbInstallerTests : DatabaseTestBase
    {
        private const string Schema =
            "CREATE TABLE Customers (Id INTEGER PRIMARY KEY, Name TEXT NOT NULL);\r\n" +
            "CREATE TABLE Orders (Id INTEGER PRIMARY KEY, CustomerId INTEGER NOT NULL, Total REAL NOT NULL);\r\n";

        private const string Seed =
            "INSERT INTO Customers (Id, Name) VALUES (1, 'Baker & Sons Hardware');\r\n" +
            "INSERT INTO Customers (Id, Name) VALUES (2, 'Oakridge Fasteners');\r\n" +
            "INSERT INTO Orders (Id, CustomerId, Total) VALUES (1, 1, 278.33);\r\n";

        private string Script(string name, string sql)
        {
            string path = Folder.File(name);
            File.WriteAllText(path, sql);
            return path;
        }

        private string LogText()
        {
            string folder = Folder.File("logs");
            if (!Directory.Exists(folder)) return "";
            string[] files = Directory.GetFiles(folder);
            return files.Length == 0 ? "" : File.ReadAllText(files[0]);
        }

        [Fact]
        public void On_an_empty_database_it_runs_the_schema_then_the_seed_and_says_so()
        {
            bool created = DbInstaller.EnsureCreated(Script("schema.sql", Schema), Script("seed.sql", Seed));

            Assert.True(created);
            Assert.Equal(2L, Database.Scalar("SELECT COUNT(*) FROM Customers"));
            Assert.Equal(278.33, Database.Scalar("SELECT Total FROM Orders WHERE Id = 1"));
        }

        [Fact]
        public void The_second_time_it_does_nothing()
        {
            string schema = Script("schema.sql", Schema);
            string seed = Script("seed.sql", Seed);
            DbInstaller.EnsureCreated(schema, seed);

            bool created = DbInstaller.EnsureCreated(schema, seed);

            Assert.False(created);
            Assert.Equal(2L, Database.Scalar("SELECT COUNT(*) FROM Customers"));
        }

        [Fact]
        public void A_database_that_already_has_any_table_is_left_alone()
        {
            Database.Execute("CREATE TABLE SomethingElse (Id INTEGER)");

            bool created = DbInstaller.EnsureCreated(Script("schema.sql", Schema), Script("seed.sql", Seed));

            Assert.False(created);
            Assert.Equal(0L, Database.Scalar("SELECT COUNT(*) FROM sqlite_master WHERE name = 'Customers'"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("no-such-seed.sql")]
        public void Without_a_seed_script_it_runs_the_schema_alone(string seedScriptPath)
        {
            bool created = DbInstaller.EnsureCreated(Script("schema.sql", Schema), seedScriptPath);

            Assert.True(created);
            Assert.Equal(0L, Database.Scalar("SELECT COUNT(*) FROM Customers"));
        }

        [Fact]
        public void A_missing_schema_script_is_an_error()
        {
            Assert.Throws<FileNotFoundException>(() => DbInstaller.EnsureCreated(Folder.File("no-such-schema.sql"), null));
        }

        [Fact]
        public void It_notes_the_schema_file_name_in_the_log()
        {
            DbInstaller.EnsureCreated(Script("schema.sql", Schema), Script("seed.sql", Seed));

            Assert.EndsWith(": Database created from schema.sql\r\n", LogText());
        }

        [Fact]
        public void When_it_does_nothing_it_logs_nothing()
        {
            Database.Execute("CREATE TABLE SomethingElse (Id INTEGER)");

            DbInstaller.EnsureCreated(Script("schema.sql", Schema), null);

            Assert.Equal("", LogText());
        }
    }
}
