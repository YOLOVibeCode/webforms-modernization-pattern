using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>The products not discontinued, in SKU order, with their id, SKU, name and price only.</summary>
    public interface IProductsForSale
    {
        IList<Product> All();
    }
}
