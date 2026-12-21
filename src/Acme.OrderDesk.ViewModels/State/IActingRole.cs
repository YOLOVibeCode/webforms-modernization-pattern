namespace Acme.OrderDesk.ViewModels;

/// <summary>
/// Who is acting, Clerk or Manager (SITE-1). The Web Forms site kept it in Session["Role"]. The
/// app keeps one for each user's connection.
/// </summary>
public interface IActingRole
{
    string Role { get; set; }
}

/// <summary>Everyone starts as Clerk.</summary>
public sealed class ActingRole : IActingRole
{
    public string Role { get; set; } = "Clerk";
}
