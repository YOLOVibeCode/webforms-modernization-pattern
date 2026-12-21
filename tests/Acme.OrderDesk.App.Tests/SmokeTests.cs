using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Acme.OrderDesk.App.Tests;

/// <summary>The app as Program.cs starts it: each page answers at the address of its Web Forms page.</summary>
public sealed class SmokeTests(AppHost host)
{
    [Fact]
    public async Task Every_page_answers_at_its_Web_Forms_address()
    {
        host.SkipUnlessAvailable();
        await using var app = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseSetting("DataRoot", host.Root));
        using HttpClient client = app.CreateClient();

        foreach (string page in new[] { "/", "/Default.aspx", "/Orders.aspx", "/OrderDetail.aspx?id=1", "/OrderEntry.aspx" })
        {
            using HttpResponseMessage response = await client.GetAsync(page, Xunit.TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("_framework/blazor.web.js", await response.Content.ReadAsStringAsync(Xunit.TestContext.Current.CancellationToken));
        }
        foreach (string file in new[] { "/Content/site.css", "/download.js" })
        {
            using HttpResponseMessage response = await client.GetAsync(file, Xunit.TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        using HttpResponseMessage missing = await client.GetAsync("/Nothing.aspx", Xunit.TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }
}
