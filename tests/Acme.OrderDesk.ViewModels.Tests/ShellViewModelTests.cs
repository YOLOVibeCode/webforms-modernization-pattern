using Acme.OrderDesk.ViewModels.Tests.Fakes;

namespace Acme.OrderDesk.ViewModels.Tests;

/// <summary>The master page: the role in the header (SITE-1) and the footer.</summary>
public class ShellViewModelTests
{
    private readonly ActingRole _role = new();
    private readonly FixedClock _clock = new(new DateTime(2026, 12, 20, 23, 2, 40));

    private ShellViewModel Shell() => new(_role, _clock, new EnUsText(), new FixedVersion("3.2"));

    [Fact]
    public void The_footer_shows_the_version_and_the_time_of_the_page()
    {
        ShellViewModel shell = Shell();

        Assert.Equal("Acme OrderDesk 3.2 | 12/20/2026 11:02 PM", shell.Footer);

        _clock.Now = new DateTime(2026, 12, 21, 8, 5, 0);
        Assert.Equal("Acme OrderDesk 3.2 | 12/21/2026 8:05 AM", shell.Footer);
    }

    [Fact]
    public void Everyone_starts_as_clerk()
    {
        Assert.Equal("Clerk", Shell().Role);
    }

    [Fact]
    public void Switching_the_role_keeps_it_for_every_page_and_starts_the_page_again()
    {
        ShellViewModel shell = Shell();
        int restarts = 0;
        shell.RoleSwitched += (_, _) => restarts++;

        shell.Role = "Manager";

        Assert.Equal("Manager", _role.Role);
        Assert.Equal("Manager", Shell().Role);    // the next page sees it
        Assert.Equal(1, restarts);
    }

    [Fact]
    public void Choosing_the_role_already_chosen_does_nothing()
    {
        ShellViewModel shell = Shell();
        int restarts = 0;
        shell.RoleSwitched += (_, _) => restarts++;

        shell.Role = "Clerk";

        Assert.Equal(0, restarts);
    }

    [Fact]
    public void The_roles_offered() => Assert.Equal(["Clerk", "Manager"], Shell().Roles);

    [Fact]
    public void A_role_the_list_did_not_offer_is_refused()
    {
        ShellViewModel shell = Shell();
        int switched = 0;
        shell.RoleSwitched += (_, _) => switched++;

        Assert.Throws<RefusedValueException>(() => shell.Role = "Admin");

        Assert.Equal("Clerk", shell.Role);
        Assert.Equal(0, switched);
    }
}
