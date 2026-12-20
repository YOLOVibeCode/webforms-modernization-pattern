using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Acme.OrderDesk.Web.HttpTests;

/// <summary>Reading, comparing and writing the golden files in tests/golden.</summary>
internal static class Golden
{
    private static readonly JsonSerializerOptions StringOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The files of cases: every .json file in tests/golden except the catalog.</summary>
    public static IEnumerable<string> CaseFiles =>
        Directory.GetFiles(Paths.Golden, "*.json")
            .Select(f => Path.GetFileNameWithoutExtension(f)!)
            .Where(n => n != "catalog")
            .Order(StringComparer.Ordinal);

    public static JsonObject Load(string name) =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(Paths.Golden, name + ".json")))!.AsObject();

    /// <summary>True when the two records match. The "clock" of a step is not compared: it depends on when the case ran.</summary>
    public static bool Same(JsonNode expected, JsonNode actual) =>
        JsonNode.DeepEquals(WithoutClock(expected), WithoutClock(actual));

    /// <summary>Where the two records differ, for the test's failure message.</summary>
    public static string Differences(JsonNode expected, JsonNode actual)
    {
        var found = new List<string>();
        Compare(WithoutClock(expected), WithoutClock(actual), "", found);
        var text = new StringBuilder("The site did not show or store what the golden case recorded:");
        foreach (string difference in found.Take(25)) text.Append('\n').Append(difference);
        if (found.Count > 25) text.Append("\n... and ").Append(found.Count - 25).Append(" more.");
        text.Append("\nWhat the site did is in the run's actual/ folder.");
        return text.ToString();
    }

    /// <summary>
    /// Writes JSON with ASCII only, as every text file in the repository is: other characters are
    /// written as \u escapes. A list of plain values stays on one line.
    /// </summary>
    public static string Write(JsonNode? node)
    {
        var text = new StringBuilder();
        Write(node, text, 0);
        text.Append('\n');
        return text.ToString();
    }

    private static JsonNode? WithoutClock(JsonNode? node)
    {
        if (node == null) return null;
        JsonNode copy = node.DeepClone();
        if (copy is JsonArray steps)
            foreach (JsonNode? step in steps)
                if (step is JsonObject record) record.Remove("clock");
        return copy;
    }

    private static void Compare(JsonNode? expected, JsonNode? actual, string path, List<string> found)
    {
        if (expected is JsonObject e && actual is JsonObject a)
        {
            foreach (string key in e.Select(p => p.Key).Union(a.Select(p => p.Key)))
                Compare(e[key], a[key], path == "" ? key : path + "." + key, found);
            return;
        }
        if (expected is JsonArray ea && actual is JsonArray aa)
        {
            for (int i = 0; i < Math.Max(ea.Count, aa.Count); i++)
                Compare(i < ea.Count ? ea[i] : null, i < aa.Count ? aa[i] : null, path + "[" + i + "]", found);
            return;
        }
        if (!JsonNode.DeepEquals(expected, actual))
            found.Add($"  {path}: expected {Show(expected)}, the site gave {Show(actual)}");
    }

    private static string Show(JsonNode? node) => node == null ? "(nothing)" : Ascii(node.ToJsonString(StringOptions));

    private static void Write(JsonNode? node, StringBuilder text, int depth)
    {
        string indent = new(' ', depth * 2);
        string inner = new(' ', (depth + 1) * 2);
        switch (node)
        {
            case null:
                text.Append("null");
                break;
            case JsonObject obj when obj.Count == 0:
                text.Append("{}");
                break;
            case JsonObject obj:
                text.Append("{\n");
                int i = 0;
                foreach (var (key, value) in obj)
                {
                    text.Append(inner).Append(Ascii(JsonSerializer.Serialize(key, StringOptions))).Append(": ");
                    Write(value, text, depth + 1);
                    text.Append(++i < obj.Count ? ",\n" : "\n");
                }
                text.Append(indent).Append('}');
                break;
            case JsonArray array when array.Count == 0:
                text.Append("[]");
                break;
            case JsonArray array when array.All(item => item is null or JsonValue):
                text.Append('[');
                for (int j = 0; j < array.Count; j++)
                {
                    if (j > 0) text.Append(", ");
                    Write(array[j], text, depth + 1);
                }
                text.Append(']');
                break;
            case JsonArray array:
                text.Append("[\n");
                for (int j = 0; j < array.Count; j++)
                {
                    text.Append(inner);
                    Write(array[j], text, depth + 1);
                    text.Append(j + 1 < array.Count ? ",\n" : "\n");
                }
                text.Append(indent).Append(']');
                break;
            default:
                text.Append(Ascii(node.ToJsonString(StringOptions)));
                break;
        }
    }

    private static string Ascii(string json)
    {
        var text = new StringBuilder(json.Length);
        foreach (char c in json)
        {
            if (c < 127) text.Append(c);
            else text.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
        }
        return text.ToString();
    }
}
