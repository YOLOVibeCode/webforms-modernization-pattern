using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>The time now, on the server's clock.</summary>
    public interface IClock
    {
        DateTime Now { get; }
    }
}
