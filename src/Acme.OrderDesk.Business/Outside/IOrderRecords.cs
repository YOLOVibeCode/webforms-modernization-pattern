using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>A saved order and its lines.</summary>
    public interface IOrderRecords
    {
        /// <summary>Null when there is no such order.</summary>
        OrderRecord Find(int orderId);

        /// <summary>The lines in the order they were saved.</summary>
        IList<OrderLineRecord> Lines(int orderId);
    }
}
