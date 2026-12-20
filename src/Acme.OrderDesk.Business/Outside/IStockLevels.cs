using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>The products not discontinued with fewer units in stock than a threshold, fewest first, then by SKU.</summary>
    public interface IStockLevels
    {
        IList<StockItem> Below(int threshold);
    }
}
