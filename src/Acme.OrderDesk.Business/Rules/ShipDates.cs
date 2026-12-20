using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// Moved from three copies that agree: <c>OrderEntry.btnCalculate_Click</c> (the time of the
    /// click), <c>btnSubmit_Click</c> (the e-mail, the time the order was saved) and
    /// <c>OrderDetail.LoadOrder</c> (the time the order was saved).
    /// </summary>
    public sealed class ShipDates : IShipDates
    {
        public DateTime Promised(DateTime placed, bool rush)
        {
            // same day before the 2 PM cutoff (4 PM for rush), never on a weekend
            int cutoff = rush ? 16 : 14;
            DateTime shipDate = placed.Hour < cutoff ? placed.Date : placed.Date.AddDays(1);
            while (shipDate.DayOfWeek == DayOfWeek.Saturday || shipDate.DayOfWeek == DayOfWeek.Sunday)
                shipDate = shipDate.AddDays(1);
            return shipDate;
        }
    }
}
