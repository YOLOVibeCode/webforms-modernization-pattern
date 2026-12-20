using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>The active customers, with their id and name only, in the order the database keeps them.</summary>
    public interface IActiveCustomers
    {
        IList<Customer> All();
    }
}
