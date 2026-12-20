using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>DASH-4: the customers with an open balance, highest share of their limit first.</summary>
    public interface ICreditWatch
    {
        IList<CreditWatchRow> Rows();
    }
}
