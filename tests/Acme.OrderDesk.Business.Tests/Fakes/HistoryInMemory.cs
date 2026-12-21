using System.Collections.Generic;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>Order counts held in a dictionary, the seeded ones; records the customers asked about.</summary>
    internal sealed class HistoryInMemory : IOrderHistory
    {
        public readonly Dictionary<int, int> Counts = Seeded.OrdersNotCancelled();
        public readonly List<int> Asked = new List<int>();

        public int CountNotCancelled(int customerId)
        {
            Asked.Add(customerId);
            return Counts[customerId];
        }
    }
}
