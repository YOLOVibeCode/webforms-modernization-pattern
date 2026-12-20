using System.Collections.Generic;
using System.Linq;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>Customers held in a list; the seeded ones unless the test gives others.</summary>
    internal sealed class CustomersInMemory : ICustomerLookup
    {
        public readonly List<Customer> Customers;

        public CustomersInMemory()
            : this(Seeded.Customers())
        {
        }

        public CustomersInMemory(List<Customer> customers)
        {
            Customers = customers;
        }

        public Customer Find(int customerId)
        {
            return Customers.Single(c => c.Id == customerId);
        }
    }
}
