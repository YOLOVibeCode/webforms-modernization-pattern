using System.Text;

namespace Acme.OrderDesk.Web.HttpTests;

/// <summary>
/// What ASP.NET refused before any of the site's code ran, so the business library never saw it:
/// a value a list did not offer (event validation) and text that looks like markup (request
/// validation). Nothing in the site asks for either; the framework did both. The new front end
/// refuses the same (Acme.OrderDesk.ViewModels, Posted).
/// </summary>
public sealed class WhatTheSiteRefuses(Site site)
{
    [Fact]
    public async Task A_customer_the_list_did_not_offer()
    {
        site.SkipUnlessRunning();
        site.Reset();
        using var browser = new Browser(site.BaseAddress);
        await browser.Open("OrderEntry.aspx");

        // Customer 8 is the closed account: the list leaves it out, the database still has it.
        Reply reply = await browser.PostBack(new Dictionary<string, string?> { ["ddlCustomer"] = "8" }, eventTarget: "ddlCustomer");

        Assert.Equal(500, reply.Status);
        Assert.Contains("Invalid postback or callback argument", Encoding.UTF8.GetString(reply.Body));
    }

    [Fact]
    public async Task Text_that_looks_like_markup()
    {
        site.SkipUnlessRunning();
        site.Reset();
        using var browser = new Browser(site.BaseAddress);
        await browser.Open("OrderEntry.aspx");

        Reply reply = await browser.PostBack(new Dictionary<string, string?> { ["txtPromo"] = "<b>SAVE10</b>" }, button: "btnCalculate");

        Assert.Equal(500, reply.Status);
        Assert.Contains("A potentially dangerous Request.Form value was detected", Encoding.UTF8.GetString(reply.Body));
    }

    [Fact]
    public async Task An_address_with_markup()
    {
        site.SkipUnlessRunning();
        using var browser = new Browser(site.BaseAddress);

        Reply reply = await browser.Open("OrderDetail.aspx?id=%3Cb%3E");

        Assert.Equal(500, reply.Status);
        Assert.Contains("A potentially dangerous Request.QueryString value was detected", Encoding.UTF8.GetString(reply.Body));
    }
}
