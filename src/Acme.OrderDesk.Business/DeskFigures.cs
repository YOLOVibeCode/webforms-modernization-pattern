namespace Acme.OrderDesk.Business
{
    /// <summary>The figures at the top of the dashboard.</summary>
    public sealed class DeskFigures
    {
        /// <summary>DASH-1: new and approved orders.</summary>
        public int OpenOrders { get; set; }

        /// <summary>DASH-1: orders on credit hold.</summary>
        public int OnHold { get; set; }

        /// <summary>DASH-2: the orders not cancelled placed since the first of this month.</summary>
        public decimal MonthToDate { get; set; }

        /// <summary>DASH-2: the orders not cancelled placed in the calendar month before.</summary>
        public decimal LastMonth { get; set; }

        /// <summary>DASH-3: the change from last month to this month in percent, not rounded; 0 when there were no sales last month.</summary>
        public double Change { get; set; }

        /// <summary>
        /// DASH-3: <see cref="Change"/> in whole percent. A half goes to the even neighbour, the way
        /// <see cref="System.Math.Round(double)"/> rounds; a small fall rounds to minus zero.
        /// </summary>
        public double ChangeInWholePercent { get; set; }
    }
}
