using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>Every order's status, total and date.</summary>
    public interface IOrderFigures
    {
        IList<OrderFigure> All();
    }
}
