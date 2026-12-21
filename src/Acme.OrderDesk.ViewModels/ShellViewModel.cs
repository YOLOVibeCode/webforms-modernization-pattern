namespace Acme.OrderDesk.ViewModels;

/// <summary>
/// Site.Master: who is acting (SITE-1) and the footer. Choosing another role starts the page
/// again, as the master page's redirect to the same address did.
/// </summary>
public sealed class ShellViewModel(IActingRole role, IClock clock, IStampText stamps, IAppVersion version) : ObservableObject
{
    /// <summary>Raised when the role changes: the page starts again, under the new role.</summary>
    public event EventHandler? RoleSwitched;

    /// <summary>The roles to choose from.</summary>
    public IReadOnlyList<string> Roles { get; } = ["Clerk", "Manager"];

    /// <summary>Who is acting. A role the list did not offer is refused.</summary>
    public string Role
    {
        get => role.Role;
        set
        {
            Posted.Offered(value, Roles, "role");
            // Web Forms raised SelectedIndexChanged only when the choice changed.
            if (SetProperty(role.Role, value, role, (r, v) => r.Role = v))
                RoleSwitched?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>The version and the time of the page, read each time the page is drawn.</summary>
    public string Footer => "Acme OrderDesk " + version.Version + " | " + stamps.Stamp(clock.Now);
}
