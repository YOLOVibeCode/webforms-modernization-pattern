using System.Text.Json.Nodes;

namespace Acme.OrderDesk.App.Tests;

/// <summary>
/// Phase 4, step 5: every golden case in tests/golden, played against the app from a freshly made
/// database. What the app shows and stores must be what the Web Forms site showed and stored: the
/// expected values are the ones recorded from the site, never from the app.
/// </summary>
public sealed class GoldenJourneys(AppHost host)
{
    public static IEnumerable<TheoryDataRow<string, int>> All()
    {
        foreach (string file in Golden.CaseFiles)
        {
            JsonArray cases = Golden.Load(file)["cases"]!.AsArray();
            for (int i = 0; i < cases.Count; i++)
                yield return new TheoryDataRow<string, int>(file, i) { TestDisplayName = file + ": " + (string)cases[i]!["name"]! };
        }
    }

    /// <summary>Phase 4 is done when every page has a counterpart: no golden case may be skipped for want of one.</summary>
    [Fact]
    public void Every_page_the_golden_cases_go_to_is_here()
    {
        string[] missing = Golden.CaseFiles
            .SelectMany(file => Golden.Load(file)["cases"]!.AsArray())
            .SelectMany(golden => AppCaseRunner.PagesMissing(golden!["steps"]!.AsArray()))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        Assert.Empty(missing);
    }

    [Theory]
    [MemberData(nameof(All))]
    public void Case(string file, int index)
    {
        JsonObject golden = Golden.Load(file)["cases"]![index]!.AsObject();
        JsonArray steps = golden["steps"]!.AsArray();
        IReadOnlyList<string> missing = AppCaseRunner.PagesMissing(steps);
        if (missing.Count > 0) Assert.Skip("The app has no page yet for " + string.Join(", ", missing) + ".");
        host.SkipUnlessAvailable();

        host.Reset();
        using var runner = new AppCaseRunner(host);
        JsonArray actual = runner.Run(steps);
        JsonNode expected = golden["expected"] ?? throw new InvalidOperationException("The case has no expected values: record them from the Web Forms site.");
        bool matched = Golden.Same(expected, actual);
        if (!matched)
        {
            // What the app did, to compare with the case: in the run's actual/ folder.
            Directory.CreateDirectory(Paths.Actual);
            System.IO.File.WriteAllText(Path.Combine(Paths.Actual, file + "." + index + ".app.json"), Golden.Write(actual));
        }
        Assert.True(matched, Golden.Differences(expected, actual));
    }
}
