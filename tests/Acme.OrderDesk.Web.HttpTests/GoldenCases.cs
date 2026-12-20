using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

[assembly: AssemblyFixture(typeof(Acme.OrderDesk.Web.HttpTests.Site))]

// One site, one database: the cases take turns.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace Acme.OrderDesk.Web.HttpTests;

/// <summary>
/// Every golden case in tests/golden, played against the untouched site from a freshly seeded
/// database. The expected values were captured from the site, never written by hand.
/// </summary>
public sealed class GoldenCases
{
    private readonly Site site;

    public GoldenCases(Site site) => this.site = site;

    public static IEnumerable<TheoryDataRow<string, int>> All()
    {
        foreach (string file in Golden.CaseFiles)
        {
            JsonArray cases = Golden.Load(file)["cases"]!.AsArray();
            for (int i = 0; i < cases.Count; i++)
                yield return new TheoryDataRow<string, int>(file, i) { TestDisplayName = file + ": " + (string)cases[i]!["name"]! };
        }
    }

    [Theory]
    [MemberData(nameof(All))]
    public async Task Case(string file, int index)
    {
        site.SkipUnlessRunning();
        JsonObject golden = Golden.Load(file)["cases"]![index]!.AsObject();

        site.Reset();
        using var runner = new CaseRunner(site);
        JsonArray actual = await runner.Run(golden["steps"]!.AsArray());

        JsonNode? expected = golden["expected"];
        bool matched = expected != null && Golden.Same(expected, actual);
        Recorder.Keep(file, index, actual, matched);
        if (Recorder.Recording) return;

        Assert.True(expected != null, "This case has no expected values yet. Record them from the site: see tests/golden/README.md.");
        Assert.True(matched, Golden.Differences(expected!, actual));
    }

    /// <summary>The customers, products and orders the site seeds a new database with.</summary>
    [Fact]
    public void The_seeded_data()
    {
        site.SkipUnlessRunning();
        Snapshot seeded = Snapshot.Read(site.PristineFile, "Customers", "Products", "Orders", "OrderLines");
        var actual = new JsonObject
        {
            ["about"] = "What a new database holds, read from the database the site created and seeded. Recorded from the site; see README.md.",
            ["customers"] = seeded.Rows("Customers"),
            ["products"] = seeded.Rows("Products"),
            ["orders"] = seeded.Rows("Orders"),
            ["orderLines"] = seeded.Rows("OrderLines"),
        };
        var normalizer = new Normalizer();
        normalizer.Apply(actual);

        string path = Path.Combine(Paths.Golden, "catalog.json");
        JsonNode? expected = File.Exists(path) ? JsonNode.Parse(File.ReadAllText(path)) : null;
        bool matched = expected != null && Golden.Same(new JsonArray(expected.DeepClone()), new JsonArray(actual.DeepClone()));
        Recorder.KeepCatalog(actual, matched);
        if (Recorder.Recording) return;

        Assert.True(expected != null, "tests/golden/catalog.json is missing. Record it from the site: see tests/golden/README.md.");
        Assert.True(matched, Golden.Differences(new JsonArray(expected!.DeepClone()), new JsonArray(actual.DeepClone())));
    }

    /// <summary>Part B covers every rule in the inventory with at least one case.</summary>
    [Fact]
    public void Every_rule_in_the_inventory_has_a_case()
    {
        var rules = Regex.Matches(File.ReadAllText(Paths.Inventory), @"^\| ((?:ENTRY|DETAIL|LIST|DASH|SITE)-\d+) \|", RegexOptions.Multiline)
            .Select(m => m.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);
        var covered = Golden.CaseFiles
            .SelectMany(file => Golden.Load(file)["cases"]!.AsArray())
            .SelectMany(c => c!["rules"]!.AsArray().Select(r => (string)r!))
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(32, rules.Count);
        Assert.Empty(rules.Except(covered).Order(StringComparer.Ordinal));
        Assert.Empty(covered.Except(rules).Order(StringComparer.Ordinal));
    }
}
