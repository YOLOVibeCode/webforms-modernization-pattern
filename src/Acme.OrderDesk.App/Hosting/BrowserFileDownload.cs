using Acme.OrderDesk.ViewModels;
using Microsoft.JSInterop;

namespace Acme.OrderDesk.App.Hosting;

/// <summary>Sends a file to the browser through wwwroot/download.js, which saves it under its name.</summary>
internal sealed class BrowserFileDownload(IJSRuntime js) : IFileDownload
{
    public async Task Send(string fileName, string contentType, byte[] content)
    {
        using var stream = new MemoryStream(content);
        using var reference = new DotNetStreamReference(stream);
        await js.InvokeVoidAsync("orderDesk.download", fileName, contentType, reference);
    }
}
