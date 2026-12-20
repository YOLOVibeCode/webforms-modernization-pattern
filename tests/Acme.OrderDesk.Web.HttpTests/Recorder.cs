using System.Text.Json.Nodes;

namespace Acme.OrderDesk.Web.HttpTests;

/// <summary>
/// Collects what the site did in each case. With GOLDEN_RECORD=1 the run writes complete golden
/// files to its actual/ folder, to be reviewed and copied into tests/golden. Without it, a file
/// is written there only when one of its cases did not match.
/// </summary>
internal static class Recorder
{
    private static readonly object Gate = new();
    private static readonly Dictionary<string, Dictionary<int, JsonArray>> Seen = new(StringComparer.Ordinal);
    private static readonly HashSet<string> Mismatched = new(StringComparer.Ordinal);
    private static JsonObject? catalog;
    private static bool catalogMismatched;

    public static bool Recording { get; } = Environment.GetEnvironmentVariable("GOLDEN_RECORD") == "1";

    public static void Keep(string file, int index, JsonArray actual, bool matched)
    {
        lock (Gate)
        {
            if (!Seen.TryGetValue(file, out Dictionary<int, JsonArray>? cases)) Seen[file] = cases = new();
            cases[index] = actual;
            if (!matched) Mismatched.Add(file);
        }
    }

    public static void KeepCatalog(JsonObject actual, bool matched)
    {
        lock (Gate)
        {
            catalog = actual;
            catalogMismatched = !matched;
        }
    }

    public static void WriteFiles()
    {
        lock (Gate)
        {
            foreach (var (file, cases) in Seen)
            {
                if (!Recording && !Mismatched.Contains(file)) continue;
                JsonObject golden = Golden.Load(file);
                var all = golden["cases"]!.AsArray();
                foreach (var (index, actual) in cases)
                    all[index]!.AsObject()["expected"] = actual.DeepClone();
                Save(file, golden);
            }
            if (catalog != null && (Recording || catalogMismatched))
                Save("catalog", catalog);
        }
    }

    private static void Save(string name, JsonNode content)
    {
        Directory.CreateDirectory(Paths.Actual);
        File.WriteAllText(Path.Combine(Paths.Actual, name + ".json"), Golden.Write(content));
    }
}
