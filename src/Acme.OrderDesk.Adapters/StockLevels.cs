using System.Collections.Generic;
using System.Data;
using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>Default.Page_Load</c>. The threshold is a number, so it can be written into the statement.</summary>
    public sealed class StockLevels : IStockLevels
    {
        public IList<StockItem> Below(int threshold)
        {
            DataTable lowStock = Database.Query(
                "SELECT Sku, Name, UnitsInStock FROM Products WHERE Discontinued = 0 AND UnitsInStock < " + threshold +
                " ORDER BY UnitsInStock, Sku");
            var items = new List<StockItem>();
            foreach (DataRow row in lowStock.Rows)
            {
                items.Add(new StockItem
                {
                    Sku = row.Str("Sku"),
                    Name = row.Str("Name"),
                    UnitsInStock = row.Int("UnitsInStock"),
                });
            }
            return items;
        }
    }
}
