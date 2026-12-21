using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Components;

namespace Acme.OrderDesk.App.Tests;

/// <summary>
/// Plays the steps of one golden case against the app, as the HTTP suite's CaseRunner plays them
/// against the Web Forms site, and records the same things after each step: what the page showed
/// (or the file it sent), the rows the step stored, the mail it wrote and the lines it logged.
/// </summary>
/// <remarks>
/// What has no counterpart is filled in as the Web Forms site gave it: the status is 200, which
/// every recorded step had, and a file's disposition is "attachment; filename=" and its name.
/// A step on a page the app does not have yet is not played: see <see cref="PagesMissing"/>.
/// </remarks>
internal sealed class AppCaseRunner(AppHost host) : IDisposable
{
    private static readonly HashSet<string> Routes = typeof(Program).Assembly.GetTypes()
        .SelectMany(type => type.GetCustomAttributes<RouteAttribute>())
        .Select(route => route.Template)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, AppBrowser> browsers = new(StringComparer.Ordinal);
    private readonly Normalizer normalizer = new();
    private long? lastOrder;

    /// <summary>The pages a case's steps go to that the app has no route for.</summary>
    public static IReadOnlyList<string> PagesMissing(JsonArray steps) =>
        steps.Select(step => PageOf(step!.AsObject()))
            .Where(page => page != null && !Routes.Contains(page))
            .Select(page => page!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public JsonArray Run(JsonArray steps)
    {
        var records = new JsonArray();
        Snapshot before = Snapshot.Read(host.DatabaseFile);
        foreach (JsonNode? node in steps)
        {
            JsonObject step = node!.AsObject();
            AppBrowser browser = BrowserFor((string?)step["browser"] ?? "A");
            HashSet<string> mailBefore = MailFiles();
            Dictionary<string, long> logBefore = LogLengths();
            int filesBefore = browser.Downloads.Files.Count;

            Take(browser, step);

            Snapshot after = Snapshot.Read(host.DatabaseFile);
            JsonArray changes = Snapshot.Changes(before, after);
            before = after;
            foreach (JsonNode? change in changes)
            {
                if ((string?)change!["table"] == "Orders" && change["added"] is JsonObject order)
                {
                    normalizer.AddNewOrder((string)order["OrderNumber"]!);
                    lastOrder = (long)change["id"]!;
                }
            }

            var record = new JsonObject
            {
                ["status"] = 200,
                ["path"] = browser.Url.PathAndQuery,
            };
            if (browser.Downloads.Files.Count > filesBefore)
            {
                record["file"] = File(browser.Downloads.Files[^1]);
            }
            else
            {
                bool isGet = (string)step["do"]! is "open" or "view order";
                foreach (var (key, value) in browser.Describe(withOptions: isGet))
                    record[key] = value!.DeepClone();
            }
            if (changes.Count > 0) record["changes"] = changes;
            JsonArray mail = NewMail(mailBefore);
            if (mail.Count > 0) record["mail"] = mail;
            JsonArray log = NewLog(logBefore);
            if (log.Count > 0) record["log"] = log;
            normalizer.Apply(record);
            records.Add(record);
        }
        return records;
    }

    public void Dispose()
    {
        foreach (AppBrowser browser in browsers.Values) browser.Dispose();
    }

    private static string? PageOf(JsonObject step) => (string)step["do"]! switch
    {
        "open" => "/" + (string)step["path"]!,
        "view order" or "approve" or "ship" or "cancel" => "/OrderDetail.aspx",
        "choose customer" or "add line" or "remove line" or "calculate" or "submit" => "/OrderEntry.aspx",
        "find orders" or "export orders" => "/Orders.aspx",
        _ => null,
    };

    private void Take(AppBrowser browser, JsonObject step)
    {
        string action = (string)step["do"]!;
        switch (action)
        {
            case "open":
                browser.Open((string)step["path"]!);
                break;
            case "choose customer":
                browser.Change("ddlCustomer", (string?)step["customer"] ?? "");
                break;
            case "add line":
                browser.Change("ddlProduct", (string?)step["product"] ?? "");
                browser.Change("txtQuantity", (string?)step["quantity"] ?? "");
                browser.Click("btnAdd");
                break;
            case "remove line":
                browser.ClickInRow("gvCart", (int)step["line"]!);
                break;
            case "calculate" or "submit":
                if (step["shipState"] is JsonNode state) browser.Change("ddlShipState", (string)state!);
                if (step["rush"] is JsonNode rush) browser.Check("chkRush", (bool)rush!);
                if (step["promo"] is JsonNode promo) browser.Change("txtPromo", (string)promo!);
                if (step["notes"] is JsonNode notes) browser.Change("txtNotes", (string)notes!);
                browser.Click(action == "calculate" ? "btnCalculate" : "btnSubmit");
                break;
            case "view order":
                browser.Open("OrderDetail.aspx" + OrderQuery(step));
                break;
            case "approve":
                browser.Click("btnApprove");
                break;
            case "ship":
                browser.Click("btnShip");
                break;
            case "cancel":
                browser.Click("btnCancel");
                break;
            case "switch role":
                browser.Change("ddlRole", (string)step["role"]!);
                break;
            case "find orders" or "export orders":
                if (step["status"] is JsonNode status) browser.Change("ddlStatus", (string)status!);
                if (step["search"] is JsonNode search) browser.Change("txtSearch", (string)search!);
                browser.Click(action == "find orders" ? "btnFilter" : "btnExport");
                break;
            default:
                throw new InvalidOperationException("A golden case has a step nobody knows: " + action);
        }
    }

    private string OrderQuery(JsonObject step)
    {
        JsonNode? order = step["order"];
        if (order == null) return "";
        if (order.GetValueKind() == System.Text.Json.JsonValueKind.Number) return "?id=" + (long)order;
        string text = (string)order!;
        if (text == "last") return "?id=" + (lastOrder ?? throw new InvalidOperationException("The case has not created an order yet."));
        return "?id=" + Uri.EscapeDataString(text);
    }

    private AppBrowser BrowserFor(string name)
    {
        if (!browsers.TryGetValue(name, out AppBrowser? browser))
            browsers[name] = browser = new AppBrowser();
        return browser;
    }

    private static JsonObject File((string FileName, string ContentType, byte[] Content) file)
    {
        // The export is in the ANSI code page of Acme's Windows machines, 1252, as the Web Forms site wrote it.
        string text = Encoding.GetEncoding(1252).GetString(file.Content);
        return new JsonObject
        {
            ["contentType"] = file.ContentType,
            ["disposition"] = "attachment; filename=" + file.FileName,
            ["bytes"] = file.Content.Length,
            ["lines"] = new JsonArray(text.Split("\r\n").Select(line => (JsonNode)line).ToArray()),
        };
    }

    private HashSet<string> MailFiles() =>
        Directory.Exists(host.MailFolder)
            ? Directory.GetFiles(host.MailFolder, "*.eml").ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    // .NET 10 does not double a dot that starts a line, so the file is read as written.
    private JsonArray NewMail(HashSet<string> before) =>
        new(MailFiles()
            .Where(f => !before.Contains(f))
            .OrderBy(f => new FileInfo(f).LastWriteTimeUtc)
            .ThenBy(f => f, StringComparer.Ordinal)
            .Select(f => (JsonNode)Mail.Read(f, dotsDoubled: false))
            .ToArray());

    private Dictionary<string, long> LogLengths() =>
        Directory.Exists(host.LogFolder)
            ? Directory.GetFiles(host.LogFolder, "*.log").ToDictionary(f => f, f => new FileInfo(f).Length, StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

    private JsonArray NewLog(Dictionary<string, long> before)
    {
        var lines = new JsonArray();
        if (!Directory.Exists(host.LogFolder)) return lines;
        foreach (string file in Directory.GetFiles(host.LogFolder, "*.log").Order(StringComparer.Ordinal))
        {
            long start = before.GetValueOrDefault(file);
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (stream.Length <= start) continue;
            stream.Position = start;
            using var reader = new StreamReader(stream, Encoding.UTF8);
            foreach (string line in reader.ReadToEnd().Split("\r\n"))
            {
                // As the HTTP suite: an error's stack trace names methods and lines, which move.
                if (line.Length == 0 || line.StartsWith("   at ", StringComparison.Ordinal) || line.StartsWith("--- End of ", StringComparison.Ordinal))
                    continue;
                lines.Add(line);
            }
        }
        return lines;
    }
}
