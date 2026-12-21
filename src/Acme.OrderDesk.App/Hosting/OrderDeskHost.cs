using System.Data.Common;
using System.Data.SQLite;
using System.Globalization;
using Acme.Common;
using Acme.Data;

namespace Acme.OrderDesk.App.Hosting;

/// <summary>
/// What a .NET 10 host owes the shared libraries: what .NET Framework, System.Web and Web.config
/// gave them on the Web Forms site (findings.md, Phase 1, section 5). Process-wide, set once.
/// </summary>
public static class OrderDeskHost
{
    /// <param name="root">The folder "~" stands for: the one that holds App_Data.</param>
    public static void Configure(string root)
    {
        UseCulture();
        UseFolders(root);
        UseProvider();
        // 4. The settings are App.config, which the build writes next to the program as <program>.dll.config.
        // 5. Doubles are written through LegacyFormat (Text/SiteText.cs).
        // 6. Nothing calls ObjectCopier.DeepClone, so no ObjectCloner.
    }

    /// <summary>1. The culture of Web.config's &lt;globalization&gt;, written as .NET Framework wrote it.</summary>
    public static void UseCulture()
    {
        CultureInfo culture = LegacyCulture.EnUS;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    /// <summary>
    /// 2. Who a log line is written for and the folder "~" stands for; and |DataDirectory| in the
    /// connection string, which ASP.NET pointed at App_Data.
    /// </summary>
    public static void UseFolders(string root)
    {
        HostServices.CurrentUser = new RoleOfTheConnection();
        HostServices.ApplicationRoot = new FolderRoot(root);
        string appData = Path.Combine(root, "App_Data");
        Directory.CreateDirectory(appData);
        AppDomain.CurrentDomain.SetData("DataDirectory", appData);
    }

    /// <summary>3. The provider Web.config registered in &lt;system.data&gt;. It loads SQLite's native library.</summary>
    public static void UseProvider()
    {
        DbProviderFactories.RegisterFactory("System.Data.SQLite", SQLiteFactory.Instance);
    }

    /// <summary>
    /// What Global.asax did at Application_Start: makes the database from the scripts when it
    /// has no tables, and writes that the application started.
    /// </summary>
    public static void Start(string scripts)
    {
        bool created = DbInstaller.EnsureCreated(Path.Combine(scripts, "schema.sql"), Path.Combine(scripts, "seed.sql"));
        Log.Info("OrderDesk started" + (created ? " (database created)" : ""));
    }

    private sealed class FolderRoot(string path) : IApplicationRoot
    {
        public string Path { get; } = path;
    }
}
