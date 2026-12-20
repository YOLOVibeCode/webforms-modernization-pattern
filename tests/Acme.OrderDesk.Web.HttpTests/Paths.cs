namespace Acme.OrderDesk.Web.HttpTests;

internal static class Paths
{
    /// <summary>The repository: the folder that holds Acme.OrderDesk.sln.</summary>
    public static string Root { get; } = FindRoot();

    /// <summary>The golden cases, in the repository.</summary>
    public static string Golden => Path.Combine(Root, "tests", "golden");

    /// <summary>Where a run writes what it recorded, or what it saw when a case did not match.</summary>
    public static string Actual => Path.Combine(AppContext.BaseDirectory, "actual");

    public static string Inventory => Path.Combine(Root, "docs", "modernization", "inventory.md");

    private static string FindRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "Acme.OrderDesk.sln")))
            folder = folder.Parent;
        return folder?.FullName
            ?? throw new InvalidOperationException("Acme.OrderDesk.sln was not found above " + AppContext.BaseDirectory);
    }
}
