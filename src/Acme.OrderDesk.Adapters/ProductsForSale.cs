using System;
using System.Collections.Generic;
using System.Data;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>OrderEntry.Page_Load</c>. Only the id, the SKU, the name and the price are read: what the drop-down shows.</summary>
    public sealed class ProductsForSale : IProductsForSale
    {
        public IList<Product> All()
        {
            DataTable products = Database.Query("SELECT Id, Sku, Name, UnitPrice FROM Products WHERE Discontinued = 0 ORDER BY Sku");
            var all = new List<Product>();
            foreach (DataRow product in products.Rows)
            {
                all.Add(new Product
                {
                    Id = Convert.ToInt32(product["Id"]),
                    Sku = Convert.ToString(product["Sku"]),
                    Name = Convert.ToString(product["Name"]),
                    UnitPrice = Convert.ToDecimal(product["UnitPrice"]),
                });
            }
            return all;
        }
    }
}
