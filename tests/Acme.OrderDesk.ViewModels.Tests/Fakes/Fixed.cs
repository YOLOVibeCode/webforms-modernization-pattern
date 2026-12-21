using Acme.OrderDesk.ViewModels;

namespace Acme.OrderDesk.ViewModels.Tests.Fakes;

internal sealed class FixedClock(DateTime now) : IClock
{
    public DateTime Now { get; set; } = now;
}

internal sealed class FixedVersion(string version) : IAppVersion
{
    public string Version { get; } = version;
}
