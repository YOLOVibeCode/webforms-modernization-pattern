using Acme.Data;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>Orders.btnExport_Click</c>: the search's own table, written by <see cref="CsvExport"/>.</summary>
    public sealed class OrderCsv : IOrderCsv
    {
        public byte[] Export(string status, string nameContains)
        {
            OrderSearchStatement statement = OrderSearchStatement.For(status, nameContains);
            return CsvExport.ToBytes(Database.Query(statement.Sql, statement.Args));
        }
    }
}
