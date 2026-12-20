using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Acme.OrderDesk.Web.HttpTests;

/// <summary>
/// Some of what the site shows depends on when the case runs: today's date, the time, the month
/// in an order number. Those parts are replaced by a placeholder, so a case recorded on one day
/// still matches on another. What was replaced is kept, as the site showed it, under "clock":
/// together with the server's time from the page footer, it is a captured example for the unit
/// tests of Part C, which pin the rules that depend on the clock.
/// </summary>
internal sealed class Normalizer
{
    private static readonly Regex OrderNumber = new(@"SO-\d{6}-(\d{4})", RegexOptions.CultureInvariant);
    private static readonly Regex Stamp = new(@"\b\d{1,2}/\d{1,2}/\d{4} \d{1,2}:\d{2} [AP]M\b", RegexOptions.CultureInvariant);
    private static readonly Regex StoredTime = new(@"\b\d{4}-\d{2}-\d{2}[ T]\d{2}:\d{2}:\d{2}(?:\.\d+)?", RegexOptions.CultureInvariant);
    private static readonly Regex LongDate = new(
        @"\b(?:Monday|Tuesday|Wednesday|Thursday|Friday|Saturday|Sunday), " +
        @"(?:January|February|March|April|May|June|July|August|September|October|November|December) \d{1,2}\b",
        RegexOptions.CultureInvariant);

    /// <summary>Values that depend on today as a whole: the dashboard's sales for this month and its trend.</summary>
    private static readonly HashSet<string> WholeValues = new(StringComparer.Ordinal)
    {
        "labels.lblMonthToDate",
        "labels.lblTrend",
    };

    private readonly List<string> newOrders = new();

    /// <summary>An order the case created. Its number becomes "{order 1}", "{order 2}" and so on.</summary>
    public void AddNewOrder(string number)
    {
        if (!newOrders.Contains(number)) newOrders.Add(number);
    }

    public string Text(string value)
    {
        string text = value;
        for (int i = 0; i < newOrders.Count; i++)
            text = text.Replace(newOrders[i], "{order " + (i + 1) + "}", StringComparison.Ordinal);
        text = OrderNumber.Replace(text, "SO-{yyyyMM}-$1");     // a seeded order: its month is the month it was seeded in
        text = Stamp.Replace(text, "{stamp}");
        text = LongDate.Replace(text, "{date}");
        text = text.Replace("{date} - LATE", "{date}", StringComparison.Ordinal);
        text = StoredTime.Replace(text, "{datetime}");
        return text;
    }

    /// <summary>Normalizes every text in a step's record and keeps the originals under "clock".</summary>
    public void Apply(JsonObject record)
    {
        var clock = new JsonObject();
        Walk(record, "", clock);
        if (clock.Count > 0) record["clock"] = clock;
    }

    private void Walk(JsonNode node, string path, JsonObject clock)
    {
        if (node is JsonObject obj)
        {
            foreach (string key in obj.Select(p => p.Key).ToList())
            {
                string childPath = path == "" ? key : path + "." + key;
                JsonNode? child = obj[key];
                if (child is JsonValue value && value.TryGetValue(out string? text))
                {
                    string normalized = WholeValues.Contains(childPath) ? "{depends on today}" : Text(text);
                    if (normalized != text)
                    {
                        clock[childPath] = text;
                        obj[key] = normalized;
                    }
                }
                else if (child != null)
                {
                    Walk(child, childPath, clock);
                }
            }
        }
        else if (node is JsonArray array)
        {
            for (int i = 0; i < array.Count; i++)
            {
                string childPath = path + "[" + i + "]";
                JsonNode? child = array[i];
                if (child is JsonValue value && value.TryGetValue(out string? text))
                {
                    string normalized = Text(text);
                    if (normalized != text)
                    {
                        clock[childPath] = text;
                        array[i] = normalized;
                    }
                }
                else if (child != null)
                {
                    Walk(child, childPath, clock);
                }
            }
        }
    }
}
