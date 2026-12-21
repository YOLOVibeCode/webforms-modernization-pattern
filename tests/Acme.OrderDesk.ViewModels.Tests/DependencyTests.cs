namespace Acme.OrderDesk.ViewModels.Tests;

/// <summary>The view models hold no rule and know no UI framework: they reference nothing else.</summary>
public class DependencyTests
{
    [Fact]
    public void The_view_models_reference_the_business_library_and_the_MVVM_toolkit_only()
    {
        string[] referenced = typeof(ShellViewModel).Assembly.GetReferencedAssemblies()
            .Select(assembly => assembly.Name!)
            .Where(name => name != "netstandard" && !name.StartsWith("System", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(["Acme.OrderDesk.Business", "CommunityToolkit.Mvvm"], referenced);
    }
}
