using Acme.Common;
using Acme.OrderDesk.ViewModels;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Acme.OrderDesk.App.Hosting;

/// <summary>
/// The services of the user connection (Blazor circuit) a piece of code runs for. The shared
/// libraries ask who is acting through a static <see cref="ICurrentUser"/>, as they asked
/// System.Web for the session; this is how that question finds the connection, and so the role.
/// </summary>
public static class ConnectionServices
{
    private static readonly AsyncLocal<IServiceProvider?> Current = new();

    /// <summary>The services of the connection this code runs for, or null outside one.</summary>
    public static IServiceProvider? Services
    {
        get => Current.Value;
        set => Current.Value = value;
    }
}

/// <summary>Sets <see cref="ConnectionServices.Services"/> for everything a connection does: each click, change and navigation.</summary>
internal sealed class ConnectionServicesHandler(IServiceProvider services) : CircuitHandler
{
    public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(Func<CircuitInboundActivityContext, Task> next) =>
        async context =>
        {
            ConnectionServices.Services = services;
            await next(context);
            ConnectionServices.Services = null;
        };
}

/// <summary>
/// SITE-1: a log line is written for the role the user acts as, as the Web Forms log read
/// Session["Role"]. Outside a connection, at start-up, there is none, and the log writes the
/// account the program runs as, as it did outside a request.
/// </summary>
internal sealed class RoleOfTheConnection : ICurrentUser
{
    public string? Name => ConnectionServices.Services?.GetService<IActingRole>()?.Role;
}
