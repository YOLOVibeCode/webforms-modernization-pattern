using System.Diagnostics;

namespace Acme.OrderDesk.Web.HttpTests;

/// <summary>
/// The untouched legacy site, started once for the whole run under IIS Express, from a fresh
/// database. Before each case the database goes back to the state the site seeded it in.
/// </summary>
public sealed class Site : IAsyncLifetime
{
    public const int Port = 5081;

    private Process? iis;
    private StreamWriter? iisLog;

    public Uri BaseAddress { get; } = new($"http://localhost:{Port}/");

    public string WebFolder { get; } = Path.Combine(Paths.Root, "src", "Acme.OrderDesk.Web");

    public string DatabaseFile => Path.Combine(WebFolder, "App_Data", "orderdesk.db");

    public string MailFolder => Path.Combine(WebFolder, "App_Data", "mail");

    public string LogFolder => Path.Combine(WebFolder, "App_Data", "logs");

    /// <summary>The database as the site created and seeded it, before any case touched it.</summary>
    public string PristineFile { get; } =
        Path.Combine(Path.GetTempPath(), "orderdesk-pristine-" + Guid.NewGuid().ToString("N") + ".db");

    /// <summary>Why the site cannot run on this machine, or null when it runs.</summary>
    public string? Unavailable { get; private set; }

    private static string IisExpress =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "IIS Express", "iisexpress.exe");

    public async ValueTask InitializeAsync()
    {
        Unavailable = WhyItCannotRun();
        if (Unavailable != null)
        {
            // On a developer's Mac the suite reports itself skipped. In CI it must run.
            if (Environment.GetEnvironmentVariable("CI") == "true")
                throw new InvalidOperationException(Unavailable);
            return;
        }

        // Start from nothing, the way a fresh install starts: the site creates and seeds the database.
        if (File.Exists(DatabaseFile)) File.Delete(DatabaseFile);
        foreach (string folder in new[] { MailFolder, LogFolder })
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);

        string artifacts = Path.Combine(Paths.Root, "artifacts");
        Directory.CreateDirectory(artifacts);
        iisLog = new StreamWriter(Path.Combine(artifacts, "iisexpress-http.log")) { AutoFlush = true };
        var start = new ProcessStartInfo(IisExpress, $"/path:\"{WebFolder}\" /port:{Port} /clr:v4.0 /systray:false")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        iis = Process.Start(start) ?? throw new InvalidOperationException("IIS Express did not start.");
        iis.OutputDataReceived += (_, e) => WriteIisLog(e.Data);
        iis.ErrorDataReceived += (_, e) => WriteIisLog(e.Data);
        iis.BeginOutputReadLine();
        iis.BeginErrorReadLine();

        using var http = new HttpClient { BaseAddress = BaseAddress, Timeout = TimeSpan.FromSeconds(90) };
        DateTime giveUp = DateTime.UtcNow.AddMinutes(4);
        while (true)
        {
            if (iis.HasExited)
                throw new InvalidOperationException("IIS Express exited with code " + iis.ExitCode + ". See artifacts/iisexpress-http.log.");
            try
            {
                using HttpResponseMessage response = await http.GetAsync("Default.aspx");
                if (response.IsSuccessStatusCode) break;
            }
            catch (HttpRequestException)
            {
            }
            catch (TaskCanceledException)
            {
            }
            if (DateTime.UtcNow > giveUp)
                throw new TimeoutException("The site never answered on " + BaseAddress);
            await Task.Delay(1000);
        }

        // The first request made the site create and seed its database. Every case starts from a copy.
        File.Copy(DatabaseFile, PristineFile, overwrite: true);
    }

    /// <summary>Puts the database back as the site seeded it and empties the mail folder.</summary>
    public void Reset()
    {
        File.Copy(PristineFile, DatabaseFile, overwrite: true);
        if (Directory.Exists(MailFolder))
            foreach (string mail in Directory.GetFiles(MailFolder))
                File.Delete(mail);
    }

    public void SkipUnlessRunning()
    {
        if (Unavailable != null) Assert.Skip(Unavailable);
    }

    public ValueTask DisposeAsync()
    {
        Recorder.WriteFiles();
        if (iis != null)
        {
            if (!iis.HasExited)
            {
                iis.Kill(entireProcessTree: true);
                iis.WaitForExit(10000);
            }
            iis.Dispose();
        }
        lock (this) iisLog?.Dispose();
        if (File.Exists(PristineFile)) File.Delete(PristineFile);
        return ValueTask.CompletedTask;
    }

    private void WriteIisLog(string? line)
    {
        if (line == null) return;
        lock (this) iisLog?.WriteLine(line);
    }

    private string? WhyItCannotRun()
    {
        if (!OperatingSystem.IsWindows())
            return "The legacy site runs only on Windows, under IIS Express. These cases run in CI.";
        if (!File.Exists(IisExpress))
            return "IIS Express is not installed: " + IisExpress;
        if (!File.Exists(Path.Combine(WebFolder, "bin", "Acme.OrderDesk.Web.dll")))
            return "Build the solution first: msbuild Acme.OrderDesk.sln -restore";
        return null;
    }
}
