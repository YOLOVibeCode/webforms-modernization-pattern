using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// The orders with a status (any when empty) whose customer's name contains a text (any when
    /// blank), newest first. A search the database cannot run throws the database's exception.
    /// </summary>
    public interface IOrderSearch
    {
        IList<OrderRow> Find(string status, string nameContains);
    }
}
