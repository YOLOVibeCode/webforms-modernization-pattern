using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>ENTRY-12: the day an order placed at a given time ships.</summary>
    public interface IShipDates
    {
        DateTime Promised(DateTime placed, bool rush);
    }
}
