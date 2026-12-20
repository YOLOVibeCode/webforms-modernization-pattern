using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>Moved from <c>Default.Page_Load</c>.</summary>
    public sealed class ReorderList : IReorderList
    {
        private readonly IStockLevels _stock;
        private readonly IStockSettings _settings;

        public ReorderList(IStockLevels stock, IStockSettings settings)
        {
            _stock = stock;
            _settings = settings;
        }

        public IList<ReorderRow> Rows()
        {
            // anything under the threshold, with a suggested reorder up to three times the threshold
            int threshold = _settings.LowStockThreshold;
            var rows = new List<ReorderRow>();
            foreach (StockItem item in _stock.Below(threshold))
            {
                rows.Add(new ReorderRow
                {
                    Sku = item.Sku,
                    Name = item.Name,
                    UnitsInStock = item.UnitsInStock,
                    Reorder = threshold * 3 - item.UnitsInStock,
                });
            }
            return rows;
        }
    }
}
