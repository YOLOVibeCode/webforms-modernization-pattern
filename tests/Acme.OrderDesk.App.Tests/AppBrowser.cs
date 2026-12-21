using System.Text.Json.Nodes;
using Acme.OrderDesk.App.Components;
using Acme.OrderDesk.App.Hosting;
using Acme.OrderDesk.ViewModels;
using AngleSharp.Dom;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.OrderDesk.App.Tests;

/// <summary>
/// One browser on the app: its own connection, so its own role and order being entered. bUnit
/// renders the app's router, layout and pages with the app's own services; a step changes a
/// field or clicks a button by the id the Web Forms control had, and the page is read back with
/// the HTTP suite's <see cref="HtmlPage"/>.
/// </summary>
internal sealed class AppBrowser : IDisposable
{
    private readonly BunitContext context = new();
    private IRenderedComponent<Routes>? routes;

    /// <param name="replace">Registrations that replace the app's, such as fakes of the business library.</param>
    public AppBrowser(Action<IServiceCollection>? replace = null)
    {
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddOrderDesk();
        context.Services.AddScoped<IFileDownload>(_ => Downloads);
        replace?.Invoke(context.Services);
    }

    /// <summary>The files the app sent to this browser to save.</summary>
    public RecordingDownload Downloads { get; } = new();

    /// <summary>The services of this browser's connection.</summary>
    public IServiceProvider Services => context.Services;

    public Uri Url => new(Navigation.Uri);

    private NavigationManager Navigation => context.Services.GetRequiredService<NavigationManager>();

    private IRenderedComponent<Routes> Page => routes ?? throw new InvalidOperationException("No page is open in this browser yet.");

    /// <summary>Goes to an address, relative to the site, as following a link or typing it does.</summary>
    public void Open(string address)
    {
        ConnectionServices.Services = Services;
        Navigation.NavigateTo(address);
        routes ??= context.Render<Routes>();
    }

    public void Change(string id, string value) => Act(() => Element(id).Change(value));

    public void Check(string id, bool value) => Act(() => Element(id).Change(value));

    public void Click(string id) => Act(() => Element(id).Click());

    /// <summary>Clicks the button in a row of a grid, counting the rows of data from 0.</summary>
    public void ClickInRow(string gridId, int row) => Act(() => Page.FindAll("#" + gridId + " button")[row].Click());

    /// <summary>The page as the browser has it.</summary>
    public string Markup => Page.Markup;

    /// <summary>What the page shows, keyed by control id, as the HTTP suite reads a Web Forms page.</summary>
    public JsonObject Describe(bool withOptions) => new HtmlPage(Url, Page.Markup).Describe(withOptions);

    public void Dispose() => context.Dispose();

    private IElement Element(string id) => Page.Find("#" + id);

    // What the app does for a click or a change, it does for this browser's connection.
    private void Act(Action action)
    {
        ConnectionServices.Services = Services;
        action();
    }
}

/// <summary>Keeps the files the app sends, instead of a browser saving them.</summary>
internal sealed class RecordingDownload : IFileDownload
{
    public List<(string FileName, string ContentType, byte[] Content)> Files { get; } = [];

    public Task Send(string fileName, string contentType, byte[] content)
    {
        Files.Add((fileName, contentType, content));
        return Task.CompletedTask;
    }
}
