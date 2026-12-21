using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    internal sealed class FixedListSettings : IListSettings
    {
        public int StaleAfterDays { get; set; } = 3;
    }
}
