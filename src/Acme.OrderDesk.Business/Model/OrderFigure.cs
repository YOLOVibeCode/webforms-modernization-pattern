using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>What the dashboard needs of an order.</summary>
    public sealed class OrderFigure
    {
        public string Status { get; set; }

        public decimal Total { get; set; }

        public DateTime Placed { get; set; }
    }
}
