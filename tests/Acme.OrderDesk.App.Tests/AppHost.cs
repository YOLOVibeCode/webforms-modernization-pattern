using System.Data.SQLite;
using System.Runtime.InteropServices;
using Acme.OrderDesk.App.Hosting;

[assembly: AssemblyFixture(typeof(Acme.OrderDesk.App.Tests.AppHost))]
// One host, one database, settings for the whole process: the tests take turns.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace Acme.OrderDesk.App.Tests;

/// <summary>
/// The app's host, set up once for the run as Program.cs sets it up, in a folder of its own. The
/// database is made from the scripts once; before each case it goes back to that state.
/// </summary>
public sealed class AppHost : IAsyncLifetime
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "orderdesk-app-" + Guid.NewGuid().ToString("N"));

    public string DatabaseFile => Path.Combine(Root, "App_Data", "orderdesk.db");

    public string MailFolder => Path.Combine(Root, "App_Data", "mail");

    public string LogFolder => Path.Combine(Root, "App_Data", "logs");

    private string PristineFile => Path.Combine(Root, "pristine.db");

    /// <summary>Why the database cannot open on this machine, or null when it can.</summary>
    public string? Unavailable { get; private set; }

    public ValueTask InitializeAsync()
    {
        Unavailable = WhyTheDatabaseCannotOpen();
        if (Unavailable != null)
        {
            // On a developer's ARM Mac the database tests report themselves skipped. In CI they must run.
            if (Environment.GetEnvironmentVariable("CI") == "true")
                throw new InvalidOperationException(Unavailable);
            OrderDeskHost.UseCulture();
            OrderDeskHost.UseFolders(Root);
            return ValueTask.CompletedTask;
        }

        OrderDeskHost.Configure(Root);
        OrderDeskHost.Start(Path.Combine(Paths.Root, "database"));
        File.Copy(DatabaseFile, PristineFile);
        return ValueTask.CompletedTask;
    }

    /// <summary>Puts the database back as it was made and empties the mail folder.</summary>
    public void Reset()
    {
        File.Copy(PristineFile, DatabaseFile, overwrite: true);
        if (Directory.Exists(MailFolder))
            foreach (string mail in Directory.GetFiles(MailFolder))
                File.Delete(mail);
    }

    public void SkipUnlessAvailable()
    {
        if (Unavailable != null) Assert.Skip(Unavailable);
    }

    public ValueTask DisposeAsync()
    {
        SQLiteConnection.ClearAllPools();
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return ValueTask.CompletedTask;
    }

    private static string? WhyTheDatabaseCannotOpen()
    {
        try
        {
            using var connection = new SQLiteConnection("Data Source=:memory:");
            connection.Open();
            return null;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or TypeInitializationException)
        {
            return "System.Data.SQLite 1.0.119 has no native library for " + RuntimeInformation.RuntimeIdentifier
                + " (" + e.GetType().Name + "). The tests that need the database run in CI.";
        }
    }
}
