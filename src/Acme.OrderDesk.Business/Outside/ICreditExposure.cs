using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>Every active customer with the open balance of <see cref="OrderStatus.Open"/> orders, in the database's order.</summary>
    public interface ICreditExposure
    {
        IList<CustomerExposure> ActiveCustomers();
    }
}
