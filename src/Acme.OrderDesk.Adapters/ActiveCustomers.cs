using System;
using System.Collections.Generic;
using System.Data;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>OrderEntry.Page_Load</c>. Only the id and the name are read: what the drop-down shows.</summary>
    public sealed class ActiveCustomers : IActiveCustomers
    {
        public IList<Customer> All()
        {
            DataTable customers = Database.Query("SELECT Id, Name FROM Customers WHERE IsActive = 1");
            var all = new List<Customer>();
            foreach (DataRow customer in customers.Rows)
            {
                all.Add(new Customer
                {
                    Id = Convert.ToInt32(customer["Id"]),
                    Name = Convert.ToString(customer["Name"]),
                });
            }
            return all;
        }
    }
}
