using System;
using Acme.Testing;

namespace Acme.Data.Tests
{
    /// <summary>Gives each test its own empty database folder and its own log folder.</summary>
    public abstract class DatabaseTestBase : IDisposable
    {
        private readonly object _dataDirectoryBefore = AppDomain.CurrentDomain.GetData("DataDirectory");

        internal readonly TempFolder Folder = new TempFolder();
        internal readonly AppSettingScope Settings = new AppSettingScope();
        internal readonly CultureScope Culture = new CultureScope("en-US");

#if !NETFRAMEWORK
        // .NET Framework finds a provider through the <system.data> section of the config file
        // (App.config here, Web.config in the site). .NET 10 has no such list: the host registers
        // each provider in code, once, before the first connection is opened.
        static DatabaseTestBase()
        {
            System.Data.Common.DbProviderFactories.RegisterFactory("System.Data.SQLite", System.Data.SQLite.SQLiteFactory.Instance);
        }

#endif
        protected DatabaseTestBase()
        {
            AppDomain.CurrentDomain.SetData("DataDirectory", Folder.Path);
            Settings.Set("Log.Directory", Folder.File("logs"));
        }

        public virtual void Dispose()
        {
            AppDomain.CurrentDomain.SetData("DataDirectory", _dataDirectoryBefore);
            Culture.Dispose();
            Settings.Dispose();
            Folder.Dispose();
        }

        protected static void CreateItems()
        {
            Database.Execute("CREATE TABLE Items (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, Price REAL, Stock INTEGER, Notes TEXT)");
            Database.Execute("INSERT INTO Items (Name, Price, Stock, Notes) VALUES ('Hammer', 12.5, 40, 'Leave at loading dock B.')");
            Database.Execute("INSERT INTO Items (Name, Price, Stock, Notes) VALUES ('Level', 34.99, 3, NULL)");
            Database.Execute("INSERT INTO Items (Name, Price, Stock, Notes) VALUES ('Washer', 0.1, 1000, '')");
        }
    }
}
