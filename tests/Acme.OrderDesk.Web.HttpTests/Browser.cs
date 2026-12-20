using System.Net;
using System.Text;

namespace Acme.OrderDesk.Web.HttpTests;

/// <summary>
/// One browser: its own cookies, so its own session and cart. It gets pages and posts them back
/// with their view state, as a person clicking through the site would.
/// </summary>
internal sealed class Browser : IDisposable
{
    private readonly HttpClient http;

    public Browser(Uri baseAddress)
    {
        var handler = new HttpClientHandler
        {
            CookieContainer = new CookieContainer(),
            UseCookies = true,
            AllowAutoRedirect = true,
        };
        http = new HttpClient(handler) { BaseAddress = baseAddress, Timeout = TimeSpan.FromMinutes(2) };
    }

    /// <summary>The page the browser shows. A file download leaves it where it was.</summary>
    public HtmlPage? Page { get; private set; }

    public Task<Reply> Open(string path) => Send(new HttpRequestMessage(HttpMethod.Get, path));

    /// <summary>
    /// Posts the current page back: every field as it stands, the values in <paramref name="set"/>
    /// (null clears a check box), and either the button that was clicked or the control that raised
    /// the postback.
    /// </summary>
    public Task<Reply> PostBack(
        IReadOnlyDictionary<string, string?> set,
        string? button = null,
        string? eventTarget = null,
        string eventArgument = "")
    {
        HtmlPage page = Page ?? throw new InvalidOperationException("No page is open.");
        var form = new Dictionary<string, string>(page.Fields, StringComparer.Ordinal);
        foreach (var (control, value) in set)
        {
            string name = page.NameOf(control);
            if (value == null) form.Remove(name);
            else form[name] = value;
        }
        if (button != null)
        {
            string name = page.NameOf(button);
            form[name] = page.ButtonValue(name);
        }
        if (eventTarget != null)
        {
            form["__EVENTTARGET"] = page.NameOf(eventTarget);
            form["__EVENTARGUMENT"] = eventArgument;
        }
        var request = new HttpRequestMessage(HttpMethod.Post, new Uri(page.Url, page.FormAction))
        {
            Content = new FormUrlEncodedContent(form),
        };
        return Send(request);
    }

    public void Dispose() => http.Dispose();

    private async Task<Reply> Send(HttpRequestMessage request)
    {
        using (request)
        using (HttpResponseMessage response = await http.SendAsync(request))
        {
            byte[] body = await response.Content.ReadAsByteArrayAsync();
            var reply = new Reply(
                (int)response.StatusCode,
                response.RequestMessage?.RequestUri ?? request.RequestUri!,
                response.Content.Headers.ContentType?.MediaType ?? "",
                response.Content.Headers.TryGetValues("Content-Disposition", out var disposition) ? string.Join(", ", disposition) : null,
                body);
            if (reply.IsHtml) Page = new HtmlPage(reply.Url, Encoding.UTF8.GetString(body));
            return reply;
        }
    }
}

internal sealed record Reply(int Status, Uri Url, string ContentType, string? Disposition, byte[] Body)
{
    public bool IsHtml => ContentType.Equals("text/html", StringComparison.OrdinalIgnoreCase);
}
