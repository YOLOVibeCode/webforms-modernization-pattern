using System;
using System.IO;
using Acme.Data;
using Acme.Testing;

namespace Acme.OrderDesk.Adapters.Tests
{
    /// <summary>
    /// Gives each test its own database file, created and seeded by the site's own scripts the way
    /// the site creates it on first start, its own log folder, and the site's culture.
    /// </summary>
    public abstract class SeededDatabase : IDisposable
    {
        private readonly object _dataDirectoryBefore = AppDomain.CurrentDomain.GetData("DataDirectory");

        internal readonly TempFolder Folder = new TempFolder();
        internal readonly AppSettingScope Settings = new AppSettingScope();
        internal readonly CultureScope Culture = new CultureScope("en-US");

#if !NETFRAMEWORK
        // .NET Framework finds the provider through the <system.data> section of the config file
        // (App.config here, Web.config in the site). .NET 10 has no such list: the host registers
        // each provider in code, once, before the first connection is opened.
        static SeededDatabase()
        {
            System.Data.Common.DbProviderFactories.RegisterFactory("System.Data.SQLite", System.Data.SQLite.SQLiteFactory.Instance);
        }
#endif

        protected SeededDatabase()
        {
            AppDomain.CurrentDomain.SetData("DataDirectory", Folder.Path);
            Settings.Set("Log.Directory", Folder.File("logs"));
            string appData = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data");
            DbInstaller.EnsureCreated(Path.Combine(appData, "schema.sql"), Path.Combine(appData, "seed.sql"));
        }

        public virtual void Dispose()
        {
            AppDomain.CurrentDomain.SetData("DataDirectory", _dataDirectoryBefore);
            Culture.Dispose();
            Settings.Dispose();
            Folder.Dispose();
        }
    }
}
