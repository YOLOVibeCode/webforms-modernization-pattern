using System.Text;
using System.Text.Json.Nodes;

namespace Acme.OrderDesk.Web.HttpTests;

/// <summary>
/// Plays the steps of one golden case against the site and records, after each step, what the
/// site showed (the page, or the file it sent) and what it stored: rows in the database, mail in
/// the pickup folder, lines in the log.
/// </summary>
/// <remarks>
/// The steps a case can take, each one request:
/// open {path}; choose customer {customer}; add line {product, quantity}; remove line {line};
/// calculate and submit {shipState, rush, promo, notes: each optional};
/// view order {order: an id, a text, "last" for the order the case created last, or absent};
/// approve; ship; cancel; switch role {role}; find orders and export orders {status, search}.
/// A step with "browser" runs in that browser, with its own session; the default is "A".
/// </remarks>
internal sealed class CaseRunner : IDisposable
{
    private readonly Site site;
    private readonly Dictionary<string, Browser> browsers = new(StringComparer.Ordinal);
    private readonly Normalizer normalizer = new();
    private long? lastOrder;

    public CaseRunner(Site site) => this.site = site;

    public async Task<JsonArray> Run(JsonArray steps)
    {
        var records = new JsonArray();
        Snapshot before = Snapshot.Read(site.DatabaseFile);
        foreach (JsonNode? node in steps)
        {
            JsonObject step = node!.AsObject();
            Browser browser = BrowserFor((string?)step["browser"] ?? "A");
            HashSet<string> mailBefore = MailFiles();
            Dictionary<string, long> logBefore = LogLengths();

            Reply reply = await Take(browser, step);

            Snapshot after = Snapshot.Read(site.DatabaseFile);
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
                ["status"] = reply.Status,
                ["path"] = reply.Url.PathAndQuery,
            };
            if (reply.IsHtml)
            {
                bool isGet = (string)step["do"]! is "open" or "view order";
                foreach (var (key, value) in browser.Page!.Describe(withOptions: isGet))
                    record[key] = value!.DeepClone();
            }
            else
            {
                record["file"] = File(reply);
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
        foreach (Browser browser in browsers.Values) browser.Dispose();
    }

    private Task<Reply> Take(Browser browser, JsonObject step)
    {
        string action = (string)step["do"]!;
        return action switch
        {
            "open" => browser.Open((string)step["path"]!),
            "choose customer" => browser.PostBack(Set(("ddlCustomer", (string?)step["customer"] ?? "")), eventTarget: "ddlCustomer"),
            "add line" => browser.PostBack(
                Set(("ddlProduct", (string?)step["product"] ?? ""), ("txtQuantity", (string?)step["quantity"] ?? "")),
                button: "btnAdd"),
            "remove line" => browser.PostBack(Set(), eventTarget: "gvCart", eventArgument: "RemoveLine$" + (int)step["line"]!),
            "calculate" => browser.PostBack(OrderFields(step), button: "btnCalculate"),
            "submit" => browser.PostBack(OrderFields(step), button: "btnSubmit"),
            "view order" => browser.Open("OrderDetail.aspx" + OrderQuery(step)),
            "approve" => browser.PostBack(Set(), button: "btnApprove"),
            "ship" => browser.PostBack(Set(), button: "btnShip"),
            "cancel" => browser.PostBack(Set(), button: "btnCancel"),
            "switch role" => browser.PostBack(Set(("ddlRole", (string)step["role"]!)), eventTarget: "ddlRole"),
            "find orders" => browser.PostBack(ListFields(step), button: "btnFilter"),
            "export orders" => browser.PostBack(ListFields(step), button: "btnExport"),
            _ => throw new InvalidOperationException("A golden case has a step nobody knows: " + action),
        };
    }

    private static Dictionary<string, string?> Set(params (string Control, string? Value)[] values) =>
        values.ToDictionary(v => v.Control, v => v.Value, StringComparer.Ordinal);

    private static Dictionary<string, string?> OrderFields(JsonObject step)
    {
        var fields = new Dictionary<string, string?>(StringComparer.Ordinal);
        if (step["shipState"] is JsonNode state) fields["ddlShipState"] = (string)state!;
        if (step["rush"] is JsonNode rush) fields["chkRush"] = (bool)rush! ? "on" : null;
        if (step["promo"] is JsonNode promo) fields["txtPromo"] = (string)promo!;
        if (step["notes"] is JsonNode notes) fields["txtNotes"] = (string)notes!;
        return fields;
    }

    private static Dictionary<string, string?> ListFields(JsonObject step)
    {
        var fields = new Dictionary<string, string?>(StringComparer.Ordinal);
        if (step["status"] is JsonNode status) fields["ddlStatus"] = (string)status!;
        if (step["search"] is JsonNode search) fields["txtSearch"] = (string)search!;
        return fields;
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

    private Browser BrowserFor(string name)
    {
        if (!browsers.TryGetValue(name, out Browser? browser))
            browsers[name] = browser = new Browser(site.BaseAddress);
        return browser;
    }

    private static JsonObject File(Reply reply)
    {
        // The export is written in the server's ANSI code page, 1252 on Windows set up for English.
        Encoding encoding = reply.ContentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
            ? Encoding.GetEncoding(1252)
            : Encoding.Latin1;
        string text = encoding.GetString(reply.Body);
        return new JsonObject
        {
            ["contentType"] = reply.ContentType,
            ["disposition"] = reply.Disposition,
            ["bytes"] = reply.Body.Length,
            ["lines"] = new JsonArray(text.Split("\r\n").Select(line => (JsonNode)line).ToArray()),
        };
    }

    private HashSet<string> MailFiles() =>
        Directory.Exists(site.MailFolder)
            ? Directory.GetFiles(site.MailFolder, "*.eml").ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    private JsonArray NewMail(HashSet<string> before) =>
        new(MailFiles()
            .Where(f => !before.Contains(f))
            .OrderBy(f => new FileInfo(f).LastWriteTimeUtc)
            .ThenBy(f => f, StringComparer.Ordinal)
            .Select(f => (JsonNode)Mail.Read(f, dotsDoubled: true))
            .ToArray());

    private Dictionary<string, long> LogLengths() =>
        Directory.Exists(site.LogFolder)
            ? Directory.GetFiles(site.LogFolder, "*.log").ToDictionary(f => f, f => new FileInfo(f).Length, StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

    private JsonArray NewLog(Dictionary<string, long> before)
    {
        var lines = new JsonArray();
        if (!Directory.Exists(site.LogFolder)) return lines;
        foreach (string file in Directory.GetFiles(site.LogFolder, "*.log").Order(StringComparer.Ordinal))
        {
            long start = before.GetValueOrDefault(file);
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (stream.Length <= start) continue;
            stream.Position = start;
            using var reader = new StreamReader(stream, Encoding.UTF8);
            foreach (string line in reader.ReadToEnd().Split("\r\n"))
            {
                // An error line carries the exception's text. Its stack trace names the methods and
                // source lines the code runs in, which Part C moves; the type and message stay.
                if (line.Length == 0 || line.StartsWith("   at ", StringComparison.Ordinal) || line.StartsWith("--- End of ", StringComparison.Ordinal))
                    continue;
                lines.Add(line);
            }
        }
        return lines;
    }
}
