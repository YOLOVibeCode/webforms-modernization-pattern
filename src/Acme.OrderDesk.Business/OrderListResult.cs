using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>What a search of the order list came to: the rows and the total not yet shipped, or why it failed.</summary>
    public sealed class OrderListResult
    {
        private OrderListResult(IList<OrderListRow> rows, decimal notYetShipped, string error)
        {
            Rows = rows;
            NotYetShipped = notYetShipped;
            Error = error;
        }

        /// <summary>Null when the search failed.</summary>
        public IList<OrderListRow> Rows { get; private set; }

        /// <summary>LIST-2: the total of the rows that are new, on hold or approved.</summary>
        public decimal NotYetShipped { get; private set; }

        /// <summary>The database's message when the search failed; otherwise null.</summary>
        public string Error { get; private set; }

        public static OrderListResult Found(IList<OrderListRow> rows, decimal notYetShipped)
        {
            return new OrderListResult(rows, notYetShipped, null);
        }

        public static OrderListResult Failed(string error)
        {
            return new OrderListResult(null, 0, error);
        }
    }
}
