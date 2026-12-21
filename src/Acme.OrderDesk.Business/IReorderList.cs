using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>DASH-5: the products running low, fewest first, with a suggested reorder.</summary>
    public interface IReorderList
    {
        IList<ReorderRow> Rows();
    }
}
