using System;
using System.Data;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>OrderEntry.ddlCustomer_SelectedIndexChanged</c>. The id is a number, so it can be written into the statement.</summary>
    public sealed class CustomerLookup : ICustomerLookup
    {
        public Customer Find(int customerId)
        {
            DataRow customer = Database.Query("SELECT * FROM Customers WHERE Id = " + customerId).Rows[0];
            return new Customer
            {
                Id = Convert.ToInt32(customer["Id"]),
                Name = Convert.ToString(customer["Name"]),
                Email = Convert.ToString(customer["Email"]),
                Tier = Convert.ToString(customer["Tier"]),
                State = Convert.ToString(customer["State"]),
                TaxExempt = Convert.ToInt32(customer["TaxExempt"]) == 1,
                CreditLimit = Convert.ToDecimal(customer["CreditLimit"]),
            };
        }
    }
}
