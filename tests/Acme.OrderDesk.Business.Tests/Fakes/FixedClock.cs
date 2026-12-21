using System;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>A clock that shows the time the test sets.</summary>
    internal sealed class FixedClock : IClock
    {
        public FixedClock(DateTime now)
        {
            Now = now;
        }

        public DateTime Now { get; set; }
    }
}
