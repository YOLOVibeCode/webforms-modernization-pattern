using System.Linq;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>The business library's set of open statuses, written for a statement: 'NEW','HOLD','APPROVED'.</summary>
    internal static class OpenStatuses
    {
        public static readonly string InList = string.Join(",", OrderStatus.Open.Select(s => "'" + s + "'"));
    }
}
