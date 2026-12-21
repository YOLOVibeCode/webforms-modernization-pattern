using Acme.Common;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Acme.OrderDesk.App.Components.Layout;

/// <summary>
/// What Global.asax's Application_Error did: writes an unhandled error to the log, with the
/// address it happened on. The page then shows its ErrorContent, not the error's details.
/// </summary>
public sealed class LoggedErrorBoundary : ErrorBoundary
{
    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    protected override async Task OnErrorAsync(Exception exception)
    {
        Log.Error("Unhandled error on /" + Navigation.ToBaseRelativePath(Navigation.Uri), exception);
        await base.OnErrorAsync(exception);
    }
}
