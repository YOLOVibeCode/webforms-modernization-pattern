using System;
using System.Data;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>OrderEntry.btnAdd_Click</c>. The id is a number, so it can be written into the statement.</summary>
    public sealed class ProductLookup : IProductLookup
    {
        public Product Find(int productId)
        {
            DataRow product = Database.Query("SELECT * FROM Products WHERE Id = " + productId).Rows[0];
            return new Product
            {
                Id = Convert.ToInt32(product["Id"]),
                Sku = Convert.ToString(product["Sku"]),
                Name = Convert.ToString(product["Name"]),
                Category = Convert.ToString(product["Category"]),
                UnitPrice = Convert.ToDecimal(product["UnitPrice"]),
                WeightLbs = Convert.ToDouble(product["WeightLbs"]),
                UnitsInStock = Convert.ToInt32(product["UnitsInStock"]),
            };
        }
    }
}
