using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// Moved from <c>Default.Page_Load</c>. The words of the trend stay with the page; the rounding of
    /// the change moved here in Phase 4.
    /// </summary>
    public sealed class DeskFiguresReader : IDeskFigures
    {
        private readonly IOrderFigures _orders;
        private readonly IClock _clock;

        public DeskFiguresReader(IOrderFigures orders, IClock clock)
        {
            _orders = orders;
            _clock = clock;
        }

        public DeskFigures Read()
        {
            DateTime now = _clock.Now;
            DateTime monthStart = new DateTime(now.Year, now.Month, 1);
            DateTime lastMonthStart = monthStart.AddMonths(-1);

            int open = 0;
            int onHold = 0;
            decimal monthToDate = 0;
            decimal lastMonth = 0;

            foreach (OrderFigure order in _orders.All())
            {
                string status = order.Status;
                if (OrderStatus.OpenOnTheDashboard.Contains(status)) open++;
                if (status == "HOLD") onHold++;
                if (status == "CANCELLED") continue;

                DateTime placed = order.Placed;
                if (placed >= monthStart) monthToDate += order.Total;
                else if (placed >= lastMonthStart) lastMonth += order.Total;
            }

            double change = lastMonth == 0 ? 0 : (double)((monthToDate - lastMonth) / lastMonth) * 100;
            return new DeskFigures
            {
                OpenOrders = open,
                OnHold = onHold,
                MonthToDate = monthToDate,
                LastMonth = lastMonth,
                Change = change,
                ChangeInWholePercent = Math.Round(change),
            };
        }
    }
}
