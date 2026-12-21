using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Acme.OrderDesk.Testing;

/// <summary>
/// A page as the site rendered it: the form a browser would post back, and what it shows.
/// Web Forms renders predictable markup, so a few patterns read it. They read the markup of the
/// new front end too (Phase 4), which writes the same elements under the same ids in Blazor's
/// own forms: an attribute with an empty value bare, the text of a text area in its value, a
/// line break as &lt;br&gt;, and no "MainContent_" before an id.
/// </summary>
internal sealed class HtmlPage
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant;
    private const string ContentPrefix = "MainContent_";

    private static readonly Regex AttributePattern = new(@"([\w:-]+)\s*=\s*""([^""]*)""", Options);
    private static readonly Regex InputPattern = new(@"<input\b([^>]*)>", Options);
    private static readonly Regex SelectPattern = new(@"<select\b([^>]*)>(.*?)</select>", Options);
    private static readonly Regex OptionPattern = new(@"<option\b([^>]*)>(.*?)</option>", Options);
    private static readonly Regex TextAreaPattern = new(@"<textarea\b([^>]*)>(.*?)</textarea>", Options);
    private static readonly Regex SpanPattern = new(@"<span\b([^>]*)>(.*?)</span>", Options);
    private static readonly Regex AnchorPattern = new(@"<a\b([^>]*)>(.*?)</a>", Options);
    private static readonly Regex TablePattern = new(@"<table\b([^>]*)>(.*?)</table>", Options);
    private static readonly Regex RowPattern = new(@"<tr\b([^>]*)>(.*?)</tr>", Options);
    private static readonly Regex CellPattern = new(@"<t[dh]\b[^>]*>(.*?)</t[dh]>", Options);
    private static readonly Regex FormPattern = new(@"<form\b([^>]*)>", Options);
    private static readonly Regex TitlePattern = new(@"<title>(.*?)</title>", Options);
    private static readonly Regex TagPattern = new(@"<[^>]+>", Options);
    private static readonly Regex QuotedPattern = new(@"""[^""]*""", Options);
    private static readonly Regex BarePattern = new(@"(?<=^|\s)([\w:-]+)(?=\s|/|$)", Options);
    private static readonly Regex LineBreakPattern = new(@"<br>", Options);

    private readonly List<Control> controls = new();

    public HtmlPage(Uri url, string html)
    {
        Url = url;
        Html = html;

        Match form = FormPattern.Match(html);
        FormAction = form.Success && Attributes(form.Groups[1].Value).TryGetValue("action", out string? action)
            ? action
            : url.PathAndQuery;

        foreach (Match input in InputPattern.Matches(html))
        {
            Dictionary<string, string> a = Attributes(input.Groups[1].Value);
            if (!a.TryGetValue("name", out string? name)) continue;
            string type = a.TryGetValue("type", out string? t) ? t.ToLowerInvariant() : "text";
            controls.Add(new Control("input", a.GetValueOrDefault("id"), name, type, a.GetValueOrDefault("value") ?? "", a.ContainsKey("checked"), null));
        }

        foreach (Match select in SelectPattern.Matches(html))
        {
            Dictionary<string, string> a = Attributes(select.Groups[1].Value);
            if (!a.TryGetValue("name", out string? name)) continue;
            var options = new List<(string Value, string Text, bool Selected)>();
            foreach (Match option in OptionPattern.Matches(select.Groups[2].Value))
            {
                Dictionary<string, string> o = Attributes(option.Groups[1].Value);
                string text = WebUtility.HtmlDecode(option.Groups[2].Value);
                options.Add((o.GetValueOrDefault("value") ?? text, text, o.ContainsKey("selected")));
            }
            string chosen = options.Where(o => o.Selected).Select(o => o.Value).FirstOrDefault()
                ?? options.Select(o => o.Value).FirstOrDefault()
                ?? "";
            controls.Add(new Control("select", a.GetValueOrDefault("id"), name, "select", chosen, false, options));
        }

        foreach (Match area in TextAreaPattern.Matches(html))
        {
            Dictionary<string, string> a = Attributes(area.Groups[1].Value);
            if (!a.TryGetValue("name", out string? name)) continue;
            // A browser drops one line break straight after <textarea>; Web Forms always writes one.
            // Blazor writes no text inside, and the text in the value attribute.
            string text = area.Groups[2].Value;
            if (text.StartsWith("\r\n", StringComparison.Ordinal)) text = text[2..];
            else if (text.StartsWith("\n", StringComparison.Ordinal)) text = text[1..];
            string value = a.TryGetValue("value", out string? attribute) ? attribute : WebUtility.HtmlDecode(text);
            controls.Add(new Control("textarea", a.GetValueOrDefault("id"), name, "textarea", value, false, null));
        }

        foreach (Control control in controls)
        {
            switch (control.Type)
            {
                case "submit" or "button" or "image" or "reset":
                    break;
                case "checkbox" or "radio":
                    if (control.Checked) Fields[control.Name] = control.Value == "" ? "on" : control.Value;
                    break;
                default:
                    Fields[control.Name] = control.Value;
                    break;
            }
        }
    }

    public Uri Url { get; }

    public string Html { get; }

    public string FormAction { get; }

    /// <summary>Every field a browser would post back, with its current value.</summary>
    public Dictionary<string, string> Fields { get; } = new(StringComparer.Ordinal);

    /// <summary>The name a control posts under, from its id: "ddlCustomer" gives "ctl00$MainContent$ddlCustomer".</summary>
    public string NameOf(string id)
    {
        Control? control = controls.FirstOrDefault(c => c.Id == ContentPrefix + id)
            ?? controls.FirstOrDefault(c => c.Id == id)
            ?? controls.FirstOrDefault(c => c.Id != null && c.Id.EndsWith("_" + id, StringComparison.Ordinal));
        if (control != null) return control.Name;

        // A grid has no field of its own; its links post back under its name.
        Match link = Regex.Match(Html, @"__doPostBack\((?:&#39;|')([^&']*\$" + Regex.Escape(id) + @")(?:&#39;|')", Options);
        if (link.Success) return link.Groups[1].Value;
        throw new InvalidOperationException($"The page {Url.PathAndQuery} has no control '{id}'.");
    }

    /// <summary>The value a browser posts for a submit button: its caption.</summary>
    public string ButtonValue(string name) =>
        controls.FirstOrDefault(c => c.Name == name && c.Type == "submit")?.Value
        ?? throw new InvalidOperationException($"The page {Url.PathAndQuery} has no button '{name}'.");

    /// <summary>What the page shows: its labels, links, fields, drop-downs and grids, keyed by control id.</summary>
    public JsonObject Describe(bool withOptions)
    {
        var shown = new JsonObject();

        var labels = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (Match span in SpanPattern.Matches(Html))
        {
            if (!Attributes(span.Groups[1].Value).TryGetValue("id", out string? id)) continue;
            if (id.Contains("_gv", StringComparison.Ordinal)) continue;     // inside a grid: read with the grid
            labels[Key(id)] = WebUtility.HtmlDecode(LineBreakPattern.Replace(span.Groups[2].Value, "<br />"));
        }
        if (labels.Count > 0) shown["labels"] = Object(labels);

        var links = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (Match anchor in AnchorPattern.Matches(Html))
        {
            Dictionary<string, string> a = Attributes(anchor.Groups[1].Value);
            if (a.TryGetValue("id", out string? id) && a.TryGetValue("href", out string? href))
                links[Key(id)] = href;
        }
        if (links.Count > 0) shown["links"] = Object(links);

        var fields = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (Control control in controls)
        {
            if (control.Id == null) continue;
            if (control.Type is "text" or "textarea") fields[Key(control.Id)] = control.Value;
            else if (control.Type is "checkbox") fields[Key(control.Id)] = control.Checked ? "checked" : "";
        }
        if (fields.Count > 0) shown["fields"] = Object(fields);

        var selects = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var options = new JsonObject();
        foreach (Control control in controls.Where(c => c.Tag == "select" && c.Id != null).OrderBy(c => Key(c.Id!), StringComparer.Ordinal))
        {
            selects[Key(control.Id!)] = control.Value;
            if (withOptions)
                options[Key(control.Id!)] = new JsonArray(control.Options!.Select(o => (JsonNode)new JsonArray(o.Value, o.Text)).ToArray());
        }
        if (selects.Count > 0) shown["selects"] = Object(selects);
        if (options.Count > 0) shown["options"] = options;

        var grids = new JsonObject();
        foreach (Match table in TablePattern.Matches(Html))
        {
            if (!Attributes(table.Groups[1].Value).TryGetValue("id", out string? id) || !Key(id).StartsWith("gv", StringComparison.Ordinal))
                continue;
            var rows = new JsonArray();
            var classes = new List<string>();
            foreach (Match row in RowPattern.Matches(table.Groups[2].Value))
            {
                var cells = CellPattern.Matches(row.Groups[2].Value).Select(c => (JsonNode)Text(c.Groups[1].Value)).ToArray();
                rows.Add(new JsonArray(cells));
                classes.Add(Attributes(row.Groups[1].Value).GetValueOrDefault("class") ?? "");
            }
            var grid = new JsonObject { ["rows"] = rows };
            if (classes.Any(c => c != "")) grid["rowClasses"] = new JsonArray(classes.Select(c => (JsonNode)c).ToArray());
            grids[Key(id)] = grid;
        }
        if (grids.Count > 0) shown["grids"] = grids;

        if (labels.Count == 0)
        {
            Match title = TitlePattern.Match(Html);
            if (title.Success) shown["title"] = WebUtility.HtmlDecode(title.Groups[1].Value).Trim();
        }
        return shown;
    }

    private static string Key(string id) => id.StartsWith(ContentPrefix, StringComparison.Ordinal) ? id[ContentPrefix.Length..] : id;

    private static string Text(string html) => WebUtility.HtmlDecode(TagPattern.Replace(html, "")).Trim();

    private static JsonObject Object(SortedDictionary<string, string> values)
    {
        var json = new JsonObject();
        foreach (var (key, value) in values) json[key] = value;
        return json;
    }

    private static Dictionary<string, string> Attributes(string text)
    {
        var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match a in AttributePattern.Matches(text))
            attributes.TryAdd(a.Groups[1].Value, WebUtility.HtmlDecode(a.Groups[2].Value));
        // Attributes written without a value: checked or selected, and an empty value as Blazor writes it.
        foreach (Match bare in BarePattern.Matches(QuotedPattern.Replace(text, "\"\"")))
        {
            string name = bare.Groups[1].Value;
            bool flag = name.Equals("checked", StringComparison.OrdinalIgnoreCase) || name.Equals("selected", StringComparison.OrdinalIgnoreCase);
            attributes.TryAdd(name, flag ? name : "");
        }
        return attributes;
    }

    private sealed record Control(
        string Tag,
        string? Id,
        string Name,
        string Type,
        string Value,
        bool Checked,
        List<(string Value, string Text, bool Selected)>? Options);
}
