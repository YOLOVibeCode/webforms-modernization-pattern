using System;
using System.IO;
using Acme.Common;

namespace Acme.Data
{
    /// <summary>Creates an application's SQLite database from its schema and seed scripts on first run.</summary>
    public static class DbInstaller
    {
        /// <summary>Runs the scripts when the database has no tables yet. Returns true when it created them.</summary>
        public static bool EnsureCreated(string schemaScriptPath, string seedScriptPath)
        {
            long tables = Convert.ToInt64(Database.Scalar(
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'"));
            if (tables > 0)
                return false;

            Database.Execute(File.ReadAllText(schemaScriptPath));
            if (!string.IsNullOrEmpty(seedScriptPath) && File.Exists(seedScriptPath))
                Database.Execute(File.ReadAllText(seedScriptPath));

            Log.Info("Database created from " + Path.GetFileName(schemaScriptPath));
            return true;
        }
    }
}
