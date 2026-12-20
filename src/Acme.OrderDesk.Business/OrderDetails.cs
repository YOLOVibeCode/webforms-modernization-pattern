using System;
using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>What the order page shows.</summary>
    public sealed class OrderDetails
    {
        public OrderRecord Order { get; set; }

        public IList<OrderLineRecord> Lines { get; set; }

        public ShippingNote Note { get; set; }

        /// <summary>When the note is Shipped.</summary>
        public DateTime ShippedDate { get; set; }

        /// <summary>When the note is Promised.</summary>
        public DateTime Promised { get; set; }

        /// <summary>When the note is Promised: today is past the promised date.</summary>
        public bool Late { get; set; }
    }
}
