using Acme.OrderDesk.App.Text;

namespace Acme.OrderDesk.App.Tests;

/// <summary>
/// The app's words, written with the shared libraries in the culture the host sets (AppHost runs
/// OrderDeskHost.Configure): the same text the Web Forms pages wrote on .NET Framework.
/// </summary>
public class TextTests
{
    private readonly SiteNumbers _numbers = new();

    [Fact]
    public void A_double_as_dot_net_framework_wrote_it()
    {
        Assert.Equal("189", _numbers.Number(189d));
        Assert.Equal("0", _numbers.Number(-0d));                     // .NET 10 alone writes "-0"
        Assert.Equal("0.3", _numbers.Number(0.1 * 3));              // .NET 10 alone writes 0.30000000000000004
    }

    [Fact]
    public void Decimals_keep_their_digits()
    {
        Assert.Equal("8.25", _numbers.Number(8.25m));
        Assert.Equal("8.250", _numbers.Number(8.250m));
        Assert.Equal("107.3", _numbers.OneDecimal(107.25m));          // halves away from zero
        Assert.Equal("1234", _numbers.Number(1234));
    }

    [Fact]
    public void A_ship_date()
    {
        Assert.Equal("Monday, December 21", new SiteDays().Day(new DateTime(2026, 12, 21, 9, 0, 0)));
    }

    [Fact]
    public void A_weight_added_up_in_binary()
    {
        Assert.Equal("99 lb", new SiteWeights().Pounds(90 * 1.1));     // 99.00000000000001
    }

    [Fact]
    public void The_first_line_of_the_notes()
    {
        var notes = new SiteNotes();
        Assert.Equal("Leave at loading dock B.", notes.FirstLine("Leave at loading dock B.\r\nCall Dana before delivery.", 40));
        Assert.Equal("Second order this month. Check with c...", notes.FirstLine("Second order this month. Check with credit.", 40));
    }

    [Fact]
    public void The_version_is_the_Web_Forms_site_s()
    {
        Assert.Equal("3.2", new AppVersion().Version);
    }
}
