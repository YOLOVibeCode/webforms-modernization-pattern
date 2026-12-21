using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>ENTRY-1 to ENTRY-3: what a new order can be made of.</summary>
    public interface IOrderEntryChoices
    {
        /// <summary>The active customers, in name order as the site's culture sorts names.</summary>
        IList<Customer> Customers();

        /// <summary>The products not discontinued, in SKU order.</summary>
        IList<Product> Products();

        /// <summary>The ten states an order can ship to.</summary>
        IList<string> ShipStates();
    }
}
